namespace Tactics.Runtime.Application.Adventure.Combat
{
    /// <summary>
    /// Predicted damage or healing for one hovered target.
    /// </summary>
    public readonly struct CombatForecast
    {
        public int DamageMin { get; }
        public int DamageMax { get; }
        public int Heal { get; }

        public CombatForecast(int damageMin, int damageMax, int heal)
        {
            this.DamageMin = damageMin;
            this.DamageMax = damageMax;
            this.Heal = heal;
        }

        public static CombatForecast None => new CombatForecast(0, 0, 0);
    }
}
