namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Finished-fight Party facts recorded on a playtest result.
    /// </summary>
    public sealed class CombatPlaytestPartyRecord
    {
        public int Uid { get; }

        public int Health { get; }

        public int Mana { get; }

        public bool IsKilled { get; }

        public CombatPlaytestPartyRecord(int uid, int health, int mana, bool isKilled)
        {
            this.Uid = uid;
            this.Health = health;
            this.Mana = mana;
            this.IsKilled = isKilled;
        }
    }
}
