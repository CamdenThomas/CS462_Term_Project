using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;
using TroUble.Interaction;
using TroUble.Player;
using TroUble.Rules;

namespace TroUble.Core {
    /// <summary>
    /// Runs the school day, start to end:
    /// wake up in bed → leave by the front door before the bus goes → school (a card) → home after school →
    /// evening and night in the house → lie down and sleep (or pass out at 2 AM) → the day's recap → next morning.
    /// Owns the GameClock and the cards between parts of the day. Getting caught sends you to your room.
    /// Tasks, meters and parent schedules plug in later; this only runs the shape of the day.
    /// </summary>
    public class DayDirector : MonoBehaviour {
        /// <summary>What happened today, for the school card and the recap.</summary>
        public class DayLog {
            public int Day;
            public bool MissedBus;
            public float SleepHour = -1f;
            public bool PassedOut;
            public bool AsleepInRoom = true;
            public int TimesCaught;
            public List<string> TasksDone = new();
            public List<string> TasksMissed = new();
            public bool HadHomework;
            public bool HomeworkDone;
        }

        [SerializeField] private DayPlan plan;
        [SerializeField] private GameClock clock;
        [SerializeField] private PlayerAnchor player;
        [SerializeField] private TaskBoard taskBoard;
        [SerializeField] private InputReader input;

        [Header( "Places" )]
        [SerializeField] private Bed bed;
        [SerializeField] private FrontDoor frontDoor;
        [Tooltip( "Just inside the front door, facing in: where you are when you get home." )]
        [SerializeField] private Transform homeSpawn;
        [Tooltip( "Your bedroom, for \"where did you fall asleep\" and \"go to your room\"." )]
        [SerializeField] private Bounds yourRoom = new( new Vector3( 2.25f, 4.2f, 7.5f ), new Vector3( 4.5f, 2.8f, 5f ) );

        [Header( "Channels" )]
        [SerializeField] private CardChannel showCard;
        [SerializeField] private VoidEventChannel cardClosed;
        [SerializeField] private VoidEventChannel sleepRequested;
        [SerializeField] private VoidEventChannel leftHouse;
        [SerializeField] private CatchChannel playerCaught;

        [Header( "Start" )]
        [SerializeField] private int startDay = 0;
        [Tooltip( "Seconds a card takes to go black before the world is moved behind it." )]
        [SerializeField] private float cardFade = 0.4f;

        private PlayerController body;
        private PlayerInteractor hands;
        private Inventory pockets;

        private DayLog today;
        private DayLog yesterday;
        private bool cardOpen;
        private bool wantsSleep;
        private bool leftForSchool;
        private bool handlingCatch;

        public DayLog Today => today;

        private void OnEnable() {
            cardClosed.Subscribe( OnCardClosed );
            sleepRequested.Subscribe( OnSleepRequested );
            leftHouse.Subscribe( OnLeftHouse );
            playerCaught.Subscribe( OnCaught );
            input.RestartPressed += Restart;
        }

        private void OnDisable() {
            cardClosed.Unsubscribe( OnCardClosed );
            sleepRequested.Unsubscribe( OnSleepRequested );
            leftHouse.Unsubscribe( OnLeftHouse );
            playerCaught.Unsubscribe( OnCaught );
            input.RestartPressed -= Restart;
            Time.timeScale = 1f;
        }

        private IEnumerator Start() {
            // The player registers itself on enable. Keep our own references: the anchor empties while the game
            // is frozen behind a card, which is exactly when the player gets moved around.
            while ( !player.IsSet ) { yield return null; }
            body = player.Controller;
            hands = player.Interactor;
            pockets = player.Inventory;

            int day = startDay;
            while ( true ) {
                yield return RunDay( day );
                day++;
            }
        }

        private IEnumerator RunDay( int day ) {
            yesterday = today;
            today = new DayLog { Day = day };
            wantsSleep = false;
            leftForSchool = false;

            // ---- Morning: wake up in bed ----
            clock.Stop();
            clock.Set( day, plan.WakeHour );
            yield return Card( plan.DayName( day ).ToUpper(), MorningText(), () => {
                hands.StandUp();
                ClearOvernightItems();
                bed.PutIn( hands );
            } );
            clock.Run();

            // The front door opens for school at 7:00. Miss the bus and Mom drives you.
            while ( !leftForSchool && clock.Hour < plan.MissBusHour ) {
                frontDoor.SetOpen( clock.Hour >= plan.SchoolDoorOpensHour, "Go to school" );
                yield return null;
            }
            frontDoor.SetOpen( false );
            today.MissedBus = !leftForSchool;
            clock.Stop();

            // ---- School (off screen), then home ----
            yield return Card( "SCHOOL", SchoolText(), () => {
                hands.StandUp();
                body.PlaceAt( homeSpawn );
                clock.Set( day, plan.HomeHour );
            } );
            clock.Run();

            // ---- After school, evening, night: until you sleep or pass out ----
            while ( !wantsSleep && clock.Hour < plan.PassOutHour ) { yield return null; }
            clock.Stop();
            today.SleepHour = clock.Hour;
            today.PassedOut = !wantsSleep;
            LogTasks();
            today.AsleepInRoom = yourRoom.Contains( body.transform.position );

            // ---- Recap ----
            yield return Card( $"{plan.DayName( day ).ToUpper()} IS OVER", RecapText( day ), null );
        }

        // Shows a card, waits until it has gone black, does the behind-the-scenes work, then waits for the player.
        private IEnumerator Card( string title, string body, System.Action whileBlack ) {
            cardOpen = true;
            showCard.Raise( new CardInfo { Title = title, Body = body } );
            yield return new WaitForSecondsRealtime( cardFade );
            whileBlack?.Invoke();
            while ( cardOpen ) { yield return null; }
        }

        private void OnCardClosed() { cardOpen = false; }
        private void OnSleepRequested() { wantsSleep = true; }
        private void OnLeftHouse() { leftForSchool = true; }

        // ---- Getting caught (for now: sent to your room, contraband goes back) ----

        private void OnCaught( CatchReport report ) {
            if ( handlingCatch || today == null || cardOpen ) { return; }
            StartCoroutine( Caught() );
        }

        private IEnumerator Caught() {
            handlingCatch = true;
            today.TimesCaught++;
            List<string> taken = new();
            foreach ( ItemData item in pockets.Items ) {
                if ( item.IsContraband ) { taken.Add( item.DisplayName.ToLower() ); }
            }
            string text = taken.Count > 0
                ? $"Mom takes the {string.Join( " and the ", taken )} back and sends you to your room."
                : "Mom sends you to your room.";
            yield return Card( "CAUGHT", text, () => {
                Confiscate();
                hands.StandUp();
                body.PlaceAt( bed.GetUpPoint );
            } );
            handlingCatch = false;
        }

        // Every contraband item goes back where it came from.
        private void Confiscate() {
            List<ItemData> carried = new( pockets.Items );
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>( FindObjectsInactive.Include, FindObjectsSortMode.None );
            foreach ( ItemData item in carried ) {
                if ( !item.IsContraband ) { continue; }
                pockets.Remove( item );
                foreach ( ItemPickup pickup in pickups ) {
                    if ( pickup.Item == item && !pickup.gameObject.activeSelf ) { pickup.Restore(); break; }
                }
            }
        }

        // Bedtime: anything undone is missed. Write down how the day went for the recap and tomorrow's school card.
        private void LogTasks() {
            if ( taskBoard == null ) { return; }
            taskBoard.EndDay();
            foreach ( TaskStatus status in taskBoard.Statuses ) {
                string name = status.Task.DisplayName.ToLower();
                if ( status.Done ) { today.TasksDone.Add( name ); }
                else { today.TasksMissed.Add( name ); }
                if ( status.Task.Kind == TaskKind.Homework ) {
                    today.HadHomework = true;
                    today.HomeworkDone = status.Done;
                }
            }
        }

        // A trash bag still in your hands in the morning is just gone.
        private void ClearOvernightItems() {
            List<ItemData> carried = new( pockets.Items );
            foreach ( ItemData item in carried ) {
                if ( item.ClearsOvernight ) { pockets.Remove( item ); }
            }
        }

        // ---- Words ----

        private string MorningText() {
            return $"{ClockTime.Format( plan.WakeHour )}. The alarm is going off.\n\n"
                + $"The bus comes at {ClockTime.Format( plan.BusHour )}. Don't miss it.";
        }

        private string SchoolText() {
            StringBuilder sb = new();
            if ( today.MissedBus ) { sb.AppendLine( "You missed the bus. Mom had to drive you, and she let you hear about it the whole way." ); }
            if ( yesterday != null && yesterday.HadHomework ) {
                sb.AppendLine( yesterday.HomeworkDone
                    ? "You handed in your homework. Gold star."
                    : "No homework again. The teacher is sending a note home." );
            }
            if ( yesterday != null ) {
                float slept = SleepHours( yesterday );
                if ( yesterday.PassedOut ) { sb.AppendLine( "You fell asleep in math. And at lunch. The nurse let you nap on the cot." ); }
                else if ( slept < plan.TiredBelowHours ) { sb.AppendLine( "You nodded off in math. The teacher noticed." ); }
                else { sb.AppendLine( "You were wide awake all day." ); }
            }
            if ( plan.SchoolFlavor.Count > 0 ) { sb.AppendLine( plan.SchoolFlavor[Random.Range( 0, plan.SchoolFlavor.Count )] ); }
            sb.AppendLine();
            sb.Append( $"You get home at {ClockTime.Format( plan.HomeHour )}." );
            return sb.ToString();
        }

        private string RecapText( int day ) {
            StringBuilder sb = new();
            if ( today.PassedOut ) {
                sb.AppendLine( today.AsleepInRoom
                    ? $"You passed out on your bedroom floor at {ClockTime.Format( today.SleepHour )}."
                    : $"You passed out somewhere that is not your bed at {ClockTime.Format( today.SleepHour )}. Someone carried you upstairs." );
            } else {
                sb.AppendLine( $"You went to sleep at {ClockTime.Format( today.SleepHour )}." );
            }
            sb.AppendLine( $"That's {SleepHours( today ):0.#} hours of sleep." );
            if ( today.TasksDone.Count > 0 ) { sb.AppendLine( "Done: " + string.Join( ", ", today.TasksDone ) + "." ); }
            if ( today.TasksMissed.Count > 0 ) { sb.AppendLine( "Missed: " + string.Join( ", ", today.TasksMissed ) + "." ); }
            if ( today.TimesCaught > 0 ) { sb.AppendLine( today.TimesCaught == 1 ? "Caught once." : $"Caught {today.TimesCaught} times." ); }
            sb.AppendLine();
            sb.Append( $"Tomorrow is {plan.DayName( day + 1 )}." );
            return sb.ToString();
        }

        // From falling asleep until the alarm the next morning.
        private float SleepHours( DayLog log ) { return Mathf.Max( 0f, plan.WakeHour + 24f - log.SleepHour ); }

        private void Restart() {
            Time.timeScale = 1f;
            SceneManager.LoadScene( SceneManager.GetActiveScene().buildIndex );
        }
    }
}
