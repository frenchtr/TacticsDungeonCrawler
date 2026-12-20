using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Unity presentation for an character template. Domain combat does not read these references.
    /// </summary>
    public interface ICharacterPresentation
    {
        Texture2D Portrait { get; }
        GameObject Prefab { get; }
    }
}
