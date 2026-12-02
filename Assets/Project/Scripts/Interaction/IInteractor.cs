using UnityEngine;

namespace TroUble.Interaction {
    /// <summary>
    /// What an interactable is allowed to know about whoever used it. Keeps Interaction independent of Player.
    /// </summary>
    public interface IInteractor {
        Transform Transform { get; }
        IItemHolder Items { get; }
        bool IsHidden { get; }
        bool IsLyingDown { get; }

        /// <summary>Going in, spot is where the eyes go. Coming out, spot is where the feet go.</summary>
        void SetHidden( bool hidden, Transform spot );

        /// <summary>
        /// Lie on something (a bed). Eyes is where the eyes go and which way they look; getUp is where the feet
        /// land on the way up. While lying, the thing lain on is the only thing in reach. Moving gets you up.
        /// </summary>
        void LieDown( IInteractable on, Transform eyes, Transform getUp );
        void GetUp();
    }
}
