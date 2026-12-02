namespace TroUble.Interaction {
    /// <summary>
    /// Somewhere the player can tuck into by crouching while looking at it: a vent, a box, under a bed.
    /// Kept apart from IInteractable so a click never hides you and a crouch never opens a door.
    /// </summary>
    public interface IHideSpot {
        string HidePrompt { get; }
        string ExitPrompt { get; }

        /// <summary>How long crouch has to be held to get in. 0 = straight in.</summary>
        float SqueezeTime { get; }

        bool CanHide( IInteractor who );
        void Enter( IInteractor who );
        void Exit();
    }
}
