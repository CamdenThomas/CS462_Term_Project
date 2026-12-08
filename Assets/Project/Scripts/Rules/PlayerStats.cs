using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Rules {
    /// <summary>
    /// The kid's numbers. Four meters from 0 to 100: Hunger, Energy and Fun (the HUD's Boredom bar) are full = good;
    /// Suspicion (the HUD's eye) is full = grounded. Plus the six hidden life traits, which only move by whole steps.
    /// Meters drain with the clock, food fills them, a chore done passes the time (Fun, once per chore a day), a
    /// parent noticing you raises Suspicion, missed chores cost
    /// Suspicion and Grades, and a parent can add Suspicion outright (SuspicionRaised, e.g. Mom's room check).
    /// Every change goes out on MetersChanged; the HUD never touches this directly.
    /// The DayDirector does the big jumps: overnight, school, getting caught.
    /// </summary>
    public class PlayerStats : MonoBehaviour {
        [SerializeField] private DayPlan plan;

        [Header( "Start of the week" )]
        [SerializeField] private float startHunger = 35f;
        [SerializeField] private float startEnergy = 100f;
        [SerializeField] private float startFun = 70f;
        [SerializeField] private float startSuspicion = 0f;

        [Header( "Channels" )]
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private DetectionChannel playerDetected;
        [SerializeField] private TaskChannel taskMissed;
        [SerializeField] private TaskChannel taskCompleted;
        [SerializeField] private ItemChannel itemEaten;
        [Tooltip( "A parent adds Suspicion directly (Mom's room check)." )]
        [SerializeField] private FloatChannel suspicionRaised;
        [SerializeField] private MeterSnapshotChannel metersChanged;

        private MeterSnapshot meters;
        private MeterSnapshot raised;
        private readonly Dictionary<TraitType, int> traits = new();
        private readonly Dictionary<Transform, float> watchers = new();
        private int lastDay = int.MinValue;
        private readonly HashSet<TaskData> funToday = new();
        private float lastHour;

        public float Hunger => meters.Hunger;
        public float Energy => meters.Energy;
        public float Fun => meters.Fun;
        public float Suspicion => meters.Suspicion;
        public MeterSnapshot Meters => meters;

        /// <summary>Out of energy: the kid drops where they stand.</summary>
        public bool Exhausted => meters.Energy <= 0f;
        /// <summary>Full Suspicion: grounded, the day is over.</summary>
        public bool Grounded => meters.Suspicion >= 100f;

        private void Awake() {
            meters = new MeterSnapshot { Hunger = startHunger, Energy = startEnergy, Fun = startFun, Suspicion = startSuspicion };
            raised = new MeterSnapshot { Hunger = -1f };
        }

        private void OnEnable() {
            clockTicked.Subscribe( OnClock );
            playerDetected.Subscribe( OnDetected );
            taskMissed.Subscribe( OnMissed );
            if ( taskCompleted != null ) { taskCompleted.Subscribe( OnCompleted ); }
            itemEaten.Subscribe( OnEaten );
            if ( suspicionRaised != null ) { suspicionRaised.Subscribe( OnSuspicionRaised ); }
        }

        private void OnDisable() {
            clockTicked.Unsubscribe( OnClock );
            playerDetected.Unsubscribe( OnDetected );
            taskMissed.Unsubscribe( OnMissed );
            if ( taskCompleted != null ) { taskCompleted.Unsubscribe( OnCompleted ); }
            itemEaten.Unsubscribe( OnEaten );
            if ( suspicionRaised != null ) { suspicionRaised.Unsubscribe( OnSuspicionRaised ); }
        }

        private void Start() { Publish(); }

        // While anyone is noticing you, Suspicion creeps up. Frozen behind a card, deltaTime is 0 and nothing moves.
        private void Update() {
            float sure = 0f;
            foreach ( float awareness in watchers.Values ) { sure = Mathf.Max( sure, awareness ); }
            if ( sure > 0f ) { Add( MeterType.Suspicion, plan.WatchedSuspicionPerSecond * sure * Time.deltaTime ); }
        }

        // Drain by however much the clock moved since the last tick. Big jumps (school, a new morning) are skipped
        // here because the DayDirector settles those itself.
        private void OnClock( ClockTime time ) {
            if ( time.Day == lastDay ) {
                float hours = time.Hour - lastHour;
                if ( hours > 0f && hours < 0.5f ) { PassTime( hours ); }
            }
            lastDay = time.Day;
            lastHour = time.Hour;
        }

        // A watcher that loses interest, or that has caught you (the catch has its own cost), stops counting.
        private void OnDetected( DetectionEvent e ) {
            if ( e.Watcher == null ) { return; }
            if ( e.Level == DetectionLevel.Suspicious ) { watchers[e.Watcher] = e.Awareness; }
            else { watchers.Remove( e.Watcher ); }
        }

        private void OnMissed( TaskData task ) {
            Add( MeterType.Suspicion, task.SuspicionIfMissed );
            AddTrait( TraitType.Grades, -task.GradesPenaltyIfMissed );
        }

        private void OnSuspicionRaised( float amount ) { Add( MeterType.Suspicion, amount ); }

        // A chore passes the time. Only the first time each day: unmaking and remaking the bed isn't a game.
        private void OnCompleted( TaskData task ) {
            if ( task.Kind != TaskKind.Chore || task.FunIfDone <= 0f || !funToday.Add( task ) ) { return; }
            Add( MeterType.Boredom, task.FunIfDone );
        }

        private void OnEaten( ItemData food ) {
            meters.Hunger += food.HungerRelief;
            meters.Fun += food.BoredomRelief;
            Publish();
        }

        /// <summary>Time going by: everything drains a little, Suspicion fades. An empty stomach tires you twice as fast.</summary>
        public void PassTime( float hours ) {
            meters.Hunger -= plan.HungerPerHour * hours;
            meters.Energy -= plan.EnergyPerHour * hours * ( meters.Hunger <= 0f ? 2f : 1f );
            meters.Fun -= plan.FunPerHour * hours;
            meters.Suspicion -= plan.SuspicionDecayPerHour * hours;
            Publish();
        }

        public void Add( MeterType meter, float amount ) {
            switch ( meter ) {
                case MeterType.Hunger: meters.Hunger += amount; break;
                case MeterType.Energy: meters.Energy += amount; break;
                case MeterType.Boredom: meters.Fun += amount; break;
                case MeterType.Suspicion: meters.Suspicion += amount; break;
            }
            Publish();
        }

        /// <summary>A new morning: hungrier, as rested as the sleep allows, and Mom has calmed down (some).</summary>
        public void NewMorning( float hoursSlept, bool wasGrounded ) {
            watchers.Clear();
            funToday.Clear();
            meters.Hunger -= plan.OvernightHunger;
            meters.Energy = Mathf.Max( 5f, hoursSlept * plan.EnergyPerSleepHour );
            meters.Fun = plan.MorningFun;
            meters.Suspicion = wasGrounded ? plan.SuspicionAfterGrounded : meters.Suspicion * plan.SuspicionKeptOvernight;
            Publish();
        }

        /// <summary>Home from school: the hours away drained you, lunch helped, recess was fun.</summary>
        public void BackFromSchool( float hoursAway ) {
            watchers.Clear();
            PassTime( hoursAway );
            meters.Hunger += plan.SchoolLunch;
            meters.Fun = plan.AfterSchoolFun;
            Publish();
        }

        // ---- Life traits (hidden; they shape the report card and the endings) ----

        public int Trait( TraitType trait ) { return traits.TryGetValue( trait, out int value ) ? value : 0; }

        public void AddTrait( TraitType trait, int amount ) {
            if ( amount == 0 ) { return; }
            traits[trait] = Trait( trait ) + amount;
        }

        public void AddTraits( IEnumerable<TraitDelta> deltas ) {
            foreach ( TraitDelta delta in deltas ) { AddTrait( delta.Trait, delta.Amount ); }
        }

        // ---- Saves ----

        /// <summary>All six traits, in TraitType order (for the save slot).</summary>
        public List<int> TraitValues() {
            var values = new List<int>();
            foreach ( TraitType trait in System.Enum.GetValues( typeof( TraitType ) ) ) { values.Add( Trait( trait ) ); }
            return values;
        }

        /// <summary>Back to how things were at a save: the meters (negative = keep the start value) and the traits.</summary>
        public void Restore( MeterSnapshot saved, IReadOnlyList<int> traitValues ) {
            if ( saved.Hunger >= 0f ) { meters.Hunger = saved.Hunger; }
            if ( saved.Energy >= 0f ) { meters.Energy = saved.Energy; }
            if ( saved.Fun >= 0f ) { meters.Fun = saved.Fun; }
            meters.Suspicion = Mathf.Max( 0f, saved.Suspicion );
            traits.Clear();
            var all = (TraitType[])System.Enum.GetValues( typeof( TraitType ) );
            for ( int i = 0; traitValues != null && i < traitValues.Count && i < all.Length; i++ ) {
                if ( traitValues[i] != 0 ) { traits[all[i]] = traitValues[i]; }
            }
            Publish();
        }

        private void Publish() {
            meters.Hunger = Mathf.Clamp( meters.Hunger, 0f, 100f );
            meters.Energy = Mathf.Clamp( meters.Energy, 0f, 100f );
            meters.Fun = Mathf.Clamp( meters.Fun, 0f, 100f );
            meters.Suspicion = Mathf.Clamp( meters.Suspicion, 0f, 100f );
            if ( meters.Hunger == raised.Hunger && meters.Energy == raised.Energy
                && meters.Fun == raised.Fun && meters.Suspicion == raised.Suspicion ) { return; }
            raised = meters;
            metersChanged.Raise( meters );
        }
    }
}
