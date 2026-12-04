using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// The family's photos and the motel-art paintings, painted soft (like a cheap camera's focus) and aged:
    /// warm cast, lifted blacks, vignette, grain. The family is always the same four: Dad tall in blue, Mom in rose,
    /// your brother in green, you smallest in red. Some of them aren't quite right, if you look.
    /// </summary>
    public static class PhotoGen {
        static readonly Color Skin = new( 0.86f, 0.68f, 0.56f ), DadC = new( 0.25f, 0.35f, 0.55f ), MomC = new( 0.72f, 0.42f, 0.48f ),
            BroC = new( 0.3f, 0.5f, 0.32f ), YouC = new( 0.72f, 0.22f, 0.2f ), Jeans = new( 0.24f, 0.28f, 0.4f ), HairD = new( 0.22f, 0.15f, 0.1f ), HairM = new( 0.45f, 0.3f, 0.18f );

        public static void All( string dir ) {
            Paint( dir + "Photo_1.png", 320, 240, 1.333f, 1f, ( x, y ) => Age( Beach( x, y ), x, y, 1.333f, 1, false ) );
            Paint( dir + "Photo_2.png", 320, 240, 1.333f, 1f, ( x, y ) => Age( Birthday( x, y ), x, y, 1.333f, 2, false ) );
            Paint( dir + "Photo_3.png", 240, 320, 0.75f, 1f, ( x, y ) => Age( Lake( x, y ), x, y, 0.75f, 3, true ) );
            Paint( dir + "Photo_4.png", 240, 320, 0.75f, 1f, ( x, y ) => Age( School( x, y ), x, y, 0.75f, 4, false ) );
            Paint( dir + "Photo_5.png", 320, 240, 1.333f, 1f, ( x, y ) => Age( HouseFront( x, y ), x, y, 1.333f, 5, false ) );
            Paint( dir + "Photo_Portrait.png", 400, 300, 1.333f, 1f, ( x, y ) => Age( Portrait( x, y ), x, y, 1.333f, 6, false ) );
            Paint( dir + "Painting_Living.png", 400, 240, 1.667f, 1f, ( x, y ) => Canvas( Sunset( x, y ), x, y, 11 ) );
            Paint( dir + "Painting_Foyer.png", 320, 246, 1.3f, 1f, ( x, y ) => Canvas( Lighthouse( x, y ), x, y, 12 ) );
            Paint( dir + "Painting_Dining.png", 400, 240, 1.667f, 1f, ( x, y ) => Canvas( Fruit( x, y ), x, y, 13 ) );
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

        // A person, feet at (fx, fy), h tall, painted over c. Soft-focus.
        static Color Person( Color c, float x, float y, float fx, float fy, float h, Color top, Color hair, float blur = 0.008f, bool longHair = false, bool redEye = false ) {
            float head = h * 0.13f;
            float hy = fy + h - head;
            c = Color.Lerp( c, Jeans, Box( x, y, fx - h * 0.1f, fy, fx + h * 0.1f, fy + h * 0.45f, blur ) );
            float torso = Oval( x, y, fx, fy + h * 0.6f, h * 0.17f, h * 0.2f, blur );
            c = Color.Lerp( c, top, torso );
            c = Color.Lerp( c, top * 0.9f, Box( x, y, fx - h * 0.22f, fy + h * 0.38f, fx - h * 0.15f, fy + h * 0.72f, blur ) );
            c = Color.Lerp( c, top * 0.9f, Box( x, y, fx + h * 0.15f, fy + h * 0.38f, fx + h * 0.22f, fy + h * 0.72f, blur ) );
            if ( longHair ) { c = Color.Lerp( c, hair, Oval( x, y, fx, hy - head * 0.4f, head * 1.25f, head * 1.4f, blur ) ); }
            c = Color.Lerp( c, Skin, Oval( x, y, fx, hy, head * 0.85f, head, blur ) );
            c = Color.Lerp( c, hair, Oval( x, y, fx, hy + head * 0.55f, head * 0.95f, head * 0.6f, blur ) * ( y > hy + head * 0.2f ? 1f : 0f ) );
            // Eyes: two dark smudges. With a flash, the red ones.
            Color eye = redEye ? new Color( 0.85f, 0.1f, 0.08f ) : new Color( 0.2f, 0.14f, 0.12f );
            c = Color.Lerp( c, eye, Oval( x, y, fx - head * 0.32f, hy + head * 0.1f, head * 0.12f, head * 0.1f, blur * 0.4f ) * 0.8f );
            c = Color.Lerp( c, eye, Oval( x, y, fx + head * 0.32f, hy + head * 0.1f, head * 0.12f, head * 0.1f, blur * 0.4f ) * 0.8f );
            return c;
        }

        static Color Family( Color c, float x, float y, float cx, float fy, float s, float blur, bool redEye = false ) {
            c = Person( c, x, y, cx - s * 0.36f, fy, s, DadC, HairD, blur, false, redEye );
            c = Person( c, x, y, cx - s * 0.1f, fy, s * 0.9f, MomC, HairM, blur, true, redEye );
            c = Person( c, x, y, cx + s * 0.14f, fy, s * 0.66f, BroC, HairD, blur, false, redEye );
            c = Person( c, x, y, cx + s * 0.34f, fy, s * 0.52f, YouC, HairM, blur, false, redEye );
            return c;
        }

        static Px Age( Color c, float x, float y, float w, int seed, bool crease ) {
            // Faded print: lifted blacks, warm-magenta drift, softer contrast.
            c = Color.Lerp( c, new Color( 0.5f, 0.45f, 0.38f ), 0.18f );
            c = new Color( c.r * 1.06f + 0.03f, c.g * 0.98f + 0.02f, c.b * 0.84f + 0.04f );
            float vx = ( x / w - 0.5f ) * 2f, vy = ( y - 0.5f ) * 2f;
            c *= 1f - 0.35f * Mathf.Clamp01( ( vx * vx + vy * vy ) * 0.5f - 0.15f );
            c *= 1f + 0.08f * ( Hash( Mathf.FloorToInt( x * 300f ), Mathf.FloorToInt( y * 300f ), seed ) - 0.5f );
            if ( crease ) {
                float d = Mathf.Abs( ( y - 0.62f ) + ( x - 0.2f ) * 0.25f );
                if ( d < 0.006f ) { c = Color.Lerp( c, new Color( 0.85f, 0.82f, 0.76f ), 0.55f ); }
            }
            c.a = 1f;
            return new Px( c );
        }

        // ---- Photos ----

        static Color Beach( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.62f, 0.74f, 0.84f ), new Color( 0.42f, 0.58f, 0.78f ), y );
            if ( y < 0.55f ) { c = Color.Lerp( new Color( 0.28f, 0.45f, 0.55f ), new Color( 0.38f, 0.55f, 0.62f ), ( y - 0.42f ) * 6f ); }
            if ( y < 0.44f ) { c = new Color( 0.82f, 0.74f, 0.58f ) * ( 0.95f + 0.05f * Fbm( x, y, 0.05f, 201 ) ); }
            return Family( c, x, y, 0.67f, 0.12f, 0.62f, 0.01f );
        }

        static Color Birthday( float x, float y ) {
            Color c = new Color( 0.2f, 0.14f, 0.1f ) * ( 1f + 0.2f * Fbm( x, y, 0.2f, 202 ) );
            // Flash falls off fast: everything near is blown out, the room behind is black.
            c = Person( c, x, y, 0.32f, 0.05f, 0.85f, MomC, HairM, 0.008f, true, true );
            c = Person( c, x, y, 1.0f, 0.1f, 0.68f, BroC, HairD, 0.008f, false, true );
            c = Person( c, x, y, 0.67f, 0.12f, 0.6f, YouC, HairM, 0.008f, false, true );
            c = Color.Lerp( c, new Color( 0.9f, 0.88f, 0.82f ), Box( x, y, 0f, 0f, 1.333f, 0.3f, 0.01f ) );
            float cake = Box( x, y, 0.5f, 0.28f, 0.84f, 0.42f, 0.008f );
            c = Color.Lerp( c, new Color( 0.92f, 0.86f, 0.78f ), cake );
            c = Color.Lerp( c, new Color( 0.75f, 0.4f, 0.5f ), Box( x, y, 0.5f, 0.38f, 0.84f, 0.4f, 0.004f ) );
            for ( int i = 0; i < 7; i++ ) {
                float cx = 0.54f + i * 0.042f;
                c = Color.Lerp( c, new Color( 0.6f, 0.75f, 0.85f ), Box( x, y, cx - 0.004f, 0.42f, cx + 0.004f, 0.48f, 0.002f ) );
                c += new Color( 1f, 0.8f, 0.4f ) * 0.6f * Oval( x, y, cx, 0.5f, 0.012f, 0.02f, 0.01f );
            }
            return c;
        }

        static Color Lake( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.72f, 0.78f, 0.8f ), new Color( 0.58f, 0.68f, 0.76f ), y );
            float tree = 0.62f + 0.12f * Fbm( x, 0f, 0.05f, 203 );
            if ( y < tree ) { c = new Color( 0.2f, 0.3f, 0.2f ) * ( 0.8f + 0.3f * Fbm( x, y, 0.03f, 204 ) ); }
            if ( y < 0.45f ) { c = new Color( 0.35f, 0.45f, 0.48f ) * ( 0.9f + 0.1f * Mathf.Sin( y * 200f + Fbm( x, y, 0.1f, 205 ) * 5f ) ); }
            if ( y < 0.2f ) { c = new Color( 0.45f, 0.38f, 0.28f ); }
            c = Person( c, x, y, 0.27f, 0.08f, 0.82f, DadC, HairD, 0.012f );
            c = Person( c, x, y, 0.52f, 0.08f, 0.6f, BroC, HairD, 0.012f );
            // A fish, held up.
            c = Color.Lerp( c, new Color( 0.62f, 0.62f, 0.55f ), Oval( x, y, 0.41f, 0.5f, 0.06f, 0.025f, 0.008f ) );
            return c;
        }

        static Color School( float x, float y ) {
            // The laser backdrop.
            float n = Fbm( x, y, 0.25f, 206 );
            Color c = Color.Lerp( new Color( 0.25f, 0.3f, 0.55f ), new Color( 0.5f, 0.35f, 0.62f ), 0.5f + n );
            float beam = Mathf.Abs( Frac( ( x * 0.7f + y * 0.4f ) * 3f ) - 0.5f );
            c += new Color( 0.3f, 0.5f, 0.8f ) * 0.4f * ( 1f - Mathf.SmoothStep( 0f, 1f, beam * 20f ) );
            // You, head and shoulders, too close. School photo smile.
            c = Color.Lerp( c, YouC, Oval( x, y, 0.375f, 0.08f, 0.32f, 0.28f, 0.01f ) );
            c = Color.Lerp( c, Skin, Oval( x, y, 0.375f, 0.5f, 0.15f, 0.19f, 0.01f ) );
            c = Color.Lerp( c, HairM, Oval( x, y, 0.375f, 0.66f, 0.17f, 0.11f, 0.01f ) * ( y > 0.58f ? 1f : 0f ) );
            c = Color.Lerp( c, new Color( 0.2f, 0.14f, 0.12f ), Oval( x, y, 0.32f, 0.53f, 0.018f, 0.014f, 0.004f ) );
            c = Color.Lerp( c, new Color( 0.2f, 0.14f, 0.12f ), Oval( x, y, 0.43f, 0.53f, 0.018f, 0.014f, 0.004f ) );
            c = Color.Lerp( c, new Color( 0.62f, 0.32f, 0.3f ), Box( x, y, 0.33f, 0.42f, 0.42f, 0.435f, 0.003f ) );
            return c;
        }

        static Color HouseFront( float x, float y ) {
            Color c = Color.Lerp( new Color( 0.72f, 0.72f, 0.7f ), new Color( 0.6f, 0.62f, 0.64f ), y );   // overcast
            if ( y < 0.18f ) { c = new Color( 0.32f, 0.42f, 0.24f ) * ( 0.9f + 0.2f * Fbm( x, y, 0.03f, 207 ) ); }
            float house = Box( x, y, 0.25f, 0.18f, 1.08f, 0.68f, 0.006f );
            c = Color.Lerp( c, new Color( 0.58f, 0.65f, 0.7f ) * ( 0.92f + 0.08f * Mathf.Sin( y * 260f ) ), house );
            float roofY = 0.68f + 0.22f * ( 1f - Mathf.Abs( x - 0.665f ) / 0.46f );
            if ( x > 0.2f && x < 1.13f && y > 0.66f && y < roofY ) { c = new Color( 0.3f, 0.26f, 0.24f ); }
            // Windows: dark. Upstairs right, someone tall looking out.
            float[] wx = { 0.36f, 0.58f, 0.86f };
            foreach ( float cx in wx ) {
                c = Color.Lerp( c, new Color( 0.12f, 0.13f, 0.15f ), Box( x, y, cx - 0.05f, 0.24f, cx + 0.05f, 0.36f, 0.004f ) );
                c = Color.Lerp( c, new Color( 0.12f, 0.13f, 0.15f ), Box( x, y, cx - 0.05f, 0.46f, cx + 0.05f, 0.6f, 0.004f ) );
            }
            c = Color.Lerp( c, new Color( 0.32f, 0.3f, 0.3f ), Box( x, y, 0.69f, 0.18f, 0.76f, 0.38f, 0.004f ) );
            c = Color.Lerp( c, new Color( 0.34f, 0.32f, 0.3f ), Oval( x, y, 0.86f, 0.555f, 0.012f, 0.014f, 0.006f ) );
            c = Color.Lerp( c, new Color( 0.3f, 0.28f, 0.28f ), Box( x, y, 0.848f, 0.46f, 0.872f, 0.545f, 0.005f ) );
            // The family out front, small.
            return Family( c, x, y, 0.5f, 0.04f, 0.26f, 0.006f );
        }

        static Color Portrait( float x, float y ) {
            float n = Fbm( x, y, 0.3f, 208 );
            Color c = Color.Lerp( new Color( 0.32f, 0.22f, 0.14f ), new Color( 0.5f, 0.36f, 0.22f ), 0.5f + n - Mathf.Abs( x - 0.67f ) * 0.4f );
            // Behind them, between Mom and Dad: a shape. Out of focus. Taller than Dad.
            float shape = Oval( x, y, 0.53f, 0.86f, 0.07f, 0.09f, 0.05f ) + Box( x, y, 0.44f, 0.2f, 0.62f, 0.8f, 0.06f );
            c = Color.Lerp( c, new Color( 0.1f, 0.08f, 0.07f ), Mathf.Clamp01( shape ) * 0.38f );
            c = Person( c, x, y, 0.37f, -0.5f, 1.35f, DadC, HairD, 0.006f );
            c = Person( c, x, y, 0.68f, -0.5f, 1.22f, MomC, HairM, 0.006f, true );
            c = Person( c, x, y, 0.92f, -0.45f, 1.0f, BroC, HairD, 0.006f );
            c = Person( c, x, y, 1.12f, -0.4f, 0.86f, YouC, HairM, 0.006f );
            return c;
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
