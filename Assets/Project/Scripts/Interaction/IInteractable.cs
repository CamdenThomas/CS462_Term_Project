namespace TroUble.Interaction {
    /// <summary>
    /// Anything the player can use (click, by default). HoldTime 0 means instant; more than 0 means a timed hold.
    /// Hiding spots are not interactables: they use crouch instead (see IHideSpot).
    /// </summary>
    public interface IInteractable {
        string Prompt { get; }
        float HoldTime { get; }
        bool CanInteract( IInteractor who );
        void Interact( IInteractor who );
    }
}
