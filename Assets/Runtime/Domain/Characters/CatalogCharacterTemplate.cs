using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;

namespace Tactics.Runtime.Domain.Characters
{
    /// <summary>
    /// Unity-free character blueprint used by the C# catalog and tests.
    /// </summary>
    public sealed class CatalogCharacterTemplate : ICharacterTemplate
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string PresetName { get; }
        public string Roles { get; }
        public string Ai { get; }
        public bool IsPartyMember { get; }
        public ColorRgba Color { get; }
        public float BodyScale { get; }
        public int BaseHealth { get; }
        public int Power { get; }
        public int Toughness { get; }
        public int Speed { get; }
        public int Armor { get; }
        public int MoveRange { get; }
        public int Initiative { get; }
        public int AttackRange { get; }
        public IItemTemplate[] Equipment { get; }
        public IPassiveTemplate[] Passives { get; }
        public IItemTemplate[] StartingAbilityOrbs { get; }
        public IAbilityLoadout[] Abilities { get; }

        public CatalogCharacterTemplate(
            string id,
            string displayName,
            string presetName,
            string roles,
            string ai,
            bool isPartyMember,
            ColorRgba color,
            float bodyScale,
            int baseHealth,
            int power,
            int toughness,
            int speed,
            int armor,
            int moveRange,
            int initiative,
            int attackRange,
            IItemTemplate[] equipment,
            IPassiveTemplate[] passives,
            IItemTemplate[] startingAbilityOrbs,
            IAbilityLoadout[] abilities)
        {
            this.Id = id ?? string.Empty;
            this.DisplayName = displayName ?? string.Empty;
            this.PresetName = presetName ?? string.Empty;
            this.Roles = roles ?? string.Empty;
            this.Ai = ai ?? string.Empty;
            this.IsPartyMember = isPartyMember;
            this.Color = color;
            this.BodyScale = bodyScale;
            this.BaseHealth = baseHealth;
            this.Power = power;
            this.Toughness = toughness;
            this.Speed = speed;
            this.Armor = armor;
            this.MoveRange = moveRange;
            this.Initiative = initiative;
            this.AttackRange = attackRange;
            this.Equipment = TemplateLists.Copy(equipment);
            this.Passives = TemplateLists.Copy(passives);
            this.StartingAbilityOrbs = TemplateLists.Copy(startingAbilityOrbs);
            this.Abilities = TemplateLists.Copy(abilities);
        }

        public Character Create(CharacterSpawn spawn)
        {
            return Character.FromTemplate(this, spawn);
        }
    }
}
