using System;
using System.Collections.Generic;
using Tactics.Runtime.Domain.Data;
using Tactics.Runtime.Domain.Entities;
using Tactics.Runtime.Domain.Templates;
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
        public Sprite Icon => this.icon;
        public AbilityDefinition Definition => this.CreateDefinition();

        public Ability Create()
        {
            return this.CreateDefinition().Create();
        }

        public AbilityDefinition CreateDefinition()
        {
            var copied = new List<EffectDefinition>();
            if (this.effects != null)
            {
                for (int i = 0; i < this.effects.Length; i++)
                {
                    if (this.effects[i] != null)
                    {
                        copied.Add(this.effects[i].CreateDefinition());
                    }
                }
            }

            return new AbilityDefinition(
                this.id,
                this.displayName,
                this.iconId,
                this.description,
                this.actionPoints,
                this.range,
                this.areaRadius,
                this.cooldown,
                this.target,
                this.affects,
                this.areaShape,
                this.isTelegraphed,
                Copy(this.tags),
                copied,
                this.projectiles,
                this.casts,
                this.durationBonus,
                this.damageMultiplier);
        }

        public void SetData(AbilityDefinition definition, EffectTemplate[] effectAssets, Sprite iconSprite)
        {
            this.id = definition.Id;
            this.displayName = definition.Name;
            this.iconId = definition.Icon;
            this.description = definition.Description;
            this.actionPoints = definition.ActionPoints;
            this.range = definition.Range;
            this.areaRadius = definition.AreaRadius;
            this.cooldown = definition.Cooldown;
            this.target = definition.Target;
            this.affects = definition.Affects;
            this.areaShape = definition.AreaShape;
            this.isTelegraphed = definition.IsTelegraphed;
            this.tags = Copy(definition.Tags);
            this.effects = effectAssets ?? Array.Empty<EffectTemplate>();
            this.projectiles = definition.Projectiles;
            this.casts = definition.Casts;
            this.durationBonus = definition.DurationBonus;
            this.damageMultiplier = definition.DamageMultiplier;
            this.icon = iconSprite;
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
