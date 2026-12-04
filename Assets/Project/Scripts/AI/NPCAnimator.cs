using UnityEngine;
using UnityEngine.AI;

namespace TroUble.AI {
    /// <summary>
    /// Plays the right body animation for how fast an NPC is moving: idle while standing, walk while walking.
    /// Each frame it hands the NavMeshAgent's speed (metres per second) to the Animator's "Speed" parameter, and the
    /// Animator Controller blends between Idle and Walking by that number. Sitting (set by ParentAI) turns on the
    /// "Sitting" bool, which the controller turns into the sitting pose.
    /// </summary>
    public class NPCAnimator : MonoBehaviour {
        private static readonly int Speed = Animator.StringToHash( "Speed" );
        private static readonly int SittingId = Animator.StringToHash( "Sitting" );

        [SerializeField] private Animator animator;
        [SerializeField] private NavMeshAgent agent;
        [Tooltip( "Seconds to ease into a new speed, so starting and stopping don't snap." )]
        [SerializeField] private float damping = 0.12f;

        public bool Sitting { get; set; }

        private bool hasSitting;

        private void Awake() {
            if ( animator == null ) { return; }
            foreach ( AnimatorControllerParameter p in animator.parameters ) { hasSitting |= p.nameHash == SittingId; }
        }

        private void Update() {
            // A hidden parent (asleep, away) has its model switched off.
            if ( animator == null || !animator.isActiveAndEnabled ) { return; }
            if ( hasSitting ) { animator.SetBool( SittingId, Sitting ); }
            float speed = 0f;
            if ( agent != null && agent.enabled ) {
                Vector3 v = agent.velocity;
                speed = new Vector2( v.x, v.z ).magnitude;
            }
            animator.SetFloat( Speed, speed, damping, Time.deltaTime );
        }
    }
}
