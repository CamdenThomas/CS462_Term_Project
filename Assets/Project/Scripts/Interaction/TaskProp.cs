using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Interaction {
    /// <summary>
    /// Makes a chore visible: dirty dishes in the sink, homework on the table, a messy blanket, the trash bag.
    /// Shows its "while undone" objects while the task is on today's list and still to do (optionally only once it
    /// opens), and its "when done" objects once it is done. Only changes things when the task's state changes,
    /// so a pickup the player takes stays taken. Put it on a parent, not on the objects it switches.
    /// </summary>
    public class TaskProp : MonoBehaviour {
        [SerializeField] private TaskData task;
        [SerializeField] private GameObject[] whileUndone;
        [SerializeField] private GameObject[] whenDone;
        [Tooltip( "Wait for the task to open before showing the undone objects (the trash bag appears after dinner)." )]
        [SerializeField] private bool onlyOnceOpen;

        [Header( "Channels" )]
        [SerializeField] private TaskListChannel taskListChanged;
        [SerializeField] private ClockChannel clockTicked;

        private bool onList;
        private bool done;
        private float hour;
        private int shown = -1;     // -1 unknown, 0 nothing, 1 undone, 2 done

        private void OnEnable() {
            taskListChanged.Subscribe( OnList );
            clockTicked.Subscribe( OnClock );
        }

        private void OnDisable() {
            taskListChanged.Unsubscribe( OnList );
            clockTicked.Unsubscribe( OnClock );
        }

        private void OnClock( ClockTime time ) {
            hour = time.Hour;
            Refresh();
        }

        private void OnList( List<TaskStatus> list ) {
            onList = false;
            done = false;
            foreach ( TaskStatus status in list ) {
                if ( status.Task != task ) { continue; }
                onList = true;
                done = status.Done;
            }
            Refresh();
        }

        private void Refresh() {
            int state = 0;
            if ( onList && done ) { state = 2; }
            else if ( onList && ( !onlyOnceOpen || hour >= task.AvailableFromHour ) ) { state = 1; }
            if ( state == shown ) { return; }
            shown = state;
            foreach ( GameObject go in whileUndone ) { Show( go, state == 1 ); }
            foreach ( GameObject go in whenDone ) { Show( go, state == 2 ); }
        }

        private static void Show( GameObject go, bool on ) {
            if ( go == null ) { return; }
            ItemPickup pickup = go.GetComponent<ItemPickup>();
            if ( on && pickup != null ) { pickup.Restore(); return; }
            go.SetActive( on );
        }
    }
}
