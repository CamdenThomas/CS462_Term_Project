using UnityEngine;
using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// An item lying in the world. Taking it puts the item in your hand and hides this object; the hand shows a copy.
    /// Dropping it puts this object down where you are. Restore sends it home (back in the jar, back in the can, or
    /// into its home stash: the brother's candy goes back in his vent). You can only take it with an empty hand.
    /// </summary>
    public class ItemPickup : MonoBehaviour, IInteractable {
        [SerializeField] private ItemData item;
        [SerializeField] private SfxCue pickupSound;    // optional
        [Tooltip( "Optional: where this lives when restored (the brother's vent), instead of lying at its first pose." )]
        [SerializeField] private Stash homeStash;
        [Tooltip( "Only the story hands this one out (a StoryGift): never picked as the stand-in for another copy of the item." )]
        [SerializeField] private bool storyOnly;

        private bool collected;
        private IInteractor lastAsked;
        private bool homeKnown;
        private Transform homeParent;
        private Vector3 homePosition;
        private Quaternion homeRotation;

        public ItemData Item => item;
        public float HoldTime => 0f;
        public bool Collected => collected;

        public string Prompt => HandFull( lastAsked ) ? "Hands full" : $"Take {item.DisplayName}";

        private void Awake() { RememberHome(); }

        private void RememberHome() {
            if ( homeKnown ) { return; }
            homeKnown = true;
            homeParent = transform.parent;
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
        }

        private static bool HandFull( IInteractor who ) => who != null && who.Items is IHands hands && hands.Held != null;

        public bool CanInteract( IInteractor who ) {
            lastAsked = who;
            return !collected;
        }

        public void Interact( IInteractor who ) {
            // Add returns false when the hand is full, and then the item stays where it is.
            if ( collected || !who.Items.Add( item ) ) { return; }
            RememberHome();
            collected = true;
            if ( pickupSound != null ) { pickupSound.PlayAt( transform.position ); }
            if ( who.Items is IHands hands ) { hands.Took( this ); }
            gameObject.SetActive( false );
        }

        /// <summary>Put the item back where it was found (a parent took it off you, the jar is refilled).</summary>
        public void Restore() {
            RememberHome();
            collected = false;
            if ( homeStash != null ) {
                // It lives in a stash: put away, the stash holds it, and this object waits hidden for someone to drop it.
                gameObject.SetActive( false );
                if ( !homeStash.Has( item ) ) { homeStash.Add( item ); }
                return;
            }
            transform.SetParent( homeParent, false );
            transform.SetLocalPositionAndRotation( homePosition, homeRotation );
            gameObject.SetActive( true );
        }

        /// <summary>Put it down here, lying in the world again where anyone can see it.</summary>
        public void DropAt( Vector3 position, Quaternion rotation ) {
            RememberHome();
            collected = false;
            transform.SetParent( null, true );
            transform.SetPositionAndRotation( position, rotation );
            gameObject.SetActive( true );
        }

        /// <summary>A pickup for this item: one that's put away (taken, eaten) if there is one, else any.</summary>
        public static ItemPickup FindFor( ItemData item, bool onlyPutAway = false ) {
            if ( item == null ) { return null; }
            ItemPickup any = null;
            foreach ( ItemPickup p in FindObjectsByType<ItemPickup>( FindObjectsInactive.Include, FindObjectsSortMode.None ) ) {
                if ( p.item != item || p.storyOnly ) { continue; }
                if ( !p.gameObject.activeSelf ) { return p; }
                any ??= p;
            }
            return onlyPutAway ? null : any;
        }
    }
}
