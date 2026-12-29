using System;
using System.Collections;
using System.IO;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Shell;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Combat
{
    /// <summary>
    /// Play Mode capture that opens presented Combat, proves frames are advancing, and pairs Game View stills with Encounter snapshots.
    /// </summary>
    public sealed class CombatPlaytestCapture
    {
        public const int DefaultSeed = 7;
        public const string CaptureFolderName = "PlaytestCaptures";
        public const float FrameWaitSeconds = 5f;
        public const float PartyWaitSeconds = 20f;
        public const float SettleWaitSeconds = 15f;
        public const float FrameStaleSeconds = 0.25f;

        private readonly CombatEncounter encounter;
        private CombatPlaytestSession session;
        private bool framesProven;
        private int openedFrameCount = -1;

        public CombatPlaytestCapture(CombatEncounter encounter)
        {
            this.encounter = encounter ?? throw new ArgumentNullException(nameof(encounter));
        }

        public CombatPlaytestSession Session => this.session;

        public CombatEncounter Encounter => this.encounter;

        public CombatPlaytestCaptureResult LastResult { get; private set; }

        public static bool IsNographics()
        {
            return SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
        }

        public static string CaptureDirectory()
        {
            return Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", CaptureFolderName));
        }

        public void OpenPresentedRidgeWatch(int seed)
        {
            if (this.session != null)
            {
                throw new InvalidOperationException("Presented Combat playtest has already opened.");
            }

            this.HideShellChrome();

            this.session = new CombatPlaytestSession();
            this.session.PreparePresented(seed);
            this.encounter.Begin(this.session.Catalog, this.session.Party, this.session.PresentedSession);
            this.encounter.SetPlaytestOwnsCommands(true);
            this.openedFrameCount = Time.frameCount;
            this.encounter.ObservePlaytestFrames();
        }

        public IEnumerator WaitUntilPartyCanAct()
        {
            this.RequireOpened();
            float deadline = Time.realtimeSinceStartup + PartyWaitSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                this.encounter.ObservePlaytestFrames();
                this.HideShellChrome();

                CombatEncounterSnapshot snapshot = this.session.Snapshot();
                if (snapshot.IsReady
                    && !snapshot.IsBusy
                    && snapshot.CurrentSide == "party"
                    && snapshot.CanActSelected)
                {
                    if (this.session.Transcript == null)
                    {
                        this.session.RecordPresentedOpening();
                    }

                    yield break;
                }

                yield return null;
            }

            throw new InvalidOperationException("Presented Combat did not reach a playable Party Turn.");
        }

        public IEnumerator WaitForFramesAdvancing()
        {
            int startFrame = Time.frameCount;
            float deadline = Time.realtimeSinceStartup + FrameWaitSeconds;
            while (Time.frameCount == startFrame && Time.realtimeSinceStartup < deadline)
            {
                this.encounter.ObservePlaytestFrames();
                yield return null;
            }

            this.framesProven = CombatPlaytestFrameProof.HasAdvanced(startFrame, Time.frameCount);
        }

        public IEnumerator ChooseAttackAndHoverLegalCell()
        {
            this.RequireOpened();
            yield return this.WaitUntilPartyCanAct();

            for (int step = 0; step < 24; step++)
            {
                CombatEncounterSnapshot snapshot = this.session.Snapshot();
                CharacterSnapshot target = this.FindLegalAttackTarget(snapshot);
                if (target != null)
                {
                    CombatLegalAction attack = FindLegalAttack(snapshot);
                    this.session.ChooseAbility(attack.Index);
                    this.session.Hover(target.Cell);
                    yield break;
                }

                CharacterSnapshot enemy = FirstEnemy(snapshot);
                if (enemy == null)
                {
                    break;
                }

                if (!this.TrySelectReadyPartyMemberWhoCanAttack())
                {
                    CellCoord stepCell = this.ReachableCellToward(snapshot, enemy.Cell);
                    if (stepCell == CellCoord.None)
                    {
                        break;
                    }

                    this.session.Hover(stepCell);
                    CombatCommandResult moved = this.session.Confirm();
                    if (!moved.IsOk)
                    {
                        throw new InvalidOperationException(moved.Reason);
                    }

                    yield return this.WaitUntilBusyClears();
                    this.session.RecordPlaySettle();
                    continue;
                }
            }

            throw new InvalidOperationException("No legal Attack Cell was available for targeting capture.");
        }

        public IEnumerator ConfirmAttackAndWaitForSettle()
        {
            this.RequireOpened();
            CombatCommandResult confirmed = this.session.Confirm();
            if (!confirmed.IsOk)
            {
                throw new InvalidOperationException(confirmed.Reason);
            }

            yield return this.WaitUntilBusyClears();
            this.session.RecordPlaySettle();
        }

        public IEnumerator WaitUntilBusyClears()
        {
            this.RequireOpened();
            float deadline = Time.realtimeSinceStartup + SettleWaitSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                this.encounter.ObservePlaytestFrames();
                if (!this.session.Snapshot().IsBusy)
                {
                    yield break;
                }

                yield return null;
            }

            throw new InvalidOperationException("Presented Combat stayed busy after the wait budget.");
        }

        /// <summary>
        /// Reaches the named Combat beat through playtest commands, proves frames, and captures that beat.
        /// </summary>
        public IEnumerator CaptureNamedBeat(string beatName)
        {
            this.RequireOpened();
            yield return this.WaitUntilPartyCanAct();

            if (beatName == CombatNamedBeat.CombatTargeting || beatName == CombatNamedBeat.CombatAttackSettled)
            {
                CombatEncounterSnapshot snapshot = this.session.Snapshot();
                if (snapshot.Pending < 0)
                {
                    yield return this.ChooseAttackAndHoverLegalCell();
                }
            }

            if (beatName == CombatNamedBeat.CombatAttackSettled)
            {
                yield return this.ConfirmAttackAndWaitForSettle();
            }

            yield return this.WaitForFramesAdvancing();
            yield return null;
            this.LastResult = this.Capture(beatName);
        }

        public CombatPlaytestCaptureResult Capture(string beatName)
        {
            this.RequireOpened();

            if (!this.framesProven && this.openedFrameCount >= 0)
            {
                this.framesProven = CombatPlaytestFrameProof.HasAdvanced(this.openedFrameCount, Time.frameCount);
            }

            if (!this.framesProven || !this.encounter.FramesAreAdvancing(FrameStaleSeconds))
            {
                this.framesProven = false;
                return CombatPlaytestCaptureResult.Rejected(beatName, CombatPlaytestFrameProof.FramesNotAdvancingReason);
            }

            if (IsNographics())
            {
                return CombatPlaytestCaptureResult.Rejected(beatName, CombatPlaytestFrameProof.NographicsReason);
            }

            this.HideShellChrome();
            CombatEncounterSnapshot snapshot = this.session.Snapshot();
            CombatPlaytestCapturePair pair = CombatPlaytestCapturePair.Record(beatName, snapshot);
            string directory = CaptureDirectory();
            Directory.CreateDirectory(directory);
            string stillPath = Path.Combine(directory, pair.StillFileName);
            string snapshotPath = Path.Combine(directory, pair.SnapshotFileName);

            Texture2D still = ScreenCapture.CaptureScreenshotAsTexture();
            if (still == null || still.width <= 0 || still.height <= 0)
            {
                if (still != null)
                {
                    UnityEngine.Object.Destroy(still);
                }

                return CombatPlaytestCaptureResult.Rejected(beatName, "Composited Game View capture returned no image.");
            }

            File.WriteAllBytes(stillPath, still.EncodeToPNG());
            UnityEngine.Object.Destroy(still);
            File.WriteAllText(snapshotPath, CombatPlaytestSnapshotFile.ToJson(beatName, this.session.Seed, snapshot));
            this.WriteManifest();
            return CombatPlaytestCaptureResult.Trusted(beatName, stillPath, snapshotPath);
        }

        private void WriteManifest()
        {
            string directory = CaptureDirectory();
            string manifestPath = Path.Combine(directory, "manifest.json");
            string json = "{\"seed\":" + this.session.Seed
                + ",\"beats\":["
                + BeatManifestEntry(CombatNamedBeat.CombatStart) + ","
                + BeatManifestEntry(CombatNamedBeat.CombatTargeting) + ","
                + BeatManifestEntry(CombatNamedBeat.CombatAttackSettled)
                + "]}";
            File.WriteAllText(manifestPath, json);
        }

        private static string BeatManifestEntry(string beatName)
        {
            return "{\"beat\":\"" + beatName
                + "\",\"still\":\"" + beatName + ".png"
                + "\",\"snapshot\":\"" + beatName + ".snapshot.json\"}";
        }

        private void HideShellChrome()
        {
            CombatHud hud = this.encounter.Hud;
            if (hud == null)
            {
                throw new InvalidOperationException("Presented Combat playtest requires a Combat HUD.");
            }

            hud.HideAllShellScreens();
        }

        private CharacterSnapshot FindLegalAttackTarget(CombatEncounterSnapshot snapshot)
        {
            CombatLegalAction attack = FindLegalAttack(snapshot);
            if (attack == null)
            {
                return null;
            }

            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character == null || character.Side != "enemy" || !character.IsAlive)
                {
                    continue;
                }

                this.session.ChooseAbility(attack.Index);
                this.session.Hover(character.Cell);
                CombatForecast forecast = this.session.Snapshot().ForecastFor(character.Uid);
                this.session.Cancel();
                if (forecast.DamageMax > 0)
                {
                    return character;
                }
            }

            return null;
        }

        private bool TrySelectReadyPartyMemberWhoCanAttack()
        {
            CombatEncounterSnapshot snapshot = this.session.Snapshot();
            for (int i = 0; i < snapshot.ReadyUids.Count; i++)
            {
                int uid = snapshot.ReadyUids[i];
                if (uid == snapshot.Selected)
                {
                    continue;
                }

                this.session.Select(uid);
                if (FindLegalAttack(this.session.Snapshot()) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private CellCoord ReachableCellToward(CombatEncounterSnapshot snapshot, CellCoord target)
        {
            CharacterSnapshot selected = snapshot.Character(snapshot.Selected);
            if (selected == null)
            {
                return CellCoord.None;
            }

            CellCoord best = CellCoord.None;
            int bestDistance = Distance(selected.Cell, target);
            for (int x = 0; x < 16; x++)
            {
                for (int z = 0; z < 16; z++)
                {
                    CellCoord cell = new CellCoord(x, z);
                    if (cell == selected.Cell)
                    {
                        continue;
                    }

                    this.session.Hover(cell);
                    CombatEncounterSnapshot hovered = this.session.Snapshot();
                    if (hovered.PreviewSpend <= 0 || hovered.Pending >= 0)
                    {
                        continue;
                    }

                    int distance = Distance(cell, target);
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = cell;
                    }
                }
            }

            return best;
        }

        private static CombatLegalAction FindLegalAttack(CombatEncounterSnapshot snapshot)
        {
            if (snapshot.LegalActions == null)
            {
                return null;
            }

            for (int i = 0; i < snapshot.LegalActions.Count; i++)
            {
                CombatLegalAction action = snapshot.LegalActions[i];
                if (action != null && action.IsLegal && action.TemplateId == InnateAbilities.AttackId)
                {
                    return action;
                }
            }

            return null;
        }

        private static CharacterSnapshot FirstEnemy(CombatEncounterSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Characters.Count; i++)
            {
                CharacterSnapshot character = snapshot.Characters[i];
                if (character != null && character.Side == "enemy" && character.IsAlive)
                {
                    return character;
                }
            }

            return null;
        }

        private static int Distance(CellCoord from, CellCoord to)
        {
            int dx = from.x - to.x;
            int dz = from.z - to.z;
            if (dx < 0)
            {
                dx = -dx;
            }

            if (dz < 0)
            {
                dz = -dz;
            }

            return dx + dz;
        }

        private void RequireOpened()
        {
            if (this.session == null)
            {
                throw new InvalidOperationException("Presented Combat playtest must open before capture.");
            }
        }
    }
}
