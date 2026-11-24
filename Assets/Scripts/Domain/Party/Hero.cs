using System;
using System.Collections.Generic;

namespace TacticsDungeonCrawler.Domain.Party
{
    public sealed class Hero
    {
        public string Id { get; }
        public string Name { get; }
        public int MaxHp { get; }
        public int Hp { get; private set; }
        public bool IsDowned { get; private set; }

        /// <summary>Equipped gear by slot (Weapon / Armor).</summary>
        public Item EquippedWeapon { get; private set; }
        public Item EquippedArmor { get; private set; }

        /// <summary>Ability id → socketed Orb (one Socket per Ability).</summary>
        readonly Dictionary<string, Orb> _sockets = new Dictionary<string, Orb>(StringComparer.Ordinal);

        public IReadOnlyList<string> AbilityIds { get; }

        public Hero(string id, string name, int maxHp, IReadOnlyList<string> abilityIds)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? throw new ArgumentNullException(nameof(name));
            MaxHp = maxHp;
            Hp = maxHp;
            IsDowned = false;
            AbilityIds = abilityIds ?? Array.Empty<string>();
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || IsDowned) return;
            Hp = Math.Max(0, Hp - amount);
            if (Hp == 0)
                IsDowned = true;
        }

        public void Heal(int amount)
        {
            if (amount <= 0 || IsDowned) return;
            Hp = Math.Min(MaxHp, Hp + amount);
        }

        public void HealToFull()
        {
            if (IsDowned) return;
            Hp = MaxHp;
        }

        /// <summary>Revive a Downed hero at Rest (stub-friendly).</summary>
        public void Revive(int hpPercent = 50)
        {
            if (!IsDowned) return;
            IsDowned = false;
            var pct = Math.Clamp(hpPercent, 1, 100);
            Hp = Math.Max(1, MaxHp * pct / 100);
        }

        /// <summary>Debug/stub: mark Downed without going through combat.</summary>
        public void MarkDownedForStub()
        {
            Hp = 0;
            IsDowned = true;
        }

        public void Equip(Item item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            switch (item.Kind)
            {
                case ItemKind.Weapon:
                    EquippedWeapon = item;
                    break;
                case ItemKind.Armor:
                    EquippedArmor = item;
                    break;
                default:
                    throw new InvalidOperationException($"Cannot equip {item.Kind}.");
            }
        }

        public bool TryGetSocketedOrb(string abilityId, out Orb orb) =>
            _sockets.TryGetValue(abilityId, out orb);

        public IReadOnlyDictionary<string, Orb> Sockets => _sockets;

        public Orb SocketOrb(string abilityId, Orb orb)
        {
            if (string.IsNullOrWhiteSpace(abilityId))
                throw new ArgumentException("Ability id required.", nameof(abilityId));
            if (orb == null) throw new ArgumentNullException(nameof(orb));
            if (!ContainsAbility(abilityId))
                throw new InvalidOperationException($"Hero '{Name}' has no ability '{abilityId}'.");

            _sockets.TryGetValue(abilityId, out var previous);
            _sockets[abilityId] = orb;
            return previous;
        }

        public Orb UnsocketOrb(string abilityId)
        {
            if (!_sockets.TryGetValue(abilityId, out var orb))
                return null;
            _sockets.Remove(abilityId);
            return orb;
        }

        bool ContainsAbility(string abilityId)
        {
            foreach (var id in AbilityIds)
            {
                if (string.Equals(id, abilityId, StringComparison.Ordinal))
                    return true;
            }
            return false;
        }
    }
}
