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

        /// <summary>Shoulder width in metres: what has to fit through a vent.</summary>
        float BodyWidth { get; }

        /// <summary>Going in, spot is where the eyes go. Coming out, spot is where the feet go.</summary>
        void SetHidden( bool hidden, Transform spot );

        /// <summary>
        /// While hidden: turn at most yawHalf degrees either side of the way the spot faces, and look at most up and
        /// down degrees (peering out through a grate). Cleared on the way out.
        /// </summary>
        void LimitLook( float yawHalf, float up, float down );

        /// <summary>
        /// Lie on something (a bed). Eyes is where the eyes go and which way they look; getUp is where the feet
        /// land on the way up. While lying, the thing lain on is the only thing in reach. Moving gets you up.
        /// </summary>
        void LieDown( IInteractable on, Transform eyes, Transform getUp );
        void GetUp();
    }
}
