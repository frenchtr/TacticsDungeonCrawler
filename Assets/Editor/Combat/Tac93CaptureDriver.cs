using System.Collections;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Presentation.Combat;
using Tactics.Runtime.Presentation.Shell;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using PartyModel = Tactics.Runtime.Domain.Party.Party;

namespace Tactics.Editor.Combat
{
    /// <summary>
    /// Play Mode driver that captures one TAC-93 beat per frame from the real Combat HUD.
    /// </summary>
    public sealed class Tac93CaptureDriver
    {
        public string Output;
        public string Phase;
        public bool AssertMarks;

        public IEnumerator Run()
        {
            Directory.CreateDirectory(this.Output);
            Tac93RejectedMarkCapture.SetGameViewSize(1920, 1080);
            yield return this.LoadCombatScene();

            string[] beats =
            {
                "c51", "c52", "c53", "c54-2.5s", "c54-10s", "c54-hover", "c54-camera", "c54-cancel", "c54-second",
                "c55-move", "c55-ability", "c55-consumable", "c55-endturn", "c55-choose-after-bar",
                "c55-choose-after-cell", "c55-choose-after-slot", "c56-enemy", "c56-telegraph",
                "c57-tab", "c57-strip", "c57-grid", "c58-victory", "c58-defeat", "c58-teardown",
                "c59", "c60", "c61-busy", "c61-strip", "c62"
            };

            yield return this.CaptureBeat("warmup", 1920, 1080);
            for (int i = 0; i < beats.Length; i++)
            {
                yield return this.CaptureBeat(beats[i], 1920, 1080);
            }

            yield return this.CaptureBeat("c61-log-1280", 1280, 720);
            EditorApplication.Exit(0);
        }

        private IEnumerator LoadCombatScene()
        {
            AsyncOperation load = SceneManager.LoadSceneAsync("SampleScene");
            while (load != null && !load.isDone)
            {
                yield return null;
            }

            for (int i = 0; i < 8; i++)
            {
                yield return null;
            }
        }

        private IEnumerator CaptureBeat(string name, int width, int height)
        {
            Tac93RejectedMarkCapture.SetGameViewSize(width, height);
            CombatEncounter encounter = Object.FindAnyObjectByType<CombatEncounter>();
            if (encounter == null)
            {
                throw new System.InvalidOperationException("SampleScene is missing CombatEncounter.");
            }

            encounter.Hud.HideAllShellScreens();
            GameCatalog catalog = encounter.CatalogAsset.Create();
            PartyModel party = PartyModel.CreateStartingParty(catalog);
            IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
            party.TryAddItem(potion);
            party.TryPlaceActionBarItem(CatalogFind.Character(catalog, "rowan"), potion, -1);
            var session = new CombatSession(
                CatalogFind.Encounter(catalog, "ridge_watch"),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive),
                party);
            session.Build();
            encounter.Begin(catalog, party, session);

            float deadline = Time.realtimeSinceStartup + 8f;
            while ((!session.isReady || session.Selected <= 0 || session.CurrentSide != "party") && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            for (int i = 0; i < 12; i++)
            {
                yield return null;
            }

            if (session.Selected > 0)
            {
                session.Submit(CombatCommand.Select(session.Selected));
            }

            float captureNow = this.ApplyBeat(name, session, catalog, encounter);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }

            if (name == "c54-2.5s" || name == "c54-10s" || name == "c54-hover" || name == "c54-camera" || name == "c54-cancel")
            {
                float until = name == "c54-10s" ? session.FlashUntil + 8f : session.FlashUntil + 0.5f;
                while (Time.time < until)
                {
                    yield return null;
                }

                encounter.Hud.Refresh();
                yield return null;
            }

            if (name == "c58-teardown" && this.Phase == "after")
            {
                encounter.Hud.Refresh();
                yield return null;
                Texture2D marked = ScreenCapture.CaptureScreenshotAsTexture();
                if (marked == null)
                {
                    throw new System.InvalidOperationException("Game View capture returned no marked teardown still.");
                }

                File.WriteAllBytes(Path.Combine(this.Output, "c58-teardown-before.png"), marked.EncodeToPNG());
                Object.DestroyImmediate(marked);
                if (RejectedMarkView.CountDrawnMarks() != 1)
                {
                    throw new System.InvalidOperationException("c58-teardown before image is missing the Cell mark.");
                }

                encounter.TearDownFight();
                this.DestroyLeftovers();
                yield return null;
            }

            Texture2D still = ScreenCapture.CaptureScreenshotAsTexture();
            if (still == null)
            {
                throw new System.InvalidOperationException("Game View capture returned no image for " + name);
            }

            if (name == "warmup")
            {
                Object.DestroyImmediate(still);
                encounter.TearDownFight();
                this.DestroyLeftovers();
                yield break;
            }

            string path = Path.Combine(this.Output, name + "-" + this.Phase + ".png");
            File.WriteAllBytes(path, still.EncodeToPNG());
            Object.DestroyImmediate(still);
            File.WriteAllText(
                Path.Combine(this.Output, name + "-" + this.Phase + ".snapshot.txt"),
                this.SnapshotLine(session, captureNow));

            if (name.StartsWith("c56") && !name.Contains("gray"))
            {
                this.WriteGrayscale(path, Path.Combine(this.Output, name + "-gray-" + this.Phase + ".png"));
            }

            this.AssertBeat(name, session);
            encounter.TearDownFight();
            this.DestroyLeftovers();
            yield return null;
            if (RejectedMarkView.CountDrawnMarks() != 0)
            {
                throw new System.InvalidOperationException(name + " left a Cell mark after teardown.");
            }
        }

        private float ApplyBeat(string name, CombatSession session, GameCatalog catalog, CombatEncounter encounter)
        {
            if (name.StartsWith("c57"))
            {
                this.EnsureMultipleReady(session);
            }

            if (name == "warmup" || name == "c51" || name.StartsWith("c54") || name.StartsWith("c55") || name.StartsWith("c57") || name.StartsWith("c58") || name == "c61-log-1280")
            {
                this.Confirm(session, this.OutOfReachCell(session));
            }

            if (name == "c52")
            {
                int defend = this.AbilityIndex(session, "defend");
                session.Characters[session.Selected].Abilities[defend].SetRemainingCooldown(2);
                session.Submit(CombatCommand.ChooseAbility(defend, this.SlotHoldingAbility(session, "defend")));
            }
            else if (name == "c53" || name == "c55-choose-after-bar")
            {
                this.Confirm(session, this.EnemyCell(session, "skirmish_bruiser"));
                if (name == "c55-choose-after-bar")
                {
                    session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "attack")));
                }
            }
            else if (name == "c54-hover")
            {
                session.Submit(CombatCommand.Hover(new CellCoord(3, 6)));
            }
            else if (name == "c54-camera")
            {
                Camera camera = Camera.main;
                if (camera != null)
                {
                    camera.transform.position += new Vector3(1.2f, 0f, 0.4f);
                }
            }
            else if (name == "c54-cancel")
            {
                session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "attack")));
                session.Submit(CombatCommand.Cancel());
            }
            else if (name == "c54-second")
            {
                this.Confirm(session, new CellCoord(6, 7));
            }
            else if (name == "c55-move")
            {
                this.Confirm(session, this.AdjacentFreeCell(session));
                session.FinishWalk();
            }
            else if (name == "c55-ability")
            {
                session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "defend")));
                session.FinishResolve();
            }
            else if (name == "c55-consumable")
            {
                session.Characters[session.Selected].SetHealth(1);
                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                session.Submit(CombatCommand.UseItem(session.Selected, potion, this.SlotHoldingItem(session, potion)));
            }
            else if (name == "c55-endturn")
            {
                session.Submit(CombatCommand.EndTurn());
            }
            else if (name == "c55-choose-after-cell")
            {
                session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "attack")));
            }
            else if (name == "c55-choose-after-slot")
            {
                int defend = this.AbilityIndex(session, "defend");
                session.Characters[session.Selected].Abilities[defend].SetRemainingCooldown(2);
                session.Submit(CombatCommand.ChooseAbility(defend, this.SlotHoldingAbility(session, "defend")));
                session.Characters[session.Selected].Abilities[defend].SetRemainingCooldown(0);
                session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "attack")));
            }
            else if (name == "c56-enemy" || name == "c60")
            {
                session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "attack")));
                this.Confirm(session, name == "c56-enemy" ? this.EnemyCell(session, "skirmish_bruiser") : this.OutOfReachCell(session));
            }
            else if (name == "c56-telegraph")
            {
                CellCoord cell = this.OutOfReachCell(session);
                session.Actions.telegraphs.Add(new Tactics.Runtime.Domain.Combat.Telegraph
                {
                    cell = cell,
                    radius = 0,
                    owner = session.Selected,
                    index = 0
                });
                session.Submit(CombatCommand.ChooseAbility(this.AbilityIndex(session, "attack")));
                this.Confirm(session, cell);
            }
            else if (name == "c57-tab")
            {
                session.NextPartyMember();
            }
            else if (name == "c57-strip")
            {
                this.ClickOtherReady(session);
            }
            else if (name == "c57-grid")
            {
                this.Confirm(session, this.OtherPartyCell(session));
            }
            else if (name == "c58-victory")
            {
                this.KillSide(session, "enemy");
                session.CheckEnd();
            }
            else if (name == "c58-defeat")
            {
                this.KillSide(session, "party");
                session.CheckEnd();
            }
            else if (name == "c58-teardown")
            {
                if (this.Phase != "after")
                {
                    encounter.TearDownFight();
                }
            }
            else if (name == "c59")
            {
                this.Confirm(session, new CellCoord(6, 7));
            }
            else if (name == "c61-busy")
            {
                this.Confirm(session, this.AdjacentFreeCell(session));
                session.Submit(CombatCommand.Confirm());
            }
            else if (name == "c61-strip")
            {
                this.ClickUnavailable(session);
            }
            else if (name == "c62")
            {
                IItemTemplate potion = CatalogFind.Item(catalog, "health_potion");
                session.Characters[session.Selected].SetActionPoints(0);
                session.Submit(CombatCommand.UseItem(session.Selected, potion, this.SlotHoldingItem(session, potion)));
            }

            if (name == "c54-2.5s")
            {
                return session.FlashUntil + 0.5f;
            }

            if (name == "c54-10s")
            {
                return session.FlashUntil + 8f;
            }

            return Time.time;
        }

        private void AssertBeat(string name, CombatSession session)
        {
            int cellMarks = RejectedMarkView.CountDrawnMarks();
            CombatRejectedMark mark = session.RejectedMark;
            bool expectsCell = this.AssertMarks && (
                name == "c51" || name == "c59" || name == "c60" || name.StartsWith("c54") && name != "c54-second"
                || name == "c55-choose-after-cell" || name.StartsWith("c56") || name == "c61-log-1280");
            if (name == "c54-second")
            {
                expectsCell = this.AssertMarks;
            }

            if (expectsCell && cellMarks != 1)
            {
                throw new System.InvalidOperationException(name + " expected one Cell mark, found " + cellMarks);
            }

            if (this.AssertMarks && !expectsCell && name != "c58-teardown" && cellMarks != 0)
            {
                throw new System.InvalidOperationException(name + " still shows " + cellMarks + " Cell mark(s).");
            }

            if (this.AssertMarks && (name == "c51" || name == "c59") && GameObject.Find(RejectedMarkView.OctagonName) == null)
            {
                throw new System.InvalidOperationException(name + " is missing the Cell octagon.");
            }

            if (name == "c61-log-1280")
            {
                bool found = false;
                for (int i = 0; i < session.LogLines.Count; i++)
                {
                    if (session.LogLines[i].Contains("Out of reach"))
                    {
                        found = true;
                    }
                }

                if (!found)
                {
                    throw new System.InvalidOperationException("1280 log capture is missing the rejection log line.");
                }
            }

            File.AppendAllText(
                Path.Combine(this.Output, "cleanliness.txt"),
                name + " mark=" + mark.Kind + " cellMarks=" + cellMarks + " flash=" + session.FlashText + "\n");
        }

        private string SnapshotLine(CombatSession session, float captureNow)
        {
            CombatRejectedMark mark = session.RejectedMark;
            return "flash=" + session.FlashText
                + " mark=" + mark.Kind
                + " cell=" + mark.Cell.x + "," + mark.Cell.z
                + " slot=" + mark.SlotIndex
                + " logs=" + session.LogLines.Count
                + " now=" + captureNow;
        }

        private void DestroyLeftovers()
        {
            GameObject[] objects = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Exclude);
            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] == null)
                {
                    continue;
                }

                string objectName = objects[i].name;
                if (objectName == "Grid" || objectName == RejectedMarkView.RootName || objectName.StartsWith("Cell "))
                {
                    Object.DestroyImmediate(objects[i]);
                }
            }
        }

        private void WriteGrayscale(string sourcePath, string destPath)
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
            File.WriteAllBytes(destPath, image.EncodeToPNG());
            Object.DestroyImmediate(image);
        }

        private void Select(CombatSession session, string templateId)
        {
            CharacterSnapshot snapshot = this.Find(session, templateId, "party");
            if (snapshot != null)
            {
                session.Submit(CombatCommand.Select(snapshot.Uid));
            }
        }

        private void Confirm(CombatSession session, CellCoord cell)
        {
            session.Submit(CombatCommand.Hover(cell));
            session.Submit(CombatCommand.Confirm());
        }

        private CellCoord OutOfReachCell(CombatSession session)
        {
            CellCoord origin = session.Snapshot(session.Selected).Cell;
            for (int x = 0; x < session.Encounter.Width; x++)
            {
                for (int z = 0; z < session.Encounter.Height; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (session.Occupant(cell) == 0 && session.Actions.CanMove(session.Selected, cell) == "Out of reach (AP or move range)")
                    {
                        int distance = System.Math.Abs(cell.x - origin.x) + System.Math.Abs(cell.z - origin.z);
                        if (distance >= 4 && distance <= 7)
                        {
                            return cell;
                        }
                    }
                }
            }

            return new CellCoord(15, 15);
        }

        private CellCoord AdjacentFreeCell(CombatSession session)
        {
            CellCoord origin = session.Snapshot(session.Selected).Cell;
            CellCoord[] candidates =
            {
                new CellCoord(origin.x + 1, origin.z),
                new CellCoord(origin.x, origin.z + 1)
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (session.InBounds(candidates[i]) && session.Occupant(candidates[i]) == 0)
                {
                    return candidates[i];
                }
            }

            return candidates[0];
        }

        private CellCoord EnemyCell(CombatSession session, string templateId)
        {
            return this.Find(session, templateId, "enemy").Cell;
        }

        private CellCoord OtherPartyCell(CombatSession session)
        {
            for (int i = 0; i < session.PartyMemberUids.Count; i++)
            {
                int uid = session.PartyMemberUids[i];
                if (uid != session.Selected && session.Turns.CanAct(uid))
                {
                    return session.Snapshot(uid).Cell;
                }
            }

            return session.Snapshot(session.Selected).Cell;
        }

        private void ClickOtherReady(CombatSession session)
        {
            for (int i = 0; i < session.PartyMemberUids.Count; i++)
            {
                int uid = session.PartyMemberUids[i];
                if (uid != session.Selected && session.Turns.CanAct(uid))
                {
                    session.PartyClicked(i);
                    return;
                }
            }
        }

        private void ClickUnavailable(CombatSession session)
        {
            for (int i = 0; i < session.PartyMemberUids.Count; i++)
            {
                int uid = session.PartyMemberUids[i];
                if (uid != session.Selected)
                {
                    session.Characters[uid].IsDone = true;
                    session.PartyClicked(i);
                    return;
                }
            }
        }

        private void EnsureMultipleReady(CombatSession session)
        {
            int guard = 0;
            while (session.Turns.CanActNow().Count < 2 && !session.isOver && guard < 24)
            {
                if (session.CurrentSide == "party" && session.Turns.CanActNow().Count > 0)
                {
                    session.EndTurn();
                }
                else
                {
                    session.AdvanceToNextGroup();
                }

                guard++;
            }

            var ready = session.Turns.CanActNow();
            if (ready.Count > 0)
            {
                session.Select(ready[0]);
            }
        }

        private void KillSide(CombatSession session, string side)
        {
            var present = session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == side)
                {
                    session.Characters[snapshot.Uid].SetHealth(0);
                    session.OnDefeated(snapshot.Uid);
                }
            }
        }

        private int AbilityIndex(CombatSession session, string abilityId)
        {
            CharacterSnapshot snapshot = session.Snapshot(session.Selected);
            for (int i = 0; i < snapshot.Abilities.Count; i++)
            {
                if (snapshot.Abilities[i].TemplateId == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }

        private int SlotHoldingAbility(CombatSession session, string abilityId)
        {
            var slots = session.EncounterSnapshot().ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Ability != null && slots[i].Ability.Id == abilityId)
                {
                    return i;
                }
            }

            return -1;
        }

        private int SlotHoldingItem(CombatSession session, IItemTemplate item)
        {
            var slots = session.EncounterSnapshot().ActionBarSlots;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Consumable != null && slots[i].Consumable.Id == item.Id)
                {
                    return i;
                }
            }

            return -1;
        }

        private CharacterSnapshot Find(CombatSession session, string templateId, string side)
        {
            var present = session.PresentUids;
            for (int i = 0; i < present.Count; i++)
            {
                CharacterSnapshot snapshot = session.Snapshot(present[i]);
                if (snapshot != null && snapshot.Side == side && snapshot.TemplateId == templateId)
                {
                    return snapshot;
                }
            }

            return null;
        }
    }
}
