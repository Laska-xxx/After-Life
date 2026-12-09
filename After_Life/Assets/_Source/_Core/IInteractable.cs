namespace Core
{
    public interface IInteractable
    {
        bool CanInteract { get; }
        string Prompt { get; }
        bool Interact();
    }
}
