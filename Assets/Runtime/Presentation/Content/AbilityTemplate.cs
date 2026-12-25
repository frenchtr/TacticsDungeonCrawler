using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Effects;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Ability Template")]
    public sealed class AbilityTemplate : ScriptableObject, IAbilityTemplate, IAbilityPresentation
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string iconId;
        [SerializeField] private string description;
        [SerializeField] private Sprite icon;

        [Header("Casting")]
        [SerializeField] private int actionPoints;
        [SerializeField] private int manaCost;
        [SerializeField] private int range;
        [SerializeField] private int areaRadius;
        [SerializeField] private int cooldown;
        [SerializeField] private TargetKind target;
        [SerializeField] private AffectsKind affects;
        [SerializeField] private AreaShape areaShape;
        [SerializeField] private bool isTelegraphed;
        [SerializeField] private string[] tags;
        [SerializeField] private int projectiles = 1;
        [SerializeField] private int casts = 1;
        [SerializeField] private int durationBonus;
        [SerializeField] private float damageMultiplier = 1f;

        [Header("Effects")]
        [SerializeField] private EffectTemplate[] effects;

        public string Id => this.id;
        public string Name => this.displayName;
        public string Icon => this.iconId;
        public string Description => this.description;
        public int ActionPoints => this.actionPoints;
        public int ManaCost => this.manaCost < 0 ? 0 : this.manaCost;
        public int Range => this.range;
        public int AreaRadius => this.areaRadius;
        public int Cooldown => this.cooldown;
        public TargetKind Target => this.target;
        public AffectsKind Affects => this.affects;
        public AreaShape AreaShape => this.areaShape;
        public bool IsTelegraphed => this.isTelegraphed;
        public string[] Tags => AbilityMana.WithDerivedTag(this.tags, this.ManaCost);
        public IReadOnlyList<IEffectTemplate> Effects => this.CopyEffects();
        public int Projectiles => this.projectiles < 1 ? 1 : this.projectiles;
        public int Casts => this.casts < 1 ? 1 : this.casts;
        public int DurationBonus => this.durationBonus;
        public float DamageMultiplier => this.damageMultiplier;

        Sprite IAbilityPresentation.Icon => this.icon;

        public bool HasTag(string tag)
        {
            return AbilityMana.HasTag(this.Tags, this.ManaCost, tag);
        }

        public bool Matches(string[] required)
        {
            if (required == null)
            {
                return true;
            }

            for (int i = 0; i < required.Length; i++)
            {
                if (this.HasTag(required[i]))
                {
                    return true;
                }
            }

            return false;
        }

        public Ability Create()
        {
            return Ability.FromTemplate(this);
        }

        public void SetData(IAbilityTemplate template, EffectTemplate[] effectAssets, Sprite iconSprite)
        {
            this.id = template.Id;
            this.displayName = template.Name;
            this.iconId = template.Icon;
            this.description = template.Description;
            this.actionPoints = template.ActionPoints;
            this.manaCost = template.ManaCost < 0 ? 0 : template.ManaCost;
            this.range = template.Range;
            this.areaRadius = template.AreaRadius;
            this.cooldown = template.Cooldown;
            this.target = template.Target;
            this.affects = template.Affects;
            this.areaShape = template.AreaShape;
            this.isTelegraphed = template.IsTelegraphed;
            this.tags = Copy(AbilityMana.WithDerivedTag(template.Tags, this.manaCost));
            this.effects = effectAssets ?? Array.Empty<EffectTemplate>();
            this.projectiles = template.Projectiles;
            this.casts = template.Casts;
            this.durationBonus = template.DurationBonus;
            this.damageMultiplier = template.DamageMultiplier;
            this.icon = iconSprite;
        }

        private IReadOnlyList<IEffectTemplate> CopyEffects()
        {
            if (this.effects == null || this.effects.Length == 0)
            {
                return Array.Empty<IEffectTemplate>();
            }

            var copy = new List<IEffectTemplate>();
            for (int i = 0; i < this.effects.Length; i++)
            {
                if (this.effects[i] != null)
                {
                    copy.Add(this.effects[i]);
                }
            }

            return copy;
        }

        private static string[] Copy(string[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<string>();
            }

            var copy = new string[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }
    }
}
