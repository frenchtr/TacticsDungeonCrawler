using System;
using Tactics.Runtime.Domain.Combat;

namespace Tactics.Runtime.Domain.Encounters
{
    [Serializable]
    public class EncounterDef
    {
        public string name;
        public string type;
        public int radius;
        public bool blocks;
        public bool statuses;
        public bool supports;
        public bool passives;
        public bool equipment;
        public bool telegraphs;
        public bool orbs;
        public bool builds;
        public HexCoord[] rocks = Array.Empty<HexCoord>();
        public SpawnDef[] heroes = Array.Empty<SpawnDef>();
        public SpawnDef[] enemies = Array.Empty<SpawnDef>();
    }
}
