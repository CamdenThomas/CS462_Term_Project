using System.Collections.Generic;
using UnityEngine;

namespace TroUble.Data {
    /// <summary>
    /// The story of one week, told in beats on the day's cards (morning, school, dinner, recap). A beat shows once,
    /// on its day, if its conditions pass: a StoryCheck on how the day went, life traits, and story flags that
    /// earlier beats and choices set. A beat can also ask a question (the dialogue box) whose answer sets a flag
    /// and moves traits, so later beats can branch on it. Write the story here without touching code.
    /// </summary>
    [CreateAssetMenu( menuName = "TroUble/Data/Story Week" )]
    public class StoryWeek : ScriptableObject {
        [field: SerializeField] public List<StoryBeat> Beats { get; private set; } = new();
    }

    [System.Serializable]
    public class StoryBeat {
        [Tooltip( "For your own notes and for the shown-once check. Keep it unique." )]
        public string Id;
        [Tooltip( "0 = the first day of the week (Monday)." )]
        public int Day;
        public StoryMoment Moment;
        [TextArea( 2, 6 )] public string Text;

        [Header( "Only if" )]
        public StoryCheck Check;
        [Tooltip( "Every one of these must hold." )]
        public List<TraitCondition> NeedsTraits = new();
        [Tooltip( "Every one of these flags must be set." )]
        public List<string> RequiresFlags = new();
        [Tooltip( "Any one of these flags being set skips the beat." )]
        public List<string> BlockedByFlags = new();

        [Header( "When shown" )]
        [Tooltip( "Set when the beat is shown (leave empty for none)." )]
        public string SetsFlag;
        public List<TraitDelta> TraitChanges = new();
        [Tooltip( "This beat sets the scene itself (says what's for dinner, or the mood at the table), so the card " +
                  "leaves out its random line (DayPlan's School/Dinner Flavor) that could contradict it." )]
        public bool ReplacesFlavor;

        [Header( "Question (optional; not on the recap)" )]
        public StoryChoice Choice = new();

        public bool HasChoice => Choice != null && Choice.Options != null && Choice.Options.Count > 0;
    }

    [System.Serializable]
    public class StoryChoice {
        public string Speaker;
        [TextArea( 2, 4 )] public string Line;
        public List<StoryOption> Options = new();
    }

    [System.Serializable]
    public class StoryOption {
        [Tooltip( "What you say (the reply list)." )]
        public string Text;
        [Tooltip( "What they say back. Empty = no reply box." )]
        [TextArea( 2, 4 )] public string Reply;
        public string SetsFlag;
        [Tooltip( "A second flag, for when two answers should share one (\"he's going out\" either way)." )]
        public string AlsoSetsFlag;
        public List<TraitDelta> TraitChanges = new();
        [Tooltip( "Suspicion added on the spot (a lie Mom half believes)." )]
        public float Suspicion;
    }
}
