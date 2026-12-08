using UnityEditor;
using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// The pictures on the ending cards in the main menu's gallery, painted in code.
    ///   Up In Smoke (the gas leak): the house at night with its roof on fire, smoke rolling up into the dark, the
    ///   family standing small on the lawn watching it, and fire-truck lights at the edge of the picture.
    ///   Lights Out (the hairdryer): the whole street dark under the moon, not one window lit, and the transformer on
    ///   the pole spitting a blue-white spark.
    ///   Grounded. Literally. (the window): your bedroom window from the yard in daylight, two boards nailed across
    ///   it in an X, a flattened bush underneath and a pair of crutches leaning on the siding.
    ///   Lemon Fresh (the bleach): a hospital room at night, the heart monitor's green line (one beat, then flat), and the jug in front
    ///   with its cheerful lemon on the label.
    /// Saved in DriveAssets/UI/Endings as sprites (synced through Drive: run ./push after rebuilding).
    /// </summary>
    public static class EndingArt {
        public const string Dir = "Assets/Project/DriveAssets/UI/Endings/";
        public const string GasLeak = Dir + "Ending_GasLeak.png";
        public const string Hairdryer = Dir + "Ending_Hairdryer.png";
        public const string WindowFall = Dir + "Ending_WindowFall.png";
        public const string Bleach = Dir + "Ending_Bleach.png";

        [MenuItem( "TroUble/Art/Rebuild Ending Pictures" )]
        public static void Rebuild() {
            Paint( GasLeak, 800, 500, 1.6f, 1f, Smoke, 0f );
            Paint( Hairdryer, 800, 500, 1.6f, 1f, Blackout, 0f );
            Paint( WindowFall, 800, 500, 1.6f, 1f, Boarded, 0f );
            Paint( Bleach, 800, 500, 1.6f, 1f, Hospital, 0f );
            AssetDatabase.Refresh();
            foreach ( string path in new[] { GasLeak, Hairdryer, WindowFall, Bleach } ) {
                AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceSynchronousImport );
                var ti = AssetImporter.GetAtPath( path ) as TextureImporter;
                if ( ti == null ) { continue; }
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
        }

        // Film grain and a vignette, like a photo (all four pictures).
        static Color Photo( Color c, float x, float y, int seed ) {
            float vig = 1f - 0.55f * Mathf.Pow( new Vector2( ( x / 1.6f - 0.5f ) * 1.3f, y - 0.5f ).magnitude, 2f );
            c = Mul( c, vig * ( 0.94f + 0.12f * Hash( Mathf.FloorToInt( x * 500f ), Mathf.FloorToInt( y * 500f ), seed ) ) );
            c.a = 1f;
            return c;
        }

        // ---- Lights Out ----

        static Px Blackout( float x, float y ) {
            const float ground = 0.2f;
            Vector2 spark = new( 1.38f, 0.6f );
            float toSpark = Vector2.Distance( new Vector2( x, y ), spark );
            // Night sky, a little lighter at the horizon, stars and the moon.
            Color c = Color.Lerp( new Color( 0.09f, 0.11f, 0.2f ), new Color( 0.02f, 0.025f, 0.07f ), Smooth( 0.2f, 1f, y ) );
            if ( Hash( Mathf.FloorToInt( x * 400f ), Mathf.FloorToInt( y * 400f ), 17 ) > 0.996f ) { c = Color.Lerp( c, Color.white, 0.75f ); }
            float moon = Vector2.Distance( new Vector2( x, y ), new Vector2( 0.3f, 0.82f ) );
            c = Color.Lerp( c, new Color( 0.2f, 0.22f, 0.3f ), Mathf.Exp( -moon * moon * 60f ) * 0.6f );
            if ( moon < 0.055f ) { c = Color.Lerp( new Color( 0.85f, 0.86f, 0.8f ), new Color( 0.7f, 0.72f, 0.68f ), Fbm( x, y, 0.02f, 18, 0f, 0f, 3 ) + 0.5f ); }
            // The spark's light on everything near it.
            float flare = Mathf.Exp( -toSpark * toSpark * 9f );
            c += new Color( 0.25f, 0.35f, 0.6f ) * flare * 0.6f;
            // The street: a row of houses, every window dark.
            float[] x0 = { -0.05f, 0.3f, 0.66f, 1.0f }, x1 = { 0.26f, 0.62f, 0.95f, 1.3f }, eave = { 0.46f, 0.52f, 0.44f, 0.5f }, peak = { 0.6f, 0.68f, 0.57f, 0.64f };
            for ( int i = 0; i < 4; i++ ) {
                float mid = ( x0[i] + x1[i] ) * 0.5f, half = ( x1[i] - x0[i] ) * 0.5f + 0.03f;
                float roof = Mathf.Lerp( peak[i], eave[i], Mathf.Abs( x - mid ) / half );
                bool wall = x > x0[i] && x < x1[i] && y >= ground && y < eave[i];
                bool top = Mathf.Abs( x - mid ) < half && y >= eave[i] - 0.001f && y < roof;
                if ( !wall && !top ) { continue; }
                c = Color.Lerp( new Color( 0.03f, 0.035f, 0.055f ), new Color( 0.1f, 0.12f, 0.2f ), flare * 0.8f );
                if ( !wall ) { continue; }
                // Windows: glass catching a little moonlight, frames black. Two floors of two.
                for ( int fl = 0; fl < 2; fl++ ) for ( int k = 0; k < 2; k++ ) {
                    float wx = x0[i] + ( x1[i] - x0[i] ) * ( 0.28f + k * 0.44f ), wy = ground + 0.06f + fl * ( eave[i] - ground ) * 0.5f;
                    if ( Mathf.Abs( x - wx ) < 0.035f && y > wy && y < wy + 0.08f ) {
                        c = new Color( 0.06f, 0.08f, 0.13f ) * ( 0.8f + 0.4f * Smooth( wy, wy + 0.08f, y ) );
                        if ( Mathf.Abs( x - wx ) < 0.003f || Mathf.Abs( y - wy - 0.04f ) < 0.003f ) { c = new Color( 0.02f, 0.02f, 0.03f ); }
                    }
                }
            }
            // The power line: a pole on the right, wires sagging away to the left, the transformer on top.
            bool pole = Mathf.Abs( x - 1.42f ) < 0.012f && y > ground - 0.02f && y < 0.74f;
            bool arm = Mathf.Abs( y - 0.7f ) < 0.008f && Mathf.Abs( x - 1.42f ) < 0.09f;
            bool can = Mathf.Abs( x - 1.38f ) < 0.03f && y > 0.56f && y < 0.64f;
            float sag = 0.7f - 0.06f * Mathf.Sin( Mathf.Clamp01( ( 1.42f - x ) / 1.5f ) * Mathf.PI );
            bool wire = x < 1.42f && ( Mathf.Abs( y - sag ) < 0.0025f || Mathf.Abs( y - sag + 0.035f ) < 0.0025f );
            if ( pole || arm || can || wire ) { c = Color.Lerp( new Color( 0.02f, 0.02f, 0.03f ), new Color( 0.15f, 0.2f, 0.35f ), flare ); }
            // The ground: dark lawns, the road in front.
            if ( y < ground ) {
                c = y < 0.09f ? new Color( 0.035f, 0.035f, 0.045f ) : new Color( 0.02f, 0.04f, 0.03f );
                c = Mul( c, 0.85f + 0.3f * Fbm( x, y, 0.01f, 19, 0f, 0f, 2 ) );
                c += new Color( 0.15f, 0.2f, 0.35f ) * flare * 0.5f;
                if ( y < 0.09f && Mathf.Abs( y - 0.045f ) < 0.003f && Frac( x * 6f ) < 0.5f ) { c = new Color( 0.12f, 0.11f, 0.08f ); }
            }
            // The spark: a white-hot core, blue around it, rays shooting out, and bits flying.
            float ang = Mathf.Atan2( y - spark.y, x - spark.x );
            float rays = Mathf.Pow( Mathf.Abs( Mathf.Sin( ang * 5f + 0.6f ) ), 12f ) * Mathf.Exp( -toSpark * 14f );
            float core = Mathf.Exp( -toSpark * toSpark * 900f );
            c = Color.Lerp( c, new Color( 0.55f, 0.75f, 1f ), Mathf.Clamp01( rays * 0.9f + Mathf.Exp( -toSpark * toSpark * 160f ) * 0.8f ) );
            c = Color.Lerp( c, Color.white, Mathf.Clamp01( core * 1.2f ) );
            if ( toSpark < 0.25f && Hash( Mathf.FloorToInt( x * 300f ), Mathf.FloorToInt( y * 300f ), 23 ) > 0.985f - 0.03f * ( 1f - toSpark / 0.25f ) ) { c = new Color( 0.9f, 0.95f, 1f ); }
            return new Px( Photo( c, x, y, 13 ) );
        }

        // ---- Grounded. Literally. ----

        static Px Boarded( float x, float y ) {
            const float ground = 0.16f;
            const float wx0 = 0.5f, wx1 = 1.02f, wy0 = 0.38f, wy1 = 0.88f;
            // Pale blue lap siding in afternoon light, each board's lower edge in shadow.
            float lap = Frac( ( y - ground ) / 0.055f );
            Color c = new Color( 0.62f, 0.7f, 0.76f ) * ( 0.9f + 0.1f * lap ) * ( 0.95f + 0.05f * Fbm( x, y, 0.08f, 61, 0f, 0f, 3 ) );
            if ( lap < 0.12f ) { c = Mul( c, 0.72f ); }
            // The window: white trim, dark glass with a sky reflection, the sill sticking out.
            bool trim = x > wx0 - 0.04f && x < wx1 + 0.04f && y > wy0 - 0.04f && y < wy1 + 0.04f;
            bool glass = x > wx0 && x < wx1 && y > wy0 && y < wy1;
            if ( trim ) { c = new Color( 0.9f, 0.9f, 0.86f ) * ( 0.92f + 0.08f * Smooth( wy0 - 0.04f, wy1, y ) ); }
            if ( glass ) {
                c = Color.Lerp( new Color( 0.18f, 0.22f, 0.27f ), new Color( 0.45f, 0.55f, 0.65f ), Smooth( wy0, wy1, y ) * 0.5f );
                // A diagonal glare.
                float glare = Frac( ( x + y * 0.8f ) * 2.2f );
                if ( glare < 0.08f ) { c = Color.Lerp( c, Color.white, 0.25f ); }
                // The curtain inside, drawn.
                if ( x < wx0 + 0.12f || x > wx1 - 0.12f ) { c = Color.Lerp( c, new Color( 0.45f, 0.25f, 0.22f ), 0.5f ); }
                // Muntin.
                if ( Mathf.Abs( x - ( wx0 + wx1 ) * 0.5f ) < 0.008f || Mathf.Abs( y - ( wy0 + wy1 ) * 0.5f ) < 0.008f ) { c = new Color( 0.88f, 0.88f, 0.84f ); }
            }
            if ( x > wx0 - 0.07f && x < wx1 + 0.07f && y > wy0 - 0.075f && y < wy0 - 0.04f ) { c = new Color( 0.82f, 0.82f, 0.78f ) * ( y < wy0 - 0.06f ? 0.75f : 1f ); }
            // Two boards nailed across it in an X, with the nail heads showing.
            Vector2 cen = new( ( wx0 + wx1 ) * 0.5f, ( wy0 + wy1 ) * 0.5f );
            foreach ( float sgn in new[] { 1f, -1f } ) {
                Vector2 dir = new Vector2( wx1 - wx0 + 0.1f, ( wy1 - wy0 + 0.1f ) * sgn ).normalized;
                Vector2 rel = new Vector2( x, y ) - cen;
                float along = Vector2.Dot( rel, dir ), across = dir.x * rel.y - dir.y * rel.x;
                float halfLen = 0.4f;
                if ( Mathf.Abs( across ) < 0.035f && Mathf.Abs( along ) < halfLen ) {
                    float grain = Fbm( along * 0.4f, across * 6f, 0.02f, sgn > 0f ? 71 : 72, 0f, 0f, 3 );
                    c = new Color( 0.66f, 0.5f, 0.32f ) * ( 0.85f + 0.25f * grain );
                    if ( Mathf.Abs( across ) > 0.03f ) { c = Mul( c, 0.7f ); }
                    foreach ( float e in new[] { -0.34f, 0.34f } ) {
                        foreach ( float o in new[] { -0.015f, 0.015f } ) {
                            if ( new Vector2( along - e, across - o ).magnitude < 0.006f ) { c = new Color( 0.25f, 0.25f, 0.27f ); }
                        }
                    }
                }
            }
            // The flower bed, and the bush you landed in, flattened.
            if ( y < ground + 0.06f && y > ground - 0.02f ) {
                float bush = Mathf.Exp( -( x - 0.78f ) * ( x - 0.78f ) * 40f );
                float top = ground + 0.02f + 0.05f * Fbm( x, 0f, 0.03f, 73, 0f, 0f, 3 ) * ( 1f - bush ) + 0.005f;
                if ( y < top ) { c = new Color( 0.2f, 0.32f, 0.14f ) * ( 0.8f + 0.4f * Fbm( x, y, 0.008f, 74, 0f, 0f, 2 ) ); }
            }
            if ( y < ground ) {
                c = new Color( 0.3f, 0.45f, 0.2f ) * ( 0.85f + 0.3f * Fbm( x, y, 0.006f, 75, 0f, 0f, 2 ) );
                // The dent in the dirt.
                float dent = ( x - 0.78f ) * ( x - 0.78f ) * 30f + ( y - 0.1f ) * ( y - 0.1f ) * 300f;
                if ( dent < 1f ) { c = Color.Lerp( new Color( 0.32f, 0.24f, 0.16f ), c, dent ); }
            }
            // A pair of crutches leaning on the siding at the right.
            foreach ( float cx in new[] { 1.3f, 1.36f } ) {
                float lean = ( y - ground ) * 0.12f;
                float px = x - ( cx + lean );
                bool stick = Mathf.Abs( px ) < 0.009f && y > ground - 0.03f && y < 0.66f;
                bool pad = Mathf.Abs( px ) < 0.04f && y > 0.66f && y < 0.69f;
                bool grip = Mathf.Abs( px ) < 0.03f && Mathf.Abs( y - 0.46f ) < 0.008f;
                bool foot = Mathf.Abs( px ) < 0.013f && y > ground - 0.03f && y < ground;
                if ( stick || grip ) { c = new Color( 0.7f, 0.72f, 0.74f ) * ( px > 0f ? 0.8f : 1f ); }
                if ( pad || foot ) { c = new Color( 0.12f, 0.12f, 0.13f ); }
            }
            // The house's shadow edge falling across from the left, late in the day.
            if ( x + y * 0.3f < 0.22f ) { c = Mul( c, 0.7f ); }
            return new Px( Photo( c, x, y, 14 ) );
        }

        // ---- Lemon Fresh ----

        static Px Hospital( float x, float y ) {
            const float table = 0.24f;
            // Hospital wall at night: pale green under one weak light, darker toward the corners.
            float lamp = Mathf.Exp( -( ( x - 0.6f ) * ( x - 0.6f ) * 1.2f + ( y - 0.9f ) * ( y - 0.9f ) * 2f ) );
            Color c = Color.Lerp( new Color( 0.1f, 0.15f, 0.13f ), new Color( 0.38f, 0.48f, 0.42f ), lamp );
            if ( Frac( x / 0.2f ) < 0.012f || Frac( ( y - table ) / 0.2f ) < 0.012f ) { c = Mul( c, 0.85f ); }   // tile joints
            // The heart monitor on the wall: a dark screen with a green line, bright at the leading edge. One beat,
            // then nothing: the line runs flat all the way to the edge.
            const float mx0 = 0.72f, mx1 = 1.5f, my0 = 0.5f, my1 = 0.86f;
            if ( x > mx0 - 0.03f && x < mx1 + 0.03f && y > my0 - 0.03f && y < my1 + 0.03f ) { c = new Color( 0.16f, 0.17f, 0.17f ); }
            if ( x > mx0 && x < mx1 && y > my0 && y < my1 ) {
                c = new Color( 0.02f, 0.05f, 0.04f );
                if ( Frac( ( x - mx0 ) / 0.06f ) < 0.03f || Frac( ( y - my0 ) / 0.06f ) < 0.03f ) { c = new Color( 0.03f, 0.08f, 0.06f ); }
                float ph = ( x - mx0 ) / 0.26f;
                float beat = ph < 0.4f || ph > 1f ? 0f
                           : ph < 0.45f ? Mathf.Lerp( 0f, 0.02f, ( ph - 0.4f ) / 0.05f )
                           : ph < 0.5f ? Mathf.Lerp( 0.02f, -0.03f, ( ph - 0.45f ) / 0.05f )
                           : ph < 0.54f ? Mathf.Lerp( -0.03f, 0.13f, ( ph - 0.5f ) / 0.04f )
                           : ph < 0.58f ? Mathf.Lerp( 0.13f, -0.05f, ( ph - 0.54f ) / 0.04f )
                           : ph < 0.63f ? Mathf.Lerp( -0.05f, 0f, ( ph - 0.58f ) / 0.05f ) : 0f;
                float trace = my0 + 0.15f + beat;
                float d = Mathf.Abs( y - trace );
                float fresh = Smooth( mx0, mx1 - 0.08f, x ) * ( x < mx1 - 0.06f ? 1f : 0f );
                float line = ( Mathf.Exp( -d * d / ( 0.004f * 0.004f ) ) + 0.35f * Mathf.Exp( -d * d / ( 0.02f * 0.02f ) ) ) * ( 0.25f + 0.75f * fresh );
                c = Color.Lerp( c, new Color( 0.45f, 1f, 0.55f ), Mathf.Clamp01( line ) );
            }
            // The table (a hospital tray), lit from the lamp.
            if ( y < table ) {
                c = Color.Lerp( new Color( 0.12f, 0.12f, 0.14f ), new Color( 0.42f, 0.43f, 0.45f ), Smooth( 0f, table, y ) * ( 0.5f + 0.5f * lamp ) );
                if ( y > table - 0.012f ) { c = new Color( 0.55f, 0.56f, 0.58f ); }
            }
            // The jug: white plastic, shoulders up into a neck with a blue cap, a loop handle, and the label.
            const float jx = 0.5f, w = 0.13f;
            float yb = y - table;
            float halfW = yb < 0.28f ? w : yb < 0.36f ? Mathf.Lerp( w, 0.035f, Smooth( 0.28f, 0.36f, yb ) ) : 0.035f;
            float corner = Mathf.Max( 0f, Mathf.Abs( x - jx ) - ( halfW - 0.025f ) ) + Mathf.Max( 0f, 0.025f - yb );
            bool body = yb > 0f && yb < 0.4f && Mathf.Abs( x - jx ) < halfW && corner < 0.03f;
            bool cap = yb >= 0.4f && yb < 0.45f && Mathf.Abs( x - jx ) < 0.04f;
            Vector2 hc = new( jx + 0.09f, table + 0.31f );
            float hr = Vector2.Distance( new Vector2( x, y ), hc );
            bool handle = hr > 0.035f && hr < 0.055f && x > jx + 0.03f && y > table + 0.26f;
            if ( body || handle ) {
                float shade = 0.75f + 0.25f * Mathf.Cos( ( x - jx + 0.03f ) / w * 1.4f );
                c = new Color( 0.9f, 0.92f, 0.9f ) * shade * ( 0.8f + 0.2f * lamp );
                // The label: blue, a white band, and a big yellow lemon.
                if ( body && yb > 0.06f && yb < 0.24f && Mathf.Abs( x - jx ) < w - 0.015f ) {
                    c = new Color( 0.12f, 0.22f, 0.62f ) * shade;
                    if ( Mathf.Abs( yb - 0.2f ) < 0.015f ) { c = new Color( 0.92f, 0.92f, 0.95f ) * shade; }
                    Vector2 lem = new( ( x - jx ) / 0.065f, ( yb - 0.12f ) / 0.042f );
                    float r = lem.magnitude + 0.08f * Mathf.Pow( Mathf.Abs( lem.x ), 6f );
                    if ( r < 1f ) { c = Color.Lerp( new Color( 1f, 0.88f, 0.2f ), new Color( 0.85f, 0.65f, 0.1f ), Smooth( 0.4f, 1f, r ) ) * shade; }
                    if ( Mathf.Abs( lem.x - 0.25f ) < 0.06f && lem.y > 0.9f && lem.y < 1.4f ) { c = new Color( 0.25f, 0.5f, 0.15f ) * shade; }
                }
            }
            if ( cap ) { c = new Color( 0.1f, 0.25f, 0.7f ) * ( 0.8f + 0.2f * lamp ); }
            // A paper cup knocked over beside it, and the jug's shadow on the tray.
            if ( y < table && y > table - 0.05f && Mathf.Abs( x - ( jx + 0.05f ) ) < 0.2f ) { c = Mul( c, 0.75f ); }
            Vector2 cup = new( x - 0.88f, y - ( table + 0.03f ) );
            if ( Mathf.Abs( cup.y ) < 0.03f - cup.x * 0.08f && cup.x > -0.06f && cup.x < 0.06f ) { c = new Color( 0.88f, 0.88f, 0.84f ) * ( 0.85f + 0.15f * lamp ); }
            return new Px( Photo( c, x, y, 15 ) );
        }

        // ---- Up In Smoke ----

        const float Ground = 0.2f, Eave = 0.56f, Peak = 0.76f, L0 = 0.48f, L1 = 1.12f;

        static float RoofAt( float x ) {
            float mid = ( L0 + L1 ) * 0.5f;
            return Mathf.Lerp( Peak, Eave, Mathf.Abs( x - mid ) / ( ( L1 - L0 ) * 0.5f + 0.06f ) );
        }

        static Px Smoke( float x, float y ) {
            float mid = ( L0 + L1 ) * 0.5f;
            // The sky: night, glowing orange low down around the house.
            float glow = Mathf.Exp( -( ( x - mid ) * ( x - mid ) * 1.6f + ( y - 0.45f ) * ( y - 0.45f ) * 3.5f ) );
            Color c = Color.Lerp( new Color( 0.05f, 0.05f, 0.13f ), new Color( 0.12f, 0.08f, 0.16f ), 1f - y );
            c = Color.Lerp( c, new Color( 0.85f, 0.36f, 0.08f ), glow * 0.75f );
            // Stars, up where the glow doesn't reach.
            if ( Hash( Mathf.FloorToInt( x * 420f ), Mathf.FloorToInt( y * 420f ), 7 ) > 0.997f && glow < 0.2f ) { c = Color.Lerp( c, Color.white, 0.7f ); }
            // Smoke rolling up and drifting right.
            float sx = x - mid - ( y - 0.6f ) * 0.45f;
            float width = 0.12f + ( y - 0.6f ) * 0.55f;
            float plume = 1f - Smooth( width * 0.6f, width * 1.25f, Mathf.Abs( sx + 0.12f * Fbm( x, y * 0.7f, 0.18f, 5, 0f, 0f, 3 ) ) );
            plume *= Smooth( 0.55f, 0.75f, y );
            float billow = Fbm( x - y * 0.3f, y, 0.07f, 11, 0f, 0f, 5 );
            plume *= Smooth( 0.25f, 0.6f, billow + 0.25f );
            Color smoke = Color.Lerp( new Color( 0.32f, 0.18f, 0.1f ), new Color( 0.13f, 0.12f, 0.13f ), Smooth( 0.6f, 0.95f, y ) );
            smoke = Mul( smoke, 0.75f + 0.5f * billow );
            c = Color.Lerp( c, smoke, Mathf.Clamp01( plume ) * 0.95f );
            // Embers.
            if ( y > 0.6f && Hash( Mathf.FloorToInt( x * 260f ), Mathf.FloorToInt( y * 260f ), 9 ) > 0.993f && plume > 0.2f ) { c = new Color( 1f, 0.7f, 0.25f ); }
            // The lawn, lit orange near the house.
            if ( y < Ground ) {
                float lit = Mathf.Exp( -( x - mid ) * ( x - mid ) * 3f ) * Smooth( 0f, Ground, y );
                c = Color.Lerp( new Color( 0.03f, 0.05f, 0.03f ), new Color( 0.35f, 0.17f, 0.05f ), lit * 0.8f );
                c = Mul( c, 0.85f + 0.3f * Fbm( x, y, 0.01f, 21, 0f, 0f, 2 ) );
            }
            // The house: a black two-storey shape with a gable roof, a chimney, the windows lit by the fire inside.
            float roof = RoofAt( x );
            bool inHouse = y >= Ground && x > L0 && x < L1 && y < Eave;
            bool inRoof = y >= Eave - 0.001f && y < roof && x > L0 - 0.06f && x < L1 + 0.06f;
            bool chimney = x > L1 - 0.17f && x < L1 - 0.11f && y < Peak + 0.02f && y > Eave;
            if ( inHouse || inRoof || chimney ) {
                c = new Color( 0.035f, 0.028f, 0.03f );
                if ( inHouse ) {
                    // Siding lines, barely.
                    if ( Frac( ( y - Ground ) * 60f ) < 0.08f ) { c = Mul( c, 1.6f ); }
                    // Windows: two floors of three, and the door.
                    for ( int fl = 0; fl < 2; fl++ ) for ( int k = 0; k < 3; k++ ) {
                        float wx = L0 + 0.12f + k * 0.2f, wy = Ground + 0.08f + fl * 0.16f;
                        if ( fl == 0 && k == 1 ) { continue; }
                        if ( Mathf.Abs( x - wx ) < 0.04f && y > wy && y < wy + 0.08f ) {
                            float f = 0.6f + 0.4f * Fbm( x * 3f, y * 3f, 0.05f, 31 + k, 0f, 0f, 2 );
                            c = Color.Lerp( new Color( 0.9f, 0.3f, 0.05f ), new Color( 1f, 0.85f, 0.4f ), f * Smooth( wy, wy + 0.08f, y ) );
                            if ( Mathf.Abs( x - wx ) < 0.004f || Mathf.Abs( y - wy - 0.04f ) < 0.004f ) { c = new Color( 0.05f, 0.03f, 0.03f ); }
                        }
                    }
                    if ( Mathf.Abs( x - ( L0 + 0.32f ) ) < 0.035f && y < Ground + 0.12f ) { c = new Color( 0.75f, 0.25f, 0.04f ); }
                }
            }
            // Flames: off the roof, licking up out of the upstairs windows, a hole burnt through on the right.
            float top = roof + 0.02f;
            float fl2 = 0f;
            if ( x > L0 - 0.02f && x < L1 + 0.02f ) {
                float h = 0.06f + 0.16f * Fbm( x, 0.3f, 0.05f, 41, 0f, 0f, 3 ) + 0.1f * Smooth( 0.75f, 1.05f, x );
                float tongue = Fbm( x * 1.3f, y * 0.8f - x * 0.2f, 0.03f, 43, 0f, 0f, 4 );
                float rise = ( y - ( roof - 0.03f ) ) / h;
                fl2 = Mathf.Clamp01( 1.2f - rise - ( 1f - tongue ) * 0.9f ) * Smooth( -0.1f, 0.05f, rise );
            }
            for ( int k = 0; k < 3; k++ ) {
                float wx = L0 + 0.12f + k * 0.2f, wy = Ground + 0.24f;
                if ( Mathf.Abs( x - wx ) < 0.05f && y > wy + 0.06f && y < Eave + 0.08f ) {
                    float t = Fbm( x * 2f, y, 0.025f, 51 + k, 0f, 0f, 3 );
                    fl2 = Mathf.Max( fl2, Mathf.Clamp01( t * 1.4f - ( y - wy ) * 4f + 0.3f ) * ( 1f - Mathf.Abs( x - wx ) / 0.05f ) );
                }
            }
            if ( fl2 > 0f ) {
                Color flame = fl2 > 0.7f ? Color.Lerp( new Color( 1f, 0.72f, 0.2f ), new Color( 1f, 0.95f, 0.7f ), ( fl2 - 0.7f ) / 0.3f )
                            : Color.Lerp( new Color( 0.75f, 0.15f, 0.03f ), new Color( 1f, 0.72f, 0.2f ), fl2 / 0.7f );
                c = Color.Lerp( c, flame, Smooth( 0f, 0.25f, fl2 ) );
            }
            // The family on the lawn, small, watching. Two grown-ups, two kids, in a row.
            float[] fx = { 0.2f, 0.26f, 0.31f, 0.355f };
            float[] fh = { 0.13f, 0.125f, 0.08f, 0.07f };
            for ( int i = 0; i < 4; i++ ) {
                float bx = x - fx[i], by = y - ( Ground - 0.04f );
                float hh = fh[i];
                bool body = Mathf.Abs( bx ) < hh * 0.16f * ( 1f - by / hh * 0.25f ) && by > 0f && by < hh * 0.78f;
                bool head = new Vector2( bx, by - hh * 0.88f ).magnitude < hh * 0.12f;
                if ( body || head ) { c = new Color( 0.02f, 0.02f, 0.025f ); }
            }
            // Fire-truck lights spilling in from the right.
            float red = Mathf.Exp( -( ( x - 1.62f ) * ( x - 1.62f ) * 20f + ( y - 0.12f ) * ( y - 0.12f ) * 40f ) );
            float blue = Mathf.Exp( -( ( x - 1.5f ) * ( x - 1.5f ) * 30f + ( y - 0.18f ) * ( y - 0.18f ) * 50f ) );
            c += new Color( 0.6f, 0.05f, 0.05f ) * red + new Color( 0.05f, 0.12f, 0.55f ) * blue * 0.7f;
            // Film grain and a vignette, like a photo.
            float vig = 1f - 0.55f * Mathf.Pow( new Vector2( ( x / 1.6f - 0.5f ) * 1.3f, y - 0.5f ).magnitude, 2f );
            c = Mul( c, vig * ( 0.94f + 0.12f * Hash( Mathf.FloorToInt( x * 500f ), Mathf.FloorToInt( y * 500f ), 3 ) ) );
            c.a = 1f;
            return new Px( c );
        }
    }
}
