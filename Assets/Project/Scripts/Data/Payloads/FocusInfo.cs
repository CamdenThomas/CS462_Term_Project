namespace TroUble.Data {
    /// <summary>
    /// Payload of FocusChanged ("Click: Open", "Hold C: Hide in vent"). AltPrompt is an optional second action
    /// shown under the first (hidden with a cookie: "Hold Click: Eat Cookie", then "C: Climb out").
    /// </summary>
    [System.Serializable]
    public struct FocusInfo {
        public bool HasFocus;
        public string Prompt;
        public float HoldTime;
        public PromptInput Input;
        public string AltPrompt;
        public PromptInput AltInput;
    }
}
