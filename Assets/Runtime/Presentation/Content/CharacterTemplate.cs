using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Conditions;
using UnityEngine;
using UnityEngine.Serialization;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Character Template")]
    public sealed class CharacterTemplate : ScriptableObject, ICharacterTemplate, ICharacterPresentation
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [FormerlySerializedAs("className")]
        [SerializeField] private string presetName;
        [SerializeField] private string roles;
        [SerializeField] private string ai;

        [Header("Presentation")]
        [SerializeField] private ColorRgba color;
        [SerializeField] private float bodyScale = 1f;
        [SerializeField] private Texture2D portrait;
        [SerializeField] private GameObject prefab;

        [Header("Stats")]
        [FormerlySerializedAs("baseHp")]
        [SerializeField] private int baseHealth;
        [SerializeField] private int maxMana;
        [SerializeField] private int power;
        [SerializeField] private int toughness;
        [SerializeField] private int speed;
        [SerializeField] private int armor;
        [SerializeField] private int moveRange;
        [SerializeField] private int initiative;
        [SerializeField] private int attackRange;

        [Header("Loadout")]
        [SerializeField] private ItemTemplate[] equipment;
        [SerializeField] private ConditionTemplate[] conditions;
        [SerializeField] private ItemTemplate[] startingAbilityOrbs;
        [SerializeField] private AbilityLoadoutData[] abilities;

        public string Id => this.id;
        public string DisplayName => this.displayName;
        public string PresetName => this.presetName;
        public string Roles => this.roles;
        public string Ai => this.ai;
        public ColorRgba Color => this.color;
        public float BodyScale => this.bodyScale;
        public int BaseHealth => this.baseHealth;
        public int MaxMana => this.maxMana < 0 ? 0 : this.maxMana;
        public int Power => this.power;
        public int Toughness => this.toughness;
        public int Speed => this.speed;
        public int Armor => this.armor;
        public int MoveRange => this.moveRange;
        public int Initiative => this.initiative;
        public int AttackRange => this.attackRange;
        public IItemTemplate[] Equipment => this.CopyItems(this.equipment);
        public IConditionTemplate[] Conditions => this.CopyConditions();
        public IItemTemplate[] StartingAbilityOrbs => this.CopyItems(this.startingAbilityOrbs);
        public IAbilityLoadout[] Abilities => this.CopyLoadouts();
        public Texture2D Portrait => this.portrait;
        public GameObject Prefab => this.prefab;

        public Character Create(CharacterSpawn spawn)
        {
            return Character.FromTemplate(this, spawn);
        }

        public void SetData(ICharacterTemplate template, Texture2D portraitTexture, GameObject characterPrefab)
        {
            this.id = template.Id;
            this.displayName = template.DisplayName;
            this.presetName = template.PresetName;
            this.roles = template.Roles;
            this.ai = template.Ai;
            this.color = template.Color;
            this.bodyScale = template.BodyScale;
            this.baseHealth = template.BaseHealth;
            this.maxMana = template.MaxMana;
            this.power = template.Power;
            this.toughness = template.Toughness;
            this.speed = template.Speed;
            this.armor = template.Armor;
            this.moveRange = template.MoveRange;
            this.initiative = template.Initiative;
            this.attackRange = template.AttackRange;
            this.portrait = portraitTexture;
            this.prefab = characterPrefab;
        }

        public void SetLoadout(
            ItemTemplate[] equipmentAssets,
            ConditionTemplate[] conditionAssets,
            ItemTemplate[] startingAbilityOrbAssets,
            AbilityLoadoutData[] abilityLoadouts)
        {
            this.equipment = equipmentAssets ?? Array.Empty<ItemTemplate>();
            this.conditions = conditionAssets ?? Array.Empty<ConditionTemplate>();
            this.startingAbilityOrbs = startingAbilityOrbAssets ?? Array.Empty<ItemTemplate>();
            this.abilities = abilityLoadouts ?? Array.Empty<AbilityLoadoutData>();
        }

        private IAbilityLoadout[] CopyLoadouts()
        {
            if (this.abilities == null || this.abilities.Length == 0)
            {
                return Array.Empty<IAbilityLoadout>();
            }

            var copy = new IAbilityLoadout[this.abilities.Length];
            for (int i = 0; i < this.abilities.Length; i++)
            {
                copy[i] = this.abilities[i] ?? new AbilityLoadoutData(null, Array.Empty<ItemTemplate>());
            }

            return copy;
        }

        private IItemTemplate[] CopyItems(ItemTemplate[] source)
        {
            if (source == null || source.Length == 0)
            {
                return Array.Empty<IItemTemplate>();
            }

            var copy = new IItemTemplate[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                copy[i] = source[i];
            }

            return copy;
        }

        private IConditionTemplate[] CopyConditions()
        {
            if (this.conditions == null || this.conditions.Length == 0)
            {
                return Array.Empty<IConditionTemplate>();
            }

            var copy = new IConditionTemplate[this.conditions.Length];
            for (int i = 0; i < this.conditions.Length; i++)
            {
                copy[i] = this.conditions[i];
            }

            return copy;
        }
    }
}
