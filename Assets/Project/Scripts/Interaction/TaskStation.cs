using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Interaction {
    /// <summary>
    /// Where a chore or homework happens: hold Use for the task's Duration and it is done (TaskCompleted).
    /// It only offers itself while the task is on today's list, not done yet, and open at this hour. Some tasks
    /// need an item first (the trash bag), which is used up. Beats other interactables on the same object.
    /// </summary>
    public class TaskStation : MonoBehaviour, IPriorityInteractable {
        [SerializeField] private TaskData task;
        [Tooltip( "Optional: something the player has to have in their hand, used up when the task is done." )]
        [SerializeField] private ItemData requiredItem;
        [SerializeField] private SfxCue doneSound;

        [Header( "Channels" )]
        [SerializeField] private TaskChannel taskCompleted;
        [SerializeField] private TaskListChannel taskListChanged;
        [SerializeField] private ClockChannel clockTicked;

        private bool onList;
        private bool done;
        private float hour;

        public TaskData Task => task;
        public string Prompt => task.DisplayName;
        public float HoldTime => task.Duration;
        public int Priority => 10;

        private void OnEnable() {
            taskListChanged.Subscribe( OnList );
            clockTicked.Subscribe( OnClock );
        }

        private void OnDisable() {
            taskListChanged.Unsubscribe( OnList );
            clockTicked.Unsubscribe( OnClock );
        }

        private void OnClock( ClockTime time ) { hour = time.Hour; }

        private void OnList( List<TaskStatus> list ) {
            onList = false;
            done = false;
            foreach ( TaskStatus status in list ) {
                if ( status.Task != task ) { continue; }
                onList = true;
                done = status.Done || status.Missed;
            }
        }

        public bool CanInteract( IInteractor who ) {
            if ( !onList || done || !task.IsOpenAt( hour ) ) { return false; }
            if ( requiredItem == null ) { return true; }
            return who.Items is IHands hands ? hands.Held == requiredItem : who.Items.Has( requiredItem );
        }

        public void Interact( IInteractor who ) {
            if ( !CanInteract( who ) ) { return; }
            if ( requiredItem != null ) { who.Items.Remove( requiredItem ); }
            done = true;
            if ( doneSound != null ) { doneSound.PlayAt( transform.position ); }
            taskCompleted.Raise( task );
        }
    }
}
