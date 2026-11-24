using UnityEngine;

namespace TacticsDungeonCrawler.Presentation.Encounter
{
    public static class EncounterColors
    {
        public static readonly Color BoardLight = new(0.42f, 0.44f, 0.40f);
        public static readonly Color BoardDark = new(0.32f, 0.34f, 0.31f);
        public static readonly Color MoveGhost = new(0.25f, 0.55f, 0.85f, 0.55f);
        public static readonly Color AttackGhost = new(0.90f, 0.35f, 0.25f, 0.55f);
        public static readonly Color AbilityGhost = new(0.75f, 0.55f, 0.15f, 0.55f);
        public static readonly Color ActiveCell = new(0.95f, 0.90f, 0.35f, 0.7f);

        public static readonly Color HeroVanguard = new(0.55f, 0.35f, 0.22f);
        public static readonly Color HeroChanneler = new(0.25f, 0.45f, 0.70f);
        public static readonly Color HeroWarden = new(0.28f, 0.58f, 0.40f);
        public static readonly Color Enemy = new(0.62f, 0.22f, 0.22f);
        public static readonly Color Downed = new(0.25f, 0.25f, 0.25f);
    }
}
