using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Party;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Combat.Hud;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Captures TAC-93 before/after Game View stills at 1920x1080.
    /// Invoke with -executeMethod Tactics.Editor.Combat.Tac93RejectedMarkCapture.RunFromCli
    /// </summary>
    public static class Tac93RejectedMarkCapture
    {
        private const int Width = 1920;
        private const int Height = 1080;

        public static void RunFromCli()
        {
            string output = GetArg("-tac93Output") ?? "/tmp/tac93-captures";
            string phase = GetArg("-tac93Phase") ?? "after";
            Directory.CreateDirectory(output);
            Random.InitState(93);
            int frames = 0;
            EditorApplication.update += () =>
            {
                if (!EditorApplication.isPlaying)
                {
                    EditorApplication.EnterPlaymode();
                    return;
                }

                frames++;
                if (frames == 1)
                {
                    System.Type gameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
                    if (gameViewType != null)
                    {
                        EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
                        gameView.Show();
                        gameView.Focus();
                    }
                }

                if (frames < 12)
                {
                    return;
                }

                try
                {
                    CaptureWorld warmup = CaptureWorld.Open();
                    warmup.WaitReady();
                    warmup.Paint(Time.time);
                    warmup.Capture(System.IO.Path.Combine(output, "warmup.png"));
                    warmup.Dispose();
                    CaptureAll(output, phase);
                    EditorApplication.Exit(0);
                }
                catch (System.Exception exception)
                {
                    Debug.LogException(exception);
                    EditorApplication.Exit(1);
                }
            };
        }

        [MenuItem("Tactics/Capture TAC-93 Rejected Marks")]
        public static void RunFromMenu()
        {
            string output = "/opt/cursor/artifacts/tac-93";
            Directory.CreateDirectory(output);
            Random.InitState(93);
            CaptureAll(output, "after");
        }

        private static void CaptureAll(string output, string phase)
        {
            CaptureBeat(output, phase, "c51", world => world.Confirm(world.OutOfReachCell()));
            CaptureBeat(output, phase, "c52", world =>
            {
                int defend = world.AbilityIndex("defend");
                int slot = world.SlotHoldingAbility("defend");
                world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(2);
                world.Session.Submit(CombatCommand.ChooseAbility(defend, slot));
            });
            CaptureBeat(output, phase, "c53", world => world.Confirm(world.EnemyCell("skirmish_bruiser")));
            CaptureBeat(output, phase, "c54-2.5s", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.CaptureNow = world.Session.FlashUntil + 0.5f;
            });
            CaptureBeat(output, phase, "c54-10s", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.CaptureNow = world.Session.FlashUntil + 8f;
            });
            CaptureBeat(output, phase, "c54-hover", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.Session.Submit(CombatCommand.Hover(new CellCoord(3, 6)));
            });
            CaptureBeat(output, phase, "c54-camera", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.NudgeCamera();
            });
            CaptureBeat(output, phase, "c54-cancel", world =>
            {
                world.Confirm(world.OutOfReachCell());
                int attack = world.AbilityIndex("attack");
                world.Session.Submit(CombatCommand.ChooseAbility(attack));
                world.Session.Submit(CombatCommand.Cancel());
            });
            CaptureBeat(output, phase, "c54-second", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.Confirm(new CellCoord(6, 7));
            });
            CaptureBeat(output, phase, "c55-move", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.Confirm(world.AdjacentFreeCell());
                world.Session.FinishWalk();
            });
            CaptureBeat(output, phase, "c55-ability", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("defend")));
                world.Session.FinishResolve();
            });
            CaptureBeat(output, phase, "c55-consumable", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.SelectedCharacter().SetHealth(1);
                IItemTemplate potion = CatalogFind.Item(world.Catalog, "health_potion");
                world.Session.Submit(CombatCommand.UseItem(world.Session.Selected, potion, world.SlotHoldingItem(potion)));
            });
            CaptureBeat(output, phase, "c55-endturn", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.Session.Submit(CombatCommand.EndTurn());
            });
            CaptureBeat(output, phase, "c55-choose-after-bar", world =>
            {
                world.Confirm(world.EnemyCell("skirmish_bruiser"));
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("attack")));
            });
            CaptureBeat(output, phase, "c55-choose-after-cell", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("attack")));
            });
            CaptureBeat(output, phase, "c55-choose-after-slot", world =>
            {
                int defend = world.AbilityIndex("defend");
                world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(2);
                world.Session.Submit(CombatCommand.ChooseAbility(defend, world.SlotHoldingAbility("defend")));
                world.SelectedCharacter().Abilities[defend].SetRemainingCooldown(0);
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("attack")));
            });
            CaptureBeat(output, phase, "c56-enemy", world =>
            {
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("attack")));
                world.Confirm(world.EnemyCell("skirmish_bruiser"));
            });
            CaptureBeat(output, phase, "c56-telegraph", world =>
            {
                CellCoord telegraph = world.OutOfReachCell();
                world.SeedTelegraph(telegraph);
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("attack")));
                world.Confirm(telegraph);
            });
            CaptureBeat(output, phase, "c57-tab", world =>
            {
                world.EnsureMultipleReadyPartyMembers();
                world.Confirm(world.OutOfReachCell());
                world.Session.NextPartyMember();
            });
            CaptureBeat(output, phase, "c57-strip", world =>
            {
                world.EnsureMultipleReadyPartyMembers();
                world.Confirm(world.OutOfReachCell());
                world.ClickOtherPartyMember();
            });
            CaptureBeat(output, phase, "c57-grid", world =>
            {
                world.EnsureMultipleReadyPartyMembers();
                world.Confirm(world.OutOfReachCell());
                world.Confirm(world.OtherPartyCell());
            });
            CaptureBeat(output, phase, "c58-victory", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.KillAllEnemies();
                world.Session.CheckEnd();
            });
            CaptureBeat(output, phase, "c58-defeat", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.KillAllParty();
                world.Session.CheckEnd();
            });
            CaptureBeat(output, phase, "c58-teardown", world =>
            {
                world.Confirm(world.OutOfReachCell());
                world.TearDownPresentation();
            });
            CaptureBeat(output, phase, "c59", world => world.Confirm(new CellCoord(6, 7)));
            CaptureBeat(output, phase, "c60", world =>
            {
                world.Session.Submit(CombatCommand.ChooseAbility(world.AbilityIndex("attack")));
                world.Confirm(world.OutOfReachCell());
            });
            CaptureBeat(output, phase, "c61-busy", world =>
            {
                world.Confirm(world.AdjacentFreeCell());
                world.Session.Submit(CombatCommand.Confirm());
            });
            CaptureBeat(output, phase, "c61-strip", world => world.ClickUnavailablePartyMember());
            CaptureBeat(output, phase, "c62", world =>
            {
                IItemTemplate potion = CatalogFind.Item(world.Catalog, "health_potion");
                world.SelectedCharacter().SetActionPoints(0);
                world.Session.Submit(CombatCommand.UseItem(world.Session.Selected, potion, world.SlotHoldingItem(potion)));
            });
        }

        private static void CaptureBeat(string output, string phase, string name, System.Action<CaptureWorld> act)
        {
            CaptureWorld world = CaptureWorld.Open();
            try
            {
                world.WaitReady();
                world.Select("rowan");
                world.Paint(Time.time);
                act(world);
                if (world.HasPresentation)
                {
                    world.Paint(world.CaptureNow > 0f ? world.CaptureNow : Time.time);
                }

                string path = Path.Combine(output, name + "-" + phase + ".png");
                world.Capture(path);
                File.WriteAllText(Path.Combine(output, name + "-" + phase + ".snapshot.txt"), world.SnapshotLine());
                if (name.StartsWith("c56"))
                {
                    world.CaptureGrayscale(Path.Combine(output, name + "-gray-" + phase + ".png"), path);
                }
            }
            finally
            {
                world.Dispose();
            }
        }

        private static string GetArg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }

            return null;
        }

        private sealed class CaptureWorld
        {
            public CombatSession Session;
            public GameCatalog Catalog;
            public float CaptureNow;
            private GridView grid;
            private CombatHudChrome chrome;
            private VisualElement root;
            private Camera camera;
            private GameObject cameraObject;
            private GameObject panelObject;
            private GameObject lightObject;
            private RenderTexture target;
            private RenderTexture uiTarget;
            private GameObject hudRoot;
            private Text flashLabel;
            private Text logLabel;
            private Text[] slotLabels;
            private GameObject[] slotMarks;
            private GameObject barMark;

            public static CaptureWorld Open()
            {
                var world = new CaptureWorld();
                world.Build();
                return world;
            }

            public void WaitReady()
            {
                if (!this.Session.isReady)
                {
                    this.Session.StartTurns();
                }

                int guard = 0;
                while (!this.Session.isOver && this.Session.CurrentSide != "party" && guard < 16)
                {
                    this.Session.AdvanceToNextGroup();
                    guard++;
                }
            }

            public void Select(string templateId)
            {
                CharacterSnapshot snapshot = this.Find(templateId, "party");
                if (snapshot == null)
                {
                    return;
                }

                this.Session.Characters[snapshot.Uid].SetActionPoints(this.Session.Characters[snapshot.Uid].MaxAp);
                this.Session.Characters[snapshot.Uid].IsDone = false;
                this.Session.Submit(CombatCommand.Select(snapshot.Uid));
            }

            public void Confirm(CellCoord cell)
            {
                this.Session.Submit(CombatCommand.Hover(cell));
                this.Session.Submit(CombatCommand.Confirm());
            }

            public bool HasPresentation => this.grid != null;

            public void Paint(float now)
            {
                if (this.grid == null)
                {
                    return;
                }

                this.grid.Paint(this.Session.Board());
                this.grid.RefreshRejectedMark(this.Session.EncounterSnapshot(), this.camera);
                this.chrome.Refresh(this.Session.EncounterSnapshot(), now, false, false);
                this.RefreshCaptureHud(now);
            }

            private void RefreshCaptureHud(float now)
            {
                CombatEncounterSnapshot snapshot = this.Session.EncounterSnapshot();
                this.EnsureCaptureHud();
                bool flashVisible = now < snapshot.FlashUntil && !string.IsNullOrEmpty(snapshot.FlashText);
                this.flashLabel.text = flashVisible ? snapshot.FlashText : string.Empty;
                this.flashLabel.gameObject.SetActive(flashVisible);
                var log = new System.Text.StringBuilder();
                int start = snapshot.LogLines.Count > 6 ? snapshot.LogLines.Count - 6 : 0;
                for (int i = start; i < snapshot.LogLines.Count; i++)
                {
                    if (i > start)
                    {
                        log.Append('\n');
                    }

                    log.Append(snapshot.LogLines[i]);
                }

                this.logLabel.text = log.ToString();
                CombatRejectedMark mark = snapshot.RejectedMark;
                for (int i = 0; i < this.slotMarks.Length; i++)
                {
                    bool slotMarked = mark.Kind == CombatRejectedMarkKind.ActionSlot && mark.SlotIndex == i;
                    this.slotMarks[i].SetActive(slotMarked);
                    this.slotLabels[i].text = SlotCaption(snapshot, i);
                }

                this.barMark.SetActive(mark.Kind == CombatRejectedMarkKind.ActionBar);
            }

            private static string SlotCaption(CombatEncounterSnapshot snapshot, int index)
            {
                if (snapshot.ActionBarSlots == null || index >= snapshot.ActionBarSlots.Count || snapshot.ActionBarSlots[index] == null)
                {
                    return (index + 1).ToString();
                }

                ActionBarShortcut slot = snapshot.ActionBarSlots[index];
                if (slot.Ability != null)
                {
                    return slot.Ability.Name;
                }

                if (slot.Consumable != null)
                {
                    return slot.Consumable.Name;
                }

                return (index + 1).ToString();
            }

            private void EnsureCaptureHud()
            {
                if (this.hudRoot != null)
                {
                    return;
                }

                this.hudRoot = new GameObject("tac93-capture-hud");
                Canvas canvas = this.hudRoot.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = this.camera;
                canvas.planeDistance = 1f;
                this.flashLabel = MakeLabel(this.hudRoot.transform, "flash", new Vector2(0.5f, 0.92f), 28, Color.white);
                this.logLabel = MakeLabel(this.hudRoot.transform, "log", new Vector2(0.16f, 0.28f), 16, new Color(0.93f, 0.88f, 0.77f));
                this.slotMarks = new GameObject[12];
                this.slotLabels = new Text[12];
                for (int i = 0; i < 12; i++)
                {
                    float x = 0.28f + i * 0.055f;
                    this.slotLabels[i] = MakeLabel(this.hudRoot.transform, "slot-" + i, new Vector2(x, 0.08f), 12, Color.white);
                    this.slotMarks[i] = MakeMark(this.hudRoot.transform, "slot-mark-" + i, new Vector2(x, 0.08f), new Vector2(90f, 54f));
                }

                this.barMark = MakeMark(this.hudRoot.transform, "bar-mark", new Vector2(0.58f, 0.08f), new Vector2(760f, 70f));
            }

            private static Text MakeLabel(Transform parent, string name, Vector2 anchor, int size, Color color)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                Text text = go.AddComponent<Text>();
                text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                    ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                text.fontSize = size;
                text.color = color;
                text.alignment = TextAnchor.MiddleCenter;
                RectTransform rect = text.rectTransform;
                rect.anchorMin = anchor;
                rect.anchorMax = anchor;
                rect.sizeDelta = new Vector2(520f, 80f);
                return text;
            }

            private static GameObject MakeMark(Transform parent, string name, Vector2 anchor, Vector2 size)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                UnityEngine.UI.Image image = go.AddComponent<UnityEngine.UI.Image>();
                image.color = new Color(1f, 0.956f, 0.839f, 0.35f);
                RectTransform rect = image.rectTransform;
                rect.anchorMin = anchor;
                rect.anchorMax = anchor;
                rect.sizeDelta = size;
                go.SetActive(false);
                return go;
            }

            public CellCoord OutOfReachCell()
            {
                CellCoord origin = this.SelectedCharacter().Cell;
                for (int x = 0; x < this.Session.Encounter.Width; x++)
                {
                    for (int z = 0; z < this.Session.Encounter.Height; z++)
                    {
                        CellCoord cell = new CellCoord(x, z);
                        if (this.Session.Occupant(cell) == 0 && this.Session.Actions.CanMove(this.Session.Selected, cell) == "Out of reach (AP or move range)")
                        {
                            int distance = System.Math.Abs(cell.x - origin.x) + System.Math.Abs(cell.z - origin.z);
                            if (distance >= 4 && distance <= 7)
                            {
                                return cell;
                            }
                        }
                    }
                }

                return new CellCoord(origin.x + 5, origin.z);
            }

            public Character SelectedCharacter()
            {
                return this.Session.Characters[this.Session.Selected];
            }

            public int AbilityIndex(string abilityId)
            {
                CharacterSnapshot snapshot = this.Session.Snapshot(this.Session.Selected);
                for (int i = 0; i < snapshot.Abilities.Count; i++)
                {
                    if (snapshot.Abilities[i].TemplateId == abilityId)
                    {
                        return i;
                    }
                }

                return -1;
            }

            public int SlotHoldingAbility(string abilityId)
            {
                var slots = this.Session.EncounterSnapshot().ActionBarSlots;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == abilityId)
                    {
                        return i;
                    }
                }

                return 0;
            }

            public int SlotHoldingItem(IItemTemplate item)
            {
                var slots = this.Session.EncounterSnapshot().ActionBarSlots;
                for (int i = 0; i < slots.Count; i++)
                {
                    if (slots[i] != null && slots[i].Consumable != null && slots[i].Consumable.Id == item.Id)
                    {
                        return i;
                    }
                }

                return 0;
            }

            public CellCoord EnemyCell(string templateId)
            {
                return this.Find(templateId, "enemy").Cell;
            }

            public CellCoord AdjacentFreeCell()
            {
                CellCoord origin = this.SelectedCharacter().Cell;
                CellCoord[] candidates =
                {
                    new CellCoord(origin.x + 1, origin.z),
                    new CellCoord(origin.x, origin.z + 1)
                };
                for (int i = 0; i < candidates.Length; i++)
                {
                    if (this.Session.InBounds(candidates[i]) && this.Session.Occupant(candidates[i]) == 0)
                    {
                        return candidates[i];
                    }
                }

                return candidates[0];
            }

            public void NudgeCamera()
            {
                this.cameraObject.transform.position += new Vector3(1.2f, 0f, 0.4f);
            }

            public void SeedTelegraph(CellCoord cell)
            {
                this.Session.Actions.telegraphs.Add(new Tactics.Runtime.Domain.Combat.Telegraph
                {
                    cell = cell,
                    radius = 0,
                    owner = this.Session.Selected,
                    index = 0
                });
            }

            public void EnsureMultipleReadyPartyMembers()
            {
                int guard = 0;
                while (this.Session.Turns.CanActNow().Count < 2 && !this.Session.isOver && guard < 24)
                {
                    if (this.Session.CurrentSide == "party" && this.Session.Turns.CanActNow().Count > 0)
                    {
                        this.Session.EndTurn();
                    }
                    else
                    {
                        this.Session.AdvanceToNextGroup();
                    }

                    guard++;
                }

                var ready = this.Session.Turns.CanActNow();
                if (ready.Count > 0)
                {
                    this.Session.Select(ready[0]);
                }
            }

            public void ClickOtherPartyMember()
            {
                for (int i = 0; i < this.Session.PartyMemberUids.Count; i++)
                {
                    int uid = this.Session.PartyMemberUids[i];
                    if (uid != this.Session.Selected && this.Session.Turns.CanAct(uid))
                    {
                        this.Session.PartyClicked(i);
                        return;
                    }
                }
            }

            public CellCoord OtherPartyCell()
            {
                var ready = this.Session.EncounterSnapshot().ReadyUids;
                for (int i = 0; i < ready.Count; i++)
                {
                    if (ready[i] != this.Session.Selected)
                    {
                        return this.Session.Snapshot(ready[i]).Cell;
                    }
                }

                return this.SelectedCharacter().Cell;
            }

            public void ClickUnavailablePartyMember()
            {
                for (int i = 0; i < this.Session.PartyMemberUids.Count; i++)
                {
                    int uid = this.Session.PartyMemberUids[i];
                    if (uid != this.Session.Selected)
                    {
                        this.Session.Characters[uid].IsDone = true;
                        this.Session.Submit(CombatCommand.PartyClicked(i));
                        return;
                    }
                }
            }

            public void KillAllParty()
            {
                for (int i = 0; i < this.Session.PartyMemberUids.Count; i++)
                {
                    int uid = this.Session.PartyMemberUids[i];
                    this.Session.Characters[uid].SetHealth(0);
                    this.Session.OnDefeated(uid);
                }
            }

            public void TearDownPresentation()
            {
                this.grid?.Clear();
                this.grid = null;
                GameObject[] objects = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
                for (int i = 0; i < objects.Length; i++)
                {
                    if (objects[i] == null)
                    {
                        continue;
                    }

                    string name = objects[i].name;
                    if (name == "Grid" || name.StartsWith("Rejected") || name.StartsWith("Cell_") || objects[i].GetComponent<CharacterView>() != null)
                    {
                        Object.DestroyImmediate(objects[i]);
                    }
                }
            }

            public void KillAllEnemies()
            {
                var present = this.Session.PresentUids;
                for (int i = 0; i < present.Count; i++)
                {
                    CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                    if (snapshot != null && snapshot.Side == "enemy")
                    {
                        this.Session.Characters[snapshot.Uid].SetHealth(0);
                        this.Session.OnDefeated(snapshot.Uid);
                    }
                }
            }

            public string SnapshotLine()
            {
                CombatEncounterSnapshot snapshot = this.Session.EncounterSnapshot();
                CombatRejectedMark mark = snapshot.RejectedMark;
                return "flash=" + snapshot.FlashText
                    + " mark=" + mark.Kind
                    + " cell=" + mark.Cell.x + "," + mark.Cell.z
                    + " slot=" + mark.SlotIndex
                    + " logs=" + snapshot.LogLines.Count;
            }

            public void Capture(string path)
            {
                this.camera.targetTexture = this.target;
                this.camera.Render();
                RenderTexture previous = RenderTexture.active;
                RenderTexture.active = this.target;
                var image = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                image.Apply();

                try
                {
                    Texture2D screen = ScreenCapture.CaptureScreenshotAsTexture();
                    if (screen != null && screen.width > 0 && screen.height > 0)
                    {
                        Color[] under = image.GetPixels();
                        for (int y = 0; y < Height; y++)
                        {
                            for (int x = 0; x < Width; x++)
                            {
                                int sx = Mathf.Clamp(x * screen.width / Width, 0, screen.width - 1);
                                int sy = Mathf.Clamp(y * screen.height / Height, 0, screen.height - 1);
                                Color over = screen.GetPixel(sx, sy);
                                if (over.a > 0.05f)
                                {
                                    under[y * Width + x] = Color.Lerp(under[y * Width + x], over, over.a);
                                }
                            }
                        }

                        image.SetPixels(under);
                        image.Apply();
                        Object.DestroyImmediate(screen);
                    }
                }
                catch (System.Exception)
                {
                }

                File.WriteAllBytes(path, image.EncodeToPNG());
                RenderTexture.active = previous;
                Object.DestroyImmediate(image);
                this.camera.targetTexture = this.target;
            }

            public void CaptureGrayscale(string path, string sourcePath)
            {
                byte[] bytes = File.ReadAllBytes(sourcePath);
                var image = new Texture2D(2, 2, TextureFormat.RGB24, false);
                image.LoadImage(bytes);
                Color[] pixels = image.GetPixels();
                for (int i = 0; i < pixels.Length; i++)
                {
                    float gray = pixels[i].grayscale;
                    pixels[i] = new Color(gray, gray, gray, 1f);
                }

                image.SetPixels(pixels);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
                Object.DestroyImmediate(image);
            }

            public void Dispose()
            {
                this.grid?.Clear();
                if (this.hudRoot != null)
                {
                    Object.DestroyImmediate(this.hudRoot);
                    this.hudRoot = null;
                }

                if (this.panelObject != null)
                {
                    Object.DestroyImmediate(this.panelObject);
                }

                if (this.cameraObject != null)
                {
                    Transform rig = this.cameraObject.transform.parent;
                    Object.DestroyImmediate(this.cameraObject);
                    if (rig != null)
                    {
                        Object.DestroyImmediate(rig.gameObject);
                    }
                }

                if (this.lightObject != null)
                {
                    Object.DestroyImmediate(this.lightObject);
                }

                if (this.target != null)
                {
                    this.target.Release();
                    Object.DestroyImmediate(this.target);
                }

                if (this.uiTarget != null)
                {
                    this.uiTarget.Release();
                    Object.DestroyImmediate(this.uiTarget);
                }
            }

            private void Build()
            {
                this.Catalog = new GameCatalog();
                PartyModel party = PartyModel.CreateStartingParty(this.Catalog);
                IItemTemplate potion = CatalogFind.Item(this.Catalog, "health_potion");
                party.TryAddItem(potion);
                party.TryPlaceActionBarItem(CatalogFind.Character(this.Catalog, "rowan"), potion, -1);
                this.Session = new CombatSession(
                    CatalogFind.Encounter(this.Catalog, "ridge_watch"),
                    new CombatRules(),
                    0f,
                    this.Catalog,
                    new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                    party);
                this.Session.Build();
                this.Session.StartTurns();

                this.lightObject = new GameObject("tac93-light");
                Light light = this.lightObject.AddComponent<Light>();
                light.type = LightType.Directional;
                this.lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

                GameObject rig = new GameObject("tac93-camera-rig");
                Vector3 center = Tactics.Runtime.Presentation.Cameras.ArenaFraming.LookCenter(this.Session.Encounter.Width, this.Session.Encounter.Height);
                rig.transform.position = center;
                rig.transform.rotation = Quaternion.Euler(0f, Tactics.Runtime.Presentation.Cameras.ArenaFraming.DefaultYaw, 0f);
                this.cameraObject = new GameObject("tac93-camera");
                this.camera = this.cameraObject.AddComponent<Camera>();
                this.camera.orthographic = true;
                this.cameraObject.transform.SetParent(rig.transform, false);
                this.cameraObject.transform.localPosition = Tactics.Runtime.Presentation.Cameras.ArenaFraming.CameraLocalPosition(this.Session.Encounter.Width, this.Session.Encounter.Height);
                this.cameraObject.transform.localRotation = Quaternion.Euler(Tactics.Runtime.Presentation.Cameras.ArenaFraming.DefaultPitch, 0f, 0f);
                this.camera.orthographicSize = Tactics.Runtime.Presentation.Cameras.ArenaFraming.StartOrthographicSize(this.Session.Encounter.Width, this.Session.Encounter.Height, 16f / 9f);
                this.camera.clearFlags = CameraClearFlags.SolidColor;
                this.camera.backgroundColor = new Color(0.137f, 0.125f, 0.110f);
                this.target = new RenderTexture(Width, Height, 24);
                this.camera.targetTexture = this.target;
                this.uiTarget = new RenderTexture(Width, Height, 24);

                CombatFeedbackVisuals visuals = AssetDatabase.LoadAssetAtPath<CombatFeedbackVisuals>(
                    "Assets/Runtime/Content/Combat/CombatFeedbackVisuals.asset");
                GameObject cellPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Combat/Cell.prefab");
                GameObject rockPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Combat/Rock.prefab");
                this.grid = new GridView(cellPrefab, rockPrefab, visuals);
                this.grid.Build(this.Session);
                this.SpawnCharacters();

                PanelSettings panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(
                    "Assets/Runtime/Presentation/Shell/PanelSettings.asset");
                VisualTreeAsset hudAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(
                    "Assets/Runtime/Presentation/Shell/CombatHud.uxml");
                this.panelObject = new GameObject("tac93-hud");
                UIDocument document = this.panelObject.AddComponent<UIDocument>();
                document.panelSettings = panelSettings;
                this.root = hudAsset.CloneTree();
                document.rootVisualElement.Add(this.root);
                this.chrome = new CombatHudChrome();
                this.chrome.Bind(this.root, new HudInteractionHost(this.root), new CaptureChromeHost(this.Session), null, visuals);
            }

            private void SpawnCharacters()
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Combat/Character.prefab");
                var present = this.Session.PresentUids;
                for (int i = 0; i < present.Count; i++)
                {
                    CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                    if (snapshot == null)
                    {
                        continue;
                    }

                    GameObject instance = Object.Instantiate(prefab);
                    instance.name = snapshot.TemplateId + "_" + snapshot.Uid;
                    CharacterView view = instance.GetComponent<CharacterView>();
                    int uid = snapshot.Uid;
                    view.Bind(uid, snapshot.BodyScale, () => this.Session.Snapshot(uid));
                    view.SyncFromState();
                }
            }

            private CharacterSnapshot Find(string templateId, string side)
            {
                var present = this.Session.PresentUids;
                for (int i = 0; i < present.Count; i++)
                {
                    CharacterSnapshot snapshot = this.Session.Snapshot(present[i]);
                    if (snapshot != null && snapshot.Side == side && snapshot.TemplateId == templateId)
                    {
                        return snapshot;
                    }
                }

                return null;
            }
        }

        private sealed class CaptureChromeHost : ICombatHudChromeHost
        {
            private readonly CombatSession session;

            public CaptureChromeHost(CombatSession session)
            {
                this.session = session;
            }

            public void NotifyUiClicked()
            {
            }

            public void Submit(CombatCommand command)
            {
                this.session.Submit(command);
            }

            public Texture2D PortraitFor(int uid)
            {
                return null;
            }

            public Sprite AbilitySprite(string templateId)
            {
                return null;
            }

            public Tactics.Runtime.Domain.Abilities.IAbilityTemplate AbilityTemplate(string templateId)
            {
                return null;
            }

            public Sprite ItemSprite(IItemTemplate item)
            {
                return null;
            }

            public ICharacterTemplate ActionBarCharacter()
            {
                return null;
            }
        }
    }
}
