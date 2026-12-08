using System.Collections.Generic;
using UnityEngine;
using TroUble.Audio;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;
using TroUble.Player;

namespace TroUble.AI {
    /// <summary>
    /// A parent's day. Follows a ScheduleData by the game clock: at each entry's hour she walks to its waypoint and
    /// does its activity (stand, sit, patrol, sleep, leave for work, call bedtime, check your room). Room doors on
    /// her path open as she reaches them and close behind her. When the clock jumps (a card, school, the next
    /// morning) she is simply already where the schedule says, lights included.
    ///
    /// Noticing is the same as before: when the player's misbehaviour catches her eye she stops and turns to look,
    /// and once she is sure (Perception.Spotted) the player is caught. Asleep or away, she sees nothing.
    ///
    /// An errand (a Distraction: the router's down, a cup smashed) pulls her off the schedule: she gets up, walks over,
    /// deals with it, maybe goes and looks in on the kid, then picks the schedule up where it is by now.
    /// </summary>
    public class ParentAI : MonoBehaviour {
        /// <summary>Something to go and deal with, off the schedule.</summary>
        public class Errand {
            /// <summary>Where to stand while fixing it, facing the way it faces.</summary>
            public Transform Spot;
            public float WorkTime;
            /// <summary>Said on getting up. Empty = her DistractionFound bark.</summary>
            public string FoundLine;
            /// <summary>Said when it's fixed (optional).</summary>
            public string FixedLine;
            /// <summary>Afterwards, go to your door and look in (the same trick twice in a day).</summary>
            public bool CheckOnYou;
            /// <summary>Walking pace while on it (angry = faster).</summary>
            public float Pace = 1f;
            /// <summary>Got there: starting the fix.</summary>
            public System.Action Arrived;
            /// <summary>Fixed. Also called if the errand is cut short (the clock jumped), so nothing stays broken.</summary>
            public System.Action Done;
        }

        private enum Leg { Walk, Work, WalkToYou, LookIn }

        [SerializeField] private ScheduleData schedule;
        [SerializeField] private DayPlan plan;

        [Header( "Body" )]
        [SerializeField] private NPCAgent agent;
        [SerializeField] private NPCAnimator body;
        [SerializeField] private Speaker speaker;
        [SerializeField] private Footsteps footsteps;
        [Tooltip( "The model. Switched off while asleep or away." )]
        [SerializeField] private GameObject visual;
        [SerializeField] private Collider bodyCollider;
        [Tooltip( "Perception's eye: it drops to sitting height on a chair." )]
        [SerializeField] private Transform eye;
        [SerializeField] private float standEyeHeight = 1.62f;
        [SerializeField] private float sitEyeHeight = 1.15f;
        [Tooltip( "Optional. The shape under the duvet while she sleeps." )]
        [SerializeField] private GameObject sleepingLump;

        [Header( "Moving" )]
        [SerializeField] private float turnSpeed = 240f;
        [Tooltip( "Seconds she stands at each patrol stop." )]
        [SerializeField] private float patrolWait = 5f;
        [Tooltip( "Seconds to settle into a seat." )]
        [SerializeField] private float sitTime = 0.6f;
        [Tooltip( "A door on her path opens when she is this close to it." )]
        [SerializeField] private float doorReach = 1.1f;
        [Tooltip( "A door she opened closes again once she is this far past it." )]
        [SerializeField] private float doorRelease = 1.8f;
        [Tooltip( "Clock moving more than this many hours at once (a card, school, a debug key) = be there already." )]
        [SerializeField] private float warpAfterHours = 0.17f;

        [Header( "Noticing the player" )]
        [SerializeField] private Perception perception;
        [SerializeField] private CatchChannel playerCaught;
        [SerializeField] private float noticeAt = 0.2f;

        [Header( "Calls and the room check" )]
        [SerializeField] private PlayerAnchor player;
        [Tooltip( "Your bedroom: in it and lying in bed is what she wants to see." )]
        [SerializeField] private Bounds yourRoom = new( new Vector3( 2.25f, 4.2f, 7.5f ), new Vector3( 4.5f, 2.8f, 5f ) );
        [Tooltip( "Seconds she lingers after calling bedtime or looking into your room." )]
        [SerializeField] private float lingerTime = 3f;
        [SerializeField] private FloatChannel suspicionRaised;

        [Header( "Dozing (Doze entries)" )]
        [Tooltip( "Seconds seated before the eyes close." )]
        [SerializeField] private float dozeAfter = 25f;
        [Tooltip( "Woken up, seconds before nodding off again." )]
        [SerializeField] private float redozeAfter = 45f;
        [Tooltip( "Noises (footsteps, creaks) within their radius wake a dozer. Leave empty to sleep through anything." )]
        [SerializeField] private NoiseChannel noiseMade;
        [SerializeField, Range( 0f, 1f )] private float snoreVolume = 0.5f;
        [SerializeField] private UnityEngine.Audio.AudioMixerGroup snoreOutput;
        [SerializeField] private List<string> wokenLines = new() { "Hm? I'm awake. I'm watching this.", "Wha-- who's there?", "I wasn't asleep." };

        [Header( "Channels" )]
        [SerializeField] private ClockChannel clockTicked;

        private static readonly List<Door> doors = new();
        private static readonly Dictionary<Door, Vector3> doorCenters = new();

        private readonly List<ScheduleEntry> entries = new();
        private readonly List<Waypoint> stops = new();
        private readonly HashSet<Door> doorsOnPath = new();
        private readonly HashSet<Door> openedByMe = new();

        private bool hasTime;
        private int day;
        private float hour;
        private int entryIndex = -1;
        private int pinned = -1;       // held at this entry whatever the clock says (at the table until dinner's over)
        private int stopIndex;
        private bool arrived;
        private bool done;
        private float timer;
        private bool alerted;
        private float pathCheck;
        private bool seating;
        private float seatT;
        private Vector3 seatFromPos;
        private Quaternion seatFromRot;

        public ScheduleEntry Current => entryIndex >= 0 ? entries[entryIndex] : default;
        public bool IsSitting { get; private set; }
        public bool IsHidden { get; private set; }
        public bool Arrived => arrived;
        /// <summary>The last room check's verdict, for tests: "in bed", "out of bed" or "empty".</summary>
        public string LastRoomCheck { get; private set; }
        /// <summary>She just looked into your room: "in bed", "out of bed" or "empty" (for the cookie questions).</summary>
        public event System.Action<string> RoomChecked;

        [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
        private static void ResetStatics() { doors.Clear(); doorCenters.Clear(); }

        private Light[] ownLights = System.Array.Empty<Light>();
        private bool dozing;
        private float dozeTimer;
        private Waypoint seat;
        private AudioSource snore;
        private TVSet watching;
        private Errand errand;
        private Leg leg;

        /// <summary>Off the schedule, dealing with something.</summary>
        /// <summary>Nodded off in their seat: eyes shut, snoring.</summary>
        public bool Dozing => dozing;
        public bool OnErrand => errand != null;
        public Errand CurrentErrand => errand;
        /// <summary>Home, awake, not mid-call or mid-check, not already busy, not at dinner: someone who can go and see.</summary>
        public bool Available => hasTime && entries.Count > 0 && !IsHidden && errand == null && !Blocking && !dozing && pinned < 0;
        /// <summary>The TV she's watching, or null.</summary>
        public TVSet Watching => watching;
        /// <summary>For tests: what the errand is doing ("Walk", "Work", "WalkToYou", "LookIn") or "".</summary>
        public string ErrandLeg => errand == null ? "" : leg.ToString();

        /// <summary>Drop what she's doing and go deal with this. False if she can't right now (asleep, away, busy).</summary>
        public bool RunErrand( Errand e ) {
            if ( !Available || e == null || e.Spot == null ) { return false; }
            errand = e;
            leg = Leg.Walk;
            alerted = false;
            seating = false;
            // Up off the seat, but the TV stays on: she means to come back to it.
            if ( IsSitting ) {
                SetSitting( false );
                agent.Warp( transform.position, transform.rotation );
            }
            if ( speaker != null ) {
                if ( !string.IsNullOrEmpty( e.FoundLine ) ) { speaker.SayLine( e.FoundLine ); }
                else { speaker.Say( BarkTrigger.DistractionFound, interrupt: true ); }
            }
            agent.SetPace( e.Pace );
            agent.GoTo( e.Spot.position );
            pathCheck = 0f;
            return true;
        }

        /// <summary>She can see the player right now, and they're within radius of this point (blame).</summary>
        public bool SeesPlayerNear( Vector3 point, float radius ) {
            if ( IsHidden || !perception.enabled || player == null || !player.IsSet ) { return false; }
            Vector3 p = player.Controller.transform.position;
            return Vector3.Distance( p, point ) <= radius && perception.CanSeePlayer();
        }

        /// <summary>Say a line out loud (blame, a grumble).</summary>
        public void SayLine( string line ) { if ( speaker != null && !string.IsNullOrEmpty( line ) ) { speaker.SayLine( line ); } }

        // ---- Dinner and a late visit (the DayDirector asks for these) ----

        /// <summary>Held at one entry (the dinner table) by PinTo.</summary>
        public bool Pinned => pinned >= 0;
        /// <summary>Sitting where she's meant to be, settled in (not still easing onto the chair, not off on an errand).</summary>
        public bool Seated => IsSitting && !seating && errand == null && entryIndex == Wanted && IsSeat( Current.Activity );

        /// <summary>
        /// Family dinner: drop whatever she's doing, go and sit in her seat from the schedule entry in effect at
        /// `hour`, and stay there whatever the clock says until Unpin. False if that entry isn't a seat (she's out).
        /// </summary>
        public bool PinTo( float atHour ) {
            if ( entries.Count == 0 ) { return false; }
            int index = IndexAt( atHour );
            if ( !IsSeat( entries[index].Activity ) ) { return false; }
            pinned = index;
            if ( errand != null ) { EndErrand( true ); }
            else if ( entryIndex != pinned ) { Begin( pinned ); }
            return true;
        }

        /// <summary>Dinner's over: back to the schedule.</summary>
        public void Unpin() { pinned = -1; }

        /// <summary>At the pinned seat right now, without the walk (she was taking too long).</summary>
        public void SnapToSeat() {
            if ( pinned < 0 ) { return; }
            EndErrand( false );
            Snap( pinned );
        }

        /// <summary>
        /// Standing in your doorway, looking in (woken up or not, she wants a word). After `seconds` of game time she
        /// goes back to her schedule. False if there's no YourDoor waypoint.
        /// </summary>
        public bool StandInYourDoorway( float seconds ) {
            Waypoint door = Waypoint.Find( "YourDoor" );
            if ( door == null ) { return false; }
            EndErrand( false );
            GetUp( false );
            Hide( false, false );
            alerted = false;
            errand = new Errand { Spot = door.transform };
            leg = Leg.LookIn;
            timer = seconds;
            agent.Warp( door.ApproachPoint, door.transform.rotation );
            return true;
        }

        private void Awake() {
            ownLights = GetComponentsInChildren<Light>( true );
            if ( schedule != null ) { entries.AddRange( schedule.Entries ); }
            entries.Sort( ( a, b ) => a.StartHour.CompareTo( b.StartHour ) );
        }

        private void OnEnable() {
            clockTicked.Subscribe( OnClock );
            perception.Spotted += OnSpotted;
            if ( noiseMade != null ) { noiseMade.Subscribe( OnNoise ); }
        }

        private void OnDisable() {
            clockTicked.Unsubscribe( OnClock );
            perception.Spotted -= OnSpotted;
            if ( noiseMade != null ) { noiseMade.Unsubscribe( OnNoise ); }
            StopDozing( false );
        }

        private void Start() { FindDoors(); }

        // Room doors (not cabinets), with where their middle is while closed.
        private static void FindDoors() {
            if ( doors.Count > 0 ) { return; }
            foreach ( Door door in FindObjectsByType<Door>( FindObjectsSortMode.None ) ) {
                if ( !door.ParentsUse ) { continue; }
                doors.Add( door );
                doorCenters[door] = new Vector3( door.Doorway.x, door.transform.position.y, door.Doorway.z );
            }
        }

        // ---- The clock: follow the schedule, or jump straight to it ----

        private void OnClock( ClockTime time ) {
            bool jump = !hasTime || time.Day != day || Mathf.Abs( time.Hour - hour ) > warpAfterHours;
            hasTime = true;
            day = time.Day;
            hour = time.Hour;
            if ( jump ) { EndErrand( false ); }
            if ( jump && entries.Count > 0 ) { Snap( Wanted ); }
        }

        // The entry to be doing: the pinned one (dinner), else whatever the clock says.
        private int Wanted => pinned >= 0 ? pinned : IndexAt( hour );

        // The entry in effect: the latest one that has started. Before the first, last night's last entry.
        private int IndexAt( float h ) {
            int index = entries.Count - 1;
            for ( int i = 0; i < entries.Count; i++ ) {
                if ( entries[i].StartHour <= h ) { index = i; }
            }
            return index;
        }

        // A bedtime call or a room check is finished before she moves on, even if she got there late.
        private bool Blocking => entryIndex >= 0 && !done
            && ( Current.Activity == ParentActivity.BedtimeCall || Current.Activity == ParentActivity.RoomCheck );

        private void Update() {
            if ( !hasTime || entries.Count == 0 || Time.deltaTime <= 0f ) { return; }

            int wanted = Wanted;
            if ( wanted != entryIndex && !Blocking && errand == null ) { Begin( wanted ); }
            if ( IsHidden ) { return; }

            UpdateDoors();
            if ( seating ) { Settle(); }
            TickDoze();

            // Something caught her eye: stop and turn toward it until she loses interest. (Seated, she just looks.)
            if ( perception.enabled && perception.Awareness >= noticeAt && !IsSitting ) {
                if ( !alerted ) {
                    alerted = true;
                    agent.Stop();
                }
                agent.Face( perception.LastKnownPosition - transform.position, turnSpeed * Time.deltaTime );
                return;
            }
            if ( alerted ) {
                alerted = false;
                if ( errand != null ) { ResumeErrandWalk(); }
                else if ( !arrived && stops.Count > 0 ) { WalkTo( stops[stopIndex] ); }
            }
            if ( errand != null ) { TickErrand(); return; }

            if ( stops.Count == 0 ) { return; }
            if ( !arrived ) {
                if ( !agent.HasArrived ) { return; }
                arrived = true;
                Arrive();
            }
            Stay();
        }

        // A new entry starts: get up, come back into the house if away, and head for the first waypoint.
        private void Begin( int index ) {
            entryIndex = index;
            ScheduleEntry e = Current;
            Resolve( e );
            // Already in this seat (sitting on into a doze, or back after a doze): stay put.
            if ( IsSitting && IsSeat( e.Activity ) && stops.Count > 0 && stops[0] == seat && errand == null ) {
                stopIndex = 0;
                arrived = true;
                done = true;
                dozeTimer = dozeAfter;
                if ( e.Activity != ParentActivity.Doze ) { StopDozing( false ); }
                return;
            }
            // Heading back to the seat in front of the TV she left on (after an errand): leave it on.
            bool sameTv = IsSeat( e.Activity ) && stops.Count > 0 && stops[0].Tv != null && stops[0].Tv == watching;
            GetUp( true, sameTv );
            Hide( false, false );
            alerted = false;
            if ( e.Sound != null ) { e.Sound.PlayAt( transform.position ); }

            stopIndex = 0;
            arrived = false;
            done = stops.Count == 0;
            if ( stops.Count > 0 ) { WalkTo( stops[0] ); }
        }

        // The clock jumped: be at this entry's waypoint already, doing its thing. Lights end up as the day left them.
        private void Snap( int index ) {
            entryIndex = index;
            ScheduleEntry e = Current;
            ReplayLights();
            GetUp( false );
            Hide( false, false );
            alerted = false;
            openedByMe.Clear();
            doorsOnPath.Clear();

            Resolve( e );
            stopIndex = 0;
            arrived = true;
            done = true;
            if ( stops.Count == 0 ) { return; }
            Waypoint w = stops[0];
            switch ( e.Activity ) {
                case ParentActivity.Sit:
                case ParentActivity.Doze:
                    agent.Release();
                    transform.SetPositionAndRotation( w.transform.position, w.transform.rotation );
                    SetSitting( true );
                    seat = w;
                    WatchTV( w.Tv, false );
                    // Jumped into the middle of it: already asleep.
                    if ( e.Activity == ParentActivity.Doze ) { StartDozing(); }
                    break;
                case ParentActivity.Sleep:
                case ParentActivity.Away:
                    agent.Warp( w.transform.position, w.transform.rotation );
                    Hide( true, e.Activity == ParentActivity.Sleep );
                    break;
                default:
                    agent.Warp( w.transform.position, w.transform.rotation );
                    timer = patrolWait;
                    break;
            }
        }

        private void Resolve( ScheduleEntry e ) {
            stops.Clear();
            if ( string.IsNullOrEmpty( e.WaypointId ) ) { return; }
            foreach ( string id in e.WaypointId.Split( ',' ) ) {
                Waypoint w = Waypoint.Find( id );
                if ( w != null ) { stops.Add( w ); }
                else { Debug.LogWarning( $"{name}: no waypoint called \"{id.Trim()}\"", this ); }
            }
        }

        private void WalkTo( Waypoint w ) {
            agent.GoTo( w.ApproachPoint );
            pathCheck = 0f;
        }

        // ---- Arriving and staying ----

        private void Arrive() {
            ScheduleEntry e = Current;
            Waypoint w = stops[stopIndex];
            SetLight( w, e.Light, true );
            if ( e.Speak && speaker != null ) { speaker.Say( e.Bark, interrupt: true ); }
            timer = e.Activity == ParentActivity.Patrol ? patrolWait : lingerTime;

            switch ( e.Activity ) {
                case ParentActivity.Sit:
                case ParentActivity.Doze:
                    agent.Release();
                    seat = w;
                    dozeTimer = dozeAfter;
                    seatFromPos = transform.position;
                    seatFromRot = transform.rotation;
                    seatT = 0f;
                    seating = true;
                    SetSitting( true );
                    WatchTV( w.Tv, true );
                    done = true;
                    break;
                case ParentActivity.Sleep:
                case ParentActivity.Away:
                    Hide( true, e.Activity == ParentActivity.Sleep );
                    done = true;
                    break;
                case ParentActivity.RoomCheck:
                    CheckRoom();
                    break;
                case ParentActivity.BedtimeCall:
                    break;
                default:
                    done = true;
                    break;
            }
        }

        private void Stay() {
            ScheduleEntry e = Current;
            if ( IsSitting || IsHidden ) { return; }
            agent.Face( stops[stopIndex].transform.forward, turnSpeed * Time.deltaTime );

            timer -= Time.deltaTime;
            if ( timer > 0f ) { return; }
            if ( e.Activity == ParentActivity.BedtimeCall || e.Activity == ParentActivity.RoomCheck ) { done = true; }
            if ( e.Activity == ParentActivity.Patrol && stops.Count > 1 ) {
                stopIndex = ( stopIndex + 1 ) % stops.Count;
                arrived = false;
                WalkTo( stops[stopIndex] );
            }
        }

        // Ease from where she stopped walking onto the seat.
        private void Settle() {
            seatT = Mathf.Min( 1f, seatT + Time.deltaTime / sitTime );
            Transform seat = stops.Count > 0 ? stops[0].transform : transform;
            float t = Mathf.SmoothStep( 0f, 1f, seatT );
            transform.SetPositionAndRotation( Vector3.Lerp( seatFromPos, seat.position, t ), Quaternion.Slerp( seatFromRot, seat.rotation, t ) );
            if ( seatT >= 1f ) { seating = false; }
        }

        // Mom looks into your room: in bed is good, up is suspicious, gone (or hiding) is worse.
        private void CheckRoom() {
            if ( player == null || !player.IsSet ) { LastRoomCheck = "empty"; return; }
            bool inRoom = yourRoom.Contains( player.Controller.transform.position );
            BarkTrigger bark;
            float suspicion;
            // Lying down is only possible in your own bed, so that always counts as in bed.
            if ( player.Interactor.IsLyingDown ) {
                LastRoomCheck = "in bed";
                bark = BarkTrigger.RoomCheckInBed;
                suspicion = 0f;
            } else if ( inRoom && !player.Interactor.IsHidden ) {
                LastRoomCheck = "out of bed";
                bark = BarkTrigger.RoomCheckOutOfBed;
                suspicion = plan.RoomCheckOutOfBedSuspicion;
            } else {
                LastRoomCheck = "empty";
                bark = BarkTrigger.RoomCheckEmpty;
                suspicion = plan.RoomCheckEmptySuspicion;
            }
            if ( speaker != null ) { speaker.Say( bark, interrupt: true ); }
            if ( suspicion > 0f && suspicionRaised != null ) { suspicionRaised.Raise( suspicion ); }
            RoomChecked?.Invoke( LastRoomCheck );
        }

        // ---- Sitting, hiding, lights ----

        private void SetSitting( bool sitting ) {
            IsSitting = sitting;
            if ( body != null ) { body.Sitting = sitting; }
            if ( footsteps != null ) { footsteps.enabled = !sitting && !IsHidden; }
            if ( eye != null ) {
                Vector3 p = eye.localPosition;
                p.y = sitting ? sitEyeHeight : standEyeHeight;
                eye.localPosition = p;
            }
        }

        // Standing up puts her back on the NavMesh right beside the seat, and switches off the TV she was watching
        // (with a click, unless the clock jumped), unless she's keeping it on to come straight back.
        private void GetUp( bool click = true, bool keepTv = false ) {
            seating = false;
            StopDozing( false );
            if ( !keepTv ) { WatchTV( null, click ); }
            if ( !IsSitting ) { return; }
            SetSitting( false );
            seat = null;
            agent.Warp( transform.position, transform.rotation );
        }

        // ---- Dozing ----

        private static bool IsSeat( ParentActivity a ) => a == ParentActivity.Sit || a == ParentActivity.Doze;

        private void TickDoze() {
            if ( dozing || !IsSitting || seating || errand != null || entryIndex < 0 || Current.Activity != ParentActivity.Doze ) { return; }
            dozeTimer -= Time.deltaTime;
            if ( dozeTimer <= 0f ) { StartDozing(); }
        }

        private void StartDozing() {
            if ( dozing ) { return; }
            dozing = true;
            perception.enabled = false;
            foreach ( Light l in ownLights ) { if ( l != null ) { l.enabled = false; } }
            if ( snore == null ) {
                Transform head = eye != null ? eye : transform;
                snore = head.gameObject.AddComponent<AudioSource>();
                snore.clip = ProceduralSound.Get( ProceduralSound.Kind.Snore );
                snore.loop = true;
                snore.playOnAwake = false;
                snore.spatialBlend = 1f;
                snore.rolloffMode = AudioRolloffMode.Linear;
                snore.minDistance = 1f;
                snore.maxDistance = 13f;
                snore.dopplerLevel = 0f;
                snore.outputAudioMixerGroup = snoreOutput;
                SoundOcclusion.Attach( snore );
            }
            snore.volume = snoreVolume;
            snore.time = Random.Range( 0f, snore.clip.length * 0.9f );
            snore.Play();
        }

        // Awake again: eyes open. Startled = woken by a noise (a grumble, then they nod off again later).
        private void StopDozing( bool startled ) {
            if ( !dozing ) { return; }
            dozing = false;
            if ( !IsHidden ) {
                perception.enabled = true;
                foreach ( Light l in ownLights ) { if ( l != null ) { l.enabled = true; } }
            }
            if ( snore != null ) { snore.Stop(); }
            dozeTimer = redozeAfter;
            if ( startled && wokenLines.Count > 0 ) { SayLine( wokenLines[Random.Range( 0, wokenLines.Count )] ); }
        }

        private void OnNoise( NoiseEvent e ) {
            if ( !dozing ) { return; }
            if ( Vector3.Distance( e.Position, transform.position ) <= e.Radius ) { StopDozing( true ); }
        }

        /// <summary>For tests: drop off now (as if dozeAfter had passed).</summary>
        public void DozeNow() { if ( IsSitting && entryIndex >= 0 && Current.Activity == ParentActivity.Doze ) { StartDozing(); } }

        private void WatchTV( TVSet tv, bool click ) {
            if ( tv == watching ) { return; }
            if ( watching != null ) { watching.Watch( this, false, click ); }
            watching = tv;
            if ( tv != null ) { tv.Watch( this, true, click ); }
        }

        private void Hide( bool hidden, bool lump ) {
            if ( hidden == IsHidden && ( sleepingLump == null || sleepingLump.activeSelf == ( hidden && lump ) ) ) { return; }
            IsHidden = hidden;
            if ( visual != null ) { visual.SetActive( !hidden ); }
            // Her own glow (the faint vision spill) goes with her: an away parent parked by the front door must not
            // light it up all afternoon, and a sleeping one must not light the bedroom.
            foreach ( Light l in ownLights ) { if ( l != null ) { l.enabled = !hidden; } }
            if ( bodyCollider != null ) { bodyCollider.enabled = !hidden; }
            perception.enabled = !hidden;
            if ( footsteps != null ) { footsteps.enabled = !hidden && !IsSitting; }
            if ( sleepingLump != null ) { sleepingLump.SetActive( hidden && lump ); }
            if ( hidden ) {
                agent.Stop();
                if ( speaker != null ) { speaker.StopTalking(); }
            }
        }

        private static void SetLight( Waypoint w, LightChange change, bool click ) {
            if ( w == null || w.RoomLight == null || change == LightChange.Leave ) { return; }
            w.RoomLight.SetOn( change == LightChange.On, click );
        }

        // After a jump, work out what the lights she touches would be by now: run through the last 24 hours of
        // entries in order (the ones later than now happened yesterday) and keep the last word on each light.
        private void ReplayLights() {
            Dictionary<LightSwitch, bool> state = new();
            for ( int pass = 0; pass < 2; pass++ ) {
                foreach ( ScheduleEntry e in entries ) {
                    bool yesterday = e.StartHour > hour;
                    if ( ( pass == 0 ) != yesterday || e.Light == LightChange.Leave ) { continue; }
                    string first = string.IsNullOrEmpty( e.WaypointId ) ? null : e.WaypointId.Split( ',' )[0];
                    Waypoint w = Waypoint.Find( first );
                    if ( w != null && w.RoomLight != null ) { state[w.RoomLight] = e.Light == LightChange.On; }
                }
            }
            foreach ( var pair in state ) { pair.Key.SetOn( pair.Value, false ); }
        }

        // ---- Doors: open the ones on her way as she reaches them, close them behind her ----

        private void UpdateDoors() {
            pathCheck -= Time.deltaTime;
            if ( pathCheck <= 0f ) {
                pathCheck = 0.3f;
                doorsOnPath.Clear();
                Vector3[] corners = agent.Corners;
                for ( int i = 0; i + 1 < corners.Length; i++ ) {
                    foreach ( Door door in doors ) {
                        if ( DistanceToSegment( doorCenters[door], corners[i], corners[i + 1] ) < 0.5f ) { doorsOnPath.Add( door ); }
                    }
                }
            }

            Vector3 here = transform.position;
            foreach ( Door door in doors ) {
                Vector3 c = doorCenters[door];
                bool sameFloor = Mathf.Abs( c.y - here.y ) < 1.2f;
                float d = Vector2.Distance( new Vector2( c.x, c.z ), new Vector2( here.x, here.z ) );
                if ( sameFloor && d < doorReach && doorsOnPath.Contains( door ) && !door.IsOpen ) {
                    door.SetOpen( true );
                    openedByMe.Add( door );
                } else if ( ( d > doorRelease || !sameFloor ) && openedByMe.Contains( door ) ) {
                    openedByMe.Remove( door );
                    if ( door.IsOpen ) { door.SetOpen( false ); }
                }
            }
        }

        private static float DistanceToSegment( Vector3 p, Vector3 a, Vector3 b ) {
            if ( Mathf.Abs( p.y - a.y ) > 1.2f && Mathf.Abs( p.y - b.y ) > 1.2f ) { return float.MaxValue; }
            Vector2 p2 = new( p.x, p.z ), a2 = new( a.x, a.z ), b2 = new( b.x, b.z );
            Vector2 ab = b2 - a2;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01( Vector2.Dot( p2 - a2, ab ) / ab.sqrMagnitude ) : 0f;
            return Vector2.Distance( p2, a2 + ab * t );
        }

        // ---- Errands ----

        private void ResumeErrandWalk() {
            if ( leg == Leg.Walk ) { agent.GoTo( errand.Spot.position ); }
            else if ( leg == Leg.WalkToYou ) {
                Waypoint door = Waypoint.Find( "YourDoor" );
                if ( door != null ) { agent.GoTo( door.ApproachPoint ); }
            }
        }

        private void TickErrand() {
            switch ( leg ) {
                case Leg.Walk:
                    if ( !agent.HasArrived ) { return; }
                    leg = Leg.Work;
                    timer = errand.WorkTime;
                    errand.Arrived?.Invoke();
                    return;
                case Leg.Work:
                    agent.Face( errand.Spot.forward, turnSpeed * Time.deltaTime );
                    timer -= Time.deltaTime;
                    if ( timer > 0f ) { return; }
                    Errand e = errand;
                    e.Done?.Invoke();
                    e.Done = null;
                    if ( !string.IsNullOrEmpty( e.FixedLine ) ) { SayLine( e.FixedLine ); }
                    Waypoint door = e.CheckOnYou ? Waypoint.Find( "YourDoor" ) : null;
                    if ( door == null ) { EndErrand( true ); return; }
                    // The same trick twice: now she goes and sees where you are.
                    if ( speaker != null ) { speaker.Say( BarkTrigger.SameTrickTwice, interrupt: true ); }
                    leg = Leg.WalkToYou;
                    agent.GoTo( door.ApproachPoint );
                    pathCheck = 0f;
                    return;
                case Leg.WalkToYou:
                    if ( !agent.HasArrived ) { return; }
                    leg = Leg.LookIn;
                    timer = lingerTime;
                    CheckRoom();
                    return;
                case Leg.LookIn:
                    Waypoint d = Waypoint.Find( "YourDoor" );
                    if ( d != null ) { agent.Face( d.transform.forward, turnSpeed * Time.deltaTime ); }
                    timer -= Time.deltaTime;
                    if ( timer <= 0f ) { EndErrand( true ); }
                    return;
            }
        }

        // Back to the schedule, wherever it has got to. Cut short (the clock jumped): the thing gets fixed anyway.
        private void EndErrand( bool resume ) {
            if ( errand == null ) { return; }
            Errand e = errand;
            errand = null;
            agent.SetPace( 1f );
            e.Done?.Invoke();
            e.Done = null;
            if ( resume && entries.Count > 0 ) { Begin( Wanted ); }
        }

        private void OnSpotted( Vector3 where ) {
            playerCaught.Raise( new CatchReport { Reason = CatchReason.Seen, Item = null, Where = where } );
        }

        private void OnDrawGizmosSelected() {
            Gizmos.color = new Color( 0.4f, 0.9f, 0.4f, 0.6f );
            Gizmos.DrawWireCube( yourRoom.center, yourRoom.size );
        }
    }
}
