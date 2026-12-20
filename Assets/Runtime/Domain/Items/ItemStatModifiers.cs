namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Stat bonuses granted by one item. Values add; they do not replace character bases.
    /// </summary>
    public sealed class ItemStatModifiers
    {
        public int Power { get; }
        public int Toughness { get; }
        public int Speed { get; }
        public int Armor { get; }
        public int MaxHealth { get; }
        public int Damage { get; }
        public int CritChance { get; }
        public int Range { get; }

        public ItemStatModifiers(
            int power,
            int toughness,
            int speed,
            int armor,
            int maxHealth,
            int damage,
            int critChance,
            int range)
        {
            this.Power = power;
            this.Toughness = toughness;
            this.Speed = speed;
            this.Armor = armor;
            this.MaxHealth = maxHealth;
            this.Damage = damage;
            this.CritChance = critChance;
            this.Range = range;
        }

        public static ItemStatModifiers FromTemplate(IItemTemplate template)
        {
            if (template == null)
            {
                return Empty();
            }

            return new ItemStatModifiers(
                template.Power,
                template.Toughness,
                template.Speed,
                template.Armor,
                template.MaxHealth,
                template.Damage,
                template.CritChance,
                template.Range);
        }

        public static ItemStatModifiers Empty()
        {
            return new ItemStatModifiers(0, 0, 0, 0, 0, 0, 0, 0);
        }

        public ItemStatModifiers Combine(ItemStatModifiers other)
        {
            if (other == null)
            {
                return this;
            }

            return new ItemStatModifiers(
                this.Power + other.Power,
                this.Toughness + other.Toughness,
                this.Speed + other.Speed,
                this.Armor + other.Armor,
                this.MaxHealth + other.MaxHealth,
                this.Damage + other.Damage,
                this.CritChance + other.CritChance,
                other.Range > 0 ? other.Range : this.Range);
        }
    }
}
