using System;
using Tactics.Runtime.Domain.Abilities;
using Tactics.Runtime.Domain.Actors;
using Tactics.Runtime.Domain.Combat;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Actor Template")]
    public sealed class ActorTemplate : ScriptableObject, IActorTemplate, IActorPresentation
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private string className;
        [SerializeField] private string roles;
        [SerializeField] private string ai;
        [SerializeField] private bool isHero;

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
        [SerializeField] private string[] equipmentIds;
        [SerializeField] private string[] passiveIds;
        [SerializeField] private string[] startingAbilityOrbIds;
        [SerializeField] private AbilityLoadoutData[] abilities;

        public string Id => this.id;
        public string DisplayName => this.displayName;
        public string ClassName => this.className;
        public string Roles => this.roles;
        public string Ai => this.ai;
        public bool IsHero => this.isHero;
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
        public string[] EquipmentIds => this.equipmentIds ?? Array.Empty<string>();
        public string[] PassiveIds => this.passiveIds ?? Array.Empty<string>();
        public string[] StartingAbilityOrbIds => this.startingAbilityOrbIds ?? Array.Empty<string>();
        public IAbilityLoadout[] Abilities => this.CopyLoadouts();
        public Texture2D Portrait => this.portrait;
        public GameObject Prefab => this.prefab;

        public Actor Create(ActorSpawn spawn)
        {
            return Actor.FromTemplate(this, spawn);
        }

        public void SetData(IActorTemplate template, Texture2D portraitTexture, GameObject unitPrefab)
        {
            this.id = template.Id;
            this.displayName = template.DisplayName;
            this.className = template.ClassName;
            this.roles = template.Roles;
            this.ai = template.Ai;
            this.isHero = template.IsHero;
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
            this.equipmentIds = Copy(template.EquipmentIds);
            this.passiveIds = Copy(template.PassiveIds);
            this.startingAbilityOrbIds = Copy(template.StartingAbilityOrbIds);
            this.abilities = new AbilityLoadoutData[template.Abilities.Length];
            for (int i = 0; i < template.Abilities.Length; i++)
            {
                IAbilityLoadout loadout = template.Abilities[i];
                this.abilities[i] = loadout == null
                    ? new AbilityLoadoutData(string.Empty, Array.Empty<string>())
                    : new AbilityLoadoutData(loadout.AbilityId, Copy(loadout.SupportIds));
            }

            this.portrait = portraitTexture;
            this.prefab = unitPrefab;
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
                copy[i] = this.abilities[i] ?? new AbilityLoadoutData(string.Empty, Array.Empty<string>());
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
