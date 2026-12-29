using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Input;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using GridBoard = Tactics.Runtime.Domain.Grid.Grid;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Tests.PlayMode.Combat
{
    /// <summary>
    /// PlayMode Combat Encounter fixture with authored prefabs and a fake presentation clock.
    /// </summary>
    internal sealed class CombatResolvePlayModeFixture
    {
        public const float Step = 0.01f;
        public const string WaitReason = "Wait for the current action";

        private const string CellPrefabPath = "Assets/Runtime/Content/Combat/Cell.prefab";
        private const string RockPrefabPath = "Assets/Runtime/Content/Combat/Rock.prefab";
        private const string CharacterPrefabPath = "Assets/Runtime/Content/Combat/Character.prefab";
        private const string CameraRigPrefabPath = "Assets/Runtime/Content/Camera/CameraRig.prefab";
        private const string FloatingTextPrefabPath = "Assets/Runtime/Content/Combat/FloatingText.prefab";
        private const string InputActionsPath = "Assets/Runtime/Presentation/Input/Tactics.inputactions";

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly Dictionary<int, FakeCombatPresentationClock> viewClocks = new Dictionary<int, FakeCombatPresentationClock>();
        private float previousTimeScale = 1f;
        private float previousCaptureDeltaTime;
        private CombatFight fight;
        private TacticsInput tacticsInput;
        private GameObject hostObject;

        public GameCatalog Catalog { get; private set; }

        public CombatSession Session { get; private set; }

        public CombatFight Fight => this.fight;

        public CombatHud Hud { get; private set; }

        public FakeCombatPresentationClock Clock { get; private set; }

        public PartyModel Party { get; private set; }

        public static CombatResolvePlayModeFixture Create()
        {
            return Create(false);
        }

        public static CombatResolvePlayModeFixture CreateProductionClock()
        {
            return Create(true);
        }

        private static CombatResolvePlayModeFixture Create(bool productionClock)
        {
            var fixture = new CombatResolvePlayModeFixture();
            fixture.previousTimeScale = Time.timeScale;
            fixture.previousCaptureDeltaTime = Time.captureDeltaTime;
            Time.timeScale = 1f;
            fixture.Catalog = new GameCatalog();
            fixture.Party = CreateOutfittedParty(fixture.Catalog);
            fixture.Clock = new FakeCombatPresentationClock();
            fixture.hostObject = fixture.CreateObject("combat-resolve-host");
            fixture.hostObject.AddComponent<CombatResolvePlayModeHost>();
            Camera camera = fixture.CreateObject("combat-resolve-camera").AddComponent<Camera>();
            CombatHud hud = fixture.CreateHud();
            fixture.Hud = hud;
            InputActionAsset inputActions = LoadAsset<InputActionAsset>(InputActionsPath);
            fixture.tacticsInput = new TacticsInput(inputActions);
            fixture.tacticsInput.Enable();
            fixture.Session = new CombatSession(
                CatalogFind.Encounter(fixture.Catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                fixture.Catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                fixture.Party);
            fixture.Session.Build();
            fixture.fight = new CombatFight(
                fixture.hostObject.GetComponent<CombatResolvePlayModeHost>(),
                camera,
                hud,
                LoadPrefab(CharacterPrefabPath),
                LoadPrefab(CellPrefabPath),
                LoadPrefab(RockPrefabPath),
                LoadPrefab(CameraRigPrefabPath),
                LoadPrefab(FloatingTextPrefabPath),
                new CombatRules(),
                0f,
                fixture.Catalog,
                fixture.tacticsInput,
                productionClock ? null : fixture.Clock);
            fixture.fight.Start(fixture.Session, fixture.Party);
            fixture.fight.SetPlaytestOwnsCommands(true);
            return fixture;
        }

        public IEnumerator WaitUntilReady()
        {
            float deadline = Time.realtimeSinceStartup + 5f;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (this.Session.isReady && this.Session.CurrentSide == "party" && this.Session.Selected > 0)
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail("Combat Encounter did not reach a Party Turn.");
        }

        public IEnumerator Advance(float seconds)
        {
            int steps = Mathf.Max(1, Mathf.RoundToInt(seconds / Step));
            if (seconds <= 0f)
            {
                yield break;
            }

            for (int i = 0; i < steps; i++)
            {
                this.AdvanceOneStep();
                yield return null;
            }
        }

        public IEnumerator AdvanceUntilIdle(int maxSteps = 200)
        {
            for (int i = 0; i < maxSteps; i++)
            {
                if (!this.Session.IsBusy)
                {
                    yield break;
                }

                this.AdvanceOneStep();
                yield return null;
            }

            Assert.Fail("Combat Encounter stayed busy after presentation should have settled.");
        }

        public void AdvanceOneStep()
        {
            this.Clock.Advance(Step);
            foreach (KeyValuePair<int, FakeCombatPresentationClock> pair in this.viewClocks)
            {
                pair.Value.Advance(Step);
            }

            this.fight.Tick();
        }

        public Character Character(int uid)
        {
            return this.Session.Characters[uid];
        }

        public Character PartyMember(string templateId)
        {
            return this.FindCharacter(templateId, "party");
        }

        public Character Enemy(string templateId)
        {
            return this.FindCharacter(templateId, "enemy");
        }

        public List<Character> Enemies(string templateId)
        {
            var list = new List<Character>();
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == "enemy" && snapshot.TemplateId == templateId)
                {
                    list.Add(this.Character(present[i]));
                }
            }

            return list;
        }

        public void Place(Character character, CellCoord cell)
        {
            GridBoard grid = this.Session.Grid;
            grid.Remove(character.Uid);
            character.SetCell(cell);
            grid.Register(character);
            CharacterView view = this.fight.CharacterViewFor(character.Uid);
            if (view != null)
            {
                view.SnapToCell();
            }
        }

        public void Ready(Character character)
        {
            character.SetActionPoints(character.MaxAp);
            character.MovedThisTurn = 0;
            character.IsDone = false;
            for (int i = 0; i < character.Abilities.Count; i++)
            {
                character.Abilities[i].SetRemainingCooldown(0);
            }
        }

        public Character SelectActing(string templateId)
        {
            Character character = this.PartyMember(templateId);
            Assert.IsNotNull(character, templateId);
            for (int step = 0; step < 24; step++)
            {
                if (this.Session.CanAct(character.Uid))
                {
                    this.Ready(character);
                    this.Session.Submit(CombatCommand.Select(character.Uid));
                    return character;
                }

                if (this.Session.Selected > 0 && this.Session.CanAct(this.Session.Selected))
                {
                    this.Session.Submit(CombatCommand.EndTurn());
                    continue;
                }

                this.Session.AdvanceToNextGroup();
            }

            Assert.Fail(templateId + " never received a Party Turn.");
            return character;
        }

        public int AbilityIndex(Character character, string abilityId)
        {
            CharacterSnapshot snapshot = this.Session.Snapshot(character.Uid);
            for (int i = 0; i < snapshot.Abilities.Count; i++)
            {
                if (snapshot.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }

        public AbilityResult UseAbility(Character actor, string abilityId, CellCoord target)
        {
            int index = this.AbilityIndex(actor, abilityId);
            Assert.GreaterOrEqual(index, 0, abilityId);
            AbilityResult result = this.Session.TryAbility(actor.Uid, index, target);
            Assert.IsTrue(result.isOk, result.fail);
            return result;
        }

        public CharacterView CharacterViewFor(int uid)
        {
            return this.fight.CharacterViewFor(uid);
        }

        public FakeCombatPresentationClock HoldView(int uid)
        {
            var clock = new FakeCombatPresentationClock();
            clock.Hold();
            CharacterView view = this.CharacterViewFor(uid);
            Assert.IsNotNull(view);
            view.SetClock(clock);
            this.viewClocks[uid] = clock;
            return clock;
        }

        public void ReleaseView(int uid)
        {
            if (this.viewClocks.TryGetValue(uid, out FakeCombatPresentationClock clock))
            {
                clock.Release();
            }
        }

        public void DestroyView(int uid)
        {
            CharacterView view = this.CharacterViewFor(uid);
            if (view != null)
            {
                Object.Destroy(view.gameObject);
            }
        }

        public CellCoord FirstReachableCell(int uid)
        {
            foreach (KeyValuePair<CellCoord, int> reachable in this.Session.Grid.Reachable(uid))
            {
                if (reachable.Value > 0)
                {
                    return reachable.Key;
                }
            }

            Assert.Fail("No reachable Cell.");
            return CellCoord.None;
        }

        public void AssignMotionSettings(CombatMotionSettings settings)
        {
            foreach (int uid in this.Session.PresentUids)
            {
                CharacterView view = this.CharacterViewFor(uid);
                if (view != null)
                {
                    view.SetMotionSettings(settings);
                }
            }
        }

        public void TearDown()
        {
            Time.timeScale = this.previousTimeScale;
            Time.captureDeltaTime = this.previousCaptureDeltaTime;
            this.fight?.TearDown();
            this.tacticsInput?.Disable();
            for (int i = 0; i < this.spawned.Count; i++)
            {
                if (this.spawned[i] != null)
                {
                    Object.Destroy(this.spawned[i]);
                }
            }

            this.spawned.Clear();
        }

        public CombatCommandResult SubmitConfirmHover(CellCoord cell)
        {
            this.Session.Submit(CombatCommand.Hover(cell));
            return this.Session.Submit(CombatCommand.Confirm());
        }

        private Character FindCharacter(string templateId, string side)
        {
            IReadOnlyList<int> present = this.Session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == side && snapshot.TemplateId == templateId)
                {
                    return this.Character(present[i]);
                }
            }

            return null;
        }

        private CombatHud CreateHud()
        {
            GameObject hudObject = this.CreateObject("combat-resolve-hud");
            hudObject.SetActive(false);
            PanelRenderer panelRenderer = hudObject.AddComponent<PanelRenderer>();
            PanelSettings panelSettings = LoadAsset<PanelSettings>("Assets/Runtime/Presentation/Shell/PanelSettings.asset");
            panelRenderer.panelSettings = panelSettings;
            CombatHud hud = hudObject.AddComponent<CombatHud>();
#if UNITY_EDITOR
            var serializedHud = new UnityEditor.SerializedObject(hud);
            serializedHud.FindProperty("panelRenderer").objectReferenceValue = panelRenderer;
            serializedHud.FindProperty("panelSettings").objectReferenceValue = panelSettings;
            serializedHud.FindProperty("hudAsset").objectReferenceValue = LoadAsset<VisualTreeAsset>("Assets/Runtime/Presentation/Shell/CombatHud.uxml");
            serializedHud.FindProperty("art").objectReferenceValue = LoadAsset<HudArtCatalog>("Assets/Runtime/Content/Hud/HudArtCatalog.asset");
            serializedHud.ApplyModifiedPropertiesWithoutUndo();
#endif
            hudObject.SetActive(true);
            return hud;
        }

        private GameObject CreateObject(string name)
        {
            var created = new GameObject(name);
            this.spawned.Add(created);
            return created;
        }

        private static GameObject LoadPrefab(string path)
        {
            GameObject prefab = LoadAsset<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            return prefab;
        }

        private static T LoadAsset<T>(string path) where T : Object
        {
#if UNITY_EDITOR
            T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.IsNotNull(asset, path);
            return asset;
#else
            Assert.Fail("PlayMode Combat resolve tests need the Editor AssetDatabase.");
            return null;
#endif
        }

        private static PartyModel CreateOutfittedParty(GameCatalog catalog)
        {
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IReadOnlyList<Tactics.Runtime.Domain.Town.StartingStashItem> startingStash = catalog.StartingStash;
            for (int i = 0; i < startingStash.Count; i++)
            {
                var entry = startingStash[i];
                if (entry == null || entry.Item == null)
                {
                    continue;
                }

                for (int copy = 0; copy < entry.Count; copy++)
                {
                    party.TryAddItem(entry.Item);
                }
            }

            ICharacterTemplate rowan = CatalogFind.Character(catalog, "rowan");
            ICharacterTemplate sera = CatalogFind.Character(catalog, "sera");
            ICharacterTemplate nyx = CatalogFind.Character(catalog, "nyx");
            ICharacterTemplate alden = CatalogFind.Character(catalog, "alden");
            party.TryEquipAbilityOrb(rowan, CatalogFind.Item(catalog, "orb_shield_wall"));
            party.TryEquipAbilityOrb(sera, CatalogFind.Item(catalog, "orb_healing_light"));
            party.TryEquipAbilityOrb(nyx, CatalogFind.Item(catalog, "orb_shadowstep"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_fireball"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_blink"));
            party.TryEquipAbilityOrb(rowan, CatalogFind.Item(catalog, "orb_charge"));
            party.TryEquipAbilityOrb(alden, CatalogFind.Item(catalog, "orb_ice_block"));
            party.TryEquip(rowan, CatalogFind.Item(catalog, "war_hammer"));
            party.TryEquip(sera, CatalogFind.Item(catalog, "blessed_mace"));
            party.TryEquip(nyx, CatalogFind.Item(catalog, "viper_fang"));
            party.TryEquip(alden, CatalogFind.Item(catalog, "emberwood_staff"));
            return party;
        }
    }

    internal sealed class CombatResolvePlayModeHost : MonoBehaviour
    {
    }
}
