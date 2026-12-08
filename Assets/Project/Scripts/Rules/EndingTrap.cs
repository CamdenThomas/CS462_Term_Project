using UnityEngine;
using TroUble.AI;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;

namespace TroUble.Rules {
    /// <summary>
    /// Something in the house that ends the game the moment you use it: the bleach on the dryer, your bedroom
    /// window, the hairdryer by the tub. Hold Use for Hold Time and the ending plays (EndingScreen does the rest:
    /// the effect for that ending, the card, the gallery unlock).
    /// Optional: only while a distraction is going (the hairdryer sits on the tub's edge all along, but can only be
    /// knocked in while the water's running), things that vanish when it's used (the hairdryer drops out of sight into
    /// the water), a sound and a flash on the spot.
    /// Drop it on any object with a collider (Default or Interactable layer) to make a new ending.
    /// </summary>
    public class EndingTrap : MonoBehaviour, IPriorityInteractable {
        [SerializeField] private string prompt = "Do something stupid";
        [Tooltip( "Seconds to hold Use. A little hold keeps it from happening by accident." )]
        [SerializeField] private float holdTime = 1.5f;
        [Tooltip( "Wins over anything else on the same object." )]
        [SerializeField] private int priority = 10;
        [SerializeField] private EndingData ending;
        [SerializeField] private EndingChannel endingReached;

        [Header( "Only while" )]
        [Tooltip( "Optional: only usable while this is going (the tub's water running). Empty = always." )]
        [SerializeField] private Distraction onlyWhileGoing;

        [Header( "When it happens" )]
        [Tooltip( "Hidden the moment it's used (the hairdryer falling into the tub)." )]
        [SerializeField] private GameObject[] hideOnUse = new GameObject[0];
        [SerializeField] private ProceduralSound.Kind sound = ProceduralSound.Kind.None;
        [SerializeField, Range( 0f, 1f )] private float soundVolume = 1f;
        [Tooltip( "A light that flares up on the spot for a moment (alpha 0 = none). Blue-white for sparks." )]
        [SerializeField] private Color flash = new( 0f, 0f, 0f, 0f );

        private bool used;

        public string Prompt => prompt;
        public float HoldTime => holdTime;
        public int Priority => priority;
        public bool Used => used;

        public bool CanInteract( IInteractor who ) {
            if ( used || ending == null ) { return false; }
            return onlyWhileGoing == null || onlyWhileGoing.Going;
        }

        public void Interact( IInteractor who ) {
            if ( !CanInteract( who ) ) { return; }
            used = true;
            foreach ( GameObject go in hideOnUse ) { if ( go != null ) { go.SetActive( false ); } }

            AudioClip clip = ProceduralSound.Get( sound );
            if ( clip != null ) {
                // Flat (2D) and not paused with the listener, so it carries on under the ending's fade.
                var source = new GameObject( "EndingTrapSound" ).AddComponent<AudioSource>();
                source.clip = clip;
                source.spatialBlend = 0f;
                source.volume = soundVolume;
                source.ignoreListenerPause = true;
                source.Play();
                Destroy( source.gameObject, clip.length + 0.5f );
            }

            if ( flash.a > 0f ) {
                var light = new GameObject( "EndingTrapFlash" ).AddComponent<Light>();
                light.transform.position = transform.position + Vector3.up * 0.3f;
                light.type = LightType.Point;
                light.color = new Color( flash.r, flash.g, flash.b, 1f );
                light.intensity = 40f * flash.a;
                light.range = 12f;
                light.shadows = LightShadows.None;
            }

            if ( endingReached != null ) { endingReached.Raise( ending ); }
        }
    }
}
