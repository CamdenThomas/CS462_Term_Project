using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.AI {
    /// <summary>
    /// Something the player can break on purpose to pull a parent away: the router, a cup, the tub, the light while
    /// someone's watching TV. Once it's broken, after a moment the first parent on the list who's free gets up, walks
    /// over and fixes it, then goes back to their schedule.
    /// If they see the player near it while they're dealing with it, they blame them (Suspicion).
    /// Doing the same trick twice in a day makes them suspicious: after fixing it, they go and look in your room.
    /// Each morning everything is fixed and the count starts over.
    /// </summary>
    public abstract class Distraction : MonoBehaviour {
        [Header( "Who comes" )]
        [Tooltip( "In order of who goes and sees: the first one free (home, awake, not busy) comes." )]
        [SerializeField] protected List<ParentAI> responders = new();
        [Tooltip( "Where they stand to fix it, facing the way it faces." )]
        [SerializeField] protected Transform fixSpot;
        [Tooltip( "Seconds before anyone notices (the stream buffering, the tub filling)." )]
        [SerializeField] protected float noticeDelay = 3f;
        [Tooltip( "Seconds they spend fixing it once there." )]
        [SerializeField] protected float fixTime = 10f;
        [Tooltip( "Walking pace while on it: above 1 for an angry stomp." )]
        [SerializeField] protected float pace = 1f;
        [Tooltip( "One is said on getting up. Empty = their usual DistractionFound bark." )]
        [SerializeField] protected List<string> foundLines = new();
        [SerializeField] protected List<string> fixedLines = new();

        [Header( "Blame" )]
        [Tooltip( "Seen this close to it while they're dealing with it = blamed." )]
        [SerializeField] protected float blameRadius = 3f;
        [SerializeField] protected float blameSuspicion = 20f;
        [SerializeField] protected List<string> blameLines = new() { "Was that you?", "You. Did you do this?" };
        [SerializeField] private FloatChannel suspicionRaised;
        [SerializeField] private ClockChannel clockTicked;

        private float waiting = -1f;
        private int day = -1;

        /// <summary>Broken and not fixed yet.</summary>
        public bool Broken { get; private set; }
        /// <summary>Still actually going, for things that only work while it does (EndingTrap): broken, by default.
        /// The tub overrides it: only while the water runs, not while Mom mops up after turning it off.</summary>
        public virtual bool Going => Broken;
        /// <summary>Times it was set off today.</summary>
        public int TimesToday { get; private set; }
        /// <summary>Who's dealing with it, or null.</summary>
        public ParentAI Responder { get; private set; }
        /// <summary>This time round, they saw you near it.</summary>
        public bool Blamed { get; private set; }

        protected virtual void OnEnable() { if ( clockTicked != null ) { clockTicked.Subscribe( OnClock ); } }
        protected virtual void OnDisable() { if ( clockTicked != null ) { clockTicked.Unsubscribe( OnClock ); } }

        /// <summary>The player broke it: start the clock on someone noticing. False if it's already broken.</summary>
        protected bool Trigger() {
            if ( Broken ) { return false; }
            Broken = true;
            Blamed = false;
            TimesToday++;
            waiting = noticeDelay;
            OnBreak();
            return true;
        }

        /// <summary>Whether this parent would come for it (the light only bothers whoever is watching TV).</summary>
        protected virtual bool Wants( ParentAI parent ) => true;

        /// <summary>Anyone on the list who'd come right now.</summary>
        protected bool SomeoneWants() {
            foreach ( ParentAI p in responders ) { if ( p != null && p.Available && Wants( p ) ) { return true; } }
            return false;
        }

        protected virtual void Update() {
            if ( !Broken ) { return; }
            if ( Responder == null ) {
                if ( waiting < 0f ) { return; }
                waiting -= Time.deltaTime;
                if ( waiting > 0f ) { return; }
                if ( !Dispatch() ) { waiting = 1f; }   // nobody free yet: try again in a second
                return;
            }
            if ( !Blamed && Responder.OnErrand && Responder.SeesPlayerNear( transform.position, blameRadius ) ) {
                Blamed = true;
                Responder.SayLine( Pick( blameLines ) );
                if ( suspicionRaised != null && blameSuspicion > 0f ) { suspicionRaised.Raise( blameSuspicion ); }
            }
        }

        private bool Dispatch() {
            foreach ( ParentAI p in responders ) {
                if ( p == null || !p.Available || !Wants( p ) ) { continue; }
                var errand = new ParentAI.Errand {
                    Spot = fixSpot != null ? fixSpot : transform,
                    WorkTime = fixTime,
                    FoundLine = Pick( foundLines ),
                    FixedLine = Pick( fixedLines ),
                    CheckOnYou = TimesToday >= 2,
                    Pace = pace,
                    Arrived = OnFixing,
                    Done = Fixed
                };
                if ( !p.RunErrand( errand ) ) { continue; }
                Responder = p;
                waiting = -1f;
                return true;
            }
            return false;
        }

        /// <summary>Someone's right there: skip the rest of the notice delay.</summary>
        protected void NoticeNow() {
            if ( Broken && Responder == null && waiting > 0f ) { waiting = 0f; }
        }

        /// <summary>Nobody's coming for it after all (whoever minded has gone): quietly drop it, unfixed and uncounted.</summary>
        protected void Forget() {
            if ( !Broken || Responder != null ) { return; }
            Broken = false;
            waiting = -1f;
            TimesToday = Mathf.Max( 0, TimesToday - 1 );
        }

        private void Fixed() {
            if ( !Broken ) { return; }
            Broken = false;
            Responder = null;
            waiting = -1f;
            OnFixed();
        }

        // A new morning: whatever's still broken was sorted out overnight, and nobody remembers yesterday's tricks.
        private void OnClock( ClockTime time ) {
            if ( time.Day == day ) { return; }
            bool first = day < 0;
            day = time.Day;
            if ( first ) { return; }
            TimesToday = 0;
            if ( Broken && Responder == null ) { Fixed(); }
            OnNewDay();
        }

        private static string Pick( List<string> lines ) => lines == null || lines.Count == 0 ? null : lines[Random.Range( 0, lines.Count )];

        /// <summary>It just broke: show it (LEDs off, the cup in bits, the tap running).</summary>
        protected abstract void OnBreak();
        /// <summary>The parent got there and started fixing it.</summary>
        protected virtual void OnFixing() { }
        /// <summary>Fixed: back how it was.</summary>
        protected abstract void OnFixed();
        protected virtual void OnNewDay() { }
    }
}
