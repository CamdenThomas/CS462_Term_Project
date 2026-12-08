using UnityEngine;
using TroUble.Interaction;
using TroUble.Player;

namespace TroUble.Core {
    /// <summary>
    /// Something a story beat leaves for you (the candy bar under your pillow, the half-eaten one on your desk).
    /// Sits on an ItemPickup that starts switched off, placed where the thing should be. When the beat with this Id
    /// shows, the DayDirector gives it behind that card: into your pocket (or your hand) if IntoPocket, otherwise it
    /// appears where it's placed, to be picked up. If your pockets and hand are full, it's left where it's placed.
    /// The morning restock leaves these alone: a present isn't put back every day.
    /// </summary>
    [RequireComponent( typeof( ItemPickup ) )]
    public class StoryGift : MonoBehaviour {
        [Tooltip( "The StoryBeat Id that gives this (thu_candy)." )]
        [SerializeField] private string beat;
        [Tooltip( "On: straight into your pocket (it was under your pillow). Off: it appears where it's placed." )]
        [SerializeField] private bool intoPocket;

        public string Beat => beat;
        public bool Given { get; private set; }

        public void Give( Inventory pockets ) {
            if ( Given ) { return; }
            Given = true;
            ItemPickup pickup = GetComponent<ItemPickup>();
            if ( intoPocket && pockets != null && pockets.Receive( pickup.Item, pickup ) ) { return; }
            pickup.DropAt( transform.position, transform.rotation );
        }
    }
}
