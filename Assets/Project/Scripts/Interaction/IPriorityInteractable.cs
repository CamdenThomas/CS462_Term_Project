namespace TroUble.Interaction {
    /// <summary>
    /// For an interactable that shares an object with another one (a chore on the bed, the trash on the front
    /// door): of the ones that can be used right now, the highest Priority wins. Plain interactables count as 0.
    /// </summary>
    public interface IPriorityInteractable : IInteractable {
        int Priority { get; }
    }
}
