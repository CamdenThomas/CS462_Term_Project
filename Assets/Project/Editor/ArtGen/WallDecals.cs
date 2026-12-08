using UnityEngine;
using static TroUble.EditorTools.TexGen;
using static TroUble.EditorTools.HouseTextures;

namespace TroUble.EditorTools {
    /// <summary>
    /// Small wall textures: the pencil height marks beside your closet door, the torn corner of the closet paper, the
    /// sun-fade halo round windows, the patch where furniture once kept the sun off, the outlet plate, and the
    /// signs your brother tapes to his door (the story puts one up on Thursday, depending on what you did).
    /// </summary>
    public static class WallDecals {
        // How wide the height marks are: they fit the strip of wall between the closet door and the corner.
        public const float MarksW = 0.43f;

        // Who was measured on the wall by the closet: kids from before your family moved in, never painted over, and
        // nobody ever added yours. ELLIE's are darker and newer than the rest, though no Ellie ever lived here.
        public const string OldKidA = "TOM", OldKidB = "BEA", Stranger = "ELLIE";

        public static void All( string dir ) {
            Paint( dir + "Decal_HeightMarks.png", 215, 550, MarksW, 1.1f, ( x, y ) => HeightMarks( x - 0.017f, y ), 0f, true );
            Paint( dir + "Decal_Tear.png", 256, 256, 0.5f, 0.5f, Tear, 0f, true );
            Paint( dir + "Decal_Fade.png", 128, 64, 1f, 1f, Fade, 0f, true );
            Paint( dir + "Decal_Patch.png", 128, 128, 1f, 1f, Patch, 0f, true );
            Paint( dir + "Plate_Outlet.png", 140, 230, 0.07f, 0.115f, Outlet, 6f );
            Story( dir );
        }

        /// <summary>The ones the story touches: the height marks and the two door signs.</summary>
        public static void Story( string dir ) {
            Paint( dir + "Decal_HeightMarks.png", 215, 550, MarksW, 1.1f, ( x, y ) => HeightMarks( x - 0.017f, y ), 0f, true );
            Paint( dir + SignKeepOut + ".png", 380, 300, SignW, SignH, ( x, y ) => Sign( x, y, 61, new Color( 0.08f, 0.08f, 0.1f ),
                ( "KEEP OUT.", 0.0062f ), ( "THIS MEANS", 0.0052f ), ( "YOU.", 0.0052f ) ), 0f, true );
            Paint( dir + SignNoSnitches + ".png", 380, 300, SignW, SignH, ( x, y ) => Sign( x, y, 62, new Color( 0.62f, 0.07f, 0.06f ),
                ( "NO", 0.0095f ), ( "SNITCHES.", 0.0062f ) ), 0f, true );
        }

        public const string SignKeepOut = "Decal_Sign_KeepOut", SignNoSnitches = "Decal_Sign_NoSnitches";
        public const float SignW = 0.38f, SignH = 0.3f;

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
            ['A'] = new[] { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['B'] = new[] { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
            ['C'] = new[] { ".###.", "#...#", "#....", "#....", "#....", "#...#", ".###." },
            ['D'] = new[] { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
            ['E'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#####" },
            ['F'] = new[] { "#####", "#....", "#....", "####.", "#....", "#....", "#...." },
            ['G'] = new[] { ".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####" },
            ['H'] = new[] { "#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
            ['I'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "#####" },
            ['J'] = new[] { "..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.." },
            ['K'] = new[] { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" },
            ['L'] = new[] { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
            ['M'] = new[] { "#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#" },
            ['N'] = new[] { "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#", "#...#" },
            ['O'] = new[] { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['P'] = new[] { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
            ['Q'] = new[] { ".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#" },
            ['R'] = new[] { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
            ['S'] = new[] { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
            ['T'] = new[] { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
            ['U'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
            ['V'] = new[] { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." },
            ['W'] = new[] { "#...#", "#...#", "#...#", "#.#.#", "#.#.#", "##.##", "#...#" },
            ['X'] = new[] { "#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#" },
            ['Y'] = new[] { "#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.." },
            ['Z'] = new[] { "#####", "....#", "...#.", "..#..", ".#...", "#....", "#####" },
            ['.'] = new[] { ".....", ".....", ".....", ".....", ".....", ".##..", ".##.." },
            ['!'] = new[] { "..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.." },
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

        // Covers 0.6 m to 1.7 m above the floor (y = 0 is 0.6 m). The old kids' marks are faded: TOM's labels on the
        // right of the line, BEA's (shorter ticks) on the left below ELLIE's, which are newer and darker.
        static Px HeightMarks( float x, float y ) {
            float h = y + 0.6f;
            float lead = 0f, dark = 0f;
            void Mark( float at, string label, bool left, int seed, ref float ink, float reach = 0.27f ) {
                ink = Mathf.Max( ink, Tick( x, h, 0.17f, reach, at, seed ) );
                float dot = 0.0038f;
                float x0 = left ? 0.16f - label.Length * dot * 6f : reach + 0.012f;
                ink = Mathf.Max( ink, Text( x, h, label, x0, at - 0.012f, dot, 0.12f, seed ) * 0.9f );
            }
            // The old ones have worn a little (still plain to read in daylight).
            float worn = 0.8f + 0.2f * Fbm( x, y, 0.05f, 79, 0f, 0f, 3 );
            float old = 0f;
            float[] tom = { 0.86f, 0.93f, 0.99f, 1.06f, 1.12f, 1.17f };
            for ( int i = 0; i < tom.Length; i++ ) { Mark( tom[i], OldKidA + " " + ( 3 + i ), false, 10 + i, ref old ); }
            float[] bea = { 0.8f, 0.87f, 0.94f, 1.01f, 1.07f };
            for ( int i = 0; i < bea.Length; i++ ) { Mark( bea[i], OldKidB + " " + ( 3 + i ), true, 30 + i, ref old, 0.24f ); }
            lead = old * Mathf.Clamp01( worn );
            float[] her = { 1.13f, 1.19f, 1.245f };
            for ( int i = 0; i < her.Length; i++ ) { Mark( her[i], Stranger + " " + ( 6 + i ), true, 50 + i, ref dark ); }
            float grain = 0.85f + 0.15f * Hash( Mathf.FloorToInt( x * 2000f ), Mathf.FloorToInt( y * 2000f ), 77 );
            float a = Mathf.Max( lead * 0.92f, dark ) * grain;
            Color c = Color.Lerp( new Color( 0.2f, 0.19f, 0.21f ), new Color( 0.06f, 0.05f, 0.07f ), dark > lead ? 1f : 0f );
            c.a = a;
            return new Px( c );
        }

        // A page torn out of a notebook (blue lines, a red margin, a ragged top edge), taped up by two corners, with
        // the lines written big in marker. Each line is centred; `dot` sets its letter size.
        static Px Sign( float x, float y, int seed, Color ink, params (string text, float dot)[] lines ) {
            // The page sits a little crooked inside the texture, with the torn edge along the top.
            Vector2 c = new( SignW * 0.5f, SignH * 0.5f );
            float tilt = -0.035f;
            Vector2 d = new( x - c.x, y - c.y );
            float px = d.x * Mathf.Cos( tilt ) - d.y * Mathf.Sin( tilt ) + c.x, py = d.x * Mathf.Sin( tilt ) + d.y * Mathf.Cos( tilt ) + c.y;
            float top = SignH - 0.018f + 0.004f * Fbm( px, 0f, 0.012f, seed, 0f, 0f, 3 );
            float paper = Smooth( 0.012f, 0.014f, px ) * ( 1f - Smooth( SignW - 0.014f, SignW - 0.012f, px ) )
                        * Smooth( 0.012f, 0.014f, py ) * ( 1f - Smooth( top - 0.001f, top + 0.001f, py ) );
            Color col = new Color( 0.95f, 0.94f, 0.9f ) * ( 0.96f + 0.04f * Fbm( px, py, 0.03f, seed + 1, 0f, 0f, 3 ) );
            // Ruled lines every 7 mm, and the margin.
            float rule = 1f - Smooth( 0.0004f, 0.0009f, Mathf.Abs( Frac( py / 0.007f ) - 0.5f ) * 0.007f );
            col = Color.Lerp( col, new Color( 0.6f, 0.72f, 0.88f ), rule * 0.5f );
            col = Color.Lerp( col, new Color( 0.85f, 0.45f, 0.45f ), ( 1f - Smooth( 0.0005f, 0.001f, Mathf.Abs( px - 0.05f ) ) ) * 0.6f );
            // The writing, top line first.
            float total = 0f;
            foreach ( var l in lines ) { total += l.dot * 7f + 0.016f; }
            float baseY = c.y + total * 0.5f - 0.004f, written = 0f;
            for ( int i = 0; i < lines.Length; i++ ) {
                var (text, dot) = lines[i];
                baseY -= dot * 7f + ( i == 0 ? 0f : 0.016f );
                float width = text.Length * dot * 6f - dot;
                written = Mathf.Max( written, Text( px, py, text, c.x + 0.012f - width * 0.5f, baseY, dot, 0.06f, seed * 10 + i ) );
            }
            col = Color.Lerp( col, ink, written * 0.95f );
            // Tape over the two top corners (yellowed, see-through), which also covers past the page's edge.
            float tape = 0f;
            foreach ( float tx in new[] { 0.035f, SignW - 0.035f } ) {
                Vector2 t = new( px - tx, py - ( SignH - 0.022f ) );
                float ang = tx < c.x ? 0.7f : -0.7f;
                float u = t.x * Mathf.Cos( ang ) + t.y * Mathf.Sin( ang ), v = -t.x * Mathf.Sin( ang ) + t.y * Mathf.Cos( ang );
                tape = Mathf.Max( tape, ( 1f - Smooth( 0.026f, 0.028f, Mathf.Abs( u ) ) ) * ( 1f - Smooth( 0.009f, 0.0105f, Mathf.Abs( v ) ) ) );
            }
            col = Color.Lerp( col, new Color( 0.93f, 0.88f, 0.7f ), tape * 0.45f );
            col.a = Mathf.Max( paper, tape * 0.6f );
            return new Px( col );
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
