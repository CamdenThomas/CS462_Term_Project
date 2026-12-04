using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Player;

namespace TroUble.Audio {
    /// <summary>
    /// A floorboard or stair that creaks when someone steps on it: the board outside the parents' door and
    /// stairs 3 and 14. Put it on a thin trigger collider over the spot (on Ignore Raycast, so eyes and clicks pass
    /// through). The player's creak is a noise parents can hear. Crouching spreads your weight: a crouched step is
    /// silent, but standing up on the board makes it creak.
    /// A parent's creak is the tell: the third step means someone is coming up.
    /// </summary>
    [RequireComponent( typeof( Collider ) )]
    public class CreakyBoard : MonoBehaviour {
        [SerializeField] private SfxCue creak;
        [SerializeField] private NoiseChannel noiseMade;
        [Tooltip( "Seconds before it can creak again, so standing on the edge doesn't machine-gun it." )]
        [SerializeField] private float rearm = 0.6f;

        private float lastCreak = -99f;
        private PlayerController playerOn;   // the player standing on it, crouched, waiting to stand up

        /// <summary>For tests: who stepped on it last.</summary>
        public string LastCreaker { get; private set; }

        private void Reset() { GetComponent<Collider>().isTrigger = true; }

        private void OnTriggerEnter( Collider other ) {
            if ( creak == null ) { return; }
            PlayerController player = other.GetComponentInParent<PlayerController>();
            if ( player == null ) {
                // Anyone else with feet: a parent walking (not one sitting, asleep or away).
                Footsteps walker = other.GetComponentInParent<Footsteps>();
                if ( walker == null || !walker.isActiveAndEnabled || Time.time - lastCreak < rearm ) { return; }
                lastCreak = Time.time;
                LastCreaker = walker.name;
                creak.PlayAt( transform.position );
                return;
            }
            if ( player.Mode == MoveMode.Hidden ) { return; }
            if ( player.Mode == MoveMode.Crouch ) { playerOn = player; return; }
            PlayerCreak( player );
        }

        // Crouched on the board and then standing up: the weight comes down on it.
        private void OnTriggerStay( Collider other ) {
            if ( playerOn == null || playerOn.Mode == MoveMode.Crouch || playerOn.Mode == MoveMode.Hidden ) { return; }
            if ( other.GetComponentInParent<PlayerController>() != playerOn ) { return; }
            PlayerController player = playerOn;
            playerOn = null;
            PlayerCreak( player );
        }

        private void OnTriggerExit( Collider other ) {
            if ( playerOn != null && other.GetComponentInParent<PlayerController>() == playerOn ) { playerOn = null; }
        }

        private void PlayerCreak( PlayerController player ) {
            if ( Time.time - lastCreak < rearm ) { return; }
            lastCreak = Time.time;
            LastCreaker = player.name;
            creak.PlayAt( transform.position );
            if ( noiseMade != null && creak.NoiseRadius > 0f ) {
                noiseMade.Raise( new NoiseEvent { Position = transform.position, Radius = creak.NoiseRadius, Source = name } );
            }
        }
    }
}
