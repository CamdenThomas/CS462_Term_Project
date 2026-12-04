namespace TroUble.Data {
    /// <summary>
    /// Payload of ShowDialogue: someone says something to you, and you pick a reply (or, with no options, just
    /// carry on). The answer comes back on DialogueChosen as the option's index (0 for "carry on").
    /// </summary>
    [System.Serializable]
    public struct DialogueInfo {
        public string Speaker;
        public string Line;
        public string[] Options;
    }
}
