namespace TroUble.Data {
    /// <summary>What a parent does at a schedule entry's waypoint. New values go at the END.</summary>
    public enum ParentActivity {
        /// <summary>Walk there and stand, facing the way the waypoint faces.</summary>
        Stand,
        /// <summary>Walk there and sit down (couch, dining chair). The waypoint is where the hips go.</summary>
        Sit,
        /// <summary>Walk a loop: the entry's WaypointId is a comma-separated list of stops.</summary>
        Patrol,
        /// <summary>Walk to the bed and go to sleep: the body disappears under the duvet, the eyes switch off.</summary>
        Sleep,
        /// <summary>Walk out (to work): gone from the house until the next entry.</summary>
        Away,
        /// <summary>Walk to the foot of the stairs and call up that it is bedtime.</summary>
        BedtimeCall,
        /// <summary>Walk to your door, look in, and react to where you are: in bed, up, or gone.</summary>
        RoomCheck,
        /// <summary>
        /// Sit (like Sit) and nod off after a while: eyes shut (can't see you), snoring. A noise close by wakes them
        /// with a start; left alone, they drop off again. Already sitting at that seat, they just stay put.
        /// </summary>
        Doze
    }
}
