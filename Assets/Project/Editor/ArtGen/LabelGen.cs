using System.IO;
using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// Printed things for the props: can labels and box fronts (made-up store brands, lettered with a little pixel
    /// font), the shower curtain's seashell print, the ripples on the bath water, and the brother's space poster
    /// torn in half. Called from Rebuild House Textures.
    /// </summary>
    public static class LabelGen {
        public const float CanW = 0.24f, CanH = 0.08f;          // one can label: once round, label height
        public const int Cans = 8;
        public const float BoxCellW = 0.25f, BoxCellH = 0.3f, BoxFrontW = 0.2f;   // one box: front, then a side strip
        public const int Boxes = 8;

        public static void All( string dir ) {
            Paint( dir + "Labels_Cans.png", 512, 1536, CanW, CanH * Cans, CanLabel, 0f );
            Paint( dir + "Labels_Boxes.png", 1024, 614, BoxCellW * 4f, BoxCellH * 2f, BoxArt, 0f );
            Paint( dir + "Fabric_Shower.png", 512, 512, 0.5f, 0.5f, Shower, 0.3f );
            Paint( dir + "Water.png", 512, 512, 1f, 1f, Water, 2.5f );
            Paint( dir + "Plush.png", 256, 256, 0.25f, 0.25f, Plush, 1.2f );
            TornPoster( dir + "Poster_Space.png", dir + "Poster_Space_Torn.png" );
            Leaves( dir );
        }

        /// <summary>The houseplant leaf: across the blade (u) and from stalk to tip (v).</summary>
        public static void Leaves( string dir ) { Paint( dir + "Leaf.png", 256, 512, 1f, 1f, Leaf, 0.5f ); }

        // ---- A houseplant leaf: a pale midrib, side veins sweeping up toward the tip, mottled green ----

        static Px Leaf( float x, float y ) {
            float dx = x - 0.5f, ax = Mathf.Abs( dx );
            float mid = Mathf.Exp( -( dx * dx ) / ( 0.0001f + 0.00012f * ( 1f - y ) ) );
            float phase = ( y - ax * 0.9f ) * 16f;
            float side = Mathf.Exp( -Mathf.Pow( Frac( phase ) - 0.5f, 2f ) / 0.004f ) * Smooth( 0.02f, 0.06f, ax ) * ( 1f - Smooth( 0.38f, 0.5f, ax ) );
            float n = Fbm( x, y, 0.08f, 131, 1f, 1f, 4 );
            float fine = Fbm( x, y, 0.015f, 137, 1f, 1f, 2 );
            Color dark = new( 0.07f, 0.2f, 0.06f ), light = new( 0.16f, 0.36f, 0.11f );
            Color c = Color.Lerp( dark, light, 0.35f + 0.5f * n + 0.15f * fine );
            c = Color.Lerp( c, Mul( c, 0.8f ), Smooth( 0.35f, 0.5f, ax ) );                 // darker toward the edges
            c = Color.Lerp( c, new Color( 0.24f, 0.42f, 0.15f ), side * 0.45f );
            c = Color.Lerp( c, new Color( 0.48f, 0.6f, 0.3f ), mid * 0.85f );
            c = Color.Lerp( c, new Color( 0.32f, 0.33f, 0.12f ), Smooth( 0.93f, 1f, y ) * 0.4f );   // a dry tip
            return new Px( c, -mid * 0.6f - side * 0.25f + fine * 0.1f );
        }

        // ---- A 5x7 font ----

        static readonly string[] Glyphs = {
            "A01110100011000111111100011000110001", "B11110100011000111110100011000111110", "C01110100011000010000100001000101110",
            "D11110100011000110001100011000111110", "E11111100001000011110100001000011111", "F11111100001000011110100001000010000",
            "G01110100011000010111100011000101111", "H10001100011000111111100011000110001", "I01110001000010000100001000010001110",
            "J00111000100001000010000101001001100", "K10001100101010011000101001001010001", "L10000100001000010000100001000011111",
            "M10001110111010110101100011000110001", "N10001100011100110101100111000110001", "O01110100011000110001100011000101110",
            "P11110100011000111110100001000010000", "Q01110100011000110001101011001001101", "R11110100011000111110101001001010001",
            "S01111100001000001110000010000111110", "T11111001000010000100001000010000100", "U10001100011000110001100011000101110",
            "V10001100011000110001100010101000100", "W10001100011000110101101011010101010", "X10001100010101000100010101000110001",
            "Y10001100010101000100001000010000100", "Z11111000010001000100010001000011111", "001110100011001110101110011000101110",
            "100100011000010000100001000010001110", "201110100010000100010001000100011111", "511111100001111000001000011000101110",
            "600110010001000011110100011000101110", "801110100011000101110100011000101110", "&01100100101010001000101011001001101",
            "-00000000000000011111000000000000000", "'00100001000100000000000000000000000", "!00100001000010000100001000000000100",
        };

        static bool Bit( char ch, int col, int row ) {
            foreach ( string g in Glyphs ) { if ( g[0] == ch ) { return g[1 + row * 5 + col] == '1'; } }
            return false;
        }

        /// <summary>How much ink of the text s (capitals, centered on cx, cy, h tall) covers the point. Supersampled.</summary>
        static float Text( float x, float y, string s, float cx, float cy, float h, float px = 0.0004f ) {
            float cell = h / 7f, charW = cell * 6f, total = s.Length * charW - cell;
            float left = cx - total * 0.5f, bottom = cy - h * 0.5f;
            if ( x < left - px || x > left + total + px || y < bottom - px || y > bottom + h + px ) { return 0f; }
            float sum = 0f;
            for ( int k = 0; k < 4; k++ ) {
                float sx = x + ( ( k & 1 ) - 0.5f ) * px * 0.5f, sy = y + ( ( k >> 1 ) - 0.5f ) * px * 0.5f;
                int i = Mathf.FloorToInt( ( sx - left ) / charW );
                if ( i < 0 || i >= s.Length ) { continue; }
                int col = Mathf.FloorToInt( ( sx - left - i * charW ) / cell );
                int row = 6 - Mathf.FloorToInt( ( sy - bottom ) / cell );
                if ( col < 0 || col > 4 || row < 0 || row > 6 ) { continue; }
                if ( Bit( s[i], col, row ) ) { sum += 0.25f; }
            }
            return sum;
        }

        // Text with a darker outline (dilated by one font pixel), for titles.
        static Color Title( Color c, float x, float y, string s, float cx, float cy, float h, Color ink, Color edge ) {
            float cell = h / 7f;
            float o = 0f;
            for ( int k = 0; k < 8; k++ ) {
                float a = k * Mathf.PI / 4f;
                o = Mathf.Max( o, Text( x + Mathf.Cos( a ) * cell * 0.6f, y + Mathf.Sin( a ) * cell * 0.6f, s, cx, cy, h ) );
            }
            c = Color.Lerp( c, edge, o );
            return Color.Lerp( c, ink, Text( x, y, s, cx, cy, h ) );
        }

        // Fine print: rows of dashes the eye reads as words.
        static float Print( float x, float y, float x0, float x1, float y0, float y1, float line, int seed ) {
            if ( x < x0 || x > x1 || y < y0 || y > y1 ) { return 0f; }
            int row = Mathf.FloorToInt( ( y - y0 ) / line );
            float fy = ( y - y0 ) / line - row;
            if ( fy < 0.25f || fy > 0.75f ) { return 0f; }
            // Words: runs of ink with gaps.
            float wx = ( x - x0 ) / line;
            int w = Mathf.FloorToInt( wx / 2.2f );
            float in_ = wx / 2.2f - w;
            float len = 0.45f + 0.45f * Hash( w, row, seed );
            return in_ < len ? 0.85f : 0f;
        }

        static float Barcode( float x, float y, float x0, float y0, float w, float h ) {
            if ( x < x0 || x > x0 + w || y < y0 || y > y0 + h ) { return -1f; }
            int bar = Mathf.FloorToInt( ( x - x0 ) / w * 38f );
            return Hash( bar, 7, 91 ) > 0.5f || bar == 0 || bar == 37 ? 1f : 0f;
        }

        static float Band( float v, float a, float b, float soft = 0.0004f ) => Smooth( a - soft, a + soft, v ) * ( 1f - Smooth( b - soft, b + soft, v ) );
        static float Disc( Vector2 d, float r ) => HouseTexturesShapes.Disc( d, r );
        static float Ell( Vector2 d, float rx, float ry, float rot ) => HouseTexturesShapes.Ellipse( d, rx, ry, rot );

        // ---- Cans: one label per row, wrapping once round (front at x 0.06, back at 0.18) ----

        static Px CanLabel( float x, float y ) {
            int row = Mathf.Clamp( Mathf.FloorToInt( y / CanH ), 0, Cans - 1 );
            float ly = y - row * CanH;
            Color c;
            switch ( row ) {
                case 0: c = Can( x, ly, new Color( 0.93f, 0.88f, 0.75f ), new Color( 0.5f, 0.12f, 0.12f ), "HEARTY", "TOMATO SOUP", 0 ); break;
                case 1: c = Can( x, ly, new Color( 0.17f, 0.42f, 0.2f ), new Color( 0.92f, 0.8f, 0.25f ), "VALLEY FARM", "SWEET CORN", 1 ); break;
                case 2: c = Can( x, ly, new Color( 0.2f, 0.34f, 0.6f ), new Color( 0.93f, 0.9f, 0.82f ), "GARDEN", "SWEET PEAS", 2 ); break;
                case 3: c = Can( x, ly, new Color( 0.96f, 0.62f, 0.28f ), new Color( 0.62f, 0.12f, 0.1f ), "ORCHARD", "PEACHES", 3 ); break;
                case 4: c = Can( x, ly, new Color( 0.42f, 0.09f, 0.07f ), new Color( 0.95f, 0.78f, 0.2f ), "RANCH HAND", "CHILI", 4 ); break;
                case 5: c = Can( x, ly, new Color( 0.12f, 0.46f, 0.55f ), new Color( 0.95f, 0.95f, 0.92f ), "BLUE BAY", "TUNA", 5 ); break;
                case 6: c = Can( x, ly, new Color( 0.45f, 0.27f, 0.14f ), new Color( 0.94f, 0.86f, 0.62f ), "HOMESTYLE", "BAKED BEANS", 6 ); break;
                default: c = Can( x, ly, new Color( 0.9f, 0.48f, 0.12f ), new Color( 0.18f, 0.34f, 0.17f ), "HARVEST", "PUMPKIN", 7 ); break;
            }
            return new Px( c, 0f );
        }

        static Color Can( float x, float y, Color bg, Color ink, string brand, string name, int kind ) {
            Color c = bg;
            // A band across the top in the ink color, the brand in it.
            bool band = y > 0.058f && y < 0.074f;
            if ( band ) { c = ink; }
            c = Color.Lerp( c, new Color( 0.75f, 0.62f, 0.3f ), Band( y, 0.056f, 0.058f ) + Band( y, 0.074f, 0.0755f ) + Band( y, 0.006f, 0.0075f ) );
            foreach ( float fx in new[] { 0.06f, 0.18f } ) {
                float dx = Mathf.Repeat( x - fx + CanW * 0.5f, CanW ) - CanW * 0.5f;   // distance round the can
                c = Color.Lerp( c, bg, Text( dx, y, brand, 0f, 0.066f, 0.0085f ) );
                // The picture in a white oval, the name under it.
                Vector2 d = new( dx, y - 0.036f );
                float oval = Ell( d, 0.03f, 0.016f, 0f );
                c = Color.Lerp( c, new Color( 0.95f, 0.93f, 0.86f ), oval );
                c = Picture( c, d, kind, oval );
                c = Title( c, dx, y, name, 0f, 0.0135f, 0.0075f, ink, Color.Lerp( bg, Color.black, 0.5f ) );
            }
            // Barcode and fine print between the two faces.
            float bx = Mathf.Repeat( x, CanW );
            float bc = Barcode( bx, y, 0.112f, 0.016f, 0.016f, 0.012f );
            if ( bc >= 0f ) { c = Color.Lerp( Color.white, Color.black, bc ); }
            c = Color.Lerp( c, Color.Lerp( bg, Color.black, 0.65f ), Print( bx, y, 0.106f, 0.134f, 0.032f, 0.052f, 0.0022f, kind ) );
            c *= 1f + 0.03f * ( Hash( Mathf.FloorToInt( x * 2000f ), Mathf.FloorToInt( y * 2000f ), 5 ) - 0.5f );
            return c;
        }

        static Color Picture( Color c, Vector2 d, int kind, float oval ) {
            switch ( kind ) {
                case 0: {   // a bowl of soup
                    float bowl = Ell( d - new Vector2( 0f, -0.002f ), 0.02f, 0.009f, 0f ) * ( d.y < 0.002f ? 1f : 0f );
                    c = Color.Lerp( c, new Color( 0.9f, 0.88f, 0.82f ), bowl );
                    c = Color.Lerp( c, new Color( 0.75f, 0.18f, 0.1f ), Ell( d - new Vector2( 0f, 0.002f ), 0.018f, 0.004f, 0f ) );
                    break;
                }
                case 1: {   // an ear of corn
                    float ear = Ell( d, 0.022f, 0.008f, 0.3f );
                    float kern = 0.8f + 0.2f * Mathf.Sin( d.x * 1400f ) * Mathf.Sin( d.y * 1400f );
                    c = Color.Lerp( c, new Color( 0.95f, 0.78f, 0.2f ) * kern, ear );
                    c = Color.Lerp( c, new Color( 0.35f, 0.55f, 0.22f ), Ell( d - new Vector2( -0.016f, -0.006f ), 0.012f, 0.004f, 0.6f ) );
                    break;
                }
                case 2: {   // a pod of peas
                    c = Color.Lerp( c, new Color( 0.35f, 0.62f, 0.25f ), Ell( d, 0.024f, 0.007f, 0.15f ) );
                    for ( int i = -2; i <= 2; i++ ) { c = Color.Lerp( c, new Color( 0.5f, 0.78f, 0.32f ), Disc( d - new Vector2( i * 0.0085f, i * 0.0013f ), 0.0038f ) ); }
                    break;
                }
                case 3: {   // peach halves
                    for ( int i = -1; i <= 1; i += 2 ) {
                        Vector2 p = d - new Vector2( i * 0.011f, 0f );
                        c = Color.Lerp( c, new Color( 0.98f, 0.62f, 0.25f ), Disc( p, 0.01f ) );
                        c = Color.Lerp( c, new Color( 0.75f, 0.25f, 0.12f ), Disc( p - new Vector2( 0.002f, 0.001f ), 0.004f ) );
                    }
                    break;
                }
                case 4: {   // a chili pepper
                    float pep = Ell( d, 0.022f, 0.006f, -0.4f );
                    c = Color.Lerp( c, new Color( 0.8f, 0.1f, 0.06f ), pep );
                    c = Color.Lerp( c, new Color( 0.25f, 0.5f, 0.2f ), Disc( d - new Vector2( 0.02f, 0.009f ), 0.003f ) );
                    break;
                }
                case 5: {   // a fish
                    c = Color.Lerp( c, new Color( 0.3f, 0.45f, 0.6f ), Ell( d, 0.017f, 0.007f, 0f ) );
                    float tail = ( d.x < -0.014f && d.x > -0.026f && Mathf.Abs( d.y ) < ( -0.014f - d.x ) * 0.8f ) ? 1f : 0f;
                    c = Color.Lerp( c, new Color( 0.3f, 0.45f, 0.6f ), tail );
                    c = Color.Lerp( c, Color.black, Disc( d - new Vector2( 0.01f, 0.002f ), 0.0015f ) );
                    break;
                }
                case 6: {   // beans in sauce
                    c = Color.Lerp( c, new Color( 0.7f, 0.3f, 0.12f ), Ell( d, 0.024f, 0.01f, 0f ) );
                    for ( int i = 0; i < 9; i++ ) {
                        Vector2 p = d - new Vector2( ( Hash( i, 1, 9 ) - 0.5f ) * 0.036f, ( Hash( i, 2, 9 ) - 0.5f ) * 0.012f );
                        c = Color.Lerp( c, new Color( 0.82f, 0.48f, 0.25f ), Ell( p, 0.004f, 0.0025f, Hash( i, 3, 9 ) * 3f ) );
                    }
                    break;
                }
                default: {   // a pumpkin
                    float pk = Ell( d, 0.016f, 0.011f, 0f );
                    c = Color.Lerp( c, new Color( 0.92f, 0.5f, 0.12f ) * ( 0.85f + 0.15f * Mathf.Cos( d.x * 600f ) ), pk );
                    c = Color.Lerp( c, new Color( 0.3f, 0.4f, 0.15f ), Ell( d - new Vector2( 0f, 0.012f ), 0.002f, 0.004f, 0.2f ) );
                    break;
                }
            }
            return c;
        }

        // ---- Boxes: 4 x 2 cells; the front is the left 0.2 m of a cell, the side strip the rest ----

        static Px BoxArt( float x, float y ) {
            int col = Mathf.Clamp( Mathf.FloorToInt( x / BoxCellW ), 0, 3 ), row = Mathf.Clamp( Mathf.FloorToInt( y / BoxCellH ), 0, 1 );
            int i = row * 4 + col;
            float lx = x - col * BoxCellW, ly = y - row * BoxCellH;
            (Color bg, Color ink, string a, string b) = i switch {
                0 => ( new Color( 0.96f, 0.78f, 0.2f ), new Color( 0.12f, 0.25f, 0.6f ), "OAT", "CRUNCH" ),
                1 => ( new Color( 0.38f, 0.2f, 0.1f ), new Color( 0.98f, 0.62f, 0.75f ), "CHOCO", "PUFFS" ),
                2 => ( new Color( 0.92f, 0.92f, 0.88f ), new Color( 0.15f, 0.3f, 0.6f ), "LONG GRAIN", "RICE" ),
                3 => ( new Color( 0.88f, 0.3f, 0.12f ), new Color( 0.98f, 0.88f, 0.3f ), "MAC &", "CHEESE" ),
                4 => ( new Color( 0.75f, 0.12f, 0.1f ), new Color( 0.98f, 0.95f, 0.88f ), "BUTTERY", "CRACKERS" ),
                5 => ( new Color( 0.38f, 0.18f, 0.45f ), new Color( 0.98f, 0.86f, 0.4f ), "CHOCOLATE", "COOKIES" ),
                6 => ( new Color( 0.2f, 0.55f, 0.28f ), new Color( 0.98f, 0.95f, 0.85f ), "FRUIT", "SNACKS" ),
                _ => ( new Color( 0.95f, 0.85f, 0.5f ), new Color( 0.45f, 0.22f, 0.1f ), "PANCAKE", "MIX" ),
            };
            Color c = bg;
            if ( lx > BoxFrontW ) {
                // Side: a nutrition panel.
                float sx = lx - BoxFrontW;
                bool panel = sx > 0.006f && sx < 0.044f && ly > 0.05f && ly < 0.25f;
                if ( panel ) {
                    c = new Color( 0.96f, 0.95f, 0.9f );
                    c = Color.Lerp( c, Color.black, Print( sx, ly, 0.008f, 0.042f, 0.055f, 0.23f, 0.004f, i ) );
                    c = Color.Lerp( c, Color.black, Band( ly, 0.236f, 0.244f ) );
                }
                return new Px( c, 0f );
            }
            // Front: a sunburst behind the picture, the name, a "NEW!" flash on some.
            Vector2 d = new( lx - 0.1f, ly - 0.115f );
            float ang = Mathf.Atan2( d.y, d.x );
            c = Color.Lerp( c, Color.Lerp( bg, Color.white, 0.25f ), ( Mathf.Sin( ang * 12f ) > 0f ? 0.5f : 0f ) * ( 1f - Smooth( 0.02f, 0.11f, d.magnitude ) ) );
            c = BoxPicture( c, d, i );
            c = Title( c, lx, ly, a, 0.1f, 0.258f, a.Length > 7 ? 0.016f : 0.022f, ink, Color.Lerp( bg, Color.black, 0.55f ) );
            c = Title( c, lx, ly, b, 0.1f, 0.222f, b.Length > 6 ? 0.022f : 0.03f, ink, Color.Lerp( bg, Color.black, 0.55f ) );
            if ( i % 3 == 0 ) {
                Vector2 f = new( lx - 0.165f, ly - 0.05f );
                float burst = Mathf.Clamp01( ( 0.022f + 0.004f * Mathf.Sign( Mathf.Sin( Mathf.Atan2( f.y, f.x ) * 9f ) ) - f.magnitude ) * 900f );
                c = Color.Lerp( c, new Color( 0.95f, 0.15f, 0.12f ), burst );
                c = Color.Lerp( c, Color.white, Text( lx, ly, "NEW", 0.165f, 0.05f, 0.009f ) );
            }
            c = Color.Lerp( c, Color.Lerp( bg, Color.black, 0.6f ), Print( lx, ly, 0.02f, 0.13f, 0.012f, 0.022f, 0.0035f, i + 20 ) );
            return new Px( c, 0f );
        }

        static Color BoxPicture( Color c, Vector2 d, int i ) {
            Vector2 bowlC = d - new Vector2( 0f, -0.03f );
            switch ( i ) {
                case 0: case 1: {   // a bowl of cereal with a spoon
                    float bowl = Ell( bowlC, 0.065f, 0.035f, 0f ) * ( bowlC.y < 0.005f ? 1f : 0f );
                    c = Color.Lerp( c, new Color( 0.92f, 0.92f, 0.95f ), bowl );
                    c = Color.Lerp( c, new Color( 0.3f, 0.45f, 0.75f ), Band( bowlC.y, -0.02f, -0.012f ) * bowl );
                    for ( int k = 0; k < 26; k++ ) {
                        Vector2 p = bowlC - new Vector2( ( Hash( k, 1, i ) - 0.5f ) * 0.11f, 0.004f + Hash( k, 2, i ) * 0.022f );
                        Color bit = i == 0 ? new Color( 0.82f, 0.6f, 0.3f ) : new Color( 0.3f, 0.16f, 0.08f );
                        c = Color.Lerp( c, bit * ( 0.85f + 0.3f * Hash( k, 3, i ) ), Disc( p, i == 0 ? 0.0075f : 0.006f ) );
                    }
                    c = Color.Lerp( c, new Color( 0.8f, 0.8f, 0.82f ), Ell( bowlC - new Vector2( 0.045f, 0.03f ), 0.03f, 0.004f, 0.9f ) );
                    break;
                }
                case 2: {   // rice in a bowl
                    float bowl = Ell( bowlC, 0.06f, 0.032f, 0f ) * ( bowlC.y < 0.005f ? 1f : 0f );
                    c = Color.Lerp( c, new Color( 0.6f, 0.2f, 0.15f ), bowl );
                    c = Color.Lerp( c, new Color( 0.97f, 0.96f, 0.9f ), Ell( bowlC - new Vector2( 0f, 0.006f ), 0.056f, 0.022f, 0f ) * ( bowlC.y > 0f ? 1f : 0f ) );
                    break;
                }
                case 3: {   // macaroni
                    for ( int k = 0; k < 30; k++ ) {
                        Vector2 p = d - new Vector2( ( Hash( k, 1, 33 ) - 0.5f ) * 0.12f, ( Hash( k, 2, 33 ) - 0.5f ) * 0.08f - 0.02f );
                        float ring = Disc( p, 0.008f ) * ( 1f - Disc( p, 0.004f ) ) * ( p.y > -0.002f ? 1f : 0f );
                        c = Color.Lerp( c, new Color( 0.98f, 0.75f, 0.2f ), ring );
                    }
                    break;
                }
                case 4: {   // crackers, fanned
                    for ( int k = 0; k < 3; k++ ) {
                        Vector2 p = d - new Vector2( ( k - 1 ) * 0.035f, -0.025f + k * 0.006f );
                        float sq = ( Mathf.Abs( p.x ) < 0.028f && Mathf.Abs( p.y ) < 0.028f ) ? 1f : 0f;
                        c = Color.Lerp( c, new Color( 0.88f, 0.68f, 0.35f ), sq );
                        for ( int h = 0; h < 9; h++ ) { c = Color.Lerp( c, new Color( 0.6f, 0.4f, 0.2f ), Disc( p - new Vector2( ( h % 3 - 1 ) * 0.015f, ( h / 3 - 1 ) * 0.015f ), 0.0022f ) * sq ); }
                    }
                    break;
                }
                case 5: {   // cookies
                    for ( int k = 0; k < 3; k++ ) {
                        Vector2 p = d - new Vector2( ( k - 1 ) * 0.04f, -0.02f - ( k == 1 ? 0.012f : 0f ) );
                        c = Color.Lerp( c, new Color( 0.82f, 0.6f, 0.32f ), Disc( p, 0.026f ) );
                        for ( int h = 0; h < 6; h++ ) { c = Color.Lerp( c, new Color( 0.25f, 0.12f, 0.06f ), Disc( p - new Vector2( ( Hash( h, k, 3 ) - 0.5f ) * 0.034f, ( Hash( h, k, 4 ) - 0.5f ) * 0.034f ), 0.0035f ) ); }
                    }
                    break;
                }
                case 6: {   // fruit
                    Color[] f = { new( 0.85f, 0.12f, 0.15f ), new( 0.98f, 0.6f, 0.1f ), new( 0.55f, 0.2f, 0.6f ), new( 0.95f, 0.85f, 0.2f ) };
                    for ( int k = 0; k < 4; k++ ) { c = Color.Lerp( c, f[k], Disc( d - new Vector2( ( k - 1.5f ) * 0.032f, -0.02f + ( k & 1 ) * 0.02f ), 0.017f ) ); }
                    break;
                }
                default: {   // a stack of pancakes with butter
                    for ( int k = 0; k < 4; k++ ) { c = Color.Lerp( c, new Color( 0.78f, 0.5f, 0.22f ) * ( k % 2 == 0 ? 1f : 0.9f ), Ell( d - new Vector2( 0f, -0.045f + k * 0.014f ), 0.06f, 0.012f, 0f ) ); }
                    c = Color.Lerp( c, new Color( 0.98f, 0.92f, 0.6f ), ( Mathf.Abs( d.x ) < 0.012f && Mathf.Abs( d.y - 0.01f ) < 0.006f ) ? 1f : 0f );
                    break;
                }
            }
            return c;
        }

        // ---- Shower curtain: sea glass green, pastel shells, starfish and little fish ----

        static Px Shower( float x, float y ) {
            Color c = new Color( 0.82f, 0.9f, 0.88f ) * ( 1f + 0.03f * Fbm( x, y, 0.03f, 101, 0.5f, 0.5f, 2 ) );
            Vector2 d = Cell( x, y, 0.125f, 0.125f, true, out Vector2Int id );
            int kind = Mathf.FloorToInt( Hash( ( id.x % 4 + 4 ) % 4, ( id.y % 4 + 4 ) % 4, 102 ) * 3f );
            float h = 0f;
            if ( kind == 0 ) {
                // Scallop shell: a fan with ribs.
                Vector2 p = d + new Vector2( 0f, 0.015f );
                float ang = Mathf.Atan2( p.y, p.x );
                float fan = ( p.y > 0f && p.magnitude < 0.03f ) ? 1f : 0f;
                float ribs = 0.85f + 0.15f * Mathf.Cos( ang * 18f );
                c = Color.Lerp( c, new Color( 0.96f, 0.72f, 0.66f ) * ribs, fan );
                c = Color.Lerp( c, new Color( 0.92f, 0.66f, 0.6f ), ( Mathf.Abs( p.x ) < 0.008f && p.y > -0.006f && p.y < 0.002f ) ? 1f : 0f );
                h = fan * 0.5f;
            } else if ( kind == 1 ) {
                float s = HouseTexturesShapes.Star( d, 0.026f );
                c = Color.Lerp( c, new Color( 0.98f, 0.6f, 0.45f ), s );
                h = s * 0.5f;
            } else {
                float body = Ell( d, 0.02f, 0.009f, 0.2f );
                Vector2 t = d - new Vector2( -0.022f, -0.004f );
                float tail = ( t.x > -0.01f && t.x < 0.004f && Mathf.Abs( t.y ) < ( 0.004f - t.x ) * 0.8f ) ? 1f : 0f;
                c = Color.Lerp( c, new Color( 0.55f, 0.72f, 0.9f ), Mathf.Max( body, tail ) );
                c = Color.Lerp( c, new Color( 0.2f, 0.25f, 0.35f ), Disc( d - new Vector2( 0.012f, 0.003f ), 0.002f ) );
                h = body * 0.5f;
            }
            // Bubbles.
            Vector2 b = Cell( x + 0.06f, y + 0.03f, 0.0625f, 0.0625f, false, out _ );
            float ring = Disc( b, 0.005f ) * ( 1f - Disc( b, 0.0038f ) );
            c = Color.Lerp( c, new Color( 0.62f, 0.78f, 0.8f ), ring );
            return new Px( c, h );
        }

        // ---- Bath water: soft ripples (only the normal map matters; the color is plain) ----

        static Px Water( float x, float y ) {
            float tau = Mathf.PI * 2f;
            float h = 0.5f * Mathf.Sin( tau * ( 3f * x + 1f * y ) ) + 0.35f * Mathf.Sin( tau * ( -2f * x + 4f * y ) + 1.3f )
                    + 0.25f * Mathf.Sin( tau * ( 7f * x - 5f * y ) + 0.4f ) + 0.6f * Fbm( x, y, 0.12f, 111, 1f, 1f, 3 );
            return new Px( new Color( 0.6f, 0.7f, 0.7f ), h * 0.25f );
        }

        // ---- Chenille bath mat: tufts ----

        static Px Plush( float x, float y ) {
            float n = Fbm( x, y, 0.004f, 121, 0.25f, 0.25f, 3 );
            Vector2 d = Cell( x, y, 0.008f, 0.008f, true, out _ );
            float tuft = 1f - Smooth( 0.0015f, 0.0042f, d.magnitude );
            Color c = new Color( 0.62f, 0.4f, 0.45f ) * ( 0.8f + 0.25f * tuft + 0.15f * n );
            return new Px( c, tuft * 0.6f + n * 0.3f );
        }

        // ---- The space poster, torn down the middle; the left half and a corner under the tape stay up ----

        static void TornPoster( string from, string to ) {
            if ( !File.Exists( from ) ) { return; }
            var src = new Texture2D( 2, 2 );
            src.LoadImage( File.ReadAllBytes( from ) );
            int w = src.width, h = src.height;
            var px = src.GetPixels();
            var outPx = new Color[w * h];
            for ( int j = 0; j < h; j++ ) {
                float v = ( j + 0.5f ) / h;
                // The tear wanders down from top to bottom, a little left of the middle, ragged at small scale.
                float tear = 0.5f + 0.06f * Fbm( v * 3f, 0.5f, 0.35f, 131, 0f, 0f, 3 ) - 0.05f * v + 0.012f * Fbm( v * 40f, 2f, 0.3f, 132, 0f, 0f, 2 );
                for ( int i = 0; i < w; i++ ) {
                    float u = ( i + 0.5f ) / w;
                    Color c = px[j * w + i];
                    float edge = tear - u;   // > 0 inside the half that stays
                    // The scrap left under the tape in the top right corner.
                    float scrapEdge = ( u - 0.82f ) + ( v - 0.86f ) - 0.04f + 0.015f * Fbm( u * 30f, v * 30f, 0.3f, 133, 0f, 0f, 2 );
                    float inside = Mathf.Max( edge, scrapEdge );
                    if ( inside < 0f ) { outPx[j * w + i] = new Color( 0f, 0f, 0f, 0f ); continue; }
                    // Torn paper shows white fibres at the edge.
                    float fiber = 1f - Smooth( 0.004f, 0.012f, inside );
                    c = Color.Lerp( c, new Color( 0.92f, 0.9f, 0.84f ), fiber * 0.85f );
                    c.a = 1f;
                    outPx[j * w + i] = c;
                }
            }
            var tex = new Texture2D( w, h, TextureFormat.RGBA32, false );
            tex.SetPixels( outPx ); tex.Apply();
            Save( tex, to );
        }
    }

    /// <summary>The shape helpers HouseTextures keeps private, for the other generators.</summary>
    internal static class HouseTexturesShapes {
        public static float Disc( Vector2 d, float r, float soft = 0.0006f ) => 1f - Smooth( r - soft, r + soft, d.magnitude );
        public static float Ellipse( Vector2 d, float rx, float ry, float rot, float soft = 0.0006f ) {
            float c = Mathf.Cos( rot ), s = Mathf.Sin( rot );
            var q = new Vector2( d.x * c + d.y * s, -d.x * s + d.y * c );
            float k = Mathf.Sqrt( q.x * q.x / ( rx * rx ) + q.y * q.y / ( ry * ry ) );
            return 1f - Smooth( 1f - soft / Mathf.Min( rx, ry ), 1f + soft / Mathf.Min( rx, ry ), k );
        }
        public static float Star( Vector2 d, float r ) {
            float a = Mathf.Atan2( d.y, d.x ) + Mathf.PI * 0.5f;
            float seg = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs( ( ( a % seg ) + seg ) % seg - seg * 0.5f ) / ( seg * 0.5f );
            float rr = Mathf.Lerp( r, r * 0.45f, t );
            return 1f - Smooth( rr - 0.0008f, rr + 0.0008f, d.magnitude );
        }
    }
}
