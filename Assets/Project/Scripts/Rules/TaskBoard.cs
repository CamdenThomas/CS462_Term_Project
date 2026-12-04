using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Rules {
    /// <summary>
    /// Today's to-do list. A new day (the clock's Day changes) starts a fresh list from the daily tasks.
    /// TaskCompleted ticks a task off; reaching its DueHour undone marks it missed (TaskMissed), and so does going
    /// to bed with it undone (EndDay). Every change goes out on TaskListChanged for the note and the stations.
    /// </summary>
    public class TaskBoard : MonoBehaviour {
        [Tooltip( "Every school day's chores and homework. Later this comes from the stage's StageData." )]
        [SerializeField] private List<TaskData> dailyTasks = new();

        [Header( "Channels" )]
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private TaskChannel taskCompleted;
        [SerializeField] private TaskChannel taskMissed;
        [SerializeField] private TaskListChannel taskListChanged;

        private readonly List<TaskStatus> tasks = new();
        private int day = int.MinValue;
        private float hour;

        public IReadOnlyList<TaskStatus> Statuses => tasks;

        private void OnEnable() {
            clockTicked.Subscribe( OnClock );
            taskCompleted.Subscribe( OnCompleted );
        }

        private void OnDisable() {
            clockTicked.Unsubscribe( OnClock );
            taskCompleted.Unsubscribe( OnCompleted );
        }

        private void OnClock( ClockTime time ) {
            if ( time.Day != day ) { NewDay( time.Day ); }
            hour = time.Hour;
            MissOverdue( false );
        }

        private void NewDay( int newDay ) {
            day = newDay;
            tasks.Clear();
            foreach ( TaskData task in dailyTasks ) {
                if ( task != null ) { tasks.Add( new TaskStatus { Task = task } ); }
            }
            Publish();
        }

        private void OnCompleted( TaskData task ) {
            for ( int i = 0; i < tasks.Count; i++ ) {
                if ( tasks[i].Task != task || tasks[i].Done || tasks[i].Missed ) { continue; }
                TaskStatus status = tasks[i];
                status.Done = true;
                tasks[i] = status;
                Publish();
                return;
            }
        }

        // Anything past due, or everything still open when the day ends.
        private void MissOverdue( bool endOfDay ) {
            bool changed = false;
            for ( int i = 0; i < tasks.Count; i++ ) {
                TaskStatus status = tasks[i];
                if ( status.Done || status.Missed ) { continue; }
                if ( !endOfDay && hour < status.Task.DueHour ) { continue; }
                status.Missed = true;
                tasks[i] = status;
                changed = true;
                taskMissed.Raise( status.Task );
            }
            if ( changed ) { Publish(); }
        }

        /// <summary>Bedtime: whatever is still undone is missed.</summary>
        public void EndDay() { MissOverdue( true ); }

        /// <summary>One more chore for today (a consequence of getting caught).</summary>
        public void AddExtraChore( TaskData task ) {
            if ( task == null ) { return; }
            tasks.Add( new TaskStatus { Task = task } );
            Publish();
        }

        private void Publish() { taskListChanged.Raise( new List<TaskStatus>( tasks ) ); }
    }
}
