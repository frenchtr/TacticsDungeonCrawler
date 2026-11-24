using System;
using System.Collections.Generic;
using System.Linq;
using TacticsDungeonCrawler.Domain.Catalog;
using TacticsDungeonCrawler.Domain.Shared;

namespace TacticsDungeonCrawler.Domain.Party
{
    public sealed class Hero
    {
        readonly List<AbilityInstance> _abilities = new List<AbilityInstance>();

        public string Id { get; }
        public string DefinitionId { get; }
        public string DisplayName { get; }
        public int MaxHp { get; private set; }
        public int Hp { get; private set; }
        public int Speed { get; }
        public int MaxAp { get; }
        public int BasicAttackPower { get; private set; }
        public int Armor { get; private set; }
        public bool IsDowned { get; private set; }
        public ItemInstance Weapon { get; private set; }
        public ItemInstance ArmorItem { get; private set; }
        public IReadOnlyList<AbilityInstance> Abilities => _abilities;

        public Hero(HeroDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            Id = def.Id;
            DefinitionId = def.Id;
            DisplayName = def.DisplayName;
            MaxHp = def.MaxHp;
            Hp = def.MaxHp;
            Speed = def.Speed;
            MaxAp = def.MaxAp;
            BasicAttackPower = def.BasicAttackPower;
            foreach (var abilityId in def.AbilityIds)
                _abilities.Add(new AbilityInstance(abilityId));
        }

        public int EffectiveAttackPower => BasicAttackPower + (Weapon?.Definition.BonusPower ?? 0);

        public AbilityInstance GetAbility(string abilityId) =>
            _abilities.FirstOrDefault(a => a.AbilityId == abilityId)
            ?? throw new InvalidOperationException($"Hero {Id} lacks ability {abilityId}.");

        public IReadOnlyList<DomainEvent> ApplyDamage(int amount)
        {
            if (IsDowned || amount <= 0)
                return Array.Empty<DomainEvent>();

            var mitigated = Math.Max(0, amount - Armor);
            Hp = Math.Max(0, Hp - mitigated);
            var events = new List<DomainEvent> { new DamageApplied(Id, mitigated, Hp) };
            if (Hp == 0)
            {
                IsDowned = true;
                events.Add(new HeroDowned(Id));
            }
            return events;
        }

        public IReadOnlyList<DomainEvent> ApplyHealing(int amount)
        {
            if (amount <= 0 || IsDowned)
                return Array.Empty<DomainEvent>();
            Hp = Math.Min(MaxHp, Hp + amount);
            return new DomainEvent[] { new HealingApplied(Id, amount, Hp) };
        }

        public IReadOnlyList<DomainEvent> Revive(int hpPercent = 50)
        {
            if (!IsDowned)
                return Array.Empty<DomainEvent>();
            IsDowned = false;
            Hp = Math.Max(1, MaxHp * hpPercent / 100);
            return new DomainEvent[]
            {
                new HeroRevived(Id),
                new HealingApplied(Id, Hp, Hp)
            };
        }

        public void FullHeal()
        {
            if (!IsDowned)
                Hp = MaxHp;
        }

        public void ApplyLevelOfferingHpBump(int amount = 5)
        {
            if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount));
            MaxHp += amount;
            if (!IsDowned)
                Hp = Math.Min(MaxHp, Hp + amount);
        }

        public IReadOnlyList<DomainEvent> Equip(ItemInstance item, Stash stash)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var def = item.Definition;
            var events = new List<DomainEvent>();

            if (def.Slot == ItemSlot.Weapon)
            {
                if (Weapon != null)
                {
                    events.Add(new ItemUnequipped(Id, Weapon.InstanceId));
                    stash.ReturnItem(Weapon);
                    BasicAttackPower -= Weapon.Definition.BonusPower;
                    Weapon = null;
                }
                Weapon = item;
                BasicAttackPower += def.BonusPower;
            }
            else
            {
                if (ArmorItem != null)
                {
                    events.Add(new ItemUnequipped(Id, ArmorItem.InstanceId));
                    stash.ReturnItem(ArmorItem);
                    MaxHp -= ArmorItem.Definition.BonusMaxHp;
                    Armor -= ArmorItem.Definition.BonusArmor;
                    Hp = Math.Min(Hp, MaxHp);
                    ArmorItem = null;
                }
                ArmorItem = item;
                MaxHp += def.BonusMaxHp;
                Armor += def.BonusArmor;
            }

            events.Add(new ItemEquipped(Id, item.InstanceId, def.Slot));
            return events;
        }

        public IReadOnlyList<DomainEvent> SocketOrb(string abilityId, OrbKind orb, Stash stash)
        {
            if (!stash.TryTakeOrb(orb))
                throw new InvalidOperationException($"Stash does not contain Orb {orb}.");
            var ability = GetAbility(abilityId);
            if (ability.HasSocket)
            {
                var previous = ability.Unsocket();
                stash.AddOrbSilent(previous);
            }
            ability.Socket(orb);
            return new DomainEvent[]
            {
                new OrbSocketed(Id, abilityId, orb),
                new AbilityModified(Id, abilityId, orb)
            };
        }

        public IReadOnlyList<DomainEvent> UnsocketOrb(string abilityId, Stash stash)
        {
            var ability = GetAbility(abilityId);
            var orb = ability.Unsocket();
            stash.AddOrbSilent(orb);
            return new DomainEvent[]
            {
                new OrbUnsocketed(Id, abilityId, orb),
                new AbilityModified(Id, abilityId, null)
            };
        }
    }
}
