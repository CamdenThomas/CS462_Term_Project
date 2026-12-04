namespace TroUble.Data {
    /// <summary>
    /// Payload of MetersChanged, so the UI never needs a reference to PlayerStats. All 0 to 100.
    /// Hunger, Energy and Fun are full = good (Fun is the HUD's Boredom bar); Suspicion full = grounded.
    /// </summary>
    [System.Serializable]
    public struct MeterSnapshot {
        public float Hunger;
        public float Energy;
        public float Fun;
        public float Suspicion;
    }
}
