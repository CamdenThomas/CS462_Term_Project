using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// A secret spot for contraband (the shoebox in your room, a vent that holds one thing). Click with contraband in
    /// your hand to stash it, so a parent who sees you sees nothing; click with an empty hand to take it back out.
    /// What is in here stays from day to day. Later, a parent's room check can find it.
    /// </summary>
    public class Stash : MonoBehaviour, IInteractable, IItemHolder {
        [SerializeField] private int capacity = 3;
        [Tooltip( "Optional: shown while anything is in here." )]
        [SerializeField] private GameObject whileFull;
        [SerializeField] private SfxCue stashSound;
        [Tooltip( "Only small things fit (a vent): anything bigger gets the Too Big prompt." )]
        [SerializeField] private bool smallOnly = false;
        [Tooltip( "{0} is the item: \"Stash {0}\", \"Hide {0} in the vent\"." )]
        [SerializeField] private string stashPrompt = "Stash {0}";
        [SerializeField] private string tooBigPrompt = "Too big to fit";
        [SerializeField] private List<ItemData> items = new();

        private IInteractor lastAsked;

        public IReadOnlyList<ItemData> Items => items;

        public string Prompt {
            get {
                ItemData toStash = ContrabandOn( lastAsked );
                if ( toStash != null ) { return TooBig( toStash ) ? tooBigPrompt : string.Format( stashPrompt, toStash.DisplayName ); }
                return items.Count > 0 ? $"Take {items[^1].DisplayName}" : "";
            }
        }

        public float HoldTime => 0f;

        private void Awake() { RefreshProp(); }

        public bool CanInteract( IInteractor who ) {
            lastAsked = who;
            if ( ContrabandOn( who ) != null ) { return items.Count < capacity; }   // too big still shows, to say so
            return items.Count > 0 && !HandFull( who );
        }

        public void Interact( IInteractor who ) {
            ItemData toStash = ContrabandOn( who );
            if ( toStash != null ) {
                if ( TooBig( toStash ) || items.Count >= capacity || !who.Items.Remove( toStash ) ) { return; }
                Add( toStash );
            } else if ( items.Count > 0 ) {
                ItemData item = items[^1];
                if ( !who.Items.Add( item ) ) { return; }
                Remove( item );
            }
            if ( stashSound != null ) { stashSound.PlayAt( transform.position ); }
        }

        public bool Add( ItemData item ) {
            if ( item == null || items.Count >= capacity ) { return false; }
            items.Add( item );
            RefreshProp();
            return true;
        }

        public bool Remove( ItemData item ) {
            if ( !items.Remove( item ) ) { return false; }
            RefreshProp();
            return true;
        }

        public bool Has( ItemData item ) { return items.Contains( item ); }

        private bool TooBig( ItemData item ) => smallOnly && !item.Small;

        // The contraband in the player's hand (what's in their pockets stays there).
        private static ItemData ContrabandOn( IInteractor who ) {
            if ( who == null ) { return null; }
            if ( who.Items is IHands hands ) { return hands.Held != null && hands.Held.IsContraband ? hands.Held : null; }
            foreach ( ItemData item in who.Items.Items ) {
                if ( item.IsContraband ) { return item; }
            }
            return null;
        }

        private static bool HandFull( IInteractor who ) => who != null && who.Items is IHands hands && hands.Held != null;

        private void RefreshProp() {
            if ( whileFull != null ) { whileFull.SetActive( items.Count > 0 ); }
        }
    }
}
