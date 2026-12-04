using UnityEngine;

namespace TroUble.Audio {
    /// <summary>
    /// How the room you're standing in sounds. Each room is a box with a kind (a soft bedroom, a hard hallway, a tiled
    /// bathroom, a dead closet); whatever you hear picks up that room's echo. Walk from your room into the hall and
    /// the house opens up; hide in a closet and everything goes close and dead. One reverb zone rides along with the
    /// listener and eases between rooms, so there are no seams. Where rooms overlap (a closet inside a bedroom), the
    /// smaller one wins. UI and music sounds set their Reverb Zone Mix to 0 and stay dry.
    /// </summary>
    public class RoomAcoustics : MonoBehaviour {
        public enum Kind { Dry, Bedroom, LivingRoom, Kitchen, Hall, Tiled, Closet }

        [System.Serializable]
        public struct Room {
            public string Name;
            public Bounds Area;
            public Kind Kind;
        }

        [SerializeField] private Room[] rooms = new Room[0];
        [Tooltip( "Outside every room." )]
        [SerializeField] private Kind outside = Kind.Dry;
        [Tooltip( "Seconds to ease into a new room's sound." )]
        [SerializeField] private float blendTime = 0.5f;
        [Tooltip( "Added to every room's echo level, in millibels: raise to make the whole house wetter, lower for drier." )]
        [SerializeField, Range( -2000f, 1000f )] private float wetness = 0f;

        private AudioReverbZone zone;
        private AudioListener listener;
        private Params now;
        private bool started;

        /// <summary>The room the listener is in, for tests and debugging ("" when outside every room).</summary>
        public string CurrentRoom { get; private set; } = "";
        public Kind CurrentKind { get; private set; }

        // The parts of a reverb that matter here. Levels in millibels (0 = full, -10000 = none), times in seconds.
        private struct Params {
            public float Room, RoomHF, Decay, DecayHFRatio, Reflections, ReflectionsDelay, Reverb, ReverbDelay;

            public static Params Lerp( Params a, Params b, float t ) => new() {
                Room = Mathf.Lerp( a.Room, b.Room, t ), RoomHF = Mathf.Lerp( a.RoomHF, b.RoomHF, t ),
                Decay = Mathf.Lerp( a.Decay, b.Decay, t ), DecayHFRatio = Mathf.Lerp( a.DecayHFRatio, b.DecayHFRatio, t ),
                Reflections = Mathf.Lerp( a.Reflections, b.Reflections, t ), ReflectionsDelay = Mathf.Lerp( a.ReflectionsDelay, b.ReflectionsDelay, t ),
                Reverb = Mathf.Lerp( a.Reverb, b.Reverb, t ), ReverbDelay = Mathf.Lerp( a.ReverbDelay, b.ReverbDelay, t )
            };
        }

        private static Params For( Kind kind ) => kind switch {
            //                       room    roomHF  decay  HFratio  reflect  delay   reverb  delay
            Kind.Bedroom => P( -1200f, -800f, 0.45f, 0.55f, -1400f, 0.004f, -700f, 0.006f ),
            Kind.LivingRoom => P( -1300f, -900f, 0.55f, 0.55f, -1500f, 0.005f, -800f, 0.008f ),
            Kind.Kitchen => P( -900f, -400f, 0.75f, 0.75f, -900f, 0.005f, -500f, 0.008f ),
            Kind.Hall => P( -800f, -350f, 1.0f, 0.8f, -800f, 0.007f, -350f, 0.011f ),
            Kind.Tiled => P( -600f, -150f, 1.25f, 0.9f, -500f, 0.004f, -150f, 0.008f ),
            Kind.Closet => P( -1800f, -1500f, 0.18f, 0.4f, -2500f, 0.002f, -1800f, 0.002f ),
            _ => P( -10000f, -10000f, 0.1f, 0.5f, -10000f, 0.002f, -10000f, 0.002f )
        };

        private static Params P( float room, float roomHF, float decay, float hfRatio, float reflections, float reflDelay, float reverb, float revDelay ) =>
            new() { Room = room, RoomHF = roomHF, Decay = decay, DecayHFRatio = hfRatio, Reflections = reflections, ReflectionsDelay = reflDelay, Reverb = reverb, ReverbDelay = revDelay };

        private void Awake() {
            var host = new GameObject( "ListenerReverb" );
            host.transform.SetParent( transform, false );
            zone = host.AddComponent<AudioReverbZone>();
            zone.reverbPreset = AudioReverbPreset.User;
            // The zone sits on the listener, so the listener is always well inside it.
            zone.minDistance = 50f;
            zone.maxDistance = 60f;
        }

        private void LateUpdate() {
            if ( listener == null || !listener.isActiveAndEnabled ) { listener = FindAnyObjectByType<AudioListener>(); }
            if ( listener == null ) { return; }
            Vector3 ear = listener.transform.position;
            zone.transform.position = ear;

            Kind kind = outside;
            string roomName = "";
            float smallest = float.MaxValue;
            foreach ( Room r in rooms ) {
                if ( !r.Area.Contains( ear ) ) { continue; }
                float volume = r.Area.size.x * r.Area.size.y * r.Area.size.z;
                if ( volume >= smallest ) { continue; }
                smallest = volume;
                kind = r.Kind;
                roomName = r.Name;
            }
            CurrentRoom = roomName;
            CurrentKind = kind;

            Params target = For( kind );
            float t = started ? 1f - Mathf.Exp( -Time.unscaledDeltaTime * 3f / Mathf.Max( 0.01f, blendTime ) ) : 1f;
            now = Params.Lerp( now, target, t );
            started = true;
            Write();
        }

        private void Write() {
            float wet = now.Room > -9000f ? wetness : 0f;
            zone.room = Mathf.RoundToInt( Mathf.Clamp( now.Room + wet, -10000f, 0f ) );
            zone.roomHF = Mathf.RoundToInt( now.RoomHF );
            zone.roomLF = 0;
            zone.decayTime = now.Decay;
            zone.decayHFRatio = now.DecayHFRatio;
            zone.reflections = Mathf.RoundToInt( Mathf.Clamp( now.Reflections + wet, -10000f, 1000f ) );
            zone.reflectionsDelay = now.ReflectionsDelay;
            zone.reverb = Mathf.RoundToInt( Mathf.Clamp( now.Reverb + wet, -10000f, 2000f ) );
            zone.reverbDelay = now.ReverbDelay;
            zone.diffusion = 100f;
            zone.density = 100f;
        }

        private void OnDrawGizmosSelected() {
            foreach ( Room r in rooms ) {
                Gizmos.color = r.Kind switch {
                    Kind.Tiled => new Color( 0.3f, 0.8f, 1f, 0.5f ),
                    Kind.Hall => new Color( 1f, 0.8f, 0.3f, 0.5f ),
                    Kind.Closet => new Color( 0.6f, 0.4f, 0.8f, 0.5f ),
                    _ => new Color( 0.5f, 1f, 0.5f, 0.4f )
                };
                Gizmos.DrawWireCube( r.Area.center, r.Area.size );
            }
        }
    }
}
