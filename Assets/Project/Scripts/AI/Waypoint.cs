using System.Collections.Generic;
using UnityEngine;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// A named spot in the house that parent schedules point at ("Mom_Stove", "Couch_Dad", "YourDoor"). The arrow
    /// is the way she faces when she gets there; for a seat, this is where the hips go. A waypoint can own the room
    /// light, for schedule entries that switch it on or off on arrival. A seat can face a TV: sitting there turns it on,
    /// getting up turns it off.
    /// </summary>
    public class Waypoint : MonoBehaviour {
        private static readonly Dictionary<string, Waypoint> all = new();

        [Tooltip( "What schedules call this spot. Empty = the object's name." )]
        [SerializeField] private string id;
        [Tooltip( "Optional. The light a schedule entry can switch on or off here." )]
        [SerializeField] private LightSwitch roomLight;
        [Tooltip( "Optional, for seats: where she walks to before sitting down (in front of the couch, not behind it)." )]
        [SerializeField] private Transform approach;
        [Tooltip( "Optional, for seats: the TV that's on while someone sits here." )]
        [SerializeField] private TVSet tv;

        public string Id => string.IsNullOrEmpty( id ) ? name : id;
        public LightSwitch RoomLight => roomLight;
        public TVSet Tv => tv;
        public Vector3 ApproachPoint => approach != null ? approach.position : transform.position;

        [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
        private static void ResetStatics() { all.Clear(); }

        private void OnEnable() { all[Id] = this; }

        private void OnDisable() {
            if ( all.TryGetValue( Id, out Waypoint w ) && w == this ) { all.Remove( Id ); }
        }

        /// <summary>The waypoint with this id, or null.</summary>
        public static Waypoint Find( string id ) {
            if ( string.IsNullOrEmpty( id ) ) { return null; }
            return all.TryGetValue( id.Trim(), out Waypoint w ) ? w : null;
        }

        private void OnDrawGizmos() {
            Gizmos.color = new Color( 0.3f, 0.8f, 1f );
            Vector3 p = transform.position + Vector3.up * 0.05f;
            Gizmos.DrawWireSphere( p, 0.15f );
            Gizmos.DrawLine( p, p + transform.forward * 0.4f );
            if ( approach != null ) { Gizmos.DrawLine( p, approach.position + Vector3.up * 0.05f ); }
        }
    }
}
