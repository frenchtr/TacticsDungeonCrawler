using System.Collections;
using System.IO;
using NUnit.Framework;
using Tactics.Runtime.Application.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Turns;
using Tactics.Runtime.Presentation.Content;
using Tactics.Runtime.Presentation.Hud;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using UnityEngine.UIElements.TestFramework;

public class CombatHudStatesTest : RuntimeUITestFixture
{
    Camera m_Camera;
    CombatHud m_Hud;
    CombatSession m_Session;
    GameObject m_HudObject;

    [UnityTest]
    public IEnumerator States()
    {
        m_Camera = new GameObject("Background").AddComponent<Camera>();
        m_Camera.clearFlags = CameraClearFlags.SolidColor;

        m_HudObject = new GameObject("HUD");
        m_HudObject.SetActive(false);
        var panel = m_HudObject.AddComponent<PanelRenderer>();
#if UNITY_EDITOR
        panel.panelSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Runtime/Presentation/CombatHud/PanelSettings.asset");
        panel.visualTreeAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Runtime/Presentation/CombatHud/CombatHud.uxml");
#endif
        m_Hud = m_HudObject.AddComponent<CombatHud>();
#if UNITY_EDITOR
        var serializedHud = new UnityEditor.SerializedObject(m_Hud);
        serializedHud.FindProperty("panelSettings").objectReferenceValue = panel.panelSettings;
        serializedHud.FindProperty("hudAsset").objectReferenceValue = panel.visualTreeAsset;
        serializedHud.FindProperty("art").objectReferenceValue = UnityEditor.AssetDatabase.LoadAssetAtPath<HudArtCatalog>("Assets/Runtime/Presentation/CombatHud/HudArtCatalog.asset");
        serializedHud.FindProperty("panelRenderer").objectReferenceValue = panel;
        serializedHud.ApplyModifiedPropertiesWithoutUndo();
#endif
        m_HudObject.SetActive(true);
        yield return null;
        SetPanelRenderer(panel);
        simulate.FrameUpdate();

        ResetState();
        m_Hud.Refresh();
        simulate.FrameUpdate();

        var ability = rootVisualElement.Q<Button>("ability-0");
        Assert.That(ability, Is.Not.Null, "ability-0");
        var abilityIcon = ability.Q("ability-icon");
        Assert.That(abilityIcon, Is.Not.Null, "ability-icon");
        Assert.That(HasArt(abilityIcon), "ability-0 is missing a fantasy icon");
        var portrait = rootVisualElement.Q("chip-portrait-icon");
        Assert.That(portrait, Is.Not.Null, "chip-portrait-icon");
        Assert.That(HasArt(portrait), "timeline portrait is missing pack art");
        simulate.Click(ability);
        simulate.FrameUpdate();
        Assert.That(m_Session.Pending, Is.EqualTo(0));

        Assert.That(rootVisualElement.Q("phase-card"), Is.Null, "persistent phase banner should be gone");
        Assert.That(rootVisualElement.Q("end-turn-icon"), Is.Null, "end turn icon should be gone");
        var timeline = rootVisualElement.Q("initiative");
        Assert.That(timeline, Is.Not.Null, "initiative");
        Assert.That(timeline.layout.width >= 800f, "timeline should span at least the old banner width");
        Assert.That(rootVisualElement.Q(className: "round-break"), Is.Not.Null, "timeline should mark round ends");
        var abilityKey = ability.Q<Label>("ability-key");
        Assert.That(abilityKey, Is.Not.Null, "ability-key");
        Assert.That(abilityKey.text, Is.EqualTo("1"));
        Assert.That(rootVisualElement.Q("encounter-name"), Is.Null, "encounter name should be gone");
        Assert.That(rootVisualElement.Q("round-label"), Is.Null, "round label should be gone");
        Assert.That(rootVisualElement.Q("phase-status"), Is.Null, "phase status should be gone");
        var logLine = rootVisualElement.Q(className: "log-line") as Label;
        Assert.That(logLine, Is.Not.Null, "log-line");
        Assert.That(logLine.enableRichText, "combat log should parse rich text");
        m_Hud.Refresh();
        simulate.FrameUpdate();
        Assert.That(ability.ClassListContains("selected"), "selected ability should be marked");

        yield return Capture("default", ResetState, "initiative", "party-card-0", "action-bar", "combat-log", "end-turn", "chip-portrait");
        yield return Capture("low-health", SetLowHealth, "party-hp", "party-card-0");
        yield return Capture("ability-selected", SelectAbility, "ability-0", "action-bar", "actor-ap");
        yield return Capture("flash", ShowFlash, "flash-toast", "flash-text");
        yield return Capture("victory", ShowVictory, "result", "play-again");

        Object.Destroy(m_HudObject);
        Object.Destroy(m_Camera.gameObject);
    }

    static bool HasArt(VisualElement element)
    {
        var image = element.resolvedStyle.backgroundImage;
        return image.texture != null || image.sprite != null;
    }

    void ResetState()
    {
        m_Session = new CombatSession("slice1", new CombatRules(), 0.35f, LoadPlayCatalog(), new CombatRandom(UnityEngine.Random.Range));
        m_Session.Build();
        m_Session.isReady = true;
        m_Session.Turns.Begin();
        TurnEntry entry;
        do { entry = m_Session.Turns.Advance(); }
        while (entry != null && entry.side != "hero");
        m_Session.OnPlayerTurn();
        m_Session.Log("<b>Combat: Goblin Scouts</b>  (2 vs 2)");
        m_Hud.Bind(m_Session, null);
        m_Hud.Refresh();
    }

    void SetLowHealth()
    {
        ResetState();
        var hero = m_Session.Units[m_Session.Selected];
        hero.SetHp(4);
        m_Hud.Refresh();
    }

    void SelectAbility()
    {
        ResetState();
        m_Session.ChooseAbility(0);
        m_Hud.Refresh();
    }

    void ShowFlash()
    {
        ResetState();
        m_Session.Flash("That tile is blocked");
        m_Hud.Refresh();
    }

    void ShowVictory()
    {
        ResetState();
        m_Session.ResultTitle = "Victory";
        m_Session.ResultBody = "The Goblin Scouts are defeated in 3 rounds.";
        m_Session.isOver = true;
        m_Hud.Refresh();
    }

    IEnumerator Capture(string state, System.Action setState, params string[] sized)
    {
        foreach (var (background, color) in new[] { ("dark", new Color(0.06f, 0.06f, 0.06f)), ("light", new Color(0.96f, 0.96f, 0.96f)) })
        {
            m_Camera.backgroundColor = color;
            ResetState();
            setState();
            for (var frame = 0; frame < 5; frame++)
                simulate.FrameUpdate();
            yield return null;
            var log = $"[UI check] {state}:";
            foreach (var name in sized)
            {
                var element = rootVisualElement.Q(name);
                Assert.That(element, Is.Not.Null, name);
                Assert.That(element.layout.width > 0 && element.layout.height > 0, $"{name} has no size");
                log += $" {name} {element.layout.width:0}x{element.layout.height:0}";
            }
            Debug.Log(log);
            if (Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                continue;
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            var width = Mathf.Min(1024, shot.width);
            var height = shot.height * width / shot.width;
            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            Graphics.Blit(shot, target);
            RenderTexture.active = target;
            var small = new Texture2D(width, height, TextureFormat.RGB24, false);
            small.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            Directory.CreateDirectory("Temp/UIStates");
            File.WriteAllBytes($"Temp/UIStates/{state}-{background}.png", small.EncodeToPNG());
            Object.Destroy(shot);
            Object.Destroy(small);
        }
    }

    static GameCatalog LoadPlayCatalog()
    {
#if UNITY_EDITOR
        var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameCatalogAsset>("Assets/Runtime/Presentation/Content/GameCatalogAsset.asset");
        if (asset == null)
        {
            throw new System.InvalidOperationException("PlayMode HUD tests require the baked GameCatalogAsset.");
        }

        return asset.Create();
#else
        throw new System.InvalidOperationException("PlayMode HUD tests require the baked GameCatalogAsset.");
#endif
    }
}
