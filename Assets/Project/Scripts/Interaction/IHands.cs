using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// An item holder with a hand: one thing held where everyone can see it, the rest out of sight. New things go into
    /// the hand, and things are used on the world from the hand (the trash bag into the bin, the cookie into the stash).
    /// </summary>
    public interface IHands : IItemHolder {
        /// <summary>What's in the hand, or null.</summary>
        ItemData Held { get; }

        /// <summary>Called right after Add by a pickup: the world object the item came from, to show in the hand and to put down again.</summary>
        void Took( ItemPickup from );
    }
}
