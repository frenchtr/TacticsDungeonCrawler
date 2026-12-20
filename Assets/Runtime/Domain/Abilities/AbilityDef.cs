using System;
using System.Collections.Generic;
using System.Linq;
using Tactics.Runtime.Domain.Effects;
using Tactics.Runtime.Domain.Orbs;

namespace Tactics.Runtime.Domain.Abilities
{
    /// <summary>
    /// Catalog ability definition. Live clone and modifier application belong to runtime Ability composition.
    /// </summary>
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
            return AbilityComposition.CloneDefinition(this);
        }

        public void Apply(ModDef m)
        {
            AbilityComposition.ApplyModifier(this, m);
        }
    }
}
