namespace TroUble.Data {
    /// <summary>Payload of FocusChanged ("Click: Open", "Hold C: Hide in vent").</summary>
    [System.Serializable]
    public struct FocusInfo {
        public bool HasFocus;
        public string Prompt;
        public float HoldTime;
        public PromptInput Input;
    }
}
