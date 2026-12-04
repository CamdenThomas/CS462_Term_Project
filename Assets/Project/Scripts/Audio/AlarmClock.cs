using UnityEngine;
using UnityEngine.Audio;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Audio {
    /// <summary>
    /// The alarm clock by your bed. Beeps while the morning card is up (CardInfo.WakeUp) and stops when you get up.
    /// The beep is made in code, so there is no sound file to sync. The digits blink along with it.
    /// </summary>
    [RequireComponent( typeof( AudioSource ) )]
    public class AlarmClock : MonoBehaviour {
        [SerializeField] private CardChannel showCard;
        [SerializeField] private VoidEventChannel cardClosed;
        [SerializeField] private AudioMixerGroup output;
        [SerializeField, Range( 0f, 1f )] private float volume = 0.35f;
        [SerializeField] private float pitchHz = 2400f;
        [Tooltip( "Optional: the red digits, hidden on the off beats." )]
        [SerializeField] private Renderer digits;

        private const int Rate = 44100;
        private AudioSource source;
        private AudioClip clip;
        private bool ringing;

        private void Awake() {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1f;
            source.maxDistance = 9f;
            source.volume = volume;
            source.ignoreListenerPause = true;
            if ( output != null ) { source.outputAudioMixerGroup = output; }
            clip = MakeBeeps();
            source.clip = clip;
        }

        private void OnDestroy() {
            if ( clip != null ) { Destroy( clip ); }
        }

        private void OnEnable() {
            showCard.Subscribe( OnShow );
            cardClosed.Subscribe( OnClosed );
        }

        private void OnDisable() {
            showCard.Unsubscribe( OnShow );
            cardClosed.Unsubscribe( OnClosed );
            Ring( false );
        }

        private void OnShow( CardInfo card ) { Ring( card.WakeUp ); }
        private void OnClosed() { Ring( false ); }

        private void Ring( bool on ) {
            if ( on == ringing ) { return; }
            ringing = on;
            if ( on ) { source.Play(); } else { source.Stop(); }
            if ( digits != null ) { digits.enabled = true; }
        }

        // The game is frozen behind the card, so blink on real time.
        private void Update() {
            if ( !ringing || digits == null ) { return; }
            digits.enabled = Mathf.Repeat( Time.unscaledTime, 1f ) < 0.6f;
        }

        // Beep-beep-beep-beep, then a breath. One second long, looped. Soft edges so it doesn't click.
        private AudioClip MakeBeeps() {
            int length = Rate;
            float[] data = new float[length];
            const float beep = 0.07f, gap = 0.06f;
            for ( int b = 0; b < 4; b++ ) {
                int start = (int)( ( 0.05f + b * ( beep + gap ) ) * Rate );
                int count = (int)( beep * Rate );
                for ( int i = 0; i < count && start + i < length; i++ ) {
                    float t = (float)i / Rate;
                    float edge = Mathf.Clamp01( Mathf.Min( i, count - i ) / ( 0.004f * Rate ) );
                    // A square-ish wave (sine plus a little third harmonic) sounds like a cheap clock speaker.
                    float w = Mathf.Sin( 2f * Mathf.PI * pitchHz * t ) + 0.3f * Mathf.Sin( 2f * Mathf.PI * pitchHz * 3f * t );
                    data[start + i] = 0.5f * w * edge;
                }
            }
            AudioClip c = AudioClip.Create( "AlarmBeeps (generated)", length, 1, Rate, false );
            c.SetData( data, 0 );
            return c;
        }
    }
}
