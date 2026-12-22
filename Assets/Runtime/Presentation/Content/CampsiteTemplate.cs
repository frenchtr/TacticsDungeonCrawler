using Tactics.Runtime.Domain.Adventure;
using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    [CreateAssetMenu(menuName = "Tactics/Campsite Template")]
    public sealed class CampsiteTemplate : ScriptableObject, ICampsiteTemplate
    {
        [Header("Identity")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;

        public string Id => this.id;
        public string Name => this.displayName;

        public void SetData(ICampsiteTemplate template)
        {
            this.id = template.Id;
            this.displayName = template.Name;
        }
    }
}
