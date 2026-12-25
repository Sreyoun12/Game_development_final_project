namespace ExitIsland.Blockout
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        void Interact();
    }
}
