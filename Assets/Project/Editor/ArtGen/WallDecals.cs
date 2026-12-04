using UnityEngine;
using static TroUble.EditorTools.TexGen;
using static TroUble.EditorTools.HouseTextures;

namespace TroUble.EditorTools {
    /// <summary>
    /// Small wall textures: the pencil height marks in your closet, the torn corner of the closet paper, the
    /// sun-fade halo round windows, the patch where furniture once kept the sun off, and the outlet plate.
    /// </summary>
    public static class WallDecals {
        // Who is measured on the closet wall. Change these if the kids get names.
        public const string You = "K", Brother = "D", Stranger = "ELLIE";

        public static void All( string dir ) {
            Paint( dir + "Decal_HeightMarks.png", 250, 550, 0.5f, 1.1f, HeightMarks, 0f, true );
            Paint( dir + "Decal_Tear.png", 256, 256, 0.5f, 0.5f, Tear, 0f, true );
            Paint( dir + "Decal_Fade.png", 128, 64, 1f, 1f, Fade, 0f, true );
            Paint( dir + "Decal_Patch.png", 128, 128, 1f, 1f, Patch, 0f, true );
            Paint( dir + "Plate_Outlet.png", 140, 230, 0.07f, 0.115f, Outlet, 6f );
        }

        // ---- A tiny 5x7 font, hand-wobbled ----

        static readonly System.Collections.Generic.Dictionary<char, string[]> Glyphs = new() {
            ['0'] = new[] { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." },
            ['1'] = new[] { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
            ['2'] = new[] { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" },
            ['3'] = new[] { "####.", "....#", "....#", ".###.", "....#", "....#", "####." },
            ['4'] = new[] { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." },
            ['5'] = new[] { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." },
            ['6'] = new[] { "..##.", ".#...", "#....", "####.", "#...#", "#...#", ".###." },
            ['7'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..." },
            ['8'] = new[] { ".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###." },
            ['9'] = new[] { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['I'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" },
            ['\''] = new[] { "..#..", "..#..", ".#...", ".....", ".....", ".....", "....." },
        };

        // Ink of a string at (x, y), its baseline-left at (x0, y0), each dot `dot` meters, slanted, wobbling.
        static float Text( float x, float y, string s, float x0, float y0, float dot, float slant, int seed ) {
            float ink = 0f;
            for ( int k = 0; k < s.Length; k++ ) {
                if ( !Glyphs.TryGetValue( s[k], out string[] g ) ) { continue; }
                float gx0 = x0 + k * dot * 6f + ( Hash( k, 1, seed ) - 0.5f ) * dot * 0.8f;
                float gy0 = y0 + ( Hash( k, 2, seed ) - 0.5f ) * dot * 0.8f;
                float lx = x - gx0 - ( y - gy0 ) * slant, ly = y - gy0;
                if ( lx < -dot || lx > dot * 6f || ly < -dot || ly > dot * 8f ) { continue; }
                int col = Mathf.FloorToInt( lx / dot ), row = 6 - Mathf.FloorToInt( ly / dot );
                for ( int dy = -1; dy <= 1; dy++ ) for ( int dx = -1; dx <= 1; dx++ ) {
                    int c = col + dx, r = row + dy;
                    if ( c < 0 || c > 4 || r < 0 || r > 6 || g[r][c] != '#' ) { continue; }
                    // Round pencil dots that join into strokes.
                    Vector2 cen = new( ( c + 0.5f ) * dot, ( 6 - r + 0.5f ) * dot );
                    float d = Vector2.Distance( new Vector2( lx, ly ), cen );
                    ink = Mathf.Max( ink, 1f - Smooth( dot * 0.45f, dot * 0.75f, d ) );
                }
            }
            return ink;
        }

        // A pencil tick across the frame, a little slanted, heavier in the middle.
        static float Tick( float x, float y, float x0, float x1, float h, int seed ) {
            if ( x < x0 - 0.004f || x > x1 + 0.004f ) { return 0f; }
            float t = Mathf.InverseLerp( x0, x1, x );
            float yy = h + ( t - 0.5f ) * 0.004f + ( Hash( seed, 3, 9 ) - 0.5f ) * 0.002f;
            float w = 0.0011f + 0.0006f * Mathf.Sin( t * Mathf.PI );
            float a = 1f - Smooth( w * 0.6f, w * 1.4f, Mathf.Abs( y - yy ) );
            return a * Smooth( 0f, 0.08f, t ) * ( 1f - Smooth( 0.92f, 1f, t ) );
        }

        // Covers 0.6 m to 1.7 m above the floor (y = 0 is 0.6 m). The family's marks have their names on the right of
        // the line; someone else's, newer and darker, are written on the left.
        static Px HeightMarks( float x, float y ) {
            float h = y + 0.6f;
            float lead = 0f, dark = 0f;
            // The brother's ticks run longer, his labels further out, so the two boys' marks don't write over each other.
            void Mark( float at, string label, bool left, int seed, ref float ink, float reach = 0.3f ) {
                ink = Mathf.Max( ink, Tick( x, h, 0.2f, reach, at, seed ) );
                float dot = 0.0042f;
                float x0 = left ? 0.19f - label.Length * dot * 6f : reach + 0.012f;
                ink = Mathf.Max( ink, Text( x, h, label, x0, at - 0.012f, dot, 0.12f, seed ) * 0.9f );
            }
            float[] you = { 0.86f, 0.93f, 0.99f, 1.06f, 1.12f, 1.17f };
            for ( int i = 0; i < you.Length; i++ ) { Mark( you[i], You + " " + ( 3 + i ), false, 10 + i, ref lead ); }
            float[] bro = { 1.1f, 1.18f, 1.25f, 1.32f, 1.38f, 1.44f };
            for ( int i = 0; i < bro.Length; i++ ) { Mark( bro[i], Brother + " " + ( 6 + i ), false, 30 + i, ref lead, 0.37f ); }
            float[] her = { 1.13f, 1.18f, 1.215f };
            for ( int i = 0; i < her.Length; i++ ) { Mark( her[i], Stranger + " " + ( 6 + i ), true, 50 + i, ref dark ); }
            float grain = 0.75f + 0.25f * Hash( Mathf.FloorToInt( x * 2000f ), Mathf.FloorToInt( y * 2000f ), 77 );
            float a = Mathf.Max( lead * 0.8f, dark * 0.95f ) * grain;
            Color c = Color.Lerp( new Color( 0.32f, 0.31f, 0.33f ), new Color( 0.14f, 0.13f, 0.15f ), dark > lead ? 1f : 0f );
            c.a = a;
            return new Px( c );
        }

        // A ragged hole in the paper: an older pink layer under it, and bare plaster where that tore too.
        static Px Tear( float x, float y ) {
            Vector2 d = new( ( x - 0.25f ) / 0.25f, ( y - 0.25f ) / 0.25f );
            float r = d.magnitude + 0.28f * Fbm( x, y, 0.06f, 81, 0f, 0f, 4 );
            float hole = 1f - Smooth( 0.62f, 0.64f, r );
            float edge = Smooth( 0.55f, 0.62f, r ) * hole;   // the curled white back of the paper at the edge
            float inner = 1f - Smooth( 0.32f, 0.34f, d.magnitude + 0.35f * Fbm( x, y, 0.05f, 82, 0f, 0f, 4 ) );
            // The older paper: faded pink with small roses.
            Vector2 cell = Cell( x, y, 0.06f, 0.07f, true, out _ );
            Color old = Color.Lerp( new Color( 0.78f, 0.62f, 0.6f ), new Color( 0.62f, 0.36f, 0.38f ), Disc( cell, 0.011f ) );
            old *= 0.85f + 0.1f * Fbm( x, y, 0.04f, 83, 0f, 0f, 3 );
            Color plaster = new Color( 0.72f, 0.69f, 0.62f ) * ( 0.9f + 0.1f * Fbm( x, y, 0.02f, 84, 0f, 0f, 3 ) );
            Color c = Color.Lerp( old, plaster, inner );
            c = Color.Lerp( c, new Color( 0.86f, 0.82f, 0.72f ), edge * 0.8f );
            c.a = hole;
            return new Px( c );
        }

        // Across: 0 at the window's edge, 1 out at the halo's edge. Brightest by the window, ragged as it fades.
        static Px Fade( float x, float y ) {
            float n = Fbm( 0f, y, 0.12f, 91, 0f, 1f, 3 );
            float a = Mathf.Pow( 1f - Mathf.Clamp01( x + 0.15f * n ), 1.6f );
            return new Px( new Color( 1f, 0.98f, 0.92f, a ) );
        }

        // A soft-edged rectangle, a bit blotchy: where something stood for years.
        static Px Patch( float x, float y ) {
            float e = Mathf.Min( Mathf.Min( x, 1f - x ), Mathf.Min( y, 1f - y ) );
            float a = Smooth( 0f, 0.12f, e ) * ( 0.85f + 0.15f * Fbm( x, y, 0.2f, 92, 1f, 1f, 3 ) );
            return new Px( new Color( 1f, 1f, 1f, a ) );
        }

        // Almond plastic duplex outlet: two faces with slots and a ground hole, one screw between.
        static Px Outlet( float x, float y ) {
            Color plate = new( 0.84f, 0.79f, 0.66f );
            float h = 0.5f;
            float e = Mathf.Min( Mathf.Min( x, 0.07f - x ), Mathf.Min( y, 0.115f - y ) );
            h += Smooth( 0f, 0.004f, e ) * 0.3f;
            Color c = plate * ( 0.92f + 0.08f * Smooth( 0f, 0.004f, e ) );
            foreach ( float cy in new[] { 0.032f, 0.083f } ) {
                Vector2 d = new( x - 0.035f, y - cy );
                float face = Ellipse( d, 0.017f, 0.019f, 0f, 0.0008f ) * ( Mathf.Abs( d.y ) < 0.015f ? 1f : 0f );
                c = Color.Lerp( c, plate * 1.04f, face ); h += face * 0.3f;
                foreach ( float sx in new[] { -0.0062f, 0.0062f } ) {
                    float slot = Mathf.Abs( d.x - sx ) < 0.0011f && Mathf.Abs( d.y - 0.003f ) < ( sx < 0 ? 0.0042f : 0.0034f ) ? 1f : 0f;
                    c = Color.Lerp( c, new Color( 0.08f, 0.07f, 0.06f ), slot ); h -= slot * 0.6f;
                }
                float ground = Disc( d - new Vector2( 0f, -0.0075f ), 0.0022f, 0.0005f ) * ( d.y < -0.0075f + 0.0008f ? 1f : 0.6f );
                c = Color.Lerp( c, new Color( 0.08f, 0.07f, 0.06f ), ground ); h -= ground * 0.6f;
            }
            float screw = Disc( new Vector2( x - 0.035f, y - 0.0575f ), 0.0028f, 0.0005f );
            c = Color.Lerp( c, new Color( 0.7f, 0.66f, 0.56f ), screw );
            if ( screw > 0.5f && Mathf.Abs( y - 0.0575f ) < 0.0004f ) { c *= 0.5f; }
            return new Px( c, h );
        }
    }
}
