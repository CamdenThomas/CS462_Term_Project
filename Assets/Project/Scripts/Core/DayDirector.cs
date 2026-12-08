using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using TroUble.AI;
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
    /// you to your room. Sitting down for dinner: the family comes to the table, the story's dinner questions are
    /// asked right there, then the dinner card skips the clock past it. Skipping dinner looks suspicious.
    /// Full Suspicion means grounded: the day ends early. Out of energy, you pass out.
    /// The week's story (a StoryWeek) is told on these same cards: beats add lines to them, and a beat with a
    /// question opens the dialogue box once the card is closed. Answers set story flags that later beats check, and
    /// StoryFlagProps in the house change with them, and StoryGifts turn up (in your pocket, on your desk).
    /// Took the cookie and Mom hasn't asked yet? Going to sleep, she wakes you up to ask.
    /// After the last day's recap the week is over (an ending card).
    /// Every morning is a checkpoint: the save slot picked in the menu gets the week so far, and continuing it
    /// starts that morning again.
    /// </summary>
    public class DayDirector : MonoBehaviour {
        /// <summary>What happened today, for the school card and the recap (and the save slot, as JSON).</summary>
        [System.Serializable]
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

        [Header( "Dinner and bedtime" )]
        [Tooltip( "Your place at the table. Empty = the one in the scene." )]
        [SerializeField] private DinnerSeat dinnerSeat;
        [Tooltip( "Seconds (real time) to wait for the family to sit down before they're simply there." )]
        [SerializeField] private float familyWait = 8f;
        [Tooltip( "Seconds for the family's sitting-down animation to finish before anything is asked." )]
        [SerializeField] private float sitSettle = 0.8f;
        [Tooltip( "The cookie questions: if Mom still has to ask when you go to sleep, she wakes you up. Empty = the one in the scene." )]
        [SerializeField] private CookieInterrogation cookieQuestions;

        [Header( "Story" )]
        [Tooltip( "The week's story beats. Empty = no story, just the days." )]
        [SerializeField] private StoryWeek story;
        [SerializeField] private DialogueChannel showDialogue;
        [SerializeField] private IntChannel dialogueChosen;

        [Header( "Start and end" )]
        [SerializeField] private int startDay = 0;
        [Tooltip( "The last day of the week (4 = Friday): after its recap, Week Over plays. -1 = the days go on forever." )]
        [SerializeField] private int lastDay = 4;
        [Tooltip( "The end-of-the-week card (an ending that isn't in the gallery)." )]
        [SerializeField] private EndingData weekOver;
        [SerializeField] private EndingChannel endingReached;
        [Tooltip( "Seconds a card takes to go black before the world is moved behind it." )]
        [SerializeField] private float cardFade = 0.4f;
        [Tooltip( "Save every morning to the slot picked in the menu, and continue from it. Off = always a fresh week " +
                  "(tests). Also off while Start Day isn't 0." )]
        [SerializeField] private bool useSaveSlot = true;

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
        private bool weekEnded;     // an ending was reached: nothing more is saved
        private ParentAI[] parents = System.Array.Empty<ParentAI>();
        private StoryGift[] gifts = System.Array.Empty<StoryGift>();
        private readonly List<StoryGift> pendingGifts = new();
        private float playedBefore;
        private float playStart;

        // Story: flags set by beats and answers, beats already shown, questions waiting for their card to close.
        private readonly HashSet<string> flags = new();
        private readonly HashSet<string> shownBeats = new();
        private readonly List<StoryBeat> pendingChoices = new();
        private int chosenReply = -1;
        // Random card lines already used this week, so none comes up twice.
        private readonly HashSet<string> usedFlavor = new();

        /// <summary>For tests and debugging: the story flags set so far.</summary>
        public IReadOnlyCollection<string> StoryFlags => flags;
        public bool HasFlag( string flag ) => !string.IsNullOrEmpty( flag ) && flags.Contains( flag );
        /// <summary>The story moved on (flags may have changed). Raised once a card has gone black, so things in the
        /// house never change in front of you (an answer's flag shows up behind the next card).</summary>
        public event System.Action StoryChanged;

        public DayLog Today => today;

        private void OnEnable() {
            cardClosed.Subscribe( OnCardClosed );
            sleepRequested.Subscribe( OnSleepRequested );
            leftHouse.Subscribe( OnLeftHouse );
            playerCaught.Subscribe( OnCaught );
            dinnerJoined.Subscribe( OnDinner );
            if ( dialogueChosen != null ) { dialogueChosen.Subscribe( OnDialogueChosen ); }
            if ( endingReached != null ) { endingReached.Subscribe( OnEnding ); }
            input.RestartPressed += Restart;
        }

        private void OnDisable() {
            cardClosed.Unsubscribe( OnCardClosed );
            sleepRequested.Unsubscribe( OnSleepRequested );
            leftHouse.Unsubscribe( OnLeftHouse );
            playerCaught.Unsubscribe( OnCaught );
            dinnerJoined.Unsubscribe( OnDinner );
            if ( dialogueChosen != null ) { dialogueChosen.Unsubscribe( OnDialogueChosen ); }
            if ( endingReached != null ) { endingReached.Unsubscribe( OnEnding ); }
            input.RestartPressed -= Restart;
            Time.timeScale = 1f;
        }

        // Leaving mid-day (the menu, R, quitting): the time played counts, the progress stays at this morning.
        private void OnDestroy() {
            if ( !Saving || weekEnded ) { return; }
            SlotData data = SlotSaves.Load( SlotSaves.Active );
            if ( data == null ) { return; }
            data.playSeconds = PlayedSeconds;
            SlotSaves.Save( SlotSaves.Active, data );
        }

        private IEnumerator Start() {
            // The player registers itself on enable. Keep our own references: the anchor empties while the game
            // is frozen behind a card, which is exactly when the player gets moved around.
            while ( !player.IsSet ) { yield return null; }
            body = player.Controller;
            hands = player.Interactor;
            pockets = player.Inventory;
            if ( dinnerSeat == null ) { dinnerSeat = FindFirstObjectByType<DinnerSeat>(); }
            if ( cookieQuestions == null ) { cookieQuestions = FindFirstObjectByType<CookieInterrogation>(); }
            parents = FindObjectsByType<ParentAI>( FindObjectsSortMode.None );
            gifts = FindObjectsByType<StoryGift>( FindObjectsInactive.Include, FindObjectsSortMode.None );

            playStart = Time.realtimeSinceStartup;
            int day = Saving ? LoadSlot() : startDay;
            while ( true ) {
                if ( Saving ) { SaveSlot( day ); }
                yield return RunDay( day );
                if ( IsLastDay( day ) ) { break; }
                day++;
            }
            // The week is over: the end card, then Play again or the menu.
            if ( weekOver != null && endingReached != null ) { endingReached.Raise( weekOver ); }
        }

        private bool IsLastDay( int day ) { return lastDay >= 0 && day >= lastDay; }

        private IEnumerator RunDay( int day ) {
            yesterday = today;
            today = new DayLog { Day = day };
            wantsSleep = false;
            leftForSchool = false;

            // ---- Morning: wake up in bed, looking at the ceiling, alarm going. Use gets you up. ----
            clock.Stop();
            clock.Set( day, plan.WakeHour );
            yield return Card( plan.DayName( day ).ToUpper(), WithStory( MorningText(), StoryMoment.Morning ), () => {
                hands.StandUp();
                ClearOvernightItems();
                RestockContraband();
                bed.PutIn( hands );
                if ( yesterday != null ) { stats.NewMorning( SleepHours( yesterday ), yesterday.Grounded ); }
            }, wakeUp: true );
            if ( hands.IsLyingDown ) { hands.GetUp(); }
            yield return AskStoryQuestions();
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
            yield return AskStoryQuestions();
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
            // The cookie's gone and Mom never got to ask: she isn't letting you sleep on it.
            if ( wantsSleep && cookieQuestions != null && cookieQuestions.StillToAsk ) { yield return WokenUp(); }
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
            pendingChoices.Clear();   // no questions after the recap: the next morning is already coming
        }

        // Shows a card, waits until it has gone black, does the behind-the-scenes work, then waits for the player.
        // A wake-up card only stays black for a moment, then shows the room through a veil (see DayCardUI).
        private IEnumerator Card( string title, string body, System.Action whileBlack, bool wakeUp = false ) {
            cardOpen = true;
            showCard.Raise( new CardInfo { Title = title, Body = body, WakeUp = wakeUp } );
            yield return new WaitForSecondsRealtime( cardFade );
            whileBlack?.Invoke();
            GiveStoryItems();
            StoryChanged?.Invoke();
            while ( cardOpen ) { yield return null; }
        }

        private void OnCardClosed() { cardOpen = false; }
        private void OnSleepRequested() { wantsSleep = true; }
        private void OnLeftHouse() { leftForSchool = true; }
        // Lying down only happens in your own bed (the body sits a little below the floor then, so check that first).
        private bool InYourRoom() { return hands.IsLyingDown || yourRoom.Contains( body.transform.position ); }

        // ---- Dinner: sit down at your place, the family comes to the table, the story's questions get asked right
        // there, then the family eats (a card) and the clock skips past it ----

        private void OnDinner() {
            if ( atDinner || handlingCatch || today == null || cardOpen || today.AteDinner ) { return; }
            StartCoroutine( Dinner() );
        }

        private IEnumerator Dinner() {
            atDinner = true;
            today.AteDinner = true;
            stats.AddTrait( TraitType.FamilyTrust, 1 );
            if ( dinnerSeat != null && dinnerSeat.SitPoint != null ) { hands.SitAt( dinnerSeat.SitPoint ); }
            // A little early: it's dinner time now, and everyone comes to the table.
            if ( clock.Hour < plan.DinnerHour ) { clock.Set( today.Day, plan.DinnerHour ); }
            yield return GatherFamily();
            // Table talk: a question is asked right here, everyone sitting round. The rest goes on the card.
            string beats = StoryText( StoryMoment.Dinner, out bool setScene, askAtTable: true );
            yield return AskStoryQuestions( narrate: true );
            // Dinner is over when the family gets up (DinnerHour + DinnerLengthHours), or a quarter hour after a
            // latecomer sits down.
            float end = Mathf.Max( plan.DinnerHour + plan.DinnerLengthHours, clock.Hour + 0.25f );
            yield return Card( "DINNER", DinnerText( end, beats, setScene ), () => {
                hands.StandUp();
                if ( dinnerSeat != null && dinnerSeat.GetUpPoint != null ) { body.PlaceAt( dinnerSeat.GetUpPoint ); }
                foreach ( ParentAI p in parents ) { if ( p != null ) { p.Unpin(); } }
                stats.PassTime( end - clock.Hour );
                clock.Set( today.Day, end );
                if ( dinner != null ) { itemEaten.Raise( dinner ); }
            } );
            atDinner = false;
        }

        // Mom and Dad sit down in their places (and stay there until the card). Anyone still on the way after
        // familyWait seconds is just there.
        private IEnumerator GatherFamily() {
            var coming = new List<ParentAI>();
            foreach ( ParentAI p in parents ) {
                if ( p != null && p.isActiveAndEnabled && p.PinTo( plan.DinnerHour ) ) { coming.Add( p ); }
            }
            float waited = 0f;
            bool already = true;
            while ( waited < familyWait ) {
                bool all = true;
                foreach ( ParentAI p in coming ) { all &= p.Seated; }
                if ( all ) { break; }
                already = false;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            foreach ( ParentAI p in coming ) { if ( !p.Seated ) { p.SnapToSeat(); } }
            // Let the sitting-down animation finish before a question freezes everyone mid-pose.
            if ( !already ) { yield return new WaitForSeconds( sitSettle ); }
        }

        // ---- Bedtime: the cookie questions you tried to sleep through ----

        private IEnumerator WokenUp() {
            ParentAI mom = cookieQuestions.Mom;
            yield return Card( "WAKE UP", "You're almost asleep when the hall light comes on.\n\nMom is standing in your doorway.", () => {
                if ( mom != null ) { mom.StandInYourDoorway( 6f ); }
            } );
            yield return cookieQuestions.AskNow();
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
            // She takes what she can see: contraband in your hand. Your pockets she doesn't search (yet).
            List<string> taken = new();
            ItemData inHand = pockets.VisibleContraband();
            if ( inHand != null ) { taken.Add( inHand.DisplayName.ToLower() ); }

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

        // The contraband in your hand goes back where it came from.
        private void Confiscate() {
            ItemData item = pockets.VisibleContraband();
            if ( item == null ) { return; }
            ItemPickup source = pockets.HeldSource;
            pockets.Remove( item );
            if ( source == null ) { source = ItemPickup.FindFor( item, onlyPutAway: true ); }
            if ( source != null ) { source.Restore(); }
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
                if ( pickup.TryGetComponent( out StoryGift _ ) ) { continue; }   // a present, not a refill
                bool stashed = false;
                foreach ( Stash stash in stashes ) { stashed |= stash.Has( item ); }
                if ( !stashed ) { pickup.Restore(); }
            }
        }

        // ---- Words ----

        private string MorningText() {
            return $"{ClockTime.Format( plan.WakeHour )}.\n"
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
            string beats = StoryText( StoryMoment.School, out bool setScene );
            string flavor = setScene ? null : Flavor( plan.SchoolFlavor );
            if ( flavor != null ) { sb.AppendLine( flavor ); }
            if ( beats.Length > 0 ) { sb.AppendLine().AppendLine( beats ); }
            sb.AppendLine();
            sb.Append( $"You get home at {ClockTime.Format( plan.HomeHour )}." );
            return sb.ToString();
        }

        // beats: the dinner's story lines that weren't asked at the table (StoryText, already worked out).
        private string DinnerText( float end, string beats, bool setScene ) {
            StringBuilder sb = new();
            sb.AppendLine( "Family dinner." );
            string flavor = setScene ? null : Flavor( plan.DinnerFlavor );
            if ( flavor != null ) { sb.AppendLine( flavor ); }
            if ( beats.Length > 0 ) { sb.AppendLine().AppendLine( beats ); }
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
            string beats = StoryText( StoryMoment.Recap, out _ );
            if ( beats.Length > 0 ) { sb.AppendLine().AppendLine( beats ); }
            if ( !IsLastDay( day ) ) {
                sb.AppendLine();
                sb.Append( $"Tomorrow is {plan.DayName( day + 1 )}." );
            }
            return sb.ToString().TrimEnd();
        }

        // ---- Story ----

        // One of a card's random lines that hasn't come up yet this week (null when they all have).
        private string Flavor( List<string> pool ) {
            var fresh = new List<string>();
            foreach ( string line in pool ) { if ( !string.IsNullOrEmpty( line ) && !usedFlavor.Contains( line ) ) { fresh.Add( line ); } }
            if ( fresh.Count == 0 ) { return null; }
            string pick = fresh[Random.Range( 0, fresh.Count )];
            usedFlavor.Add( pick );
            return pick;
        }

        // A card's text with today's story beats for that moment underneath.
        private string WithStory( string text, StoryMoment moment ) {
            string beats = StoryText( moment, out _ );
            return beats.Length > 0 ? $"{text}\n\n{beats}" : text;
        }

        // Every beat for today and this moment whose conditions pass, in the order they're listed. Showing a beat
        // sets its flag and moves its traits; its question (if any) waits for AskStoryQuestions.
        // setsScene: one of them replaces the card's random line.
        // askAtTable: a beat with a question is told in the dialogue box right before it's asked, not on the card.
        private string StoryText( StoryMoment moment, out bool setsScene, bool askAtTable = false ) {
            setsScene = false;
            if ( story == null || today == null ) { return string.Empty; }
            StringBuilder sb = new();
            foreach ( StoryBeat beat in story.Beats ) {
                if ( beat == null || beat.Day != today.Day || beat.Moment != moment ) { continue; }
                string key = string.IsNullOrEmpty( beat.Id ) ? $"{beat.Day}/{beat.Moment}/{beat.Text}" : beat.Id;
                if ( shownBeats.Contains( key ) || !StoryConditionsPass( beat ) ) { continue; }
                shownBeats.Add( key );
                foreach ( StoryGift gift in gifts ) { if ( gift != null && gift.Beat == key ) { pendingGifts.Add( gift ); } }
                bool told = askAtTable && beat.HasChoice && moment != StoryMoment.Recap;
                if ( !told && !string.IsNullOrEmpty( beat.Text ) ) {
                    if ( sb.Length > 0 ) { sb.AppendLine().AppendLine(); }
                    sb.Append( beat.Text );
                }
                if ( beat.ReplacesFlavor ) { setsScene = true; }
                SetFlag( beat.SetsFlag );
                stats.AddTraits( beat.TraitChanges );
                if ( beat.HasChoice && moment != StoryMoment.Recap ) { pendingChoices.Add( beat ); }
            }
            return sb.ToString();
        }

        private bool StoryConditionsPass( StoryBeat beat ) {
            if ( !StoryCheckPasses( beat.Check ) ) { return false; }
            foreach ( TraitCondition need in beat.NeedsTraits ) {
                int value = stats.Trait( need.Trait );
                if ( need.Comparison == Comparison.AtLeast ? value < need.Value : value > need.Value ) { return false; }
            }
            foreach ( string flag in beat.RequiresFlags ) {
                if ( !string.IsNullOrEmpty( flag ) && !flags.Contains( flag ) ) { return false; }
            }
            foreach ( string flag in beat.BlockedByFlags ) {
                if ( !string.IsNullOrEmpty( flag ) && flags.Contains( flag ) ) { return false; }
            }
            return true;
        }

        private bool StoryCheckPasses( StoryCheck check ) {
            return check switch {
                StoryCheck.CaughtToday => today.TimesCaught > 0,
                StoryCheck.NotCaughtToday => today.TimesCaught == 0,
                StoryCheck.CaughtYesterday => yesterday != null && yesterday.TimesCaught > 0,
                StoryCheck.NotCaughtYesterday => yesterday != null && yesterday.TimesCaught == 0,
                StoryCheck.HomeworkDoneYesterday => yesterday != null && yesterday.HadHomework && yesterday.HomeworkDone,
                StoryCheck.HomeworkMissedYesterday => yesterday != null && yesterday.HadHomework && !yesterday.HomeworkDone,
                StoryCheck.GroundedYesterday => yesterday != null && yesterday.Grounded,
                StoryCheck.MissedBusToday => today.MissedBus,
                _ => true
            };
        }

        private void SetFlag( string flag ) { if ( !string.IsNullOrEmpty( flag ) ) { flags.Add( flag ); } }

        private void OnDialogueChosen( int index ) { chosenReply = index; }

        // The questions from the card that just closed, one after another: ask, wait for the answer, apply it,
        // show the reply. The dialogue box freezes the game while it's up.
        // narrate: the beat's own text first, as a line with no speaker (at the dinner table there's no card for it).
        private IEnumerator AskStoryQuestions( bool narrate = false ) {
            if ( showDialogue == null || dialogueChosen == null ) { pendingChoices.Clear(); yield break; }
            if ( pendingChoices.Count == 0 ) { yield break; }
            while ( pendingChoices.Count > 0 ) {
                StoryBeat beat = pendingChoices[0];
                pendingChoices.RemoveAt( 0 );
                StoryChoice choice = beat.Choice;
                if ( narrate && !string.IsNullOrEmpty( beat.Text ) ) {
                    chosenReply = -1;
                    showDialogue.Raise( new DialogueInfo { Speaker = "", Line = $"<i>{beat.Text}</i>", Options = null } );
                    while ( chosenReply < 0 ) { yield return null; }
                }
                string[] replies = new string[choice.Options.Count];
                for ( int i = 0; i < replies.Length; i++ ) { replies[i] = choice.Options[i].Text; }

                chosenReply = -1;
                showDialogue.Raise( new DialogueInfo { Speaker = choice.Speaker, Line = choice.Line, Options = replies } );
                while ( chosenReply < 0 ) { yield return null; }
                StoryOption picked = choice.Options[Mathf.Clamp( chosenReply, 0, replies.Length - 1 )];

                SetFlag( picked.SetsFlag );
                SetFlag( picked.AlsoSetsFlag );
                stats.AddTraits( picked.TraitChanges );
                if ( picked.Suspicion != 0f ) { stats.Add( MeterType.Suspicion, picked.Suspicion ); }

                if ( !string.IsNullOrEmpty( picked.Reply ) ) {
                    chosenReply = -1;
                    showDialogue.Raise( new DialogueInfo { Speaker = choice.Speaker, Line = picked.Reply, Options = null } );
                    while ( chosenReply < 0 ) { yield return null; }
                }
            }
        }

        // From falling asleep until the alarm the next morning.
        private float SleepHours( DayLog log ) { return Mathf.Max( 0f, plan.WakeHour + 24f - log.SleepHour ); }

        // ---- Things the story leaves for you ----

        private void GiveStoryItems() {
            foreach ( StoryGift gift in pendingGifts ) { if ( gift != null ) { gift.Give( pockets ); } }
            pendingGifts.Clear();
        }

        // ---- The save slot: a checkpoint every morning ----

        private bool Saving => useSaveSlot && startDay == 0;
        private float PlayedSeconds => playedBefore + Time.realtimeSinceStartup - playStart;

        private void OnEnding( EndingData ending ) { weekEnded = true; }

        // The morning to start on: a fresh week, or where the slot left off (the story, meters and traits with it).
        private int LoadSlot() {
            SlotData data = SlotSaves.Load( SlotSaves.Active );
            playedBefore = data != null ? data.playSeconds : 0f;
            if ( data == null || !data.HasProgress ) { return startDay; }
            flags.UnionWith( data.flags );
            shownBeats.UnionWith( data.shownBeats );
            usedFlavor.UnionWith( data.usedFlavor );
            stats.Restore( new MeterSnapshot { Hunger = data.hunger, Energy = data.energy, Fun = data.fun, Suspicion = data.suspicionMeter }, data.traits );
            if ( !string.IsNullOrEmpty( data.yesterday ) ) { today = JsonUtility.FromJson<DayLog>( data.yesterday ); }
            if ( data.choreToday && choreWhenCaught != null && taskBoard != null ) { taskBoard.AddForTomorrow( choreWhenCaught ); }
            return lastDay >= 0 ? Mathf.Clamp( data.day, 0, lastDay ) : Mathf.Max( 0, data.day );
        }

        // Before the morning's card: everything up to last night.
        private void SaveSlot( int day ) {
            if ( weekEnded ) { return; }
            int slot = SlotSaves.Active;
            SlotData data = SlotSaves.Load( slot ) ?? new SlotData();
            MeterSnapshot m = stats.Meters;
            data.day = day;
            data.dayName = plan.DayName( day );
            data.hunger = m.Hunger;
            data.energy = m.Energy;
            data.fun = m.Fun;
            data.suspicionMeter = m.Suspicion;
            data.suspicion = Mathf.RoundToInt( m.Suspicion );
            data.traits = stats.TraitValues();
            data.flags = new List<string>( flags );
            data.shownBeats = new List<string>( shownBeats );
            data.usedFlavor = new List<string>( usedFlavor );
            data.choreToday = taskBoard != null && taskBoard.Tomorrow.Count > 0;
            data.yesterday = today != null ? JsonUtility.ToJson( today ) : "";
            data.playSeconds = PlayedSeconds;
            SlotSaves.Save( slot, data );
        }

        private void Restart() {
            Time.timeScale = 1f;
            SceneManager.LoadScene( SceneManager.GetActiveScene().buildIndex );
        }
    }
}
