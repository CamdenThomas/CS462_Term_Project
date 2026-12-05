using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Environment {
    /// <summary>
    /// Something that is not quite where you left it some mornings: the teddy sits facing your door, but now and then
    /// you wake to find it slumped over, face down, fallen off the bed, or turned toward your pillow. You probably
    /// knocked it in your sleep. It never moves while you can see it: a change waits until it's out of view.
    /// The pose for a day is picked from the day number, so reloading a day gives the same morning.
    /// With Move When You Leave on it's more regular: every time you've seen it from inside the room and then you're out
    /// of the room and can't see it (you walked out of sight, or the door shut), it's in the next pose when you look again.
    /// </summary>
    public class MorningPose : MonoBehaviour {
        [System.Serializable]
        public struct Pose {
            public string Name;
            [Tooltip( "Metres, in the parent's space, from where it normally sits." )]
            public Vector3 Offset;
            [Tooltip( "Degrees turned around the up axis." )]
            public float Turn;
            [Tooltip( "Degrees tipped forward (+) or back (-), around its own sideways axis." )]
            public float Tip;
            [Tooltip( "Degrees rolled onto its side, around its own forward axis." )]
            public float Roll;
        }

        [SerializeField] private Pose[] poses = new Pose[0];
        [Tooltip( "Chance on any morning after the first that it's in one of the poses." )]
        [SerializeField, Range( 0f, 1f )] private float chance = 0.35f;
        [Tooltip( "Mixed into the day number, so two of these in a house don't change on the same mornings." )]
        [SerializeField] private int salt = 17;
        [Tooltip( "It won't change while the camera is this close and facing it." )]
        [SerializeField] private float seenWithin = 9f;
        [SerializeField] private ClockChannel clockTicked;
        [Tooltip( "Moves to its next pose each time you leave the room and lose sight of it." )]
        [SerializeField] private bool moveWhenYouLeave = true;
        [Tooltip( "The room it's in (world space). Leaving this box counts as leaving the room." )]
        [SerializeField] private Bounds room;

        private Vector3 restPosition;
        private Quaternion restRotation;
        private Renderer[] parts;
        private int day = int.MinValue;
        private int wanted = -1;
        private int shown = -1;
        private bool armed;

        /// <summary>The pose it's in: -1 for its usual place.</summary>
        public int Shown => shown;
        public string ShownName => shown >= 0 ? poses[shown].Name : "usual";

        private void Awake() {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            parts = GetComponentsInChildren<Renderer>();
        }

        private void OnEnable() { clockTicked.Subscribe( OnClock ); }
        private void OnDisable() { clockTicked.Unsubscribe( OnClock ); }

        private void OnClock( ClockTime time ) {
            if ( time.Day == day ) { return; }
            day = time.Day;
            wanted = PoseFor( day );
        }

        /// <summary>Which pose a day gets: -1 (its usual place) or an index into the poses.</summary>
        public int PoseFor( int dayNumber ) {
            if ( poses.Length == 0 || dayNumber <= 1 ) { return -1; }
            var rng = new System.Random( dayNumber * 7919 + salt );
            return rng.NextDouble() < chance ? rng.Next( poses.Length ) : -1;
        }

        private void LateUpdate() {
            bool seen = InView();
            Camera cam = Camera.main;
            if ( moveWhenYouLeave && poses.Length > 0 && room.size != Vector3.zero && cam != null ) {
                bool inRoom = room.Contains( cam.transform.position );
                if ( seen && inRoom ) { armed = true; }
                else if ( armed && !inRoom && !seen ) {
                    armed = false;
                    wanted = shown + 1 < poses.Length ? shown + 1 : -1;   // the next one, round and back to its usual place
                }
            }
            if ( wanted == shown || seen ) { return; }
            Apply( wanted );
        }

        private void Apply( int index ) {
            shown = index;
            if ( index < 0 ) {
                transform.SetLocalPositionAndRotation( restPosition, restRotation );
                return;
            }
            Pose p = poses[index];
            transform.SetLocalPositionAndRotation( restPosition + p.Offset,
                Quaternion.Euler( 0f, p.Turn, 0f ) * restRotation * Quaternion.Euler( p.Tip, 0f, p.Roll ) );
        }

        /// <summary>Could the player be looking at it: near, inside the view, and not behind a wall or a shut door.</summary>
        public bool InView() {
            Camera cam = Camera.main;
            if ( cam == null || parts.Length == 0 ) { return false; }
            Vector3 eye = cam.transform.position;
            if ( Vector3.Distance( eye, transform.position ) > seenWithin ) { return false; }
            Bounds b = parts[0].bounds;
            foreach ( Renderer r in parts ) { b.Encapsulate( r.bounds ); }
            if ( !GeometryUtility.TestPlanesAABB( GeometryUtility.CalculateFrustumPlanes( cam ), b ) ) { return false; }
            // Seen if any of a few points on it can be reached from the eye.
            Vector3 c = b.center, e = b.extents;
            foreach ( Vector3 at in new[] { c, c + Vector3.up * e.y * 0.8f, c + new Vector3( e.x, 0f, e.z ) * 0.7f, c - new Vector3( e.x, 0f, e.z ) * 0.7f } ) {
                if ( Clear( eye, at ) ) { return true; }
            }
            return false;
        }

        private bool Clear( Vector3 from, Vector3 to ) {
            foreach ( RaycastHit h in Physics.RaycastAll( from, to - from, Vector3.Distance( from, to ), ~0, QueryTriggerInteraction.Ignore ) ) {
                if ( h.collider.transform.IsChildOf( transform ) ) { continue; }
                if ( h.collider.GetComponentInParent<CharacterController>() != null ) { continue; }   // the player's own body
                return false;
            }
            return true;
        }

        /// <summary>For tests and the editor: show a pose now, seen or not.</summary>
        public void Show( int index ) { wanted = index; Apply( index ); }
    }
}
