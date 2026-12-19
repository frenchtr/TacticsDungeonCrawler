using System;
using System.Collections.Generic;
using System.Linq;

namespace Tactics.Runtime.Domain.Data
{
    [Serializable]
    public class AbilityDef
    {
        public string id;
        public string name;
        public string icon;
        public string desc = "";
        public int ap;
        public int range;
        public int aoe;
        public int cooldown;
        public TargetKind target;
        public AffectsKind affects;
        public AreaShape areaShape;
        public bool telegraph;
        public string[] tags = Array.Empty<string>();
        public List<EffectDef> effects = new List<EffectDef>();
        public int projectiles = 1;
        public int casts = 1;
        public int durationBonus;
        public float damageMult = 1f;
        public List<string> supportNames = new List<string>();
        public List<string> perkNames = new List<string>();

        public bool HasTag(string t)
        {
            return this.tags != null && Array.IndexOf(this.tags, t) >= 0;
        }

        public bool Matches(string[] req)
        {
            return req == null || req.Any(this.HasTag);
        }

        public AbilityDef Aoe(int r, AffectsKind a)
        {
            this.aoe = r;
            this.affects = a;
            return this;
        }

        public AbilityDef Cd(int n)
        {
            this.cooldown = n;
            return this;
        }

        public AbilityDef Telegraphed()
        {
            this.telegraph = true;
            return this;
        }

        public AbilityDef Clone()
        {
            var c = (AbilityDef)this.MemberwiseClone();
            c.effects = this.effects.Select(e => e.Clone()).ToList();
            c.supportNames = new List<string>();
            c.perkNames = new List<string>();
            c.tags = this.tags != null ? (string[])this.tags.Clone() : Array.Empty<string>();
            c.casts = this.casts < 1 ? 1 : this.casts;
            return c;
        }

        public void Apply(ModDef m)
        {
            if (m.ap != 0)
            {
                this.ap = CombatMath.Max(1, this.ap + m.ap);
            }

            if (m.range != 0 && this.range > 0)
            {
                this.range += m.range;
            }

            this.aoe += m.aoe;
            this.projectiles += m.projectiles;
            this.damageMult *= m.damageMult;
            this.durationBonus += m.duration;
            if (m.addEffect != null)
            {
                this.effects.Add(m.addEffect.Clone());
            }
        }
    }
}
