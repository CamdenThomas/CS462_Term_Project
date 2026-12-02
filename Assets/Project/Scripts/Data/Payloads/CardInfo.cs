namespace TroUble.Data {
    /// <summary>Payload of ShowCard: a full-screen card between parts of the day ("SCHOOL", "MONDAY IS OVER").</summary>
    [System.Serializable]
    public struct CardInfo {
        public string Title;
        public string Body;
    }
}
