namespace TroUble.Interaction {
    /// <summary>
    /// Optional, for a hold-to-use interactable that wants to show it's happening while the ring fills (the TV comes
    /// on, the game beeps), not only when it's done. Stopped is called once, finished or let go early.
    /// </summary>
    public interface IHoldFeedback {
        void HoldStarted( IInteractor who );
        void HoldStopped( IInteractor who, bool finished );
    }
}
