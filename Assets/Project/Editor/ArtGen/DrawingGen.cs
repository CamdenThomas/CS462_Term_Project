using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TroUble.EditorTools {
    /// <summary>
    /// Your crayon drawings (one pinned up each day you draw at your desk): the house, the sun, the family as stick
    /// figures. Kid art, wobbly lines, waxy strokes. Drawing 3 has someone tall standing in the upstairs window,
    /// which is just how kids draw. Saved as PNGs in DriveAssets/Textures/Drawings. TroUble > Art > Rebuild Drawings.
    /// </summary>
    public static class DrawingGen {
        public const string Dir = "Assets/Project/DriveAssets/Textures/Drawings/";
        private const int W = 384, H = 288;

        [MenuItem( "TroUble/Art/Rebuild Drawings" )]
        public static void Rebuild() {
            for ( int i = 1; i <= 5; i++ ) { Save( Make( i ), Dir + $"Drawing_{i}.png" ); }
            AssetDatabase.Refresh();
        }

        public static void Save( Texture2D tex, string path ) {
            Directory.CreateDirectory( Path.GetDirectoryName( path ) );
            File.WriteAllBytes( path, tex.EncodeToPNG() );
        }

        private static readonly Color Red = new( 0.82f, 0.16f, 0.14f ), Blue = new( 0.16f, 0.3f, 0.78f ), Green = new( 0.2f, 0.6f, 0.22f ),
            Yellow = new( 0.98f, 0.8f, 0.12f ), Brown = new( 0.45f, 0.27f, 0.12f ), Black = new( 0.08f, 0.08f, 0.1f ),
            Orange = new( 0.95f, 0.5f, 0.12f ), Purple = new( 0.5f, 0.22f, 0.62f ), Pink = new( 0.95f, 0.5f, 0.65f );

        private class Canvas {
            public readonly Color[] Px = new Color[W * H];
            public System.Random Rng;
            public Canvas( int seed ) {
                Rng = new System.Random( seed );
                for ( int y = 0; y < H; y++ ) for ( int x = 0; x < W; x++ ) {
                    float n = MeshGen.Fbm( x * 0.05f, y * 0.05f, seed ) * 0.03f + MeshGen.Noise( x * 0.9f, y * 0.9f, seed + 1 ) * 0.012f;
                    Px[y * W + x] = new Color( 0.96f + n, 0.94f + n, 0.88f + n );
                }
            }
            float R() => ( float ) Rng.NextDouble();
            // A waxy crayon dab: patchy coverage, with the paper's tooth showing through.
            void Dab( float cx, float cy, float r, Color c ) {
                int x0 = Mathf.FloorToInt( cx - r ), x1 = Mathf.CeilToInt( cx + r ), y0 = Mathf.FloorToInt( cy - r ), y1 = Mathf.CeilToInt( cy + r );
                for ( int y = y0; y <= y1; y++ ) for ( int x = x0; x <= x1; x++ ) {
                    if ( x < 0 || y < 0 || x >= W || y >= H ) continue;
                    float d = Mathf.Sqrt( ( x - cx ) * ( x - cx ) + ( y - cy ) * ( y - cy ) ) / r;
                    if ( d > 1f ) continue;
                    float tooth = MeshGen.Noise( x * 0.7f, y * 0.7f, 77 ) * 0.5f + 0.5f;
                    float a = Mathf.Clamp01( ( 1f - d ) * 2.2f ) * ( tooth > 0.32f ? 0.85f : 0.25f );
                    int i = y * W + x;
                    Px[i] = Color.Lerp( Px[i], c * ( 0.92f + 0.08f * tooth ), a );
                }
            }
            public void Line( Vector2 a, Vector2 b, Color c, float w = 2.2f ) {
                float len = Vector2.Distance( a, b );
                int n = Mathf.Max( 2, Mathf.CeilToInt( len / 0.8f ) );
                float wob = R() * 10f;
                Vector2 perp = len > 0f ? new Vector2( -( b - a ).y, ( b - a ).x ) / len : Vector2.zero;
                for ( int i = 0; i <= n; i++ ) {
                    float t = i / ( float ) n;
                    Vector2 p = Vector2.Lerp( a, b, t ) + perp * Mathf.Sin( t * 6f + wob ) * 1.4f;   // a kid's hand wobbles
                    Dab( p.x, p.y, w, c );
                }
            }
            public void Poly( Color c, float w, params Vector2[] pts ) { for ( int i = 0; i < pts.Length - 1; i++ ) Line( pts[i], pts[i + 1], c, w ); }
            public void Circle( Vector2 c, float r, Color col, float w = 2.2f, bool fill = false ) {
                if ( fill ) for ( float rr = r; rr > 0f; rr -= w * 1.1f ) Ring( c, rr, col, w );
                else Ring( c, r, col, w );
            }
            void Ring( Vector2 c, float r, Color col, float w ) {
                int n = Mathf.Max( 12, Mathf.CeilToInt( r * 1.2f ) );
                Vector2 prev = c + new Vector2( r, 0f );
                for ( int i = 1; i <= n + 1; i++ ) {   // overshoots the start, like a crayon circle
                    float a = i / ( float ) n * Mathf.PI * 2f;
                    Vector2 p = c + new Vector2( Mathf.Cos( a ), Mathf.Sin( a ) ) * r * ( 1f + 0.06f * Mathf.Sin( a * 3f ) );
                    Line( prev, p, col, w ); prev = p;
                }
            }
            public void Scribble( Rect r, Color c, float w = 2.4f ) {
                for ( float y = r.yMin; y < r.yMax; y += w * 1.4f ) Line( new Vector2( r.xMin, y ), new Vector2( r.xMax, y + R() * 2f ), c, w );
            }
            public Texture2D Tex() {
                var t = new Texture2D( W, H, TextureFormat.RGB24, true );
                t.SetPixels( Px ); t.Apply();
                return t;
            }
        }

        // Stick figure, feet at (x, y). Height in px. Hair/dress marks who it is.
        private static void Person( Canvas c, float x, float y, float h, Color col, bool dress, bool smile = true, bool hair = false ) {
            float head = h * 0.16f;
            Vector2 neck = new( x, y + h - head * 2f ), hip = new( x, y + h * 0.38f );
            c.Circle( new Vector2( x, y + h - head ), head, col );
            if ( smile ) c.Poly( col, 1.4f, new Vector2( x - head * 0.4f, y + h - head * 1.15f ), new Vector2( x, y + h - head * 1.35f ), new Vector2( x + head * 0.4f, y + h - head * 1.15f ) );
            c.Line( new Vector2( x - head * 0.35f, y + h - head * 0.8f ), new Vector2( x - head * 0.3f, y + h - head * 0.8f ), col, 1.6f );
            c.Line( new Vector2( x + head * 0.3f, y + h - head * 0.8f ), new Vector2( x + head * 0.35f, y + h - head * 0.8f ), col, 1.6f );
            if ( hair ) for ( int i = -2; i <= 2; i++ ) c.Line( new Vector2( x + i * head * 0.35f, y + h ), new Vector2( x + i * head * 0.6f, y + h + head * 0.5f ), col, 1.4f );
            if ( dress ) c.Poly( col, 2f, neck, new Vector2( x - h * 0.18f, hip.y - h * 0.08f ), new Vector2( x + h * 0.18f, hip.y - h * 0.08f ), neck );
            else c.Line( neck, hip, col );
            c.Line( new Vector2( x - h * 0.22f, neck.y - h * 0.12f ), new Vector2( x + h * 0.22f, neck.y - h * 0.12f ), col );
            c.Line( hip, new Vector2( x - h * 0.14f, y ), col );
            c.Line( hip, new Vector2( x + h * 0.14f, y ), col );
        }

        private static void House( Canvas c, float x, float y, float w, float h, bool nightWindow, bool watcher ) {
            c.Poly( Brown, 2.4f, new Vector2( x, y ), new Vector2( x, y + h ), new Vector2( x + w, y + h ), new Vector2( x + w, y ), new Vector2( x, y ) );
            c.Poly( Red, 2.6f, new Vector2( x - 10, y + h ), new Vector2( x + w * 0.5f, y + h + h * 0.6f ), new Vector2( x + w + 10, y + h ) );
            c.Scribble( new Rect( x + w * 0.5f - 6, y + h + h * 0.05f, 12, h * 0.25f ), Red, 2f );
            // door
            c.Poly( Brown, 2.2f, new Vector2( x + w * 0.42f, y ), new Vector2( x + w * 0.42f, y + h * 0.42f ), new Vector2( x + w * 0.58f, y + h * 0.42f ), new Vector2( x + w * 0.58f, y ) );
            // windows
            foreach ( float wx in new[] { x + w * 0.12f, x + w * 0.66f } ) {
                Rect r = new( wx, y + h * 0.58f, w * 0.22f, h * 0.26f );
                c.Poly( Blue, 2f, new Vector2( r.xMin, r.yMin ), new Vector2( r.xMin, r.yMax ), new Vector2( r.xMax, r.yMax ), new Vector2( r.xMax, r.yMin ), new Vector2( r.xMin, r.yMin ) );
                if ( nightWindow && wx > x + w * 0.5f ) c.Scribble( new Rect( r.xMin + 2, r.yMin + 2, r.width - 4, r.height - 4 ), Yellow );
                else c.Line( new Vector2( r.center.x, r.yMin ), new Vector2( r.center.x, r.yMax ), Blue, 1.6f );
                if ( watcher && wx > x + w * 0.5f ) {
                    // Someone tall in the upstairs window, no face. Drawn in black, very carefully.
                    c.Scribble( new Rect( r.center.x - 3, r.yMin + 2, 6, r.height * 0.55f ), Black, 1.8f );
                    c.Circle( new Vector2( r.center.x, r.yMin + r.height * 0.7f ), 3.5f, Black, 1.6f, fill: true );
                }
            }
        }

        private static Texture2D Make( int n ) {
            var c = new Canvas( 1000 + n * 17 );
            float ground = 38f;
            bool night = n == 5;
            if ( night ) {
                c.Scribble( new Rect( 4, 150, W - 8, H - 156 ), new Color( 0.12f, 0.12f, 0.32f ), 3f );
                c.Circle( new Vector2( 330, 245 ), 18, Yellow, 2.4f, fill: true );
                for ( int i = 0; i < 9; i++ ) c.Line( new Vector2( 30 + i * 33, 200 + ( i * 37 ) % 70 ), new Vector2( 33 + i * 33, 203 + ( i * 37 ) % 70 ), Yellow, 2f );
            } else {
                c.Circle( new Vector2( 330, 240 ), 20, Yellow, 2.4f, fill: true );
                for ( int i = 0; i < 10; i++ ) {
                    float a = i / 10f * Mathf.PI * 2f;
                    c.Line( new Vector2( 330, 240 ) + new Vector2( Mathf.Cos( a ), Mathf.Sin( a ) ) * 26, new Vector2( 330, 240 ) + new Vector2( Mathf.Cos( a ), Mathf.Sin( a ) ) * 38, Orange, 2f );
                }
                for ( int i = 0; i < 2; i++ ) { var cl = new Vector2( 70 + i * 110, 245 - i * 10 ); c.Circle( cl, 14, Blue, 1.8f ); c.Circle( cl + new Vector2( 16, 2 ), 12, Blue, 1.8f ); }
            }
            c.Scribble( new Rect( 4, 8, W - 8, ground - 8 ), Green, 2.6f );
            for ( int i = 0; i < 26; i++ ) c.Line( new Vector2( 8 + i * 14.5f, ground ), new Vector2( 12 + i * 14.5f, ground + 9 ), Green, 1.6f );
            House( c, 30, ground, 120, 92, night, n == 3 );
            // The family: Dad (tall), Mom (dress, hair), your brother, you (smallest, holding Mom's hand).
            float x0 = n == 4 ? 190 : 175;
            Person( c, x0, ground, 118, Blue, false );
            Person( c, x0 + 46, ground, 104, Pink, true, true, true );
            Person( c, x0 + 90, ground, 78, Green, false );
            Person( c, x0 + 126, ground, 62, Red, false );
            if ( n == 2 ) { c.Circle( new Vector2( x0 + 160, ground + 12 ), 10, Orange, 2f ); }   // the ball
            if ( n == 4 ) { Person( c, 60, ground, 40, Brown, false ); c.Line( new Vector2( 52, ground + 30 ), new Vector2( 68, ground + 30 ), Brown, 2f ); }   // the dog we don't have
            // Your name, written badly.
            for ( int i = 0; i < 4; i++ ) c.Line( new Vector2( 20 + i * 12, H - 20 - ( i % 2 ) * 4 ), new Vector2( 26 + i * 12, H - 30 + ( i % 2 ) * 4 ), Purple, 1.8f );
            return c.Tex();
        }
    }
}
