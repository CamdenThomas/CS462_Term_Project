using UnityEngine;
using TroUble.Events;

namespace TroUble.Interaction {
    /// <summary>
    /// The front door, the edge of the world. It only does something when the day allows it: in the morning
    /// DayDirector opens it for school ("Go to school"), and using it raises LeftHouse. The rest of the time it
    /// is just a wall with a knob (sneaking out is a Late Teen thing).
    /// </summary>
    public class FrontDoor : MonoBehaviour, IInteractable {
        [SerializeField] private VoidEventChannel leftHouse;
        [SerializeField] private float holdTime = 0.5f;

        private string prompt = "Go to school";
        private bool open;

        public string Prompt => prompt;
        public float HoldTime => holdTime;

        public bool CanInteract( IInteractor who ) { return open; }

        public void Interact( IInteractor who ) {
            if ( !open ) { return; }
            open = false;
            leftHouse.Raise();
        }

        /// <summary>Let the player leave through this door, with this prompt. Closed, it ignores them.</summary>
        public void SetOpen( bool isOpen, string withPrompt = null ) {
            open = isOpen;
            if ( !string.IsNullOrEmpty( withPrompt ) ) { prompt = withPrompt; }
        }
    }
}
