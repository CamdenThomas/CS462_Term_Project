using System.Collections.Generic;
using UnityEngine;

namespace TroUble.Data {
    /// <summary>
    /// Sounds made in code: the house's background noises (fridge, buzzing tube, clock, a TV in another room) and
    /// stand-ins for effects that have no recording yet (creaks, clicks). Each clip is built the first time it is asked
    /// for and kept. Kinds that come in variations have a few takes; take numbers wrap around.
    /// </summary>
    public static class ProceduralSound {
        public enum Kind {
            None,
            Creak,      // a floorboard or stair under someone's weight
            Settle,     // the house groaning as it cools: lower and slower than a creak
            Click,      // a TV or switch going off
            Clunk,      // the fridge compressor shuddering to a stop
            FridgeHum,  // loop
            Buzz,       // loop: a fluorescent tube
            Filament,   // loop: a failing bulb, a faint hum with crackle
            TickTock,   // loop: a wall clock, one tick a second
            TVMurmur,   // loop: grown-up TV, voices through a wall
            TVCartoon,  // loop: a cartoon left on, quicker voices over a little tune
            ToyPiano,   // a few notes of a battery toy running down; each take is a different, shorter run
            Duct,       // crawling into a sheet-metal duct: the metal pops under a knee, a scrape of clothes on it
            Grate,      // a vent cover lifted and set back: a light, tinny rattle
            Shatter,    // a mug hitting a tile floor: the crack, then bits skittering
            Beep,       // a router finishing its boot: two short electronic tones
            Water,      // loop: a tap running into a tub
            Slipper,    // Mom's house slippers: a soft quick shuffle, the sole scuffing more than landing
            Boot,       // Dad's work boots: a heavy heel thud into the floorboards, then the toe
            Sneaker,    // the kid's sneakers: a light soft pat
            Snore,      // loop: Dad asleep in front of the TV, a rattling breath in, a long breath out
            Blips,      // loop: a handheld game going: quick square-wave beeps and a bassline, small and tinny
            GasHiss,    // loop: an unlit gas burner left on, a thin steady hiss
            Boom,       // the house going up: a crack, a deep thump that rolls on, then things coming down
            Zap,        // mains electricity where it shouldn't be: a fat pop, a crackling 60 Hz buzz, the power dying
            Thud        // someone landing hard on the lawn: a whoosh of falling air, a heavy dull thump, a hedge rustle
        }

        public const int Rate = 44100;
        private static readonly Dictionary<(Kind, int), AudioClip> cache = new();

        public static int Takes( Kind kind ) => kind switch {
            Kind.Creak => 4,
            Kind.Settle => 4,
            Kind.Click => 2,
            Kind.Clunk => 2,
            Kind.ToyPiano => 6,
            Kind.Duct => 3,
            Kind.Grate => 3,
            Kind.Shatter => 3,
            Kind.Slipper => 5,
            Kind.Boot => 5,
            Kind.Sneaker => 4,
            Kind.None => 0,
            _ => 1
        };

        /// <summary>The clip for this kind and take, built on first use. Null for Kind.None.</summary>
        public static AudioClip Get( Kind kind, int take = 0 ) {
            int takes = Takes( kind );
            if ( takes == 0 ) { return null; }
            take = ( ( take % takes ) + takes ) % takes;
            if ( cache.TryGetValue( ( kind, take ), out AudioClip clip ) && clip != null ) { return clip; }

            float[] data = kind switch {
                Kind.Creak => Creak( take, false ),
                Kind.Settle => Creak( take, true ),
                Kind.Click => Click( take ),
                Kind.Clunk => Clunk( take ),
                Kind.FridgeHum => FridgeHum(),
                Kind.Buzz => Buzz(),
                Kind.Filament => Filament(),
                Kind.TickTock => TickTock(),
                Kind.TVMurmur => Murmur( 11, false ),
                Kind.TVCartoon => Murmur( 23, true ),
                Kind.Duct => Duct( take ),
                Kind.Grate => Grate( take ),
                Kind.Shatter => Shatter( take ),
                Kind.Beep => Beep(),
                Kind.Water => Water(),
                Kind.Slipper => Slipper( take ),
                Kind.Boot => Boot( take ),
                Kind.Sneaker => Sneaker( take ),
                Kind.Snore => Snore(),
                Kind.Blips => Blips(),
                Kind.GasHiss => GasHiss(),
                Kind.Boom => Boom(),
                Kind.Zap => Zap(),
                Kind.Thud => Thud(),
                _ => ToyPiano( take )
            };
            Normalize( data, 0.9f );
            clip = AudioClip.Create( $"{kind}_{take}", data.Length, 1, Rate, false );
            clip.SetData( data, 0 );
            clip.hideFlags = HideFlags.DontSave;
            cache[( kind, take )] = clip;
            return clip;
        }

        // ------------------------------------------------------------ one-shots

        // Wood under load: a train of stick-slip pulses, each ringing the board's few resonances. The pulse rate
        // wanders, which is what makes it a creak and not a buzz. Settling is the same, slower, lower and longer.
        private static float[] Creak( int take, bool settle ) {
            var rng = new System.Random( ( settle ? 2000 : 1000 ) + take );
            float len = settle ? 0.9f + 0.8f * R( rng ) : 0.45f + 0.35f * R( rng );
            float[] d = new float[Samples( len )];
            float rate = settle ? 18f + 22f * R( rng ) : 70f + 90f * R( rng );
            float drift = ( R( rng ) - 0.5f ) * ( settle ? 50f : 220f );
            float wobble = settle ? 6f : 25f;
            var a = new Resonator( ( settle ? 260f : 550f ) + ( settle ? 120f : 300f ) * R( rng ), settle ? 50f : 90f );
            var b = new Resonator( ( settle ? 700f : 1300f ) + 500f * R( rng ), settle ? 90f : 160f );
            var c = new Resonator( ( settle ? 1700f : 2900f ) + 500f * R( rng ), 300f );
            float phase = 0f;
            float wobblePhase = R( rng ) * 6.28f;
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate, u = t / len;
                float f = Mathf.Max( 8f, rate + drift * u + wobble * Mathf.Sin( 2f * Mathf.PI * 3.1f * t + wobblePhase ) );
                phase += f / Rate;
                float kick = 0f;
                if ( phase >= 1f ) {
                    phase -= 1f;
                    // Now and then the wood grips and skips a pulse: grain, not a tone.
                    kick = R( rng ) < 0.12f ? 0f : 0.6f + 0.8f * R( rng );
                }
                float env = Mathf.Clamp01( t / 0.04f ) * Mathf.Clamp01( ( len - t ) / ( settle ? 0.3f : 0.12f ) )
                            * Mathf.Pow( Mathf.Sin( Mathf.PI * u ), 0.5f );
                d[i] = ( a.Run( kick ) + 0.6f * b.Run( kick ) + 0.25f * c.Run( kick ) ) * env;
            }
            return d;
        }

        // A set switching off: the relay's snap and the thump of the speaker letting go.
        private static float[] Click( int take ) {
            var rng = new System.Random( 3000 + take );
            float[] d = new float[Samples( 0.3f )];
            var snap = new Resonator( 3200f + 600f * R( rng ), 400f );
            float thumpHz = 65f + 20f * R( rng );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float noise = t < 0.003f ? ( R( rng ) * 2f - 1f ) : 0f;
                d[i] = snap.Run( noise ) * 2f + 0.5f * Mathf.Sin( 2f * Mathf.PI * thumpHz * t ) * Mathf.Exp( -t / 0.045f );
            }
            return d;
        }

        // The compressor stopping: a low knock, a second smaller one, and a rattle that dies away.
        private static float[] Clunk( int take ) {
            var rng = new System.Random( 4000 + take );
            float[] d = new float[Samples( 1.0f )];
            var rattle = new Resonator( 240f + 60f * R( rng ), 60f );
            float second = 0.11f + 0.05f * R( rng );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float knock = Mathf.Sin( 2f * Mathf.PI * 46f * t ) * Mathf.Exp( -t / 0.16f );
                float t2 = t - second;
                if ( t2 > 0f ) { knock += 0.5f * Mathf.Sin( 2f * Mathf.PI * 52f * t2 ) * Mathf.Exp( -t2 / 0.1f ); }
                float noise = ( R( rng ) * 2f - 1f ) * Mathf.Exp( -t / 0.22f ) * ( 1f + 0.6f * Mathf.Sin( 2f * Mathf.PI * 23f * t ) );
                d[i] = knock + 0.35f * rattle.Run( noise );
            }
            return d;
        }

        // Sheet metal under a knee: two or three "oil-can" pops (the panel snapping in and out, ringing at its few
        // modes) over a dry scrape of cloth sliding along it.
        private static float[] Duct( int take ) {
            var rng = new System.Random( 5000 + take );
            float len = 0.9f + 0.3f * R( rng );
            float[] d = new float[Samples( len )];
            var low = new Resonator( 170f + 40f * R( rng ), 35f );
            var mid = new Resonator( 430f + 90f * R( rng ), 45f );
            var high = new Resonator( 1150f + 250f * R( rng ), 70f );
            var hiss = new Resonator( 2400f + 600f * R( rng ), 1400f );
            int pops = 2 + ( take % 2 );
            float[] at = new float[pops];
            for ( int k = 0; k < pops; k++ ) { at[k] = 0.02f + ( len - 0.35f ) * ( k + R( rng ) * 0.6f ) / pops; }
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float kick = 0f;
                foreach ( float a in at ) {
                    float u = t - a;
                    if ( u >= 0f && u < 0.004f ) { kick += ( R( rng ) * 2f - 1f ) * ( 1f - u / 0.004f ); }
                }
                float scrapeEnv = Mathf.Clamp01( ( t - 0.08f ) / 0.15f ) * Mathf.Clamp01( ( len - t ) / 0.25f );
                float scrape = ( R( rng ) * 2f - 1f ) * scrapeEnv * ( 0.6f + 0.4f * Mathf.Sin( 2f * Mathf.PI * 7f * t ) );
                d[i] = low.Run( kick ) * 1.2f + mid.Run( kick ) * 0.9f + high.Run( kick ) * 0.5f + 0.06f * hiss.Run( scrape );
            }
            return d;
        }

        // A small grille lifted: quick light ticks of thin metal against the frame, ringing high and dying fast.
        private static float[] Grate( int take ) {
            var rng = new System.Random( 6000 + take );
            float[] d = new float[Samples( 0.45f )];
            var a = new Resonator( 1900f + 400f * R( rng ), 120f );
            var b = new Resonator( 3600f + 700f * R( rng ), 200f );
            var body = new Resonator( 620f + 120f * R( rng ), 90f );
            int ticks = 3 + take;
            float[] at = new float[ticks];
            float tt = 0f;
            for ( int k = 0; k < ticks; k++ ) { at[k] = tt; tt += 0.03f + 0.07f * R( rng ); }
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float kick = 0f;
                for ( int k = 0; k < ticks; k++ ) {
                    float u = t - at[k];
                    if ( u >= 0f && u < 0.002f ) { kick += ( R( rng ) * 2f - 1f ) * ( k == 0 ? 1f : 0.5f + 0.4f * R( rng ) ); }
                }
                d[i] = a.Run( kick ) + 0.6f * b.Run( kick ) + 0.8f * body.Run( kick );
            }
            return d;
        }

        // Ceramic on tile: a sharp broadband crack ringing at a few high modes, then a scatter of small pieces
        // landing and skittering, each a tiny bright tick, thinning out.
        private static float[] Shatter( int take ) {
            var rng = new System.Random( 7000 + take );
            float len = 1.1f;
            float[] d = new float[Samples( len )];
            var ring = new Resonator[4];
            for ( int k = 0; k < ring.Length; k++ ) { ring[k] = new Resonator( 1800f + 4200f * R( rng ), 180f + 200f * R( rng ) ); }
            var thud = new Resonator( 140f + 40f * R( rng ), 60f );
            int bits = 14 + take * 3;
            float[] at = new float[bits];
            float[] hz = new float[bits];
            for ( int k = 0; k < bits; k++ ) {
                float u = R( rng );
                at[k] = 0.02f + 0.75f * u * u;     // most pieces land early
                hz[k] = 2500f + 5000f * R( rng );
            }
            var bit = new Resonator( 4000f, 400f );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float crack = t < 0.012f ? ( R( rng ) * 2f - 1f ) * ( 1f - t / 0.012f ) : 0f;
                float tick = 0f;
                for ( int k = 0; k < bits; k++ ) {
                    float u = t - at[k];
                    if ( u >= 0f && u < 0.0015f ) {
                        bit.Tune( hz[k], 500f );
                        tick += ( R( rng ) * 2f - 1f ) * ( 0.25f + 0.5f * R( rng ) ) * Mathf.Exp( -at[k] * 2f );
                    }
                }
                float v = crack * 0.8f + thud.Run( crack ) * 3f + bit.Run( tick ) * 2f;
                for ( int k = 0; k < ring.Length; k++ ) { v += ring[k].Run( crack ) * 0.9f; }
                d[i] = v;
            }
            return d;
        }

        // Two short square-ish tones, up a fifth, like a cheap box saying it's ready.
        private static float[] Beep() {
            float[] d = new float[Samples( 0.42f )];
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float a = t < 0.12f ? Mathf.Clamp01( t / 0.004f ) * Mathf.Clamp01( ( 0.12f - t ) / 0.01f ) : 0f;
                float u = t - 0.18f;
                float b = u > 0f && u < 0.16f ? Mathf.Clamp01( u / 0.004f ) * Mathf.Clamp01( ( 0.16f - u ) / 0.02f ) : 0f;
                d[i] = 0.5f * a * Square( 1760f, t ) + 0.5f * b * Square( 2637f, t );
            }
            LowPass( d, 6000f );
            return d;
        }

        // Felt sliding on wood: a short swish of soft noise that swells and fades ("shff"), with only a faint
        // muffled pat under it. Quiet up close, but it has its own texture, so you know it's her.
        private static float[] Slipper( int take ) {
            var rng = new System.Random( 9000 + take );
            float len = 0.26f + 0.06f * R( rng );
            float[] d = new float[Samples( len )];
            float attack = 0.035f + 0.02f * R( rng );
            float cutoff = 1400f + 900f * R( rng );
            float a = 1f - Mathf.Exp( -2f * Mathf.PI * cutoff / Rate ), lo = 0f, lo2 = 0f;
            float hp = 1f - Mathf.Exp( -2f * Mathf.PI * 350f / Rate ), base_ = 0f;
            float patAt = 0.02f + 0.03f * R( rng );
            float decay = 0.06f + 0.03f * R( rng );
            var pat = new Resonator( 110f + 30f * R( rng ), 90f );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                lo += a * ( ( R( rng ) * 2f - 1f ) - lo );
                lo2 += a * ( lo - lo2 );
                base_ += hp * ( lo2 - base_ );
                float swish = lo2 - base_;                                   // band-passed: no rumble, no fizz
                float env = t < attack ? t / attack : Mathf.Exp( -( t - attack ) / decay );
                env *= 1f + 0.25f * Mathf.Sin( 2f * Mathf.PI * ( 18f + 6f * take ) * t );   // the sole catching on the grain
                float u = t - patAt;
                float kick = u >= 0f && u < 0.004f ? ( R( rng ) * 2f - 1f ) : 0f;
                d[i] = swish * env * 3.2f + pat.Run( kick ) * 0.9f;
            }
            return d;
        }

        // A heavy hard sole: the heel lands (a deep thump the boards carry, a woody knock on top), then the toe
        // comes down a beat later, softer. Lower and slower than anyone else's, so it reads as Dad through a floor.
        private static float[] Boot( int take ) {
            var rng = new System.Random( 9500 + take );
            float[] d = new float[Samples( 0.42f )];
            float toeAt = 0.085f + 0.035f * R( rng );
            var board = new Resonator( 190f + 70f * R( rng ), 45f );
            var knock = new Resonator( 850f + 500f * R( rng ), 260f );
            var board2 = new Resonator( 320f + 60f * R( rng ), 70f );
            float thumpHz = 62f + 14f * R( rng );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float heel = t < 0.006f ? ( R( rng ) * 2f - 1f ) * ( 1f - t / 0.006f ) : 0f;
                float u = t - toeAt;
                float toe = u >= 0f && u < 0.005f ? ( R( rng ) * 2f - 1f ) * ( 1f - u / 0.005f ) * 0.45f : 0f;
                float thump = Mathf.Sin( 2f * Mathf.PI * thumpHz * t ) * Mathf.Exp( -t / 0.055f ) * 1.1f;
                if ( u > 0f ) { thump += Mathf.Sin( 2f * Mathf.PI * ( thumpHz * 1.15f ) * u ) * Mathf.Exp( -u / 0.04f ) * 0.4f; }
                float grit = ( R( rng ) * 2f - 1f ) * Mathf.Exp( -t / 0.03f ) * 0.08f;
                d[i] = thump + board.Run( heel + toe ) * 5f + board2.Run( heel ) * 2f + knock.Run( heel + toe * 0.6f ) * 1.6f + grit;
            }
            return d;
        }

        // Rubber soles: a small, soft, fairly bright pat with a tiny squeak of grip in some takes.
        private static float[] Sneaker( int take ) {
            var rng = new System.Random( 9800 + take );
            float[] d = new float[Samples( 0.16f )];
            var body = new Resonator( 160f + 50f * R( rng ), 120f );
            var tap = new Resonator( 1300f + 600f * R( rng ), 700f );
            bool squeak = take % 2 == 1;
            float sqHz = 2600f + 600f * R( rng );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float hit = t < 0.004f ? ( R( rng ) * 2f - 1f ) * ( 1f - t / 0.004f ) : 0f;
                float v = body.Run( hit ) * 4f + tap.Run( hit ) * 1.2f;
                float sq = t - 0.03f;
                if ( squeak && sq > 0f && sq < 0.04f ) { v += 0.05f * Mathf.Sin( 2f * Mathf.PI * ( sqHz + 400f * sq / 0.04f ) * t ) * Mathf.Sin( Mathf.PI * sq / 0.04f ); }
                d[i] = v;
            }
            return d;
        }

        // ------------------------------------------------------------ loops
        // Tones use whole cycles per loop so the seam is clean; noise gets its tail faded into its head.

        // A tap into a tub: a broad hiss with a gurgling wobble, and a low splash body under it.
        private static float[] Water() {
            var rng = new System.Random( 8000 );
            const float len = 4f;
            float[] hiss = Noise( rng, len, 1f, 3500f );
            float[] body = Noise( rng, len, 1f, 300f );
            float[] d = new float[hiss.Length];
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                // Whole cycles per loop (4 s) so the wobble meets itself at the seam.
                float gurgle = 0.75f + 0.15f * Mathf.Sin( 2f * Mathf.PI * 3f * t ) + 0.1f * Mathf.Sin( 2f * Mathf.PI * 7.75f * t );
                d[i] = hiss[i] * 0.55f * gurgle + body[i] * 0.45f;
            }
            return d;
        }

        private static float[] FridgeHum() {
            const float len = 4f;
            var rng = new System.Random( 5000 );
            float[] d = Noise( rng, len, 0.35f, 400f );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float tone = 0.5f * S( 60f, t ) + 0.4f * S( 120f, t ) + 0.25f * S( 121f, t ) + 0.18f * S( 180f, t )
                             + 0.1f * S( 240f, t ) + 0.05f * S( 300f, t );
                d[i] = ( tone + d[i] ) * ( 1f + 0.08f * S( 0.5f, t ) );
            }
            return d;
        }

        private static float[] Buzz() {
            const float len = 2f;
            var rng = new System.Random( 6000 );
            float[] d = Noise( rng, len, 0.04f, 7000f );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate, tone = 0f;
                for ( int k = 1; k <= 24; k++ ) { tone += S( 120f * k, t ) / Mathf.Pow( k, 0.9f ) * ( k % 2 == 1 ? 1f : 0.45f ); }
                d[i] += 0.3f * tone;
            }
            return d;
        }

        // A tired bulb: mains hum, a thin whine, and crackle from the loose filament.
        private static float[] Filament() {
            const float len = 3f;
            var rng = new System.Random( 7000 );
            float[] d = Noise( rng, len, 0.02f, 5000f );
            var spark = new Resonator( 2600f, 500f );
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float kick = R( rng ) < 9f / Rate ? 1f + R( rng ) : 0f;
                float fade = Mathf.Clamp01( ( len - t ) / 0.05f );   // no spark cut off at the seam
                d[i] += 0.6f * S( 120f, t ) + 0.25f * S( 240f, t ) + 0.04f * S( 4000f, t ) + 0.5f * spark.Run( kick ) * fade;
            }
            return d;
        }

        private static float[] TickTock() {
            float[] d = new float[Samples( 2f )];
            var rng = new System.Random( 8000 );
            Tick( d, rng, 0.01f, 3400f, 1f );
            Tick( d, rng, 1.01f, 2700f, 0.8f );
            return d;
        }

        private static void Tick( float[] d, System.Random rng, float at, float hz, float gain ) {
            var ring = new Resonator( hz, 350f );
            var body = new Resonator( 900f, 200f );
            int start = Samples( at );
            for ( int i = start; i < Mathf.Min( d.Length, start + Samples( 0.08f ) ); i++ ) {
                float t = ( i - start ) / ( float ) Rate;
                float noise = t < 0.004f ? R( rng ) * 2f - 1f : 0f;
                d[i] += gain * ( ring.Run( noise ) + 0.5f * body.Run( noise ) );
            }
        }

        // Voices through a wall: a buzzy source through two moving vowel formants, chopped into syllables and phrases,
        // two speakers taking turns. Muffled hard at the end. The cartoon is quicker and higher, over a soft tune.
        private static float[] Murmur( int seed, bool cartoon ) {
            const float len = 14f;
            var rng = new System.Random( seed );
            float[] d = new float[Samples( len )];
            float[] pitches = cartoon ? new[] { 260f, 340f } : new[] { 115f, 205f };
            float t0 = 0.3f;
            int voice = 0;
            while ( t0 < len - 1f ) {
                float dur = Mathf.Min( len - 0.6f - t0, ( cartoon ? 0.6f : 0.9f ) + ( cartoon ? 1.4f : 1.9f ) * R( rng ) );
                Phrase( d, rng, t0, dur, pitches[voice] * ( 0.95f + 0.1f * R( rng ) ), cartoon ? 7f : 4.8f );
                t0 += dur + ( cartoon ? 0.1f : 0.2f ) + 0.55f * R( rng );
                if ( R( rng ) < 0.7f ) { voice = 1 - voice; }
            }
            if ( cartoon ) {
                // A little tune under it, in whole cycles of the loop (a chord every 1.75 s).
                float[] roots = { 261.63f, 349.23f, 392f, 261.63f, 220f, 349.23f, 392f, 261.63f };
                for ( int i = 0; i < d.Length; i++ ) {
                    float t = i / ( float ) Rate;
                    int bar = Mathf.Min( roots.Length - 1, ( int ) ( t / 1.75f ) );
                    float inBar = t - bar * 1.75f;
                    float env = Mathf.Exp( -inBar / 0.6f ) * Mathf.Clamp01( inBar / 0.01f );
                    float f = roots[bar];
                    d[i] += 0.05f * env * ( Square( f, t ) + 0.6f * Square( f * 1.25f, t ) + 0.5f * Square( f * 1.5f, t ) );
                }
            }
            LowPass( d, cartoon ? 2200f : 1500f );
            LowPass( d, cartoon ? 3000f : 2000f );
            return d;
        }

        private static void Phrase( float[] d, System.Random rng, float start, float dur, float pitch, float syllableRate ) {
            var f1 = new Resonator( 500f, 90f );
            var f2 = new Resonator( 1500f, 140f );
            int from = Samples( start ), to = Mathf.Min( d.Length, Samples( start + dur ) );
            float phase = 0f, sylPhase = 0f, sylRate = syllableRate;
            float rise = ( R( rng ) - 0.4f ) * 0.3f;   // questions go up, statements fall
            for ( int i = from; i < to; i++ ) {
                float u = ( i - from ) / ( float ) ( to - from );
                float f0 = pitch * ( 1f + rise * u + 0.06f * Mathf.Sin( u * 9f ) );
                phase += f0 / Rate;
                if ( phase >= 1f ) { phase -= 1f; }
                float source = phase < 0.35f ? Mathf.Sin( Mathf.PI * phase / 0.35f ) : -0.12f;
                sylPhase += sylRate / Rate;
                if ( sylPhase >= 1f ) {
                    // Next syllable: a new vowel and a slightly different pace.
                    sylPhase -= 1f;
                    sylRate = syllableRate * ( 0.75f + 0.5f * R( rng ) );
                    f1.Tune( 300f + 500f * R( rng ), 90f );
                    f2.Tune( 900f + 1300f * R( rng ), 140f );
                }
                float syl = Mathf.Pow( Mathf.Max( 0f, Mathf.Sin( Mathf.PI * sylPhase ) ), 0.7f );
                float edge = Mathf.Clamp01( u / 0.05f ) * Mathf.Clamp01( ( 1f - u ) / 0.08f );
                d[i] += ( f1.Run( source ) + 0.7f * f2.Run( source ) ) * syl * edge;
            }
        }

        // ------------------------------------------------------------ the toy piano

        // A battery toy piano playing its tune by itself: a few notes in, slowing and sagging flat as the batteries
        // give out, and stopping partway. Bright metal-rod notes, each slightly out of tune.
        private static float[] ToyPiano( int take ) {
            int[] tune = { 0, 4, 7, 9, 7, 4, 2, 4, 0, -3 };
            var rng = new System.Random( 9000 + take * 31 );
            int notes = 4 + take % 6;
            float root = 1046.5f * Mathf.Pow( 2f, -rng.Next( 0, 3 ) / 12f );
            var starts = new List<(float time, float hz, float hold)>();
            float t = 0.05f, step = 0.32f + 0.06f * R( rng ), sag = 1f;
            for ( int k = 0; k < notes; k++ ) {
                float cents = ( R( rng ) * 2f - 1f ) * 22f;
                float hz = root * Mathf.Pow( 2f, tune[k % tune.Length] / 12f ) * sag * Mathf.Pow( 2f, cents / 1200f );
                bool last = k == notes - 1;
                starts.Add( ( t, hz, last ? 1.8f : step + 0.6f ) );
                t += step;
                step *= 1.06f + 0.06f * R( rng );
                sag *= 0.985f;
            }
            float len = t + 1.8f;
            float[] d = new float[Samples( len )];
            for ( int n = 0; n < starts.Count; n++ ) {
                var (time, hz, hold) = starts[n];
                bool last = n == starts.Count - 1;
                int from = Samples( time ), to = Mathf.Min( d.Length, Samples( time + hold ) );
                float phase1 = 0f, phase2 = 0f, phase3 = 0f;
                for ( int i = from; i < to; i++ ) {
                    float dt = ( i - from ) / ( float ) Rate;
                    // A cheap speaker's wobble, and the last note sinking as the toy dies.
                    float f = hz * ( 1f + 0.004f * Mathf.Sin( 2f * Mathf.PI * 5.3f * dt ) ) * ( last ? 1f - 0.035f * Mathf.Clamp01( dt / 1.2f ) : 1f );
                    phase1 += f / Rate;
                    phase2 += f * 3.93f / Rate;
                    phase3 += f * 9.1f / Rate;
                    float s = Mathf.Exp( -dt / 0.8f ) * Mathf.Sin( 2f * Mathf.PI * phase1 )
                            + 0.35f * Mathf.Exp( -dt / 0.12f ) * Mathf.Sin( 2f * Mathf.PI * phase2 )
                            + 0.15f * Mathf.Exp( -dt / 0.04f ) * Mathf.Sin( 2f * Mathf.PI * phase3 );
                    float click = dt < 0.002f ? 0.3f * ( R( rng ) * 2f - 1f ) : 0f;
                    float release = Mathf.Clamp01( ( to - i ) / ( float ) Samples( 0.03f ) );
                    d[i] += ( s + click ) * release;
                }
            }
            return d;
        }

        // ------------------------------------------------------------ helpers

        // In through the nose with the soft palate flapping (a low buzz on breath noise), then out, then a pause.
        // 5 s, and every part fades to nothing at the seam.
        private static float[] Snore() {
            var rng = new System.Random( 9900 );
            const float len = 5f;
            float[] breath = Noise( rng, len, 1f, 900f );
            float[] d = new float[breath.Length];
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float v = 0f;
                if ( t < 1.7f ) {
                    float u = t / 1.7f;
                    float env = Mathf.Sin( Mathf.PI * Mathf.Pow( u, 0.8f ) );
                    float flap = 0.5f + 0.5f * Mathf.Sin( 2f * Mathf.PI * ( 26f + 8f * u ) * t );
                    v = breath[i] * env * ( 0.35f + 0.9f * flap * flap ) + 0.25f * env * Mathf.Sin( 2f * Mathf.PI * ( 52f + 10f * u ) * t ) * flap;
                } else if ( t < 3.6f ) {
                    float u = ( t - 1.7f ) / 1.9f;
                    v = breath[i] * Mathf.Sin( Mathf.PI * u ) * 0.32f * ( 1f - 0.4f * u );   // the "pfff" out
                }
                d[i] = v;
            }
            LowPass( d, 2400f );
            return d;
        }

        // A little handheld game: a square-wave tune over a bass note, both looping on whole beats (4 s).
        private static float[] Blips() {
            const float len = 4f, beat = 0.125f;
            int[] tune = { 0, 4, 7, 12, 7, 4, 0, -1, 2, 5, 9, 14, 9, 5, 2, -1, 4, 7, 11, 16, 11, 7, 4, -1, 0, 7, 12, 7, 0, -1, -5, -1 };
            float[] d = new float[Samples( len )];
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                int step = Mathf.FloorToInt( t / beat ) % tune.Length;
                float u = t - Mathf.Floor( t / beat ) * beat;
                float v = 0f;
                if ( tune[step] >= -12 && tune[step] != -1 ) {
                    float hz = 880f * Mathf.Pow( 2f, tune[step] / 12f );
                    float env = Mathf.Clamp01( u / 0.003f ) * Mathf.Exp( -u / 0.07f );
                    v += 0.5f * env * Mathf.Sign( Mathf.Sin( 2f * Mathf.PI * hz * t ) );
                }
                int bar = Mathf.FloorToInt( t / ( beat * 8f ) ) % 4;
                float bass = 110f * Mathf.Pow( 2f, new[] { 0, 2, 4, 0 }[bar] / 12f );
                float bu = t - Mathf.Floor( t / ( beat * 2f ) ) * beat * 2f;
                v += 0.3f * Mathf.Exp( -bu / 0.12f ) * ( Mathf.Repeat( bass * t, 1f ) < 0.5f ? 1f : -1f );
                d[i] = v;
            }
            LowPass( d, 5000f );
            return d;
        }

        // Gas through a burner nobody lit: bright noise with the low end taken out, and a faint flutter.
        private static float[] GasHiss() {
            var rng = new System.Random( 9100 );
            const float len = 3f;
            float[] hi = Noise( rng, len, 1f, 9000f );
            float[] lo = Noise( rng, len, 1f, 1800f );
            float[] d = new float[hi.Length];
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                d[i] = ( hi[i] - 0.85f * lo[i] ) * ( 0.9f + 0.1f * S( 2f / len * 3f, t ) );
            }
            return d;
        }

        // A gas explosion heard from inside it: the crack, a thump that drops in pitch, a long low rumble, then
        // glass and bits of house landing.
        private static float[] Boom() {
            var rng = new System.Random( 9200 );
            const float len = 5f;
            float[] d = new float[Samples( len )];
            var rumble = new Resonator( 55f, 40f );
            var body = new Resonator( 140f, 120f );
            var glass = new Resonator( 3800f, 600f );
            float lp = 0f, phase = 0f;
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float n = R( rng ) * 2f - 1f;
                float crack = t < 0.03f ? n * ( 1f - t / 0.03f ) : 0f;
                // The thump: a sine falling from 70 Hz to 25 Hz.
                float hz = Mathf.Lerp( 70f, 25f, Mathf.Clamp01( t / 0.8f ) );
                phase += hz / Rate;
                float thump = Mathf.Sin( 2f * Mathf.PI * phase ) * Mathf.Exp( -t * 1.6f );
                lp += ( n - lp ) * 0.02f;
                float roll = rumble.Run( n ) * 6f * Mathf.Exp( -t * 0.7f ) + body.Run( n ) * 2.5f * Mathf.Exp( -t * 2.5f );
                // Debris: sparse ticks after the first half second, thinning out.
                float tick = t > 0.5f && R( rng ) < 0.0009f * Mathf.Exp( -( t - 0.5f ) * 0.8f ) ? ( R( rng ) * 2f - 1f ) : 0f;
                d[i] = crack * 1.2f + thump * 1.4f + roll + lp * 1.5f * Mathf.Exp( -t * 1.2f ) + glass.Run( tick ) * 4f
                       + tick * 0.3f;
                d[i] *= Mathf.Clamp01( ( len - t ) / 0.8f );
            }
            return d;
        }

        // Something electrical dropped in water: a sharp pop, then a buzzing arc (60 Hz and its harmonics, with
        // crackle riding on it) that sags in pitch and cuts out as the breaker goes, and a last few spits.
        private static float[] Zap() {
            var rng = new System.Random( 9300 );
            const float len = 2.4f;
            float[] d = new float[Samples( len )];
            var hiss = new Resonator( 3200f, 1800f );
            float phase = 0f;
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float n = R( rng ) * 2f - 1f;
                float pop = t < 0.02f ? n * ( 1f - t / 0.02f ) * 0.5f : 0f;
                // The arc: on for 1.4 s, sagging from 60 Hz toward 45 as the power gives out, with stutters.
                float on = t < 1.4f ? 1f : 0f;
                float stutter = R( rng ) < 0.002f ? 0f : 1f;
                float hz = Mathf.Lerp( 60f, 45f, Mathf.Clamp01( t / 1.4f ) );
                phase += hz / Rate;
                float buzz = 0f;
                for ( int h = 1; h <= 9; h += 2 ) { buzz += Mathf.Sin( 2f * Mathf.PI * phase * h ) / h; }
                buzz = Mathf.Sign( buzz ) * Mathf.Pow( Mathf.Abs( buzz ), 0.5f );   // harsh, clipped
                float crackle = R( rng ) < 0.02f ? n : 0f;
                float arc = ( buzz * 0.5f + hiss.Run( crackle ) * 1.2f ) * on * stutter * ( 0.7f + 0.3f * S( 7f, t ) );
                // After the breaker: a few dying spits.
                float spit = t > 1.45f && R( rng ) < 0.0006f * Mathf.Exp( -( t - 1.45f ) * 2f ) ? n * 2f : 0f;
                d[i] = pop + arc + hiss.Run( spit ) * 2.5f;
            }
            return d;
        }

        // A fall from an upstairs window, heard from the one falling: air rushing past, then a deep, dull body
        // thump into grass (low, no ring), and the hedge settling around you.
        private static float[] Thud() {
            var rng = new System.Random( 9400 );
            const float len = 2.6f, land = 0.9f;
            float[] d = new float[Samples( len )];
            var body = new Resonator( 75f, 60f );
            var hedge = new Resonator( 2400f, 1500f );
            float wind = 0f, phase = 0f;
            for ( int i = 0; i < d.Length; i++ ) {
                float t = i / ( float ) Rate;
                float n = R( rng ) * 2f - 1f;
                // The whoosh grows until you land, then stops dead.
                wind += ( n - wind ) * 0.03f;
                float whoosh = t < land ? wind * 9f * ( t / land ) * ( t / land ) : 0f;
                float u = t - land;
                float thump = 0f, rustle = 0f;
                if ( u >= 0f ) {
                    float hz = Mathf.Lerp( 90f, 40f, Mathf.Clamp01( u / 0.15f ) );
                    phase += hz / Rate;
                    thump = Mathf.Sin( 2f * Mathf.PI * phase ) * Mathf.Exp( -u * 9f ) * 1.6f
                            + body.Run( u < 0.01f ? n : 0f ) * 0.08f;
                    rustle = hedge.Run( R( rng ) < 0.05f * Mathf.Exp( -u * 2.5f ) ? n : 0f ) * 1.2f;
                }
                d[i] = whoosh + thump + rustle;
            }
            LowPass( d, 6000f );
            return d;
        }

        private static int Samples( float seconds ) => Mathf.Max( 1, Mathf.RoundToInt( seconds * Rate ) );
        private static float R( System.Random rng ) => ( float ) rng.NextDouble();
        private static float S( float hz, float t ) => Mathf.Sin( 2f * Mathf.PI * hz * t );
        private static float Square( float hz, float t ) => Mathf.Sin( 2f * Mathf.PI * hz * t ) + Mathf.Sin( 6f * Mathf.PI * hz * t ) / 3f;

        // Low-passed noise for a loop: made a little long, then the overhang is faded into the start.
        private static float[] Noise( System.Random rng, float seconds, float gain, float cutoff ) {
            int n = Samples( seconds ), overlap = Samples( 0.25f );
            float[] raw = new float[n + overlap];
            float a = 1f - Mathf.Exp( -2f * Mathf.PI * cutoff / Rate ), y = 0f;
            for ( int i = 0; i < raw.Length; i++ ) {
                y += a * ( ( R( rng ) * 2f - 1f ) - y );
                raw[i] = y;
            }
            float peak = 1e-6f;
            foreach ( float v in raw ) { peak = Mathf.Max( peak, Mathf.Abs( v ) ); }
            float[] d = new float[n];
            for ( int i = 0; i < n; i++ ) {
                float v = raw[i];
                if ( i < overlap ) {
                    float w = i / ( float ) overlap;
                    v = v * w + raw[n + i] * ( 1f - w );
                }
                d[i] = v / peak * gain;
            }
            return d;
        }

        private static void LowPass( float[] d, float cutoff ) {
            float a = 1f - Mathf.Exp( -2f * Mathf.PI * cutoff / Rate ), y = 0f;
            for ( int i = 0; i < d.Length; i++ ) { y += a * ( d[i] - y ); d[i] = y; }
        }

        private static void Normalize( float[] d, float to ) {
            float peak = 1e-6f;
            foreach ( float v in d ) { peak = Mathf.Max( peak, Mathf.Abs( v ) ); }
            float k = to / peak;
            for ( int i = 0; i < d.Length; i++ ) { d[i] *= k; }
        }

        /// <summary>A two-pole resonator: rings at one frequency, the bandwidth says how quickly it dies.</summary>
        private struct Resonator {
            private float a1, a2, gain, y1, y2;

            public Resonator( float hz, float bandwidth ) : this() { Tune( hz, bandwidth ); }

            public void Tune( float hz, float bandwidth ) {
                float r = Mathf.Exp( -Mathf.PI * bandwidth / Rate );
                a1 = 2f * r * Mathf.Cos( 2f * Mathf.PI * hz / Rate );
                a2 = -r * r;
                gain = 1f - r;
            }

            public float Run( float x ) {
                float y = gain * x + a1 * y1 + a2 * y2;
                y2 = y1;
                y1 = y;
                return y;
            }
        }
    }
}
