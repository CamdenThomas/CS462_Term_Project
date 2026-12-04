namespace TroUble.Data {
    /// <summary>
    /// One line of a parent's schedule: from this hour, go to this waypoint and do this. The entry stays in effect
    /// until the next one starts. Hours past midnight keep counting up (24.5 = 12:30 AM).
    /// </summary>
    [System.Serializable]
    public struct ScheduleEntry {
        public float StartHour;
        [UnityEngine.Tooltip( "The Waypoint's id in the scene. For Patrol, a comma-separated list of stops." )]
        public string WaypointId;
        public ParentActivity Activity;
        [UnityEngine.Tooltip( "On arrival, flip the waypoint's room light (if it has one)." )]
        public LightChange Light;
        [UnityEngine.Tooltip( "Say a line from the BarkSet on arrival." )]
        public bool Speak;
        public BarkTrigger Bark;
        [UnityEngine.Tooltip( "Optional. Played where the parent is when the entry starts (keys at the front door)." )]
        public SfxCue Sound;
    }
}
