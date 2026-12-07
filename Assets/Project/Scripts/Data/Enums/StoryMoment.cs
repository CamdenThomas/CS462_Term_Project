namespace TroUble.Data {
    /// <summary>Which card of the day a story beat appears on.</summary>
    public enum StoryMoment {
        /// <summary>The wake-up card. A choice runs once you're out of bed, before the clock starts.</summary>
        Morning,
        /// <summary>The school card. A choice runs once you're home, before the clock starts.</summary>
        School,
        /// <summary>The dinner card (only if you sit down for dinner). A choice runs right after it.</summary>
        Dinner,
        /// <summary>The end-of-day recap. Text only: choices here are ignored.</summary>
        Recap
    }
}
