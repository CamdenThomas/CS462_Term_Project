namespace TroUble.Data {
    /// <summary>Payload of ShowCard: a full-screen card between parts of the day ("SCHOOL", "MONDAY IS OVER").</summary>
    [System.Serializable]
    public struct CardInfo {
        public string Title;
        public string Body;
        /// <summary>
        /// The morning card: the player wakes up behind it. It goes black only long enough to put them in bed, then
        /// clears to a dim overlay over the ceiling view, the alarm rings, and Use gets them up.
        /// </summary>
        public bool WakeUp;
    }
}
