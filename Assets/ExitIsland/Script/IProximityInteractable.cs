using UnityEngine;

namespace ExitIsland.Blockout
{
    public interface IProximityInteractable : IInteractable
    {
        float InteractionDistance { get; }
        bool CanInteractFrom(Vector3 position);
    }
}
