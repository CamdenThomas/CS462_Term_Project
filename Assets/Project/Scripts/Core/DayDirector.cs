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
    /// Owns the GameClock and the cards between parts of the day, and settles the big jumps in the meters (overnight,
    /// school, dinner). Getting caught costs Suspicion and Family Trust, takes your contraband, adds a chore and sends
    /// you to your room. Sitting down for dinner skips the clock past it (a card); skipping dinner looks suspicious.
    /// Full Suspicion means grounded: the day ends early. Out of energy, you pass out.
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
            public bool Grounded;
            public bool WentToBedHungry;
            public bool AteDinner;
            public bool MissedDinner;
        }

        [SerializeField] private DayPlan plan;
        [SerializeField] private GameClock clock;
        [SerializeField] private PlayerAnchor player;
        [SerializeField] private TaskBoard taskBoard;
        [SerializeField] private PlayerStats stats;
        [Tooltip( "The extra chore for getting caught (Fold the laundry)." )]
        [SerializeField] private TaskData choreWhenCaught;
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
        [Tooltip( "You sat down at your place for dinner (DinnerSeat)." )]
        [SerializeField] private VoidEventChannel dinnerJoined;
        [SerializeField] private ItemChannel itemEaten;
        [Tooltip( "The dinner meal: how full it makes you." )]
        [SerializeField] private ItemData dinner;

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
        private bool atDinner;

        public DayLog Today => today;

        private void OnEnable() {
            cardClosed.Subscribe( OnCardClosed );
            sleepRequested.Subscribe( OnSleepRequested );
            leftHouse.Subscribe( OnLeftHouse );
            playerCaught.Subscribe( OnCaught );
            dinnerJoined.Subscribe( OnDinner );
            input.RestartPressed += Restart;
        }

        private void OnDisable() {
            cardClosed.Unsubscribe( OnCardClosed );
            sleepRequested.Unsubscribe( OnSleepRequested );
            leftHouse.Unsubscribe( OnLeftHouse );
            playerCaught.Unsubscribe( OnCaught );
            dinnerJoined.Unsubscribe( OnDinner );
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

            // ---- Morning: wake up in bed, looking at the ceiling, alarm going. Use gets you up. ----
            clock.Stop();
            clock.Set( day, plan.WakeHour );
            yield return Card( plan.DayName( day ).ToUpper(), MorningText(), () => {
                hands.StandUp();
                ClearOvernightItems();
                RestockContraband();
                bed.PutIn( hands );
                if ( yesterday != null ) { stats.NewMorning( SleepHours( yesterday ), yesterday.Grounded ); }
            }, wakeUp: true );
            if ( hands.IsLyingDown ) { hands.GetUp(); }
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
                if ( today.MissedBus ) { stats.Add( MeterType.Suspicion, plan.MissedBusSuspicion ); }
                stats.BackFromSchool( plan.HomeHour - clock.Hour );
                clock.Set( day, plan.HomeHour );
            } );
            clock.Run();

            // ---- After school, evening, night: until you sleep, pass out, or get grounded ----
            // (A catch or dinner in progress finishes its card first, even if it is the one that maxed Suspicion.)
            while ( handlingCatch || atDinner || ( !wantsSleep && clock.Hour < plan.PassOutHour && !stats.Exhausted && !stats.Grounded ) ) {
                hands.BreakingCurfew = clock.Hour >= plan.LightsOutHour && !InYourRoom();
                if ( !today.AteDinner && !today.MissedDinner && !atDinner && clock.Hour >= plan.DinnerHour + plan.DinnerWindowHours ) {
                    today.MissedDinner = true;
                    stats.Add( MeterType.Suspicion, plan.MissedDinnerSuspicion );
                }
                yield return null;
            }
            hands.BreakingCurfew = false;
            clock.Stop();
            today.SleepHour = clock.Hour;

            if ( !wantsSleep && stats.Grounded ) {
                today.Grounded = true;
                stats.AddTrait( TraitType.FamilyTrust, -2 );
                yield return Card( "GROUNDED", GroundedText(), () => {
                    hands.StandUp();
                    body.PlaceAt( bed.GetUpPoint );
                } );
            }
            today.PassedOut = !wantsSleep && !today.Grounded;
            LogTasks();
            today.AsleepInRoom = InYourRoom();
            today.WentToBedHungry = stats.Hunger < 25f;

            // ---- Recap ----
            yield return Card( $"{plan.DayName( day ).ToUpper()} IS OVER", RecapText( day ), null );
        }

        // Shows a card, waits until it has gone black, does the behind-the-scenes work, then waits for the player.
        // A wake-up card only stays black for a moment, then shows the room through a veil (see DayCardUI).
        private IEnumerator Card( string title, string body, System.Action whileBlack, bool wakeUp = false ) {
            cardOpen = true;
            showCard.Raise( new CardInfo { Title = title, Body = body, WakeUp = wakeUp } );
            yield return new WaitForSecondsRealtime( cardFade );
            whileBlack?.Invoke();
            while ( cardOpen ) { yield return null; }
        }

        private void OnCardClosed() { cardOpen = false; }
        private void OnSleepRequested() { wantsSleep = true; }
        private void OnLeftHouse() { leftForSchool = true; }
        // Lying down only happens in your own bed (the body sits a little below the floor then, so check that first).
        private bool InYourRoom() { return hands.IsLyingDown || yourRoom.Contains( body.transform.position ); }

        // ---- Dinner: sit down at your place, the family eats (a card), the clock skips past it ----

        private void OnDinner() {
            if ( atDinner || handlingCatch || today == null || cardOpen || today.AteDinner ) { return; }
            StartCoroutine( Dinner() );
        }

        private IEnumerator Dinner() {
            atDinner = true;
            today.AteDinner = true;
            stats.AddTrait( TraitType.FamilyTrust, 1 );
            // Dinner is over when the family gets up (DinnerHour + DinnerLengthHours), or a quarter hour after a
            // latecomer sits down.
            float end = Mathf.Max( plan.DinnerHour + plan.DinnerLengthHours, clock.Hour + 0.25f );
            yield return Card( "DINNER", DinnerText( end ), () => {
                hands.StandUp();
                stats.PassTime( end - clock.Hour );
                clock.Set( today.Day, end );
                if ( dinner != null ) { itemEaten.Raise( dinner ); }
            } );
            atDinner = false;
        }

        // ---- Getting caught: Suspicion and trust down, contraband goes back, one more chore, off to your room ----

        private void OnCaught( CatchReport report ) {
            if ( handlingCatch || atDinner || today == null || cardOpen ) { return; }
            StartCoroutine( Caught() );
        }

        private IEnumerator Caught() {
            handlingCatch = true;
            today.TimesCaught++;
            bool afterLightsOut = hands.BreakingCurfew;
            List<string> taken = new();
            foreach ( ItemData item in pockets.Items ) {
                if ( item.IsContraband ) { taken.Add( item.DisplayName.ToLower() ); }
            }

            stats.Add( MeterType.Suspicion, plan.CaughtSuspicion );
            stats.AddTrait( TraitType.FamilyTrust, -1 );
            bool choreToday = choreWhenCaught != null && taskBoard.AddExtraChore( choreWhenCaught );

            StringBuilder text = new();
            if ( taken.Count > 0 ) { text.Append( $"Mom takes the {string.Join( " and the ", taken )} back and sends you to your room." ); }
            else if ( afterLightsOut ) { text.Append( "It's way past lights out. Mom marches you back to your room." ); }
            else { text.Append( "Mom sends you to your room." ); }
            if ( choreWhenCaught != null ) {
                string chore = choreWhenCaught.DisplayName.ToLower();
                text.Append( choreToday ? $"\n\nAnd now you have to {chore} too." : $"\n\nAnd tomorrow you have to {chore} too." );
            }

            yield return Card( "CAUGHT", text.ToString(), () => {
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
                if ( status.Done ) {
                    today.TasksDone.Add( name );
                    stats.AddTraits( status.Task.Rewards );
                }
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

        // The cookie jar is full again in the morning, unless that cookie is in your pocket or your stash.
        private void RestockContraband() {
            Stash[] stashes = FindObjectsByType<Stash>( FindObjectsSortMode.None );
            foreach ( ItemPickup pickup in FindObjectsByType<ItemPickup>( FindObjectsInactive.Include, FindObjectsSortMode.None ) ) {
                ItemData item = pickup.Item;
                if ( pickup.gameObject.activeSelf || item == null || !item.IsContraband || pockets.Has( item ) ) { continue; }
                bool stashed = false;
                foreach ( Stash stash in stashes ) { stashed |= stash.Has( item ); }
                if ( !stashed ) { pickup.Restore(); }
            }
        }

        // ---- Words ----

        private string MorningText() {
            return $"{ClockTime.Format( plan.WakeHour )}. The alarm is going off.\n"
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

        private string DinnerText( float end ) {
            StringBuilder sb = new();
            sb.AppendLine( "Family dinner." );
            if ( plan.DinnerFlavor.Count > 0 ) { sb.AppendLine( plan.DinnerFlavor[Random.Range( 0, plan.DinnerFlavor.Count )] ); }
            sb.AppendLine();
            sb.Append( $"It's {ClockTime.Format( end )}. You're full." );
            return sb.ToString();
        }

        private string GroundedText() {
            return "That's it. Mom has had enough of you for one day.\n\n"
                + "You're grounded. Straight to bed, right now.";
        }

        private string RecapText( int day ) {
            StringBuilder sb = new();
            if ( today.Grounded ) {
                sb.AppendLine( $"Grounded. Sent to bed at {ClockTime.Format( today.SleepHour )}." );
            } else if ( today.PassedOut ) {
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
            if ( today.MissedDinner ) { sb.AppendLine( "You skipped family dinner. Mom noticed." ); }
            if ( today.WentToBedHungry ) { sb.AppendLine( "You went to bed hungry." ); }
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
