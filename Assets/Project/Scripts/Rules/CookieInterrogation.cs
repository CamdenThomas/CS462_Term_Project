using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TroUble.AI;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;
using TroUble.Player;

namespace TroUble.Rules {
    /// <summary>
    /// "Who ate the cookie?" If the cookie went missing from the jar today, Mom asks about it when she looks in on
    /// you at bedtime. You can own up, blame your brother, blame Dad, or play dumb, and she weighs that against
    /// what she can see:
    ///   chocolate on your pants (hidden if you're under the covers), crumbs on your bedroom floor (you ate it
    ///   in your room), the cookie cabinet left open.
    /// A lie she can see through costs Suspicion, Family Trust and an extra chore. Owning up costs a little
    /// Suspicion, but if she had nothing on you, it earns some trust. Blaming your brother costs Brother Bond,
    /// believed or not. Once a day. If the cookie went missing she always asks before the day is over: at her room
    /// check if she finds you there, and otherwise when you go to sleep (the DayDirector has her wake you: AskNow).
    /// </summary>
    public class CookieInterrogation : MonoBehaviour {
        public enum Answer { Admit, Brother, Dad, NoIdea }

        [SerializeField] private ParentAI mom;
        [SerializeField] private PlayerAnchor player;
        [SerializeField] private PlayerStats stats;
        [SerializeField] private TaskBoard taskBoard;
        [Tooltip( "The extra chore for a lie she sees through." )]
        [SerializeField] private TaskData chore;
        [SerializeField] private ItemData cookie;
        [Tooltip( "The cookie on its plate in the cabinet: gone = someone took it." )]
        [SerializeField] private ItemPickup jar;
        [Tooltip( "The cookie cabinet's doors: left open = someone was in there." )]
        [SerializeField] private Door[] cabinetDoors;
        [SerializeField] private Bounds yourRoom = new( new Vector3( 2.25f, 4.2f, 7.5f ), new Vector3( 4.5f, 2.8f, 5f ) );
        [SerializeField] private Material crumbMaterial;
        [SerializeField] private LayerMask floorMask = 1;

        [Header( "Channels" )]
        [SerializeField] private DialogueChannel showDialogue;
        [SerializeField] private IntChannel dialogueChosen;
        [SerializeField] private ItemChannel itemEaten;
        [SerializeField] private ClockChannel clockTicked;

        [Header( "What it costs" )]
        [SerializeField] private float admitSuspicion = 5f;
        [SerializeField] private float doubtSuspicion = 10f;
        [SerializeField] private float lieSuspicion = 25f;
        [SerializeField] private float dadLieSuspicion = 20f;

        private PlayerInteractor hands;
        private Inventory inventory;
        private bool jarWasFull;
        private bool takenToday;
        private bool askedToday;
        private bool asking;
        private int day = -1;
        private int chosen = -1;
        private readonly List<GameObject> crumbs = new();

        /// <summary>For tests: what happened last time she asked.</summary>
        public string LastOutcome { get; private set; } = "";
        public int LastEvidence { get; private set; }
        public bool Asking => asking;
        public bool TakenToday => takenToday;
        public bool AskedToday => askedToday;
        public ParentAI Mom => mom;
        /// <summary>The cookie's gone today and she hasn't asked about it yet.</summary>
        public bool StillToAsk => takenToday && !askedToday && !asking && !JarFull && hands != null;

        private void OnEnable() {
            if ( mom != null ) { mom.RoomChecked += OnRoomChecked; }
            dialogueChosen.Subscribe( OnChosen );
            itemEaten.Subscribe( OnEaten );
            clockTicked.Subscribe( OnClock );
        }

        private void OnDisable() {
            if ( mom != null ) { mom.RoomChecked -= OnRoomChecked; }
            dialogueChosen.Unsubscribe( OnChosen );
            itemEaten.Unsubscribe( OnEaten );
            clockTicked.Unsubscribe( OnClock );
        }

        private IEnumerator Start() {
            // Keep our own references: the anchor empties while the game is frozen.
            while ( !player.IsSet ) { yield return null; }
            hands = player.Interactor;
            inventory = player.Inventory;
            jarWasFull = JarFull;
        }

        private bool JarFull => jar != null && jar.gameObject.activeSelf;

        // Watch the jar: the moment it empties, the cookie was taken today (yesterday's stashed cookie doesn't count).
        private void Update() {
            bool full = JarFull;
            if ( jarWasFull && !full ) { takenToday = true; }
            jarWasFull = full;
        }

        private void OnClock( ClockTime time ) {
            if ( time.Day == day ) { return; }
            day = time.Day;
            takenToday = false;
            askedToday = false;
            jarWasFull = JarFull;
            foreach ( GameObject c in crumbs ) { if ( c != null ) { Destroy( c ); } }   // vacuumed
            crumbs.Clear();
        }

        // Eating the cookie leaves crumbs where you stood.
        private void OnEaten( ItemData item ) {
            if ( item != cookie || player == null || !player.IsSet ) { return; }
            Vector3 at = player.Controller.transform.position;
            if ( Physics.Raycast( at + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 2f, floorMask, QueryTriggerInteraction.Ignore ) ) { at = hit.point; }
            crumbs.Add( MakeCrumbs( at ) );
        }

        private GameObject MakeCrumbs( Vector3 at ) {
            var root = new GameObject( "Crumbs" );
            root.transform.position = at;
            for ( int i = 0; i < 9; i++ ) {
                var c = GameObject.CreatePrimitive( PrimitiveType.Cube );
                Destroy( c.GetComponent<Collider>() );
                c.transform.SetParent( root.transform, false );
                float s = Random.Range( 0.008f, 0.02f );
                Vector2 o = Random.insideUnitCircle * 0.22f;
                c.transform.localPosition = new Vector3( o.x, s * 0.3f, o.y );
                c.transform.localRotation = Quaternion.Euler( 0f, Random.Range( 0f, 360f ), 0f );
                c.transform.localScale = new Vector3( s, s * 0.6f, s * 0.8f );
                if ( crumbMaterial != null ) { c.GetComponent<Renderer>().sharedMaterial = crumbMaterial; }
            }
            return root;
        }

        private void OnChosen( int index ) { chosen = index; }

        private void OnRoomChecked( string result ) {
            if ( asking || askedToday || !takenToday || JarFull || result == "empty" || hands == null ) { return; }
            // Holding it right in front of her: that's a catch, not a question.
            if ( inventory.VisibleContraband() == cookie ) { return; }
            StartCoroutine( Ask() );
        }

        /// <summary>Ask now (she woke you up for it). Waits until it's answered. Nothing if there's nothing to ask.</summary>
        public IEnumerator AskNow() {
            if ( !StillToAsk ) { yield break; }
            yield return Ask();
        }

        // ---- Evidence ----

        private bool StainSeen => inventory.Stained && !hands.IsLyingDown;   // under the covers she can't see your pants
        private bool CrumbsInRoom {
            get {
                foreach ( GameObject c in crumbs ) { if ( c != null && yourRoom.Contains( c.transform.position + Vector3.up * 0.05f ) ) { return true; } }
                return false;
            }
        }
        private bool CabinetOpen {
            get {
                if ( cabinetDoors == null ) { return false; }
                foreach ( Door d in cabinetDoors ) { if ( d != null && d.IsOpen ) { return true; } }
                return false;
            }
        }

        private IEnumerator Ask() {
            asking = true;
            askedToday = true;
            bool stain = StainSeen, crumbsHere = CrumbsInRoom, cabinet = CabinetOpen;
            int evidence = ( stain ? 3 : 0 ) + ( crumbsHere ? 2 : 0 ) + ( cabinet ? 1 : 0 );
            LastEvidence = evidence;

            string opener = stain ? "The cookie jar is empty. ...And what is that on your pants?"
                : crumbsHere ? "The cookie jar is empty. And there are crumbs all over your floor."
                : cabinet ? "Somebody left the cookie cabinet wide open. And the jar's empty."
                : "The cookie jar is empty. You wouldn't know anything about that, would you?";

            chosen = -1;
            showDialogue.Raise( new DialogueInfo {
                Speaker = "Mom",
                Line = opener,
                Options = new[] { "I ate it. Sorry.", "It was my brother.", "Maybe Dad ate it?", "No idea." }
            } );
            while ( chosen < 0 ) { yield return null; }
            var answer = ( Answer ) Mathf.Clamp( chosen, 0, 3 );

            var (reply, suspicion, trust, bond, extraChore) = Judge( answer, evidence, stain, crumbsHere );
            LastOutcome = $"{answer}: {reply}";
            if ( suspicion > 0f ) { stats.Add( MeterType.Suspicion, suspicion ); }
            if ( trust != 0 ) { stats.AddTrait( TraitType.FamilyTrust, trust ); }
            if ( bond != 0 ) { stats.AddTrait( TraitType.BrotherBond, bond ); }
            if ( extraChore && chore != null && taskBoard != null ) {
                bool todayToo = taskBoard.AddExtraChore( chore );
                reply += todayToo ? $" And you can {chore.DisplayName.ToLower()}." : $" And tomorrow you can {chore.DisplayName.ToLower()}.";
            }

            chosen = -1;
            showDialogue.Raise( new DialogueInfo { Speaker = "Mom", Line = reply, Options = null } );
            while ( chosen < 0 ) { yield return null; }
            asking = false;
        }

        private (string reply, float suspicion, int trust, int bond, bool chore) Judge( Answer a, int evidence, bool stain, bool crumbsHere ) {
            string why = stain ? "chocolate on YOUR pants" : crumbsHere ? "crumbs all over YOUR floor" : "the cabinet open";
            switch ( a ) {
                case Answer.Admit:
                    return evidence == 0
                        ? ( "...Thank you for telling me the truth. Ask next time, okay?", admitSuspicion, 1, 0, false )
                        : ( "I know. Thank you for not lying to me about it.", admitSuspicion, 0, 0, false );
                case Answer.Brother:
                    return evidence <= 1
                        ? ( "Hm. I'll have a word with your brother in the morning.", 0f, 0, -1, false )
                        : ( $"Your brother didn't leave {why}. Don't you dare blame him.", lieSuspicion, -1, -1, true );
                case Answer.Dad:
                    // She half believes it at best, and only with nothing pointing at you.
                    return evidence == 0 && Random.value < 0.5f
                        ? ( "...That man. Every single time.", 0f, 0, 0, false )
                        : ( "Your father has been on that couch all night. Nice try.", dadLieSuspicion, -1, 0, evidence >= 2 );
                default:
                    if ( evidence == 0 ) { return ( "Hm. Well, cookies don't eat themselves.", doubtSuspicion, 0, 0, false ); }
                    if ( evidence == 1 ) { return ( "No idea. Somebody was in that cabinet.", doubtSuspicion + 5f, 0, 0, false ); }
                    return ( $"No idea. With {why}. Really.", lieSuspicion, -1, 0, true );
            }
        }
    }
}
