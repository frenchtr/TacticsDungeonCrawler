using UnityEngine;

namespace Tactics.Runtime.Presentation.Content
{
    /// <summary>
    /// Unity presentation for an actor template. Domain combat does not read these references.
    /// </summary>
    public interface IActorPresentation
    {
        Texture2D Portrait { get; }
        GameObject Prefab { get; }
    }
}
