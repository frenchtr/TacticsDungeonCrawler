using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Characters;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Items;
using Tactics.Runtime.Domain.Passives;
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
        [SerializeField] private string className;
        [SerializeField] private string roles;
        [SerializeField] private string ai;
        [FormerlySerializedAs("isHero")]
        [SerializeField] private bool isPartyMember;

        [Header("Presentation")]
        [SerializeField] private ColorRgba color;
        [SerializeField] private float bodyScale = 1f;
        [SerializeField] private Texture2D portrait;
        [SerializeField] private GameObject prefab;

        [Header("Stats")]
        [SerializeField] private int baseHp;
        [SerializeField] private int str;
        [SerializeField] private int dex;
        [SerializeField] private int intel;
        [SerializeField] private int con;
        [SerializeField] private int wis;
        [SerializeField] private int armor;
        [SerializeField] private int moveRange;
        [SerializeField] private int initiative;
        [SerializeField] private int attackRange;

        [Header("Loadout")]
        [SerializeField] private ItemTemplate[] equipment;
        [SerializeField] private PassiveTemplate[] passives;
        [SerializeField] private ItemTemplate[] startingAbilityOrbs;
        [SerializeField] private AbilityLoadoutData[] abilities;

        public string Id => this.id;
        public string DisplayName => this.displayName;
        public string ClassName => this.className;
        public string Roles => this.roles;
        public string Ai => this.ai;
        public bool IsPartyMember => this.isPartyMember;
        public ColorRgba Color => this.color;
        public float BodyScale => this.bodyScale;
        public int BaseHp => this.baseHp;
        public int Str => this.str;
        public int Dex => this.dex;
        public int Int => this.intel;
        public int Con => this.con;
        public int Wis => this.wis;
        public int Armor => this.armor;
        public int MoveRange => this.moveRange;
        public int Initiative => this.initiative;
        public int AttackRange => this.attackRange;
        public IItemTemplate[] Equipment => this.CopyItems(this.equipment);
        public IPassiveTemplate[] Passives => this.CopyPassives();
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
            this.className = template.ClassName;
            this.roles = template.Roles;
            this.ai = template.Ai;
            this.isPartyMember = template.IsPartyMember;
            this.color = template.Color;
            this.bodyScale = template.BodyScale;
            this.baseHp = template.BaseHp;
            this.str = template.Str;
            this.dex = template.Dex;
            this.intel = template.Int;
            this.con = template.Con;
            this.wis = template.Wis;
            this.armor = template.Armor;
            this.moveRange = template.MoveRange;
            this.initiative = template.Initiative;
            this.attackRange = template.AttackRange;
            this.portrait = portraitTexture;
            this.prefab = characterPrefab;
        }

        public void SetLoadout(
            ItemTemplate[] equipmentAssets,
            PassiveTemplate[] passiveAssets,
            ItemTemplate[] startingAbilityOrbAssets,
            AbilityLoadoutData[] abilityLoadouts)
        {
            this.equipment = equipmentAssets ?? Array.Empty<ItemTemplate>();
            this.passives = passiveAssets ?? Array.Empty<PassiveTemplate>();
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

        private IPassiveTemplate[] CopyPassives()
        {
            if (this.passives == null || this.passives.Length == 0)
            {
                return Array.Empty<IPassiveTemplate>();
            }

            var copy = new IPassiveTemplate[this.passives.Length];
            for (int i = 0; i < this.passives.Length; i++)
            {
                copy[i] = this.passives[i];
            }

            return copy;
        }
    }
}
