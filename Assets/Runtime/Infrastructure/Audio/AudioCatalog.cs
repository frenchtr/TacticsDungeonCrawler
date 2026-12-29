using System.Collections.Generic;
using UnityEngine;

namespace Tactics.Runtime.Infrastructure.Audio
{
    /// <summary>
    /// Authored list of cues plus the beds each screen requests.
    /// </summary>
    [CreateAssetMenu(menuName = "Tactics/Audio/Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [SerializeField] private AudioCueDefinition[] cues;
        [SerializeField] private string townMusicCueId;
        [SerializeField] private string townAmbienceCueId;
        [SerializeField] private string adventureMusicCueId;
        [SerializeField] private string adventureAmbienceCueId;
        [SerializeField] private string campsiteMusicCueId;
        [SerializeField] private string campsiteAmbienceCueId;
        [SerializeField] private string combatMusicCueId;
        [SerializeField] private string combatAmbienceCueId;

        private Dictionary<string, AudioCueDefinition> lookup;
        private bool duplicatesReported;

        public string TownMusicCueId => this.townMusicCueId;

        public string TownAmbienceCueId => this.townAmbienceCueId;

        public string AdventureMusicCueId => this.adventureMusicCueId;

        public string AdventureAmbienceCueId => this.adventureAmbienceCueId;

        public string CampsiteMusicCueId => this.campsiteMusicCueId;

        public string CampsiteAmbienceCueId => this.campsiteAmbienceCueId;

        public string CombatMusicCueId => this.combatMusicCueId;

        public string CombatAmbienceCueId => this.combatAmbienceCueId;

        public AudioCueDefinition[] Cues => this.cues;

        public AudioCueDefinition Find(string cueId)
        {
            this.EnsureLookup();
            if (string.IsNullOrEmpty(cueId) || this.lookup == null)
            {
                return null;
            }

            AudioCueDefinition definition;
            return this.lookup.TryGetValue(cueId, out definition) ? definition : null;
        }

        internal void ConfigureForTests(
            AudioCueDefinition[] cueList,
            string townMusic,
            string townAmbience,
            string adventureMusic,
            string adventureAmbience,
            string campsiteMusic,
            string campsiteAmbience,
            string combatMusic,
            string combatAmbience)
        {
            this.cues = cueList;
            this.townMusicCueId = townMusic;
            this.townAmbienceCueId = townAmbience;
            this.adventureMusicCueId = adventureMusic;
            this.adventureAmbienceCueId = adventureAmbience;
            this.campsiteMusicCueId = campsiteMusic;
            this.campsiteAmbienceCueId = campsiteAmbience;
            this.combatMusicCueId = combatMusic;
            this.combatAmbienceCueId = combatAmbience;
            this.lookup = null;
            this.duplicatesReported = false;
        }

        private void OnEnable()
        {
            this.lookup = null;
            this.duplicatesReported = false;
        }

        private void EnsureLookup()
        {
            if (this.lookup != null)
            {
                return;
            }

            this.lookup = new Dictionary<string, AudioCueDefinition>();
            if (this.cues == null)
            {
                return;
            }

            for (int i = 0; i < this.cues.Length; i++)
            {
                AudioCueDefinition definition = this.cues[i];
                if (definition == null || string.IsNullOrEmpty(definition.CueId))
                {
                    continue;
                }

                if (this.lookup.ContainsKey(definition.CueId))
                {
                    if (!this.duplicatesReported)
                    {
                        Debug.LogWarning("AudioCatalog has duplicate cue id '" + definition.CueId + "'. The first entry is used.");
                        this.duplicatesReported = true;
                    }

                    continue;
                }

                this.lookup.Add(definition.CueId, definition);
            }
        }
    }
}
