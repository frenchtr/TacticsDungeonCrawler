using Tactics.Runtime.Domain.Templates;

namespace Tactics.Runtime.Domain.Items
{
    /// <summary>
    /// Stat bonuses granted by one item. Values add; they do not replace actor bases.
    /// </summary>
    public sealed class ItemStatModifiers
    {
        public int Str { get; }
        public int Dex { get; }
        public int Int { get; }
        public int Con { get; }
        public int Wis { get; }
        public int Armor { get; }
        public int MaxHp { get; }
        public int Damage { get; }
        public int CritChance { get; }
        public int Range { get; }

        public ItemStatModifiers(
            int str,
            int dex,
            int intel,
            int con,
            int wis,
            int armor,
            int maxHp,
            int damage,
            int critChance,
            int range)
        {
            this.Str = str;
            this.Dex = dex;
            this.Int = intel;
            this.Con = con;
            this.Wis = wis;
            this.Armor = armor;
            this.MaxHp = maxHp;
            this.Damage = damage;
            this.CritChance = critChance;
            this.Range = range;
        }

        public static ItemStatModifiers FromDefinition(ItemDefinition definition)
        {
            if (definition == null)
            {
                return Empty();
            }

            return new ItemStatModifiers(
                definition.Str,
                definition.Dex,
                definition.Int,
                definition.Con,
                definition.Wis,
                definition.Armor,
                definition.MaxHp,
                definition.Damage,
                definition.CritChance,
                definition.Range);
        }

        public static ItemStatModifiers Empty()
        {
            return new ItemStatModifiers(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        }

        public ItemStatModifiers Combine(ItemStatModifiers other)
        {
            if (other == null)
            {
                return this;
            }

            return new ItemStatModifiers(
                this.Str + other.Str,
                this.Dex + other.Dex,
                this.Int + other.Int,
                this.Con + other.Con,
                this.Wis + other.Wis,
                this.Armor + other.Armor,
                this.MaxHp + other.MaxHp,
                this.Damage + other.Damage,
                this.CritChance + other.CritChance,
                other.Range > 0 ? other.Range : this.Range);
        }
    }
}
