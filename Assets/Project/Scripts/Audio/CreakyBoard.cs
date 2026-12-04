using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Player;

namespace TroUble.Audio {
    /// <summary>
    /// A floorboard or stair that creaks when someone steps on it: the board outside the parents' door and
    /// stairs 3 and 14. Put it on a thin trigger collider over the spot (on Ignore Raycast, so eyes and clicks pass
    /// through). The player's creak is a noise parents can hear; crouching makes it quieter, never silent.
    /// A parent's creak is the tell: the third step means someone is coming up.
    /// </summary>
    [RequireComponent( typeof( Collider ) )]
    public class CreakyBoard : MonoBehaviour {
        [SerializeField] private SfxCue creak;
        [SerializeField] private NoiseChannel noiseMade;
        [SerializeField, Range( 0f, 1f )] private float crouchScale = 0.5f;
        [Tooltip( "Seconds before it can creak again, so standing on the edge doesn't machine-gun it." )]
        [SerializeField] private float rearm = 0.6f;

        private float lastCreak = -99f;

        /// <summary>For tests: who stepped on it last.</summary>
        public string LastCreaker { get; private set; }

        private void Reset() { GetComponent<Collider>().isTrigger = true; }

        private void OnTriggerEnter( Collider other ) {
            if ( creak == null || Time.time - lastCreak < rearm ) { return; }
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if ( player == null ) {
                // Anyone else with feet: a parent walking (not one sitting, asleep or away).
                Footsteps walker = other.GetComponentInParent<Footsteps>();
                if ( walker == null || !walker.isActiveAndEnabled ) { return; }
                lastCreak = Time.time;
                LastCreaker = walker.name;
                creak.PlayAt( transform.position );
                return;
            }
            if ( player.Mode == MoveMode.Hidden ) { return; }
            lastCreak = Time.time;
            LastCreaker = player.name;

            float scale = player.Mode == MoveMode.Crouch ? crouchScale : 1f;
            creak.PlayAt( transform.position, scale );
            if ( noiseMade != null && creak.NoiseRadius > 0f ) {
                noiseMade.Raise( new NoiseEvent { Position = transform.position, Radius = creak.NoiseRadius * scale, Source = name } );
            }
        }
    }
}
