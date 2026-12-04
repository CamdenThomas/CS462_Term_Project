using System.Collections.Generic;

namespace TroUble.Data {
    /// <summary>
    /// Payload of HandsChanged: what's in the player's hand (everyone can see it), what's in their pockets (nobody can),
    /// and whether there's chocolate on their pants. Note is a short one-off message ("Too big for a pocket").
    /// </summary>
    public struct HandsInfo {
        public ItemData Held;
        public List<ItemData> Pockets;
        public int PocketSlots;
        public bool Stained;
        public string Note;
    }
}
