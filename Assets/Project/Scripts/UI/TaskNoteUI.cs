using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.UI {
    /// <summary>
    /// Writes today's tasks onto the HUD's sticky note: "Homework (by 6:00)", "Wash the dishes (after 6:00)",
    /// struck through when done, red when missed. The HUD lives in the GameUI scene, which loads a moment after
    /// the House, so this keeps the latest list and hands it over once the HUD shows up.
    /// </summary>
    public class TaskNoteUI : MonoBehaviour {
        [SerializeField] private TaskListChannel taskListChanged;
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private string missedColor = "#DA251D";

        private List<TaskStatus> latest = new();
        private float hour;
        private bool dirty;
        private HUD shownOn;

        private void OnEnable() {
            taskListChanged.Subscribe( OnList );
            clockTicked.Subscribe( OnClock );
        }

        private void OnDisable() {
            taskListChanged.Unsubscribe( OnList );
            clockTicked.Unsubscribe( OnClock );
        }

        private void OnList( List<TaskStatus> list ) {
            latest = list;
            dirty = true;
        }

        // "after" turns into "by" when a task opens, so the note follows the clock too.
        private void OnClock( ClockTime time ) {
            bool crossed = false;
            foreach ( TaskStatus s in latest ) {
                if ( hour < s.Task.AvailableFromHour && time.Hour >= s.Task.AvailableFromHour ) { crossed = true; }
            }
            hour = time.Hour;
            if ( crossed ) { dirty = true; }
        }

        private void Update() {
            HUD hud = HUD.Instance;
            if ( hud == null || ( hud == shownOn && !dirty ) ) { return; }
            string[] lines = new string[latest.Count];
            bool[] done = new bool[latest.Count];
            for ( int i = 0; i < latest.Count; i++ ) {
                TaskStatus s = latest[i];
                done[i] = s.Done;
                lines[i] = Line( s );
            }
            hud.SetTasks( lines, done );
            shownOn = hud;
            dirty = false;
        }

        private string Line( TaskStatus s ) {
            TaskData task = s.Task;
            if ( s.Done ) { return task.DisplayName; }
            if ( s.Missed ) { return $"<color={missedColor}>{task.DisplayName} (missed)</color>"; }
            if ( hour < task.AvailableFromHour ) { return $"{task.DisplayName} (after {ClockTime.FormatShort( task.AvailableFromHour )})"; }
            return $"{task.DisplayName} (by {ClockTime.FormatShort( task.DueHour )})";
        }
    }
}
