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
        public Texture2D Portrait => this.portrait;
        public GameObject Prefab => this.prefab;
        public ActorDefinition Definition => this.CreateDefinition();

        public Actor Create(ActorSpawn spawn)
        {
            return this.CreateDefinition().Create(spawn);
        }

        public ActorDefinition CreateDefinition()
        {
            AbilityLoadoutData[] source = this.abilities ?? Array.Empty<AbilityLoadoutData>();
            var loadouts = new AbilityLoadoutDefinition[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                AbilityLoadoutData entry = source[i];
                loadouts[i] = entry == null
                    ? new AbilityLoadoutDefinition(string.Empty, Array.Empty<string>())
                    : new AbilityLoadoutDefinition(entry.AbilityId, Copy(entry.SupportIds));
            }

            return new ActorDefinition(
                this.id,
                this.displayName,
                this.className,
                this.roles,
                this.ai,
                this.isHero,
                this.color,
                this.bodyScale,
                this.baseHp,
                this.str,
                this.dex,
                this.intel,
                this.con,
                this.wis,
                this.armor,
                this.moveRange,
                this.initiative,
                this.attackRange,
                Copy(this.equipmentIds),
                Copy(this.passiveIds),
                Copy(this.startingAbilityOrbIds),
                loadouts);
        }

        public void SetData(ActorDefinition definition, Texture2D portraitTexture, GameObject unitPrefab)
        {
            this.id = definition.Id;
            this.displayName = definition.DisplayName;
            this.className = definition.ClassName;
            this.roles = definition.Roles;
            this.ai = definition.Ai;
            this.isHero = definition.IsHero;
            this.color = definition.Color;
            this.bodyScale = definition.BodyScale;
            this.baseHp = definition.BaseHp;
            this.str = definition.Str;
            this.dex = definition.Dex;
            this.intel = definition.Int;
            this.con = definition.Con;
            this.wis = definition.Wis;
            this.armor = definition.Armor;
            this.moveRange = definition.MoveRange;
            this.initiative = definition.Initiative;
            this.attackRange = definition.AttackRange;
            this.equipmentIds = Copy(definition.EquipmentIds);
            this.passiveIds = Copy(definition.PassiveIds);
            this.startingAbilityOrbIds = Copy(definition.StartingAbilityOrbIds);
            this.abilities = new AbilityLoadoutData[definition.Abilities.Length];
            for (int i = 0; i < definition.Abilities.Length; i++)
            {
                this.abilities[i] = new AbilityLoadoutData(
                    definition.Abilities[i].AbilityId,
                    Copy(definition.Abilities[i].SupportIds));
            }

            this.portrait = portraitTexture;
            this.prefab = unitPrefab;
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
