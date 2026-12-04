using System.Collections.Generic;
using UnityEngine;
using TroUble.AI;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;

namespace TroUble.Rules {
    /// <summary>
    /// Something to do in your free time: watch TV, draw, read comics, play your brother's handheld. Hold Use for a
    /// session and your Fun goes up; the same thing again the same day is a bit less fun each time.
    /// Optional extras, set per activity:
    ///   a TV that comes on while you watch; things shown only while you're at it (a lit screen);
    ///   a looping sound and noise parents can hear (a dozing parent wakes);
    ///   traits the first time each day (drawing: Creativity; his console: Brother Bond goes down);
    ///   company: doing it while a parent does the same (Dad on the couch at the same TV) adds a trait once a day;
    ///   something left behind (each day's drawing, on your desk).
    /// </summary>
    public class FreeTimeActivity : MonoBehaviour, IPriorityInteractable, IHoldFeedback {
        [SerializeField] private string prompt = "Watch TV";
        [SerializeField] private float holdTime = 8f;
        [Tooltip( "Fun from the first session today." )]
        [SerializeField] private float fun = 18f;
        [Tooltip( "Each session after that today gives this much of the one before." )]
        [SerializeField, Range( 0f, 1f )] private float repeatFactor = 0.6f;
        [SerializeField] private List<TraitDelta> firstTimeEachDay = new();
        [Tooltip( "Said on the note line when the session ends, the first time each day (\"Your brother's going to know.\")." )]
        [SerializeField] private string firstTimeNote = "";

        [Header( "While you're at it" )]
        [SerializeField] private TVSet tv;
        [SerializeField] private GameObject[] whileActive = new GameObject[0];
        [SerializeField] private ProceduralSound.Kind loop = ProceduralSound.Kind.None;
        [SerializeField, Range( 0f, 1f )] private float loopVolume = 0.4f;
        [SerializeField] private float loopMaxDistance = 12f;
        [SerializeField] private UnityEngine.Audio.AudioMixerGroup output;
        [Tooltip( "Noise made every second while at it (0 = silent). A dozing parent this close wakes up." )]
        [SerializeField] private float noiseRadius;
        [SerializeField] private NoiseChannel noiseMade;

        [Header( "Company" )]
        [Tooltip( "Parents who might be doing the same (sitting at the same TV, awake)." )]
        [SerializeField] private List<ParentAI> company = new();
        [SerializeField] private List<TraitDelta> companyOncePerDay = new();
        [SerializeField] private float companyFunBonus = 6f;

        [Header( "Left behind" )]
        [Tooltip( "Each day's first session leaves one of these behind (shown in order): today's drawing." )]
        [SerializeField] private GameObject[] leftBehind = new GameObject[0];

        [Header( "Wiring" )]
        [SerializeField] private PlayerStats stats;
        [SerializeField] private ClockChannel clockTicked;

        private int day = -1;
        private int sessionsToday;
        private bool companyToday;
        private int leftCount;
        private AudioSource source;
        private float noiseTimer;
        private bool active;

        public string Prompt => prompt;
        public float HoldTime => holdTime;
        public int Priority => 5;
        /// <summary>For tests.</summary>
        public int SessionsToday => sessionsToday;
        public bool Active => active;
        public int LeftCount => leftCount;

        private void Awake() {
            foreach ( GameObject g in whileActive ) { if ( g != null ) { g.SetActive( false ); } }
            if ( loop != ProceduralSound.Kind.None ) {
                source = gameObject.AddComponent<AudioSource>();
                source.clip = ProceduralSound.Get( loop );
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 0.8f;
                source.maxDistance = loopMaxDistance;
                source.dopplerLevel = 0f;
                source.volume = loopVolume;
                source.outputAudioMixerGroup = output;
                TroUble.Audio.SoundOcclusion.Attach( source );
            }
        }

        private void OnEnable() { if ( clockTicked != null ) { clockTicked.Subscribe( OnClock ); } }
        private void OnDisable() { if ( clockTicked != null ) { clockTicked.Unsubscribe( OnClock ); } SetActive( false ); }

        private void OnClock( ClockTime time ) {
            if ( time.Day == day ) { return; }
            day = time.Day;
            sessionsToday = 0;
            companyToday = false;
        }

        public bool CanInteract( IInteractor who ) => !who.IsHidden;

        public void HoldStarted( IInteractor who ) { SetActive( true ); }
        public void HoldStopped( IInteractor who, bool finished ) { SetActive( false ); }

        private void SetActive( bool on ) {
            if ( active == on ) { return; }
            active = on;
            if ( tv != null ) { tv.Watch( this, on ); }
            foreach ( GameObject g in whileActive ) { if ( g != null ) { g.SetActive( on ); } }
            if ( source != null ) { if ( on ) { source.Play(); } else { source.Stop(); } }
            noiseTimer = 0f;
        }

        private void Update() {
            if ( !active || noiseRadius <= 0f || noiseMade == null ) { return; }
            noiseTimer -= Time.deltaTime;
            if ( noiseTimer > 0f ) { return; }
            noiseTimer = 1f;
            noiseMade.Raise( new NoiseEvent { Position = transform.position, Radius = noiseRadius, Source = name } );
        }

        // A session done.
        public void Interact( IInteractor who ) {
            float gained = fun * Mathf.Pow( repeatFactor, sessionsToday );
            bool first = sessionsToday == 0;
            sessionsToday++;
            if ( first ) {
                stats.AddTraits( firstTimeEachDay );
                if ( !string.IsNullOrEmpty( firstTimeNote ) && who.Items is Player.Inventory inv ) { inv.Say( firstTimeNote ); }
                if ( leftCount < leftBehind.Length && leftBehind[leftCount] != null ) { leftBehind[leftCount].SetActive( true ); leftCount++; }
            }
            if ( !companyToday && WithCompany() ) {
                companyToday = true;
                stats.AddTraits( companyOncePerDay );
                gained += companyFunBonus;
            }
            stats.Add( MeterType.Boredom, gained );
        }

        private bool WithCompany() {
            foreach ( ParentAI p in company ) {
                if ( p != null && p.IsSitting && !p.Dozing && tv != null && p.Watching == tv ) { return true; }
            }
            return false;
        }
    }
}
