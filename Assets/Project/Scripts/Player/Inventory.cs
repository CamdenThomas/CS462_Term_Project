using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;

namespace TroUble.Player {
    /// <summary>
    /// What the player is carrying: one thing in the hand, where anyone can see it, and a couple of small things in the
    /// pockets, where nobody can. Picking something up needs an empty hand. Pocketing a cookie can leave chocolate on
    /// your pants, and that stays until the pants are washed. Raises HandsChanged (and InventoryChanged, the plain
    /// list of everything carried) on every change.
    /// </summary>
    public class Inventory : MonoBehaviour, IHands {
        [SerializeField] private int pocketSlots = 2;
        [Tooltip( "Chance that pocketing something that smears (the cookie) leaves chocolate on your pants." )]
        [SerializeField, Range( 0f, 1f )] private float smearChance = 0.35f;
        [SerializeField] private InventoryChannel inventoryChanged;
        [SerializeField] private HandsChannel handsChanged;

        private ItemData held;
        private ItemPickup heldSource;
        private readonly List<ItemData> pockets = new();
        private readonly List<ItemPickup> pocketSources = new();
        private readonly List<ItemData> all = new();

        /// <summary>Everything carried, hand first.</summary>
        public IReadOnlyList<ItemData> Items => all;
        public ItemData Held => held;
        /// <summary>The world object the held item came from, if any (what the hand shows, what Drop puts down).</summary>
        public ItemPickup HeldSource => heldSource;
        public IReadOnlyList<ItemData> Pockets => pockets;
        public int PocketSlots => pocketSlots;
        public bool PocketsFull => pockets.Count >= pocketSlots;
        /// <summary>Chocolate on your pants: evidence, until they're washed.</summary>
        public bool Stained { get; private set; }

        /// <summary>For tests: rig the next pocketing's smear roll (true = smear, false = clean, null = chance).</summary>
        public bool? ForceSmear { get; set; }

        private void Start() { Publish( null ); }

        // ---- IItemHolder ----

        /// <summary>Into the hand. False if the hand is already full.</summary>
        public bool Add( ItemData item ) {
            if ( item == null || held != null ) { return false; }
            held = item;
            heldSource = null;
            Publish( null );
            return true;
        }

        public void Took( ItemPickup from ) {
            if ( from == null || from.Item != held ) { return; }
            heldSource = from;
            Publish( null );
        }

        /// <summary>Out of the hand if it's there, else out of a pocket.</summary>
        public bool Remove( ItemData item ) {
            if ( item == null ) { return false; }
            if ( held == item ) {
                held = null;
                heldSource = null;
                Publish( null );
                return true;
            }
            int i = pockets.LastIndexOf( item );
            if ( i < 0 ) { return false; }
            pockets.RemoveAt( i );
            pocketSources.RemoveAt( i );
            Publish( null );
            return true;
        }

        /// <summary>
        /// Handed something (a present under your pillow): into a pocket if there's room, else into an empty hand.
        /// From is the world object it stands for (what the hand shows, what Drop puts down). False if both are full.
        /// </summary>
        public bool Receive( ItemData item, ItemPickup from ) {
            if ( item == null ) { return false; }
            if ( !PocketsFull ) {
                pockets.Add( item );
                pocketSources.Add( from );
                Publish( $"{item.DisplayName} in your pocket" );
                return true;
            }
            if ( held != null ) { return false; }
            held = item;
            heldSource = from;
            Publish( null );
            return true;
        }

        public bool Has( ItemData item ) { return item != null && ( held == item || pockets.Contains( item ) ); }

        // ---- Hand and pockets ----

        /// <summary>The contraband a parent can see: whatever's in your hand, if it's not allowed.</summary>
        public ItemData VisibleContraband() { return held != null && held.IsContraband ? held : null; }

        /// <summary>Why the held item can't go in a pocket right now, or null if it can.</summary>
        public string WhyCantPocket() {
            if ( held == null ) { return "Nothing in your hand"; }
            if ( !held.Small ) { return $"The {held.DisplayName.ToLower()} won't fit in a pocket"; }
            if ( PocketsFull ) { return "Your pockets are full"; }
            return null;
        }

        /// <summary>Hand to pocket. A cookie may leave chocolate on your pants. False (with a note) if it can't.</summary>
        public bool Pocket() {
            string why = WhyCantPocket();
            if ( why != null ) { Publish( why ); return false; }
            ItemData item = held;
            pockets.Add( item );
            pocketSources.Add( heldSource );
            held = null;
            heldSource = null;
            string note = null;
            bool smear = item.Smears && ( ForceSmear ?? Random.value < smearChance );
            ForceSmear = null;
            if ( smear && !Stained ) {
                Stained = true;
                note = "Chocolate smeared on your pants";
            }
            Publish( note );
            return true;
        }

        /// <summary>The last thing pocketed back into an empty hand.</summary>
        public bool TakeFromPocket() {
            if ( held != null || pockets.Count == 0 ) { return false; }
            int i = pockets.Count - 1;
            held = pockets[i];
            heldSource = pocketSources[i];
            pockets.RemoveAt( i );
            pocketSources.RemoveAt( i );
            Publish( null );
            return true;
        }

        /// <summary>Empty the hand for dropping: the item and the world object to put down (found if unknown).</summary>
        public ItemData TakeOutOfHand( out ItemPickup source ) {
            ItemData item = held;
            source = heldSource != null ? heldSource : ItemPickup.FindFor( item, onlyPutAway: true );
            held = null;
            heldSource = null;
            Publish( null );
            return item;
        }

        /// <summary>Washed pants (a later chore).</summary>
        public void Wash() {
            if ( !Stained ) { return; }
            Stained = false;
            Publish( null );
        }

        /// <summary>Show a short message with the hands (e.g. "Nothing to drop").</summary>
        public void Say( string note ) { Publish( note ); }

        private void Publish( string note ) {
            all.Clear();
            if ( held != null ) { all.Add( held ); }
            all.AddRange( pockets );
            if ( inventoryChanged != null ) { inventoryChanged.Raise( new List<ItemData>( all ) ); }
            if ( handsChanged != null ) {
                handsChanged.Raise( new HandsInfo {
                    Held = held, Pockets = new List<ItemData>( pockets ), PocketSlots = pocketSlots, Stained = Stained, Note = note
                } );
            }
        }
    }
}
