using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// The pictures on the walls: thrift-store paintings, all of them impersonal, each a little wrong if you look
    /// (one goose flying the other way, a figure at the tree line, a chair whose shadow has someone in it), plus the
    /// boys' posters. Painted soft and aged: yellowed varnish, canvas weave.
    /// </summary>
    public static class PhotoGen {
        public static readonly string[] ArtNames = { "Art_Field", "Art_Geese", "Art_Ship", "Art_Dog", "Art_HouseNight", "Art_Chair" };

        public static void All( string dir ) {
            Paint( dir + "Painting_Living.png", 400, 240, 1.667f, 1f, ( x, y ) => Canvas( Sunset( x, y ), x, y, 11 ) );
            Paint( dir + "Painting_Foyer.png", 320, 246, 1.3f, 1f, ( x, y ) => Canvas( Lighthouse( x, y ), x, y, 12 ) );
            Paint( dir + "Painting_Dining.png", 400, 240, 1.667f, 1f, ( x, y ) => Canvas( Fruit( x, y ), x, y, 13 ) );
            Paint( dir + "Art_Field.png", 400, 300, 1.333f, 1f, ( x, y ) => Canvas( Field( x, y ), x, y, 14 ) );
            Paint( dir + "Art_Geese.png", 400, 240, 1.667f, 1f, ( x, y ) => Canvas( Geese( x, y ), x, y, 15 ) );
            Paint( dir + "Art_Ship.png", 320, 246, 1.3f, 1f, ( x, y ) => Canvas( Ship( x, y ), x, y, 16 ) );
            Paint( dir + "Art_Dog.png", 240, 316, 0.76f, 1f, ( x, y ) => Canvas( Dog( x, y ), x, y, 17 ) );
            Paint( dir + "Art_HouseNight.png", 320, 240, 1.333f, 1f, ( x, y ) => Canvas( HouseNight( x, y ), x, y, 18 ) );
            Paint( dir + "Art_Chair.png", 240, 300, 0.8f, 1f, ( x, y ) => Canvas( Chair( x, y ), x, y, 19 ) );
            Paint( dir + "Poster_Space.png", 300, 400, 0.75f, 1f, ( x, y ) => Poster( Space( x, y ), x, y, 21 ) );
            Paint( dir + "Poster_Skate.png", 300, 400, 0.75f, 1f, ( x, y ) => Poster( Skate( x, y ), x, y, 22 ) );
            Paint( dir + "Poster_Dino.png", 300, 400, 0.75f, 1f, ( x, y ) => Poster( Dino( x, y ), x, y, 23 ) );
        }

        // ---- Bits ----

        static float Soft( float d, float edge, float blur ) => 1f - Mathf.SmoothStep( 0f, 1f, Mathf.InverseLerp( edge - blur, edge + blur, d ) );
        static float Oval( float x, float y, float cx, float cy, float rx, float ry, float blur ) {
            float k = Mathf.Sqrt( ( x - cx ) * ( x - cx ) / ( rx * rx ) + ( y - cy ) * ( y - cy ) / ( ry * ry ) );
            return Soft( k, 1f, blur / Mathf.Min( rx, ry ) );
        }
        static float Box( float x, float y, float x0, float y0, float x1, float y1, float blur ) =>
            Soft( Mathf.Max( Mathf.Max( x0 - x, x - x1 ), Mathf.Max( y0 - y, y - y1 ) ), 0f, blur );

        // A goose in flight, facing +x (dir = -1 faces the other way), centred at (cx, cy), s wide.
        static float Goose( float x, float y, float cx, float cy, float s, float dir, float flap ) {
            float lx = ( x - cx ) * dir / s, ly = ( y - cy ) / s;
            float body = Oval( lx, ly, 0f, 0f, 0.32f, 0.07f, 0.03f );
            float neck = Box( lx, ly, 0.25f, -0.02f, 0.55f, 0.025f, 0.02f );
            float head = Oval( lx, ly, 0.58f, 0.01f, 0.06f, 0.045f, 0.02f );
            float wing = 0f;
            for ( int sgn = -1; sgn <= 1; sgn += 2 ) {
                float t = -ly * sgn;   // along the wing, out from the body
                if ( t > 0f && t < 0.5f ) { float wx = -0.05f + flap * t * 0.6f; wing = Mathf.Max( wing, Soft( Mathf.Abs( lx - wx ), 0.08f * ( 1f - t * 1.6f ), 0.02f ) ); }
            }
            return Mathf.Clamp01( Mathf.Max( Mathf.Max( body, neck ), Mathf.Max( head, wing ) ) );
        }

        // ---- The thrift-store paintings ----

        // Wheat to a dark tree line. A pale, thin, too-tall figure stands at the edge of the trees.
        static Color Field( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.78f, 0.76f, 0.66f ), new Color( 0.52f, 0.6f, 0.66f ), Smooth( 0.45f, 1f, y ) );
            float trees = 0.45f + 0.05f * Fbm( x, 0f, 0.06f, 301, 0f, 0f, 4 ) + 0.03f * Mathf.Sin( x * 7f );
            if ( y < trees ) { c = new Color( 0.2f, 0.24f, 0.17f ) * ( 0.85f + 0.2f * Fbm( x, y, 0.02f, 302, 0f, 0f, 3 ) ); }
            if ( y < 0.4f ) {
                float rows = 0.5f + 0.5f * Mathf.Sin( ( x - 0.66f ) / Mathf.Max( 0.05f, 0.42f - y ) * 3f );
                c = Color.Lerp( new Color( 0.74f, 0.6f, 0.28f ), new Color( 0.62f, 0.46f, 0.2f ), rows * 0.6f + 0.2f * Fbm( x, y, 0.02f, 303, 0f, 0f, 3 ) );
                c *= 0.75f + 0.25f * Smooth( 0f, 0.4f, y );
            }
            float fig = Box( x, y, 0.905f, 0.4f, 0.915f, 0.49f, 0.003f ) + Oval( x, y, 0.91f, 0.497f, 0.007f, 0.009f, 0.003f );
            c = Color.Lerp( c, new Color( 0.78f, 0.76f, 0.7f ), Mathf.Clamp01( fig ) * 0.75f );
            return c;
        }

        // A marsh at dusk, a skein of geese heading south. The last one flies the other way.
        static Color Geese( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.86f, 0.56f, 0.38f ), new Color( 0.36f, 0.34f, 0.5f ), Smooth( 0.25f, 1f, y ) );
            if ( y < 0.3f ) {
                c = Color.Lerp( new Color( 0.5f, 0.4f, 0.42f ), new Color( 0.8f, 0.55f, 0.4f ), y / 0.3f ) * ( 0.9f + 0.1f * Mathf.Sin( y * 300f + x * 8f ) );
                float reed = Mathf.Abs( Mathf.Sin( x * 90f + Fbm( x, 0f, 0.05f, 311, 0f, 0f, 2 ) * 8f ) );
                if ( reed > 0.92f && y < 0.12f + 0.1f * Hash( Mathf.FloorToInt( x * 30f ), 1, 312 ) ) { c = new Color( 0.18f, 0.16f, 0.14f ); }
            }
            float g = 0f;
            for ( int i = 0; i < 8; i++ ) {
                int arm = i % 2 == 0 ? 1 : -1, k = i / 2 + 1;
                g = Mathf.Max( g, Goose( x, y, 0.55f + k * 0.11f, 0.66f + arm * k * 0.045f, 0.07f, -1f, 0.6f ) );
            }
            g = Mathf.Max( g, Goose( x, y, 0.45f, 0.66f, 0.07f, -1f, 0.6f ) );
            g = Mathf.Max( g, Goose( x, y, 1.27f, 0.5f, 0.065f, 1f, -0.4f ) );
            return Color.Lerp( c, new Color( 0.16f, 0.14f, 0.16f ), g );
        }

        // A ship in a gale. Far off, a rowboat with someone standing up in it, no oars.
        static Color Ship( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.5f, 0.52f, 0.5f ), new Color( 0.3f, 0.32f, 0.36f ), Smooth( 0.4f, 1f, y + 0.2f * Fbm( x, y, 0.15f, 321, 0f, 0f, 3 ) ) );
            float sea = 0.38f + 0.03f * Mathf.Sin( x * 14f ) + 0.02f * Fbm( x, 0f, 0.05f, 322, 0f, 0f, 3 );
            if ( y < sea ) {
                float wave = 0.5f + 0.5f * Mathf.Sin( x * 30f + y * 70f + Fbm( x, y, 0.08f, 323, 0f, 0f, 3 ) * 5f );
                c = Color.Lerp( new Color( 0.14f, 0.22f, 0.22f ), new Color( 0.32f, 0.42f, 0.4f ), wave * Smooth( 0f, sea, y ) );
                if ( wave > 0.93f ) { c = Color.Lerp( c, new Color( 0.82f, 0.84f, 0.8f ), 0.6f ); }
            }
            // The ship: hull, three masts, sails.
            float hull = Box( x, y, 0.36f, 0.33f, 0.74f, 0.4f, 0.004f ) * ( y > 0.33f + Mathf.Max( 0f, Mathf.Abs( x - 0.55f ) - 0.15f ) * 0.4f ? 1f : 0f );
            c = Color.Lerp( c, new Color( 0.22f, 0.14f, 0.1f ), hull );
            foreach ( float mx in new[] { 0.44f, 0.55f, 0.66f } ) {
                c = Color.Lerp( c, new Color( 0.2f, 0.14f, 0.1f ), Box( x, y, mx - 0.003f, 0.4f, mx + 0.003f, 0.78f, 0.002f ) );
                for ( int s = 0; s < 3; s++ ) {
                    float sy = 0.46f + s * 0.1f, sw = 0.05f - s * 0.008f;
                    float bulge = 0.012f * Mathf.Sin( Mathf.InverseLerp( sy, sy + 0.08f, y ) * Mathf.PI );
                    c = Color.Lerp( c, new Color( 0.8f, 0.76f, 0.66f ), Box( x - bulge, y, mx - sw, sy, mx + sw, sy + 0.08f, 0.004f ) );
                }
            }
            float boat = Box( x, y, 1.08f, 0.33f, 1.13f, 0.345f, 0.003f );
            float man = Box( x, y, 1.103f, 0.345f, 1.108f, 0.385f, 0.002f ) + Oval( x, y, 1.1055f, 0.39f, 0.004f, 0.005f, 0.002f );
            return Color.Lerp( c, new Color( 0.12f, 0.1f, 0.1f ), Mathf.Clamp01( boat + man ) );
        }

        // A spaniel, in oils, on a brown ground. Its eyes have whites, and they look off to the side like a person's.
        static Color Dog( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.14f, 0.1f, 0.07f ), new Color( 0.3f, 0.22f, 0.14f ), Oval( x, y, 0.38f, 0.55f, 0.6f, 0.6f, 0.3f ) );
            Color fur = new( 0.55f, 0.34f, 0.18f ), white = new( 0.86f, 0.8f, 0.7f );
            float n = Fbm( x, y, 0.03f, 331, 0f, 0f, 3 );
            c = Color.Lerp( c, white * ( 0.9f + 0.1f * n ), Oval( x, y, 0.38f, 0.12f, 0.3f, 0.2f, 0.02f ) );   // chest
            c = Color.Lerp( c, fur * ( 0.85f + 0.2f * n ), Oval( x, y, 0.2f, 0.42f, 0.09f, 0.2f, 0.02f ) );    // ears
            c = Color.Lerp( c, fur * ( 0.85f + 0.2f * n ), Oval( x, y, 0.56f, 0.42f, 0.09f, 0.2f, 0.02f ) );
            c = Color.Lerp( c, fur * ( 0.95f + 0.15f * n ), Oval( x, y, 0.38f, 0.6f, 0.17f, 0.16f, 0.015f ) );   // head
            c = Color.Lerp( c, white * ( 0.92f + 0.1f * n ), Oval( x, y, 0.38f, 0.5f, 0.07f, 0.1f, 0.015f ) );   // blaze and muzzle
            c = Color.Lerp( c, new Color( 0.1f, 0.07f, 0.06f ), Oval( x, y, 0.38f, 0.45f, 0.03f, 0.02f, 0.006f ) );   // nose
            foreach ( float ex in new[] { 0.31f, 0.45f } ) {
                c = Color.Lerp( c, new Color( 0.9f, 0.88f, 0.82f ), Oval( x, y, ex, 0.62f, 0.028f, 0.017f, 0.004f ) );
                c = Color.Lerp( c, new Color( 0.12f, 0.08f, 0.06f ), Oval( x, y, ex - 0.015f, 0.62f, 0.012f, 0.013f, 0.003f ) );
            }
            return c;
        }

        // This house, at dusk, painted from the road. Every window dark but one upstairs, and someone in it.
        static Color HouseNight( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.32f, 0.3f, 0.42f ), new Color( 0.12f, 0.13f, 0.24f ), Smooth( 0.4f, 1f, y ) );
            if ( y < 0.2f ) { c = new Color( 0.12f, 0.16f, 0.1f ) * ( 0.9f + 0.2f * Fbm( x, y, 0.03f, 341, 0f, 0f, 3 ) ); }
            float house = Box( x, y, 0.25f, 0.18f, 1.08f, 0.66f, 0.005f );
            c = Color.Lerp( c, new Color( 0.3f, 0.34f, 0.4f ) * ( 0.92f + 0.08f * Mathf.Sin( y * 260f ) ), house );
            float roofY = 0.66f + 0.2f * ( 1f - Mathf.Abs( x - 0.665f ) / 0.46f );
            if ( x > 0.2f && x < 1.13f && y > 0.64f && y < roofY ) { c = new Color( 0.1f, 0.09f, 0.1f ); }
            foreach ( float cx in new[] { 0.36f, 0.58f, 0.86f } ) {
                c = Color.Lerp( c, new Color( 0.07f, 0.08f, 0.1f ), Box( x, y, cx - 0.05f, 0.24f, cx + 0.05f, 0.36f, 0.004f ) );
                bool lit = cx > 0.8f;
                Color w = lit ? new Color( 0.95f, 0.78f, 0.45f ) : new Color( 0.07f, 0.08f, 0.1f );
                c = Color.Lerp( c, w, Box( x, y, cx - 0.05f, 0.46f, cx + 0.05f, 0.58f, 0.004f ) );
            }
            // In the lit window: a tall shape, just the shoulders and head.
            float fig = Oval( x, y, 0.86f, 0.53f, 0.013f, 0.016f, 0.004f ) + Box( x, y, 0.835f, 0.46f, 0.885f, 0.505f, 0.006f );
            c = Color.Lerp( c, new Color( 0.18f, 0.12f, 0.08f ), Mathf.Clamp01( fig ) * ( x > 0.81f && x < 0.91f && y > 0.46f && y < 0.58f ? 1f : 0f ) );
            c = Color.Lerp( c, new Color( 0.2f, 0.17f, 0.15f ), Box( x, y, 0.69f, 0.18f, 0.76f, 0.38f, 0.004f ) );
            return c;
        }

        // A plain chair by a window, a square of light on the floor. The chair's shadow has someone sitting in it.
        static Color Chair( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.62f, 0.58f, 0.5f ), new Color( 0.5f, 0.46f, 0.4f ), y );
            if ( y < 0.32f ) { c = new Color( 0.4f, 0.3f, 0.22f ) * ( 0.9f + 0.1f * Mathf.Sin( x * 60f ) ); }
            c = Color.Lerp( c, new Color( 0.82f, 0.86f, 0.84f ), Box( x, y, 0.08f, 0.52f, 0.3f, 0.86f, 0.004f ) );
            c = Color.Lerp( c, new Color( 0.45f, 0.4f, 0.34f ), Box( x, y, 0.185f, 0.52f, 0.195f, 0.86f, 0.002f ) );
            // Sunlight on the floor, and the shadow in it: chair-back, and a head and shoulders above it.
            float sun = Box( x - ( 0.32f - y ) * 0.6f, y, 0.15f, 0.05f, 0.45f, 0.3f, 0.01f ) * ( y < 0.31f ? 1f : 0f );
            c = Color.Lerp( c, new Color( 0.66f, 0.54f, 0.38f ), sun * 0.8f );
            float sx = x - ( 0.32f - y ) * 0.6f;
            float shadow = Box( sx, y, 0.33f, 0.08f, 0.37f, 0.22f, 0.008f ) + Oval( sx, y, 0.35f, 0.25f, 0.025f, 0.03f, 0.01f ) + Box( sx, y, 0.31f, 0.17f, 0.39f, 0.21f, 0.01f );
            c = Color.Lerp( c, new Color( 0.3f, 0.22f, 0.16f ), Mathf.Clamp01( shadow ) * sun * 0.8f );
            // The chair.
            Color wood = new( 0.36f, 0.22f, 0.12f );
            float chair = Box( x, y, 0.5f, 0.3f, 0.7f, 0.33f, 0.003f ) + Box( x, y, 0.5f, 0.12f, 0.515f, 0.3f, 0.002f ) + Box( x, y, 0.685f, 0.12f, 0.7f, 0.3f, 0.002f )
                + Box( x, y, 0.5f, 0.33f, 0.515f, 0.6f, 0.002f ) + Box( x, y, 0.685f, 0.33f, 0.7f, 0.6f, 0.002f ) + Box( x, y, 0.5f, 0.54f, 0.7f, 0.58f, 0.002f ) + Box( x, y, 0.5f, 0.45f, 0.7f, 0.47f, 0.002f );
            return Color.Lerp( c, wood, Mathf.Clamp01( chair ) );
        }

        // ---- Paintings: brush texture, varnish yellowed ----

        static Px Canvas( Color c, float x, float y, int seed ) {
            float stroke = Fbm( x * 3f, y * 0.8f, 0.04f, seed, 0f, 0f, 3 );
            c *= 0.95f + 0.08f * stroke;
            c *= new Color( 1f, 0.94f, 0.8f );   // old varnish
            float weave = ( ( Mathf.FloorToInt( x * 250f ) + Mathf.FloorToInt( y * 250f ) ) & 1 ) == 0 ? 1f : 0.95f;
            c *= weave;
            c.a = 1f;
            return new Px( c, stroke );
        }

        static Color Sunset( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.9f, 0.55f, 0.3f ), new Color( 0.35f, 0.3f, 0.5f ), Mathf.Pow( y, 0.8f ) );
            c = Color.Lerp( c, new Color( 1f, 0.85f, 0.55f ), Oval( x, y, 1.1f, 0.42f, 0.08f, 0.08f, 0.04f ) );
            float hill1 = 0.38f + 0.08f * Mathf.Sin( x * 3f + 1f ) + 0.04f * Fbm( x, 0f, 0.1f, 209 );
            float hill2 = 0.25f + 0.06f * Mathf.Sin( x * 4.5f + 3f );
            if ( y < hill1 ) { c = new Color( 0.32f, 0.3f, 0.36f ); }
            if ( y < hill2 ) { c = new Color( 0.22f, 0.24f, 0.18f ); }
            // A barn, alone.
            c = Color.Lerp( c, new Color( 0.38f, 0.14f, 0.1f ), Box( x, y, 0.35f, 0.25f, 0.5f, 0.36f, 0.004f ) );
            if ( y > 0.36f && y < 0.36f + 0.06f * ( 1f - Mathf.Abs( x - 0.425f ) / 0.085f ) ) { c = new Color( 0.2f, 0.12f, 0.1f ); }
            return c;
        }

        static Color Lighthouse( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.6f, 0.65f, 0.7f ), new Color( 0.4f, 0.48f, 0.58f ), y );
            if ( y < 0.4f ) { c = new Color( 0.2f, 0.32f, 0.4f ) * ( 0.85f + 0.2f * Mathf.Sin( x * 40f + y * 90f ) ); }
            float rock = 0.32f + 0.1f * Mathf.Sin( x * 5f ) - Mathf.Max( 0f, x - 0.8f ) * 0.4f;
            if ( y < rock && x > 0.5f ) { c = new Color( 0.25f, 0.24f, 0.22f ); }
            float tw = 0.05f - ( y - 0.38f ) * 0.03f;
            if ( y > 0.36f && y < 0.82f && Mathf.Abs( x - 0.9f ) < tw ) { c = Frac( y * 8f ) < 0.5f ? new Color( 0.85f, 0.82f, 0.76f ) : new Color( 0.62f, 0.18f, 0.16f ); }
            c = Color.Lerp( c, new Color( 1f, 0.9f, 0.6f ), Oval( x, y, 0.9f, 0.85f, 0.04f, 0.03f, 0.02f ) );
            return c;
        }

        static Color Fruit( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.12f, 0.1f, 0.08f ), new Color( 0.26f, 0.2f, 0.14f ), Oval( x, y, 0.83f, 0.55f, 0.9f, 0.6f, 0.3f ) );
            if ( y < 0.22f ) { c = new Color( 0.36f, 0.24f, 0.15f ); }
            c = Color.Lerp( c, new Color( 0.55f, 0.5f, 0.42f ), Oval( x, y, 0.83f, 0.3f, 0.36f, 0.12f, 0.01f ) * ( y < 0.32f ? 1f : 0f ) );
            c = Color.Lerp( c, new Color( 0.7f, 0.15f, 0.12f ), Oval( x, y, 0.7f, 0.38f, 0.09f, 0.09f, 0.01f ) );
            c = Color.Lerp( c, new Color( 0.82f, 0.62f, 0.2f ), Oval( x, y, 0.9f, 0.4f, 0.1f, 0.1f, 0.01f ) );
            c = Color.Lerp( c, new Color( 0.35f, 0.18f, 0.32f ), Oval( x, y, 0.8f, 0.48f, 0.06f, 0.06f, 0.01f ) );
            c = Color.Lerp( c, new Color( 0.4f, 0.5f, 0.2f ), Oval( x, y, 1.0f, 0.36f, 0.07f, 0.07f, 0.01f ) );
            // One of the grapes has gone.
            c = Color.Lerp( c, new Color( 0.24f, 0.2f, 0.14f ), Oval( x, y, 0.58f, 0.31f, 0.04f, 0.03f, 0.01f ) );
            return c;
        }

        // ---- Posters: glossy, sun-faded, a crease where it was folded in the magazine ----

        static Px Poster( Color c, float x, float y, int seed ) {
            c = Color.Lerp( c, Gray( c ) * 1.1f, 0.2f );
            if ( Mathf.Abs( y - 0.5f ) < 0.003f ) { c *= 1.12f; }
            // Fake title bars, blocky.
            c *= 1f + 0.04f * ( Hash( Mathf.FloorToInt( x * 200f ), Mathf.FloorToInt( y * 200f ), seed ) - 0.5f );
            c.a = 1f;
            return new Px( c );
        }

        static Color Space( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.02f, 0.03f, 0.1f ), new Color( 0.1f, 0.05f, 0.2f ), y );
            if ( Hash( Mathf.FloorToInt( x * 160f ), Mathf.FloorToInt( y * 160f ), 31 ) > 0.985f ) { c = new Color( 0.9f, 0.9f, 1f ); }
            float planet = Oval( x, y, 0.5f, 0.56f, 0.2f, 0.2f, 0.004f );
            c = Color.Lerp( c, Color.Lerp( new Color( 0.85f, 0.55f, 0.25f ), new Color( 0.6f, 0.3f, 0.15f ), Mathf.Sin( y * 60f ) * 0.5f + 0.5f ), planet );
            float ring = Oval( x, y, 0.5f, 0.56f, 0.34f, 0.06f, 0.004f ) * ( 1f - Oval( x, y, 0.5f, 0.56f, 0.27f, 0.04f, 0.004f ) );
            if ( !( planet > 0.5f && y > 0.56f ) ) { c = Color.Lerp( c, new Color( 0.85f, 0.78f, 0.6f ), ring * 0.9f ); }
            // Title bars.
            c = Color.Lerp( c, new Color( 0.95f, 0.85f, 0.2f ), Box( x, y, 0.08f, 0.87f, 0.67f, 0.93f, 0.003f ) );
            c = Color.Lerp( c, new Color( 0.9f, 0.9f, 0.95f ), Box( x, y, 0.15f, 0.1f, 0.6f, 0.13f, 0.003f ) );
            return c;
        }

        static Color Skate( float x, float y ) {
            Color c = new( 0.1f, 0.65f, 0.62f );
            // Memphis squiggles and triangles.
            float sq = Mathf.Abs( y - 0.75f - 0.04f * Mathf.Sin( x * 40f ) ) < 0.012f ? 1f : 0f;
            c = Color.Lerp( c, new Color( 0.95f, 0.2f, 0.6f ), sq );
            Vector2 d = Cell( x, y, 0.15f, 0.15f, true, out Vector2Int id );
            if ( ( ( id.x + id.y ) & 1 ) == 0 && Mathf.Abs( d.x ) + Mathf.Abs( d.y ) < 0.025f ) { c = new Color( 0.98f, 0.85f, 0.15f ); }
            if ( ( ( id.x + id.y ) & 1 ) == 1 && d.magnitude < 0.015f ) { c = new Color( 0.1f, 0.1f, 0.12f ); }
            // The board, diagonal.
            float u = ( x - 0.375f ) * 0.8f + ( y - 0.45f ) * 0.6f, v = -( x - 0.375f ) * 0.6f + ( y - 0.45f ) * 0.8f;
            float deck = Oval( u + 0.375f, v + 0.45f, 0.375f, 0.45f, 0.3f, 0.07f, 0.004f );
            c = Color.Lerp( c, new Color( 0.12f, 0.1f, 0.1f ), deck );
            c = Color.Lerp( c, new Color( 0.95f, 0.4f, 0.15f ), deck * ( Mathf.Abs( v ) < 0.02f ? 1f : 0f ) );
            c = Color.Lerp( c, new Color( 0.95f, 0.95f, 0.9f ), Box( x, y, 0.06f, 0.05f, 0.69f, 0.14f, 0.003f ) );
            return c;
        }

        static Color Dino( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.95f, 0.6f, 0.25f ), new Color( 0.75f, 0.3f, 0.35f ), y );
            c = Color.Lerp( c, new Color( 1f, 0.85f, 0.5f ), Oval( x, y, 0.55f, 0.45f, 0.18f, 0.18f, 0.004f ) );
            if ( y < 0.22f + 0.03f * Mathf.Sin( x * 9f ) ) { c = new Color( 0.25f, 0.35f, 0.15f ); }
            Color sil = new( 0.12f, 0.2f, 0.12f );
            // A long-neck: body, neck, head, tail, legs.
            float body = Oval( x, y, 0.36f, 0.33f, 0.16f, 0.08f, 0.004f );
            float neck = Box( x, y, 0.45f, 0.33f, 0.5f, 0.62f, 0.004f );
            float head = Oval( x, y, 0.52f, 0.63f, 0.045f, 0.025f, 0.004f );
            float tail = Mathf.Abs( y - ( 0.3f - ( 0.22f - x ) * 0.6f ) ) < 0.02f && x < 0.22f && x > 0.06f ? 1f : 0f;
            float legs = Box( x, y, 0.25f, 0.2f, 0.29f, 0.3f, 0.004f ) + Box( x, y, 0.42f, 0.2f, 0.46f, 0.3f, 0.004f );
            c = Color.Lerp( c, sil, Mathf.Clamp01( body + neck + head + tail + legs ) );
            // A palm.
            c = Color.Lerp( c, sil, Box( x, y, 0.66f, 0.2f, 0.68f, 0.55f, 0.003f ) );
            for ( int i = 0; i < 5; i++ ) { float a = i * 0.7f - 1.4f; c = Color.Lerp( c, sil, Oval( x, y, 0.67f + Mathf.Sin( a ) * 0.06f, 0.56f + Mathf.Cos( a ) * 0.02f - 0.01f, 0.07f, 0.012f, 0.004f ) ); }
            c = Color.Lerp( c, new Color( 0.2f, 0.55f, 0.3f ), Box( x, y, 0.08f, 0.86f, 0.67f, 0.93f, 0.003f ) );
            return c;
        }
    }
}
