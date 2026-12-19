using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Tactics.Data
{
    public enum TargetKind { Enemy, Ally, Self, Tile, Area }
    public enum AffectsKind { None, Enemy, Ally }
    public enum EffectKind { Damage, Heal, Status, Teleport }
    public enum StatKind { None, Str, Dex, Int, Con }

    [Serializable]
    public class CombatRules
    {
        public int startAp = 6, apPerRound = 6, maxAp = 6, moveApPerTile = 1;
        public float abilityCostScale = 1f, enemyStrength = 1f, heroHealthScale = 1f, heroDamageScale = 1f, armorScale = 1f;
        public bool rangedNeedsLineOfSight = true;

        public static int RoundHalfUp(float value) => Mathf.FloorToInt(value + 0.5f);
    }

    [Serializable]
    public class EffectDef
    {
        public EffectKind type;
        public int min, max, dur, amount;
        public StatKind stat;
        public string status;

        public EffectDef Clone() => (EffectDef)MemberwiseClone();

        public static EffectDef Dmg(int a, int b, StatKind s) =>
            new EffectDef { type = EffectKind.Damage, min = a, max = b, stat = s };

        public static EffectDef Heal(int a, int b, StatKind s) =>
            new EffectDef { type = EffectKind.Heal, min = a, max = b, stat = s };

        public static EffectDef Status(string id, int dur, int amount = 0) =>
            new EffectDef { type = EffectKind.Status, status = id, dur = dur, amount = amount };

        public static EffectDef Teleport() => new EffectDef { type = EffectKind.Teleport };
    }

    [Serializable]
    public class ModDef
    {
        public string name, desc;
        public string[] requires;
        public int ap, range, aoe, projectiles, duration;
        public float damageMult = 1f;
        public EffectDef addEffect;
    }

    [Serializable]
    public class AbilityDef
    {
        public string id, name, icon, desc = "";
        public int ap, range, aoe, cooldown;
        public TargetKind target;
        public AffectsKind affects;
        public bool telegraph;
        public string[] tags = Array.Empty<string>();
        public List<EffectDef> effects = new List<EffectDef>();
        public int projectiles = 1, durationBonus;
        public float damageMult = 1f;
        public List<string> supportNames = new List<string>();
        public List<string> perkNames = new List<string>();

        public bool HasTag(string t) => tags != null && Array.IndexOf(tags, t) >= 0;

        public bool Matches(string[] req) => req == null || req.Any(HasTag);

        public AbilityDef Aoe(int r, AffectsKind a)
        {
            aoe = r;
            affects = a;
            return this;
        }

        public AbilityDef Cd(int n)
        {
            cooldown = n;
            return this;
        }

        public AbilityDef Telegraphed()
        {
            telegraph = true;
            return this;
        }

        public AbilityDef Clone()
        {
            var c = (AbilityDef)MemberwiseClone();
            c.effects = effects.Select(e => e.Clone()).ToList();
            c.supportNames = new List<string>();
            c.perkNames = new List<string>();
            c.tags = tags != null ? (string[])tags.Clone() : Array.Empty<string>();
            return c;
        }

        public void Apply(ModDef m)
        {
            if (m.ap != 0) ap = Mathf.Max(1, ap + m.ap);
            if (m.range != 0 && range > 0) range += m.range;
            aoe += m.aoe;
            projectiles += m.projectiles;
            damageMult *= m.damageMult;
            durationBonus += m.duration;
            if (m.addEffect != null) effects.Add(m.addEffect.Clone());
        }
    }

    [Serializable]
    public class StatusDef
    {
        public string name;
        public int dot, armor;
        public bool stacks;
        public float mult = 1f;
        public Color color;
    }

    [Serializable]
    public class PassiveDef
    {
        public string name, desc;
        public int onKillAP, turnStartHeal, firstSpellDiscount;
        public string[] bonusVs;
        public float bonusMult = 1f;
    }

    [Serializable]
    public class ItemDef
    {
        public string name, slot, desc;
        public int str, dex, intl, con, armor;
        public ModDef perk;
    }

    [Serializable]
    public class AbilityLoadout
    {
        public string id;
        public string[] supports = Array.Empty<string>();
    }

    [Serializable]
    public class HeroDef
    {
        public string name, cls, roles;
        public Color color;
        public int str, dex, intl, con, armor, moveRange, initiative;
        public string[] equipment = Array.Empty<string>();
        public string[] passives = Array.Empty<string>();
        public AbilityLoadout[] abilities = Array.Empty<AbilityLoadout>();
    }

    [Serializable]
    public class EnemyDef
    {
        public string name, shortName, ai;
        public Color color;
        public float scale = 1f;
        public int hp, armor, moveRange, initiative, str, dex, intl, con;
        public string[] abilities = Array.Empty<string>();
    }

    [Serializable]
    public class SpawnDef
    {
        public string id;
        public int x, z;
    }

    [Serializable]
    public class EncounterDef
    {
        public string name, type;
        public int radius;
        public bool blocks;
        public bool statuses, supports, passives, equipment, telegraphs;
        public Vector2Int[] rocks = Array.Empty<Vector2Int>();
        public SpawnDef[] heroes = Array.Empty<SpawnDef>();
        public SpawnDef[] enemies = Array.Empty<SpawnDef>();
    }
}
