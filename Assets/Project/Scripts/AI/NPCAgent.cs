using UnityEngine;
using UnityEngine.AI;

namespace TroUble.AI {
    /// <summary>
    /// The legs of an NPC: walks to a point on the NavMesh and says when it has arrived. ParentAI decides where.
    /// Sitting down takes the NPC off the NavMesh (Release); Warp puts it back.
    /// </summary>
    [RequireComponent( typeof( NavMeshAgent ) )]
    public class NPCAgent : MonoBehaviour {
        [SerializeField] private string npcId;

        private NavMeshAgent nav;
        private float baseSpeed = -1f;

        public string NpcId => npcId;

        /// <summary>True once the NPC has reached where GoTo sent it (or is off the NavMesh, sitting).</summary>
        public bool HasArrived => !OnMesh || ( !nav.pathPending && nav.remainingDistance <= nav.stoppingDistance + 0.05f );

        /// <summary>The corners of the path she is walking, for doors on the way. Empty when not walking.</summary>
        public Vector3[] Corners => OnMesh && nav.hasPath ? nav.path.corners : System.Array.Empty<Vector3>();

        private bool OnMesh => nav != null && nav.enabled && nav.isOnNavMesh;

        private void Awake() { nav = GetComponent<NavMeshAgent>(); }

        /// <summary>Walk to the point on the NavMesh closest to the target (a bed or a chair is off the mesh).</summary>
        public void GoTo( Vector3 target ) {
            if ( !OnMesh ) { Warp( transform.position, transform.rotation ); }
            if ( !OnMesh ) { return; }
            if ( NavMesh.SamplePosition( target, out NavMeshHit hit, 2.5f, NavMesh.AllAreas ) ) { target = hit.position; }
            nav.isStopped = false;
            nav.SetDestination( target );
        }

        /// <summary>Walk faster (an angry stomp) or at the usual pace (1).</summary>
        public void SetPace( float scale ) {
            if ( nav == null ) { return; }
            if ( baseSpeed < 0f ) { baseSpeed = nav.speed; }
            nav.speed = baseSpeed * scale;
        }

        /// <summary>Stand still right here. GoTo starts her walking again.</summary>
        public void Stop() {
            if ( OnMesh ) { nav.isStopped = true; nav.ResetPath(); }
        }

        /// <summary>Appear at a spot at once (the clock jumped). Lands on the nearest bit of NavMesh.</summary>
        public void Warp( Vector3 position, Quaternion rotation ) {
            if ( !nav.enabled ) { nav.enabled = true; }
            if ( NavMesh.SamplePosition( position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas ) ) { position = hit.position; }
            nav.Warp( position );
            transform.rotation = rotation;
            if ( nav.isOnNavMesh ) { nav.ResetPath(); }
        }

        /// <summary>Step off the NavMesh so the body can be placed by hand (sitting on a chair).</summary>
        public void Release() {
            if ( OnMesh ) { nav.ResetPath(); }
            nav.enabled = false;
        }

        /// <summary>Turn on the spot toward a direction, by at most this many degrees.</summary>
        public void Face( Vector3 direction, float maxDegrees ) {
            direction.y = 0f;
            if ( direction.sqrMagnitude < 0.0001f ) { return; }
            transform.rotation = Quaternion.RotateTowards( transform.rotation, Quaternion.LookRotation( direction ), maxDegrees );
        }
    }
}
