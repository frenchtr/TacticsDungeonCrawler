using System;
using Tactics.Runtime.Domain.Effects;

namespace Tactics.Runtime.Domain.Orbs
{
    /// <summary>
    /// Authored Support Orb. Describes how a linked ability is modified and when the link is legal.
    /// </summary>
    [Serializable]
    public sealed class SupportOrbDef
    {
        public string id;
        public string name;
        public string desc;
        public string[] requiresAnyTag = Array.Empty<string>();
        public string[] requiresAllTags = Array.Empty<string>();
        public string[] forbidsTags = Array.Empty<string>();
        public bool requiresArea;
        public bool requiresDamage;
        public bool requiresHeal;
        public bool requiresPositiveRange;
        public bool requiresRepeatableEffects;
        public bool uniquePerAbility;
        public int ap;
        public int range;
        public int aoe;
        public int extraCasts;
        public int duration;
        public float damageMult = 1f;
        public EffectDef addEffect;
    }
}
