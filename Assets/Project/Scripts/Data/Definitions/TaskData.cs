using System.Collections.Generic;
using UnityEngine;

namespace TroUble.Data {
    /// <summary>
    /// One chore or homework assignment. It can be done from AvailableFromHour until DueHour; still undone at
    /// DueHour (or at bedtime), it is missed. Hours are 24-hour floats, like the DayPlan (18.5 = 6:30 PM).
    /// </summary>
    [CreateAssetMenu( menuName = "TroUble/Data/Task" )]
    public class TaskData : ScriptableObject {
        [field: SerializeField] public string Id { get; private set; }
        [field: Tooltip( "Shown on the prompt and the to-do note: \"Wash the dishes\"." )]
        [field: SerializeField] public string DisplayName { get; private set; }
        [field: SerializeField] public TaskKind Kind { get; private set; }
        [field: Tooltip( "Seconds the Use key is held to finish it." )]
        [field: SerializeField] public float Duration { get; private set; } = 3f;
        [field: SerializeField] public float AvailableFromHour { get; private set; } = 15.5f;
        [field: SerializeField] public float DueHour { get; private set; } = 21f;
        [field: SerializeField] public List<TraitDelta> Rewards { get; private set; } = new();
        [field: Tooltip( "Fun gained the first time it's done each day (a chore passes the time). Homework gives none." )]
        [field: SerializeField] public float FunIfDone { get; private set; } = 20f;
        [field: SerializeField] public float SuspicionIfMissed { get; private set; }
        [field: SerializeField] public int GradesPenaltyIfMissed { get; private set; }

        public bool IsOpenAt( float hour ) { return hour >= AvailableFromHour && hour < DueHour; }
    }
}
