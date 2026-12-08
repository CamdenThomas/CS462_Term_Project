using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Rules {
    /// <summary>
    /// Today's to-do list. A new day (the clock's Day changes) starts a fresh list from the daily tasks.
    /// TaskCompleted ticks a task off, TaskUndone puts it back (lying down in a made bed) while it is still open;
    /// reaching its DueHour undone marks it missed (TaskMissed), and so does going to bed with it undone (EndDay).
    /// Every change goes out on TaskListChanged for the note and the stations.
    /// </summary>
    public class TaskBoard : MonoBehaviour {
        [Tooltip( "Every school day's chores and homework. Later this comes from the stage's StageData." )]
        [SerializeField] private List<TaskData> dailyTasks = new();

        [Header( "Channels" )]
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private TaskChannel taskCompleted;
        [SerializeField] private TaskChannel taskUndone;
        [SerializeField] private TaskChannel taskMissed;
        [SerializeField] private TaskListChannel taskListChanged;

        private readonly List<TaskStatus> tasks = new();
        private readonly List<TaskData> tomorrow = new();   // extra chores that came too late for today
        private int day = int.MinValue;
        private float hour;

        public IReadOnlyList<TaskStatus> Statuses => tasks;

        private void OnEnable() {
            clockTicked.Subscribe( OnClock );
            taskCompleted.Subscribe( OnCompleted );
            taskUndone.Subscribe( OnUndone );
        }

        private void OnDisable() {
            clockTicked.Unsubscribe( OnClock );
            taskCompleted.Unsubscribe( OnCompleted );
            taskUndone.Unsubscribe( OnUndone );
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
            foreach ( TaskData task in tomorrow ) {
                if ( IndexOf( task ) < 0 ) { tasks.Add( new TaskStatus { Task = task } ); }
            }
            tomorrow.Clear();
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

        // Undoing only counts while there is still time to redo it; after that, done is done.
        private void OnUndone( TaskData task ) {
            int i = IndexOf( task );
            if ( i < 0 || !tasks[i].Done || hour >= task.DueHour ) { return; }
            TaskStatus status = tasks[i];
            status.Done = false;
            tasks[i] = status;
            Publish();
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

        /// <summary>
        /// One more chore (a consequence of getting caught). It goes on today's list if there is still time to do it
        /// and it is not on the list already; otherwise it waits for tomorrow's. Returns true if it is for today.
        /// </summary>
        public bool AddExtraChore( TaskData task ) {
            if ( task == null ) { return false; }
            if ( IndexOf( task ) >= 0 || hour >= task.DueHour ) {
                if ( !tomorrow.Contains( task ) ) { tomorrow.Add( task ); }
                return false;
            }
            tasks.Add( new TaskStatus { Task = task } );
            Publish();
            return true;
        }

        /// <summary>Extra chores waiting for tomorrow's list (for the save slot).</summary>
        public IReadOnlyList<TaskData> Tomorrow => tomorrow;

        /// <summary>A chore on the next day's list (loading a save).</summary>
        public void AddForTomorrow( TaskData task ) {
            if ( task != null && !tomorrow.Contains( task ) ) { tomorrow.Add( task ); }
        }

        private int IndexOf( TaskData task ) {
            for ( int i = 0; i < tasks.Count; i++ ) {
                if ( tasks[i].Task == task ) { return i; }
            }
            return -1;
        }

        private void Publish() { taskListChanged.Raise( new List<TaskStatus>( tasks ) ); }
    }
}
