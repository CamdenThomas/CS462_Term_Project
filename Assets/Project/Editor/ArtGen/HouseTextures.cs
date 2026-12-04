using System;
using UnityEditor;
using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// The house's surfaces, painted in code: a dated, lived-in 90s home. Wallpapers are full-height wall
    /// elevations (1 m wide, 2.6 m floor to ceiling) so each can carry paneling, a chair rail or a border at the
    /// right height, plus the age: sun fade, nicotine yellowing, seams, grime along the baseboard and ceiling.
    /// Floors, fabrics, rugs, stains and the family photos too. TroUble > Art > Rebuild House Textures.
    /// The wood floor, carpet and ceiling plaster are CC0 scans in Textures/CC0.
    /// </summary>
    public static class HouseTextures {
        public const string Dir = "Assets/Project/DriveAssets/Textures/House/";
        public const float WallH = 2.6f;
        const int WW = 512, WH = 1280;   // a wall: 1 m x 2.6 m

        [MenuItem( "TroUble/Art/Rebuild House Textures" )]
        public static void Rebuild() {
            // Wallpapers. No strip seams, except the two the downstairs laundry and bathrooms use (kept as they are).
            Wall( "WP_Living", Living, 0.9f );
            Wall( "WP_LivingLow", Living, 0.9f, top: false );   // under the open stairwell: no ceiling grime at the top
            Paint( Dir + "WP_LivingUpper.png", WW, 1260, 1f, UpperH, ( x, y ) => AgeTiled( LivingFloral( x, y ), x, y, 61 ), 0.9f );   // over it: floral only, tiles upward
            Wall( "WP_Kitchen", Kitchen, 0.6f );
            Wall( "WP_Dining", Dining, 0.9f );
            Wall( "WP_Parents", Parents, 0.6f );
            Wall( "WP_Yours", Yours, 0.6f );
            Wall( "WP_Brother", Brother, 0.6f );
            Wall( "WP_Closet", Closet, 0.7f );
            Wall( "WP_Bath", Bath, 1.2f, seams: true );
            Wall( "WP_BathUp", Bath, 1.2f );   // the upstairs bathroom: the same tile and paint, no seams
            Wall( "WP_Study", Study, 0.6f );
            Wall( "WP_Paint", PaintWall, 0.4f, seams: true );
            Wall( "WP_PaintSmooth", PaintWall, 0.4f );
            // Floors and counters.
            Paint( Dir + "Lino_Kitchen.png", 512, 512, 0.6f, 0.6f, Lino, 0.6f );
            Paint( Dir + "Vinyl_Laundry.png", 512, 512, 1f, 1f, Vinyl, 0.3f );
            Paint( Dir + "Tile_BathFloor.png", 512, 512, 0.5f, 0.5f, BathFloor, 1f );
            Paint( Dir + "Laminate.png", 256, 256, 0.5f, 0.5f, Laminate, 0.2f );
            Paint( Dir + "WoodGrain.png", 512, 512, 1f, 1f, WoodGrain, 0.4f );
            // Fabrics.
            Paint( Dir + "Fabric_Plaid.png", 512, 512, 0.4f, 0.4f, Plaid, 0.5f );
            Paint( Dir + "Fabric_Floral.png", 512, 512, 0.4f, 0.4f, FloralFabric, 0.4f );
            Paint( Dir + "Fabric_Drape.png", 512, 512, 0.5f, 0.5f, Drape, 0.4f );
            Paint( Dir + "Fabric_Gingham.png", 256, 256, 0.2f, 0.2f, Gingham, 0.3f );
            Paint( Dir + "Fabric_Stars.png", 512, 512, 0.5f, 0.5f, StarFabric, 0.3f );
            Paint( Dir + "Fabric_Quilt.png", 512, 512, 0.68f, 0.68f, Quilt, 0.6f );
            // Rugs (whole rug in one texture).
            Paint( Dir + "Rug_Oriental.png", 384, 512, 1.8f, 2.4f, ( x, y ) => Oriental( x, y, 1.8f, 2.4f ), 0.6f );
            Paint( Dir + "Rug_Braided.png", 512, 410, 3.0f, 2.4f, ( x, y ) => Braided( x, y, 3.0f, 2.4f ), 0.8f );
            Paint( Dir + "Rug_Runner.png", 1024, 104, 6.9f, 0.7f, ( x, y ) => Runner( x, y, 6.9f, 0.7f ), 0.6f );
            Paint( Dir + "Doormat.png", 256, 176, 0.8f, 0.55f, Coir, 1f );
            // Decals (alpha).
            Paint( Dir + "Stain_Water.png", 256, 256, 1f, 1f, WaterStain, 0f, true );
            Paint( Dir + "Stain_Streak.png", 128, 256, 0.6f, 1.2f, Streak, 0f, true );
            Paint( Dir + "Ghost_Frame.png", 128, 128, 1f, 1f, Ghost, 0f, true );
            WallDecals.All( Dir );
            // Pictures, and the woods made from the CC0 scans.
            PhotoGen.All( Dir );
            LabelGen.All( Dir );
            WoodGen.All( Dir );
            BookGen.Atlas( Dir );
            AssetDatabase.Refresh();
            foreach ( string p in AssetDatabase.FindAssets( "t:Texture2D", new[] { Dir.TrimEnd( '/' ) } ) ) {
                string path = AssetDatabase.GUIDToAssetPath( p );
                bool normal = path.EndsWith( "_N.png" );
                bool alpha = path.Contains( "Stain_" ) || path.Contains( "Ghost_" ) || path.Contains( "Decal_" ) || path.Contains( "_Torn" );
                bool clamp = alpha || path.Contains( "Rug_" ) || path.Contains( "Doormat" ) || path.Contains( "Art_" ) || path.Contains( "Painting_" ) || path.Contains( "Poster_" ) || path.Contains( "Door_" ) || path.Contains( "Books" ) || path.Contains( "Labels_" );
                Import( path, normal, clamp, alpha );
            }
        }

        public const float UpperH = 2.56f;   // WP_LivingUpper's height: a whole number of floral rows, so it tiles upward

        static void Wall( string name, Func<float, float, Px> at, float bump, bool seams = false, bool top = true ) {
            Paint( Dir + name + ".png", WW, WH, 1f, WallH, ( x, y ) => Age( at( x, y ), x, y, name.GetHashCode() & 0xffff, seams, top ), bump );
        }

        // ---- Age: sun fade, smoke, seams, grime at the baseboard and ceiling ----

        static Px Age( Px p, float x, float y, int seed, bool seams, bool top ) {
            Color c = p.C;
            float low = Fbm( x, y, 0.7f, seed, 1f, 0f, 3 );
            // Sun-faded toward a washed-out, slightly yellowed gray.
            Color washed = Gray( c ) * new Color( 1.08f, 1.04f, 0.92f );
            c = Color.Lerp( c, washed, 0.22f + 0.15f * low );
            // Years of cigarette smoke and cooking.
            c *= Color.Lerp( Color.white, new Color( 1f, 0.93f, 0.78f ), 0.25f + 0.2f * Fbm( x, y, 0.35f, seed + 5, 1f, 0f, 2 ) );
            // Strip seams every half meter (only the papers kept from before have them).
            if ( seams ) {
                float sx = Frac( x / 0.5f ) * 0.5f, seam = Mathf.Min( sx, 0.5f - sx );
                if ( seam < 0.0016f ) { c *= 0.86f; p.H -= 0.4f; }
                else if ( seam < 0.004f && Hash( Mathf.FloorToInt( y * 9f ), Mathf.FloorToInt( x / 0.5f + 0.5f ), seed ) > 0.8f ) { c *= 1.06f; p.H += 0.3f; }   // lifting a little
            }
            // Grime: the band above the baseboard (feet, vacuum, dog that died), and under the ceiling.
            float grimeN = 0.6f + 0.4f * Fbm( x, y, 0.08f, seed + 9, 1f, 0f, 3 );
            c *= 1f - 0.28f * ( 1f - Smooth( 0.08f, 0.42f, y ) ) * grimeN;
            if ( top ) { c *= 1f - 0.18f * Smooth( 2.25f, 2.6f, y ) * grimeN; }
            // Hand-height smudges, faint.
            float smudge = Mathf.Clamp01( Fbm( x, y, 0.12f, seed + 13, 1f, 0f, 3 ) * 3f - 0.9f ) * ( 1f - Mathf.Abs( y - 1.15f ) / 0.45f );
            c *= 1f - 0.08f * Mathf.Max( 0f, smudge );
            // Paper tooth.
            c *= 1f + 0.035f * ( Hash( Mathf.FloorToInt( x * 700f ), Mathf.FloorToInt( y * 700f ), seed ) - 0.5f );
            c.a = 1f;
            return new Px( c, p.H );
        }

        // The same age as Age, minus the baseboard and ceiling grime, with every noise wrapping both ways (it tiles upward).
        static Px AgeTiled( Px p, float x, float y, int seed ) {
            Color c = p.C;
            float low = Fbm( x, y, 0.7f, seed, 1f, UpperH, 3 );
            Color washed = Gray( c ) * new Color( 1.08f, 1.04f, 0.92f );
            c = Color.Lerp( c, washed, 0.22f + 0.15f * low );
            c *= Color.Lerp( Color.white, new Color( 1f, 0.93f, 0.78f ), 0.25f + 0.2f * Fbm( x, y, 0.35f, seed + 5, 1f, UpperH, 2 ) );
            c *= 1f + 0.035f * ( Hash( Mathf.FloorToInt( x * 700f ) % 700, Mathf.FloorToInt( y * 700f ) % 1792, seed ) - 0.5f );
            c.a = 1f;
            return new Px( c, p.H );
        }

        // ---- Shapes ----

        internal static float Disc( Vector2 d, float r, float soft = 0.0015f ) => 1f - Smooth( r - soft, r + soft, d.magnitude );
        internal static float Ellipse( Vector2 d, float rx, float ry, float rot, float soft = 0.0015f ) {
            float c = Mathf.Cos( rot ), s = Mathf.Sin( rot );
            var q = new Vector2( d.x * c + d.y * s, -d.x * s + d.y * c );
            float k = Mathf.Sqrt( q.x * q.x / ( rx * rx ) + q.y * q.y / ( ry * ry ) );
            return 1f - Smooth( 1f - soft / Mathf.Min( rx, ry ), 1f + soft / Mathf.Min( rx, ry ), k );
        }
        static float Flower( Vector2 d, float r, int petals ) {
            float a = Mathf.Atan2( d.y, d.x );
            float rr = r * ( 0.55f + 0.45f * Mathf.Abs( Mathf.Cos( a * petals * 0.5f ) ) );
            return 1f - Smooth( rr - 0.0015f, rr + 0.0015f, d.magnitude );
        }
        static float Star( Vector2 d, float r ) {
            float a = Mathf.Atan2( d.y, d.x ) + Mathf.PI * 0.5f;
            float seg = Mathf.PI * 2f / 5f;
            float t = Mathf.Abs( ( ( a % seg ) + seg ) % seg - seg * 0.5f ) / ( seg * 0.5f );   // 0 at a point, 1 between
            float rr = Mathf.Lerp( r, r * 0.45f, t );
            return 1f - Smooth( rr - 0.0015f, rr + 0.0015f, d.magnitude );
        }
        static float Band( float v, float a, float b, float soft = 0.0012f ) => Smooth( a - soft, a + soft, v ) * ( 1f - Smooth( b - soft, b + soft, v ) );
        static Color Over( Color under, Color over, float a ) => Color.Lerp( under, over, Mathf.Clamp01( a ) );

        // Trim profile: a rounded rail between y0 and y1.
        static Px Rail( float y, float y0, float y1, Color col, float x ) {
            float t = ( y - y0 ) / ( y1 - y0 );
            float h = Mathf.Sin( t * Mathf.PI ) * 0.8f + ( t > 0.3f && t < 0.38f ? -0.4f : 0f );
            Color c = col * ( 0.88f + 0.16f * Mathf.Sin( t * Mathf.PI ) );
            if ( t < 0.06f || t > 0.94f ) { c *= 0.6f; }
            c *= 1f + 0.03f * Fbm( x, y, 0.05f, 7, 1f, 0f, 2 );
            return new Px( c, h );
        }

        static float Grain( float x, float y, float scaleAlong, int seed, float period = 1f ) {
            // Wood grain running along x.
            float warp = Fbm( x * 0.5f, y * 3f, 0.25f, seed, period * 0.5f, 0f, 3 );
            return 0.5f + 0.5f * Mathf.Sin( ( y * 90f + warp * 6f ) * scaleAlong );
        }

        // ---- Walls ----

        // Living room: dark faux-wood paneling to the chair rail, sage floral paper above.
        static Px Living( float x, float y ) {
            if ( y < 0.88f ) {
                float[] grooves = { 0f, 0.2f, 0.3f, 0.5f, 0.7f, 0.8f, 1f };
                float gd = 1f; int board = 0;
                for ( int i = 0; i < grooves.Length; i++ ) { float dg = Mathf.Abs( x - grooves[i] ); if ( dg < gd ) { gd = dg; } if ( x >= grooves[i] ) { board = i; } }
                float bv = Hash( board % 6, 3, 11 );
                Color wood = new Color( 0.40f, 0.25f, 0.14f ) * ( 0.88f + 0.22f * bv );
                // Vertical grain on the panels.
                float warp = Fbm( x, y, 0.3f, 21 + board, 1f, 0f, 3 );
                float g = 0.5f + 0.5f * Mathf.Sin( ( x * 140f + warp * 5f + bv * 20f ) );
                wood *= 0.84f + 0.18f * g;
                wood *= 1f + 0.06f * Fbm( x * 4f, y * 0.2f, 0.05f, 22, 4f, 0f, 2 );
                if ( gd < 0.004f ) { return new Px( new Color( 0.12f, 0.07f, 0.04f ), -1f ); }
                return new Px( wood, 0.1f * g );
            }
            if ( y < 0.96f ) { return Rail( y, 0.88f, 0.96f, new Color( 0.36f, 0.23f, 0.13f ), x ); }
            return LivingFloral( x, y );
        }

        // The sage floral above the rail (rows every 0.16 m from the floor, so the paper over the stairwell lines up with it).
        static Px LivingFloral( float x, float y ) {
            Color bg = new( 0.47f, 0.53f, 0.43f );
            Vector2 d = Cell( x, y, 0.125f, 0.16f, true, out Vector2Int id );
            Color c = bg;
            float h = 0f;
            float leafA = Ellipse( d - new Vector2( -0.016f, -0.02f ), 0.014f, 0.0055f, 0.7f ), leafB = Ellipse( d - new Vector2( 0.016f, -0.02f ), 0.014f, 0.0055f, -0.7f );
            float stem = Band( d.x, -0.0008f, 0.0008f ) * Band( d.y, -0.034f, -0.006f );
            c = Over( c, new Color( 0.33f, 0.42f, 0.30f ), Mathf.Max( Mathf.Max( leafA, leafB ), stem ) );
            float fl = Flower( d, 0.017f, 5 );
            c = Over( c, new Color( 0.84f, 0.79f, 0.66f ), fl );
            c = Over( c, new Color( 0.66f, 0.38f, 0.38f ), Disc( d, 0.005f ) );
            h += fl * 0.4f + Mathf.Max( leafA, leafB ) * 0.3f;
            // Tiny dots between.
            Vector2 d2 = Cell( x + 0.0625f, y + 0.08f, 0.125f, 0.16f, true, out _ );
            c = Over( c, new Color( 0.62f, 0.6f, 0.5f ), Disc( d2, 0.0025f ) );
            return new Px( c, h );
        }

        // Kitchen: cream with a faint blue gingham, little red apples, a vine border up near the ceiling.
        static Px Kitchen( float x, float y ) {
            if ( y > 2.17f && y < 2.37f ) {
                Color b = new( 0.24f, 0.34f, 0.27f );
                if ( y < 2.18f || y > 2.36f ) { return new Px( new Color( 0.7f, 0.62f, 0.4f ), 0.4f ); }
                float vy = 2.27f + 0.045f * Mathf.Sin( x * Mathf.PI * 2f * 4f );
                float vine = 1f - Smooth( 0.002f, 0.0045f, Mathf.Abs( y - vy ) );
                b = Over( b, new Color( 0.78f, 0.74f, 0.58f ), vine );
                Vector2 dl = Cell( x, y - 2.27f, 0.0625f, 1f, false, out Vector2Int lid );
                float side = ( lid.x & 1 ) == 0 ? 1f : -1f;
                float leaf = Ellipse( dl - new Vector2( 0f, side * 0.035f ), 0.012f, 0.005f, side * 0.5f );
                b = Over( b, new Color( 0.55f, 0.66f, 0.42f ), leaf );
                float berry = Disc( Cell( x + 0.03125f, y - 2.27f + 0.02f * side, 0.125f, 1f, false, out _ ), 0.008f );
                b = Over( b, new Color( 0.68f, 0.18f, 0.16f ), berry );
                return new Px( b, vine * 0.4f + leaf * 0.3f );
            }
            Color c = new( 0.85f, 0.79f, 0.63f );
            float gx = Band( Frac( x / 0.04f ), 0.0f, 0.3f, 0.02f ), gy = Band( Frac( y / 0.04f ), 0.0f, 0.3f, 0.02f );
            c = Over( c, new Color( 0.55f, 0.64f, 0.75f ), 0.16f * gx + 0.16f * gy );
            Vector2 d = Cell( x, y, 0.125f, 0.13f, true, out _ );
            float apple = Disc( d - new Vector2( 0f, -0.002f ), 0.009f );
            c = Over( c, new Color( 0.7f, 0.2f, 0.17f ), apple );
            c = Over( c, new Color( 0.32f, 0.48f, 0.26f ), Ellipse( d - new Vector2( 0.005f, 0.011f ), 0.005f, 0.0022f, 0.6f ) );
            return new Px( c, apple * 0.3f );
        }

        // Dining: cream beadboard to the rail, wine stripes above with gold pinstripes.
        static Px Dining( float x, float y ) {
            if ( y < 0.84f ) {
                float t = Frac( x / 0.0625f );
                float h = Mathf.Sin( t * Mathf.PI ) * 0.6f;
                Color c = new Color( 0.78f, 0.74f, 0.63f ) * ( 0.9f + 0.1f * Mathf.Sin( t * Mathf.PI ) );
                if ( t < 0.05f || t > 0.95f ) { c *= 0.55f; h = -1f; }
                c *= 1f + 0.03f * Fbm( x, y, 0.1f, 31, 1f, 0f, 2 );
                return new Px( c, h );
            }
            if ( y < 0.92f ) { return Rail( y, 0.84f, 0.92f, new Color( 0.33f, 0.21f, 0.12f ), x ); }
            float s = Frac( x / ( 1f / 6f ) ) / 6f;   // 0..1/6 m
            Color col;
            float hh = 0f;
            if ( s < 0.09f ) {
                col = new Color( 0.42f, 0.14f, 0.17f );
                // Tone-on-tone dots in the wide stripe.
                Vector2 d = Cell( s - 0.045f + 0.045f, y, 0.09f, 0.06f, false, out _ );
                float dot = Disc( d, 0.008f );
                col = Over( col, new Color( 0.48f, 0.18f, 0.2f ), dot ); hh = dot * 0.3f;
            } else if ( Mathf.Abs( s - 0.095f ) < 0.0022f || Mathf.Abs( s - 0.162f ) < 0.0022f ) {
                col = new Color( 0.68f, 0.55f, 0.3f ); hh = 0.3f;
            } else { col = new Color( 0.5f, 0.21f, 0.22f ); }
            return new Px( col, hh );
        }

        // (Was the hall's: mustard damask, tone on tone. The halls now take the living room's paper.)
        static Px Hall( float x, float y ) {
            Color bg = new( 0.6f, 0.48f, 0.26f ), fg = new( 0.69f, 0.57f, 0.34f );
            Vector2 d = Cell( x, y, 0.25f, 0.36f, true, out Vector2Int id );
            float dx = Mathf.Abs( d.x ), dy = d.y;
            float env = ( dx / 0.105f ) * ( dx / 0.105f ) + ( dy / 0.16f ) * ( dy / 0.16f );
            float m = 0f;
            if ( env < 1f ) {
                float n = TexGen.Noise( dx * 55f, dy * 40f + 3f, 77 ) * 0.7f + TexGen.Noise( dx * 110f, dy * 80f, 78 ) * 0.3f;
                float shape = n + 0.35f * ( 1f - env ) - 0.12f;
                m = Smooth( -0.02f, 0.02f, shape );
                // A spine and a crown keep it reading as one ornament.
                m = Mathf.Max( m, Band( dx, -1f, 0.004f ) * Band( dy, -0.14f, 0.13f ) );
                m = Mathf.Max( m, Ellipse( new Vector2( dx, dy - 0.135f ), 0.02f, 0.03f, 0f ) );
            }
            // Small fleur between ornaments.
            Vector2 d2 = Cell( x + 0.125f, y + 0.18f, 0.25f, 0.36f, true, out _ );
            m = Mathf.Max( m, Ellipse( new Vector2( Mathf.Abs( d2.x ), d2.y ), 0.006f, 0.018f, 0f ) );
            m = Mathf.Max( m, Ellipse( new Vector2( Mathf.Abs( d2.x ) - 0.01f, d2.y + 0.008f ), 0.009f, 0.004f, 0.6f ) );
            return new Px( Over( bg, fg, m ), m * 0.5f );
        }

        // Parents' room: dusty blue with paired cream pinstripes and tiny rosebuds.
        static Px Parents( float x, float y ) {
            Color c = new( 0.45f, 0.51f, 0.6f );
            float s = Frac( x / 0.1f ) * 0.1f;
            float stripe = Mathf.Max( Band( s, 0.0f, 0.0025f, 0.0005f ), Band( s, 0.007f, 0.0095f, 0.0005f ) );
            c = Over( c, new Color( 0.8f, 0.77f, 0.66f ), stripe * 0.8f );
            Vector2 d = Cell( x + 0.05f, y, 0.1f, 0.12f, true, out _ );
            float bud = Ellipse( d, 0.0055f, 0.008f, 0f );
            c = Over( c, new Color( 0.36f, 0.48f, 0.36f ), Ellipse( d - new Vector2( -0.006f, -0.008f ), 0.006f, 0.0025f, -0.6f ) );
            c = Over( c, new Color( 0.36f, 0.48f, 0.36f ), Ellipse( d - new Vector2( 0.006f, -0.008f ), 0.006f, 0.0025f, 0.6f ) );
            c = Over( c, new Color( 0.74f, 0.47f, 0.5f ), bud );
            return new Px( c, stripe * 0.3f + bud * 0.3f );
        }

        // Your room: butter yellow with faded stars and moons, a balloon border at chair-rail height.
        static Px Yours( float x, float y ) {
            if ( y > 1.0f && y < 1.19f ) {
                if ( y < 1.012f || y > 1.178f ) { return new Px( new Color( 0.86f, 0.84f, 0.78f ), 0.4f ); }
                Color b = new( 0.56f, 0.68f, 0.78f );
                Vector2 d = Cell( x, y - 1.11f, 0.125f, 1f, false, out Vector2Int id );
                Color[] bal = { new( 0.78f, 0.25f, 0.22f ), new( 0.92f, 0.78f, 0.3f ), new( 0.35f, 0.62f, 0.38f ), new( 0.62f, 0.38f, 0.66f ) };
                float ball = Ellipse( d - new Vector2( 0f, 0.02f ), 0.026f, 0.032f, 0f );
                float str = Band( d.x + 0.004f * Mathf.Sin( d.y * 200f ), -0.0008f, 0.0008f ) * Band( d.y, -0.06f, -0.012f );
                b = Over( b, new Color( 0.92f, 0.9f, 0.85f ), str );
                b = Over( b, bal[( ( id.x % 4 ) + 4 ) % 4], ball );
                b = Over( b, new Color( 1f, 1f, 1f ), Ellipse( d - new Vector2( -0.009f, 0.032f ), 0.005f, 0.008f, 0.4f ) * 0.5f );
                Vector2 dc = Cell( x + 0.0625f, y - 1.14f, 0.125f, 1f, false, out _ );
                float cloud = Mathf.Max( Ellipse( dc, 0.022f, 0.01f, 0f ), Mathf.Max( Disc( dc - new Vector2( -0.008f, 0.007f ), 0.009f ), Disc( dc - new Vector2( 0.007f, 0.006f ), 0.011f ) ) );
                b = Over( b, new Color( 0.9f, 0.92f, 0.92f ), cloud );
                return new Px( b, ball * 0.4f );
            }
            Color c = new( 0.82f, 0.75f, 0.5f );
            Vector2 dd = Cell( x, y, 0.16667f, 0.15f, true, out Vector2Int cid );
            float jx = ( Hash( cid.x, cid.y, 5 ) - 0.5f ) * 0.03f, jy = ( Hash( cid.x, cid.y, 6 ) - 0.5f ) * 0.03f;
            dd -= new Vector2( jx, jy );
            if ( ( ( cid.x + cid.y ) & 1 ) == 0 ) {
                float st = Star( dd, 0.016f );
                c = Over( c, new Color( 0.55f, 0.64f, 0.76f ), st );
                return new Px( c, st * 0.3f );
            }
            float moon = Disc( dd, 0.013f ) * ( 1f - Disc( dd - new Vector2( 0.006f, 0.004f ), 0.011f ) );
            c = Over( c, new Color( 0.9f, 0.88f, 0.75f ), moon );
            return new Px( c, moon * 0.3f );
        }

        // Your brother's room: navy and red tartan, with a border of sports pennants up near the ceiling.
        static Px Brother( float x, float y ) {
            if ( y > 2.02f && y < 2.24f ) {
                if ( y < 2.03f || y > 2.23f ) { return new Px( new Color( 0.82f, 0.78f, 0.66f ), 0.4f ); }
                Color b = new( 0.13f, 0.16f, 0.27f );
                // A string, and pennants hanging from it pointing right, in team colors.
                float sy = 2.2f - 0.006f * Mathf.Sin( Frac( x / 0.25f ) * Mathf.PI );
                b = Over( b, new Color( 0.8f, 0.78f, 0.7f ), 1f - Smooth( 0.0008f, 0.0022f, Mathf.Abs( y - sy ) ) );
                float cx = Frac( x / 0.25f ) * 0.25f;   // 0..0.25 across one pennant slot
                int id = Mathf.FloorToInt( x / 0.25f ) & 3;
                Color[] team = { new( 0.72f, 0.16f, 0.14f ), new( 0.86f, 0.7f, 0.2f ), new( 0.2f, 0.45f, 0.3f ), new( 0.85f, 0.83f, 0.78f ) };
                Color[] trim = { new( 0.86f, 0.83f, 0.76f ), new( 0.15f, 0.2f, 0.4f ), new( 0.86f, 0.83f, 0.76f ), new( 0.62f, 0.14f, 0.13f ) };
                float px = cx - 0.03f, top = sy - 0.004f, half = 0.042f;
                float t = px / 0.19f;   // 0 at the wide end, 1 at the point
                float mid = top - half;
                float inside = ( t > 0f && t < 1f ) ? 1f - Smooth( half * ( 1f - t ) - 0.0015f, half * ( 1f - t ) + 0.0015f, Mathf.Abs( y - mid ) ) : 0f;
                float stripe = t > 0f && t < 0.12f ? 1f : 0f;
                b = Over( b, Color.Lerp( team[id], trim[id], stripe ), inside );
                // A ball between pennants.
                float ball = Disc( new Vector2( cx - 0.235f, y - 2.105f ), 0.012f );
                b = Over( b, new Color( 0.88f, 0.86f, 0.8f ), ball );
                return new Px( b, inside * 0.4f + ball * 0.5f );
            }
            // Tartan: navy ground, wide red bands both ways (darker where they cross), thin green and gold lines.
            float u = Frac( x / 0.2f ) * 0.2f, v = Frac( y / 0.2f ) * 0.2f;
            Color c = new( 0.14f, 0.18f, 0.32f );
            float rx = Band( u, 0.06f, 0.1f, 0.001f ), ry = Band( v, 0.06f, 0.1f, 0.001f );
            Color red = new( 0.55f, 0.13f, 0.13f );
            c = Over( c, red, 0.75f * rx );
            c = Over( c, red, 0.75f * ry );
            c *= 1f - 0.18f * rx * ry;
            float gx = Band( u, 0.145f, 0.152f, 0.0006f ), gy = Band( v, 0.145f, 0.152f, 0.0006f );
            c = Over( c, new Color( 0.2f, 0.4f, 0.28f ), 0.7f * Mathf.Max( gx, gy ) );
            float yx = Band( u, 0.0f, 0.004f, 0.0006f ), yy = Band( v, 0.0f, 0.004f, 0.0006f );
            c = Over( c, new Color( 0.82f, 0.66f, 0.25f ), 0.6f * Mathf.Max( yx, yy ) );
            c *= Weave( x, y );
            return new Px( c, 0.15f * ( rx + ry ) );
        }

        // Your closet: the paper the people before you put up (nobody papered over it). Harvest gold with big
        // avocado and brown flowers, gone dingy and blotched.
        static Px Closet( float x, float y ) {
            Color c = new( 0.66f, 0.55f, 0.27f );
            Vector2 d = Cell( x, y, 0.25f, 0.3f, true, out Vector2Int id );
            float big = Disc( d, 0.085f, 0.004f );
            float ring = Disc( d, 0.062f, 0.004f );
            float eye = Disc( d, 0.026f, 0.003f );
            c = Over( c, new Color( 0.42f, 0.42f, 0.18f ), big );
            c = Over( c, new Color( 0.5f, 0.31f, 0.15f ), ring );
            c = Over( c, new Color( 0.78f, 0.62f, 0.3f ), eye );
            // Petals: four lobes round each flower.
            float a = Mathf.Atan2( d.y, d.x ), r = d.magnitude;
            float petal = ( r > 0.085f && r < 0.115f + 0.02f * Mathf.Cos( a * 4f ) ) ? Mathf.Clamp01( Mathf.Cos( a * 4f ) * 3f ) : 0f;
            c = Over( c, new Color( 0.56f, 0.38f, 0.17f ), petal );
            // Small circles between.
            Vector2 d2 = Cell( x + 0.125f, y + 0.15f, 0.25f, 0.3f, true, out _ );
            c = Over( c, new Color( 0.46f, 0.43f, 0.2f ), Disc( d2, 0.022f ) * ( 1f - Disc( d2, 0.012f ) ) );
            // Old blotches (damp, hands, years in the dark).
            float blot = Mathf.Clamp01( Fbm( x, y, 0.22f, 71, 1f, 0f, 4 ) * 2.4f - 0.35f );
            c = Color.Lerp( c, c * new Color( 0.78f, 0.7f, 0.55f ), blot * 0.6f );
            return new Px( c, ( big + petal ) * 0.35f );
        }

        // Bathroom: pink square tile to 1.2 m with a maroon bullnose, painted above.
        static Px Bath( float x, float y ) {
            if ( y < 1.2f ) {
                float tx = Frac( x / 0.1f ), ty = Frac( y / 0.1f );
                int ix = Mathf.FloorToInt( x / 0.1f ), iy = Mathf.FloorToInt( y / 0.1f );
                float g = Mathf.Min( Mathf.Min( tx, 1f - tx ), Mathf.Min( ty, 1f - ty ) ) * 0.1f;
                if ( g < 0.0018f ) {
                    // Grout: dirtier near the floor.
                    Color grout = Color.Lerp( new Color( 0.38f, 0.4f, 0.36f ), new Color( 0.62f, 0.6f, 0.56f ), Smooth( 0.05f, 0.6f, y ) );
                    return new Px( grout, -1f );
                }
                Color t = new Color( 0.82f, 0.58f, 0.58f ) * ( 0.94f + 0.08f * Hash( ix % 10, iy, 3 ) );
                float bevel = Smooth( 0f, 0.012f, g );
                t *= 0.92f + 0.12f * bevel;
                float gloss = Mathf.Pow( Mathf.Clamp01( 1f - Vector2.Distance( new Vector2( tx, ty ), new Vector2( 0.3f, 0.7f ) ) * 2.2f ), 3f );
                t = Over( t, Color.white, gloss * 0.12f );
                return new Px( t, bevel );
            }
            if ( y < 1.26f ) { return Rail( y, 1.2f, 1.26f, new Color( 0.48f, 0.2f, 0.24f ), x ); }
            Color c = new Color( 0.8f, 0.72f, 0.68f );
            // Mildew blooming near the ceiling.
            float mil = Mathf.Clamp01( Fbm( x, y, 0.05f, 41, 1f, 0f, 4 ) * 2.5f - 0.55f ) * Smooth( 2.15f, 2.58f, y ) * 0.6f;
            c = Over( c, new Color( 0.32f, 0.34f, 0.28f ), mil * 0.55f );
            return new Px( c * ( 1f + 0.03f * Fbm( x, y, 0.02f, 42, 1f, 0f, 2 ) ), 0f );
        }

        // Study: Dad's den paper. Hunter green with a thin gold trellis, a chair rail, and a border of mallards
        // flying over the reeds at chair-rail height (stripes below).
        static Px Study( float x, float y ) {
            Color green = new( 0.11f, 0.23f, 0.16f ), gold = new( 0.72f, 0.6f, 0.32f ), cream = new( 0.86f, 0.81f, 0.66f );
            if ( y < 0.84f ) {
                // Below the rail: a darker green with gold hairlines every 5 cm.
                float u = Frac( x / 0.05f ) * 0.05f;
                Color c = green * ( Band( u, 0f, 0.025f, 0.0005f ) > 0.5f ? 0.82f : 0.92f );
                c = Over( c, gold, 0.75f * Band( u, 0.0245f, 0.0258f, 0.0004f ) );
                return new Px( c, 0.05f );
            }
            if ( y < 0.88f ) { return Rail( y, 0.84f, 0.88f, new Color( 0.3f, 0.19f, 0.1f ), x ); }
            if ( y < 1.14f ) { return Ducks( x, y ); }
            if ( y < 1.15f ) { return new Px( gold * 0.9f, 0.2f ); }
            // Trellis: two sets of diagonal lines 12.5 cm apart (so it tiles across a 1 m strip), dots where they cross.
            float a = Frac( ( x + y ) / 0.125f ) * 0.125f, b = Frac( ( x - y ) / 0.125f ) * 0.125f;
            float da = Mathf.Min( a, 0.125f - a ) * 0.7071f, db = Mathf.Min( b, 0.125f - b ) * 0.7071f;
            float line = Mathf.Max( 1f - Smooth( 0.0007f, 0.0017f, da ), 1f - Smooth( 0.0007f, 0.0017f, db ) );
            float dot = 1f - Smooth( 0.003f, 0.0045f, Mathf.Sqrt( da * da + db * db ) );
            Color t = green * ( 1f + 0.05f * Fbm( x, y, 0.03f, 81, 1f, 0f, 2 ) );
            t = Over( t, gold, 0.7f * Mathf.Max( line, dot ) );
            return new Px( t, 0.35f * Mathf.Max( line, dot ) );
        }

        // The border: cream, green rules, cattails, and mallards flying right, wings up and down in turn.
        static Px Ducks( float x, float y ) {
            Color cream = new( 0.86f, 0.8f, 0.64f ), green = new( 0.11f, 0.23f, 0.16f );
            if ( y < 0.895f || y > 1.125f ) { return new Px( green, 0.1f ); }
            Color c = cream * ( 1f + 0.04f * Fbm( x, y, 0.02f, 82, 1f, 0f, 2 ) );
            float h = 0f;
            // Reeds and cattails along the bottom.
            for ( int k = 0; k < 9; k++ ) {
                float rx = ( k + 0.3f * Hash( k, 1, 83 ) ) / 9f, top = 0.93f + 0.06f * Hash( k, 2, 83 );
                float lean = ( Hash( k, 3, 83 ) - 0.5f ) * 0.08f;
                float sx = rx + lean * ( y - 0.895f );
                float stalk = ( y < top ? 1f : 0f ) * ( 1f - Smooth( 0.0006f, 0.0014f, Mathf.Abs( x - sx ) ) );
                c = Over( c, new Color( 0.38f, 0.42f, 0.24f ), stalk );
                if ( Hash( k, 4, 83 ) > 0.4f ) {
                    float cat = Ellipse( new Vector2( x - sx - lean * ( top - y ), y - top - 0.008f ), 0.0035f, 0.011f, 0f );
                    c = Over( c, new Color( 0.36f, 0.22f, 0.12f ), cat );
                    h += cat * 0.3f;
                }
            }
            // Three ducks to a meter.
            float cx = ( Mathf.Floor( x * 3f ) + 0.5f ) / 3f;
            int which = Mathf.FloorToInt( x * 3f ) & 1;
            float cy = which == 0 ? 1.03f : 1.0f;
            Vector2 d = new( x - cx, y - cy );
            Color body = new( 0.56f, 0.5f, 0.42f ), breast = new( 0.45f, 0.24f, 0.14f ), head = new( 0.1f, 0.36f, 0.22f );
            float bodyA = Ellipse( d, 0.046f, 0.016f, 0.08f );
            c = Over( c, d.x > 0.018f ? breast : body, bodyA );
            float tail = Ellipse( d - new Vector2( -0.05f, 0.002f ), 0.012f, 0.005f, 0.2f );
            c = Over( c, new Color( 0.22f, 0.2f, 0.18f ), tail );
            float neck = Ellipse( d - new Vector2( 0.048f, 0.008f ), 0.012f, 0.007f, 0.4f );
            c = Over( c, head, neck );
            float ring = Band( d.x, 0.039f, 0.042f, 0.0005f ) * Ellipse( d - new Vector2( 0.04f, 0.006f ), 0.006f, 0.008f, 0f );
            c = Over( c, new Color( 0.92f, 0.9f, 0.84f ), ring );
            float hd = Disc( d - new Vector2( 0.062f, 0.014f ), 0.011f );
            c = Over( c, head, hd );
            float bill = Ellipse( d - new Vector2( 0.077f, 0.011f ), 0.01f, 0.0035f, -0.15f );
            c = Over( c, new Color( 0.86f, 0.7f, 0.22f ), bill );
            c = Over( c, new Color( 0.05f, 0.05f, 0.05f ), Disc( d - new Vector2( 0.065f, 0.017f ), 0.0018f ) );
            // The wing: raised on one duck, down on the next, with the blue patch.
            float up = which == 0 ? 1f : -1f;
            Vector2 wc = new( -0.004f, 0.026f * up );
            float wing = Ellipse( d - wc, 0.038f, 0.011f, 0.75f * up );
            c = Over( c, new Color( 0.5f, 0.45f, 0.37f ), wing );
            float tips = Ellipse( d - wc - new Vector2( -0.016f, 0.017f * up ), 0.012f, 0.006f, 0.75f * up );
            c = Over( c, new Color( 0.3f, 0.27f, 0.23f ), tips * wing );
            float spec = Ellipse( d - new Vector2( 0.004f, 0.012f * up ), 0.009f, 0.0035f, 0.75f * up );
            c = Over( c, new Color( 0.24f, 0.3f, 0.62f ), spec * wing );
            h += ( bodyA + wing + hd ) * 0.3f;
            // Thin rules top and bottom.
            c = Over( c, new Color( 0.72f, 0.6f, 0.32f ), Band( y, 0.898f, 0.9f, 0.0004f ) + Band( y, 1.12f, 1.122f, 0.0004f ) );
            return new Px( c, h );
        }

        // Plain paint (tinted per room): roller stipple, scuffs.
        static Px PaintWall( float x, float y ) {
            Color c = new Color( 0.86f, 0.84f, 0.79f ) * ( 1f + 0.04f * Fbm( x, y, 0.015f, 51, 1f, 0f, 3 ) );
            float scuff = Mathf.Clamp01( Fbm( x * 0.4f, y * 3f, 0.05f, 52, 0.4f, 0f, 3 ) * 4f - 1.2f ) * Band( y, 0.12f, 0.6f, 0.05f );
            c *= 1f - 0.18f * scuff;
            return new Px( c, 0.3f * Fbm( x, y, 0.006f, 53, 1f, 0f, 2 ) );
        }

        // ---- Floors and counters ----

        static Px Lino( float x, float y ) {
            int ix = Mathf.FloorToInt( x / 0.3f ), iy = Mathf.FloorToInt( y / 0.3f );
            bool dark = ( ( ix + iy ) & 1 ) == 1;
            Color c = dark ? new Color( 0.52f, 0.3f, 0.22f ) : new Color( 0.82f, 0.77f, 0.64f );
            float fx = Frac( x / 0.3f ), fy = Frac( y / 0.3f );
            float edge = Mathf.Min( Mathf.Min( fx, 1f - fx ), Mathf.Min( fy, 1f - fy ) ) * 0.3f;
            c *= 1f + 0.05f * Fbm( x, y, 0.03f, 61, 0.6f, 0.6f, 3 );
            // Worn paths, lighter and duller.
            float wear = Mathf.Clamp01( Fbm( x, y, 0.3f, 62, 0.6f, 0.6f, 3 ) * 2f + 0.2f );
            c = Color.Lerp( c, Gray( c ) * 1.1f, wear * 0.25f );
            // Flecks.
            float fl = Hash( Mathf.FloorToInt( x * 400f ), Mathf.FloorToInt( y * 400f ), 63 );
            if ( fl > 0.985f ) { c *= dark ? 1.25f : 0.7f; }
            if ( edge < 0.0012f ) { c *= 0.75f; return new Px( c, -0.6f ); }
            return new Px( c, 0f );
        }

        static Px Vinyl( float x, float y ) {
            Color c = new Color( 0.66f, 0.63f, 0.56f ) * ( 1f + 0.06f * Fbm( x, y, 0.08f, 71, 1f, 1f, 3 ) );
            float f = Hash( Mathf.FloorToInt( x * 220f ), Mathf.FloorToInt( y * 220f ), 72 );
            if ( f > 0.96f ) { c = Color.Lerp( c, new Color( 0.35f, 0.33f, 0.3f ), 0.6f ); }
            else if ( f < 0.03f ) { c = Color.Lerp( c, new Color( 0.82f, 0.8f, 0.74f ), 0.6f ); }
            return new Px( c, 0f );
        }

        static Px BathFloor( float x, float y ) {
            float tx = Frac( x / 0.05f ), ty = Frac( y / 0.05f );
            int ix = Mathf.FloorToInt( x / 0.05f ), iy = Mathf.FloorToInt( y / 0.05f );
            float g = Mathf.Min( Mathf.Min( tx, 1f - tx ), Mathf.Min( ty, 1f - ty ) ) * 0.05f;
            if ( g < 0.0015f ) { return new Px( new Color( 0.42f, 0.42f, 0.38f ) * ( 1f + 0.1f * Fbm( x, y, 0.1f, 81, 0.5f, 0.5f, 2 ) ), -1f ); }
            float h = Hash( ( ix % 10 + 10 ) % 10, ( iy % 10 + 10 ) % 10, 82 );
            Color c = h > 0.86f ? new Color( 0.58f, 0.72f, 0.66f ) : new Color( 0.84f, 0.83f, 0.78f );
            c *= 0.95f + 0.06f * Hash( ix % 10, iy % 10, 83 );
            return new Px( c, Smooth( 0f, 0.005f, g ) );
        }

        static Px Laminate( float x, float y ) {
            Color c = new Color( 0.74f, 0.7f, 0.62f ) * ( 1f + 0.04f * Fbm( x, y, 0.05f, 91, 0.5f, 0.5f, 3 ) );
            float f = Hash( Mathf.FloorToInt( x * 300f ), Mathf.FloorToInt( y * 300f ), 92 );
            if ( f > 0.93f ) { c *= 0.72f; } else if ( f < 0.05f ) { c = Color.Lerp( c, new Color( 0.55f, 0.42f, 0.3f ), 0.4f ); }
            return new Px( c, 0f );
        }

        static Px WoodGrain( float x, float y ) {
            // Fine, straight-ish grain running along x, with the odd long cathedral sweep; boards of slightly different tone.
            float warp = Fbm( x, y, 0.5f, 101, 1f, 1f, 3 );
            float lines = 0.5f + 0.5f * Mathf.Sin( ( y * 260f + warp * 14f ) );
            float pores = Fbm( x * 0.25f, y * 8f, 0.01f, 102, 0.25f, 8f, 3 );
            float board = Hash( Mathf.FloorToInt( y / 0.125f ) & 7, 1, 103 );
            Color c = new Color( 0.78f, 0.64f, 0.48f ) * ( 0.9f + 0.06f * lines + 0.06f * pores + 0.08f * ( board - 0.5f ) );
            return new Px( c, lines * 0.15f + pores * 0.2f );
        }

        // ---- Fabrics ----

        static float Weave( float x, float y ) {
            int ix = Mathf.FloorToInt( x * 1000f ), iy = Mathf.FloorToInt( y * 1000f );
            return ( ( ( ix + iy ) / 2 ) & 1 ) == 0 ? 1f : 0.9f;   // twill
        }

        static Px Plaid( float x, float y ) {
            Color c = new( 0.2f, 0.3f, 0.24f );
            float px = Frac( x / 0.2f ), py = Frac( y / 0.2f );
            float wide = Mathf.Max( Band( px, 0.35f, 0.65f, 0.01f ), Band( py, 0.35f, 0.65f, 0.01f ) );
            float both = Band( px, 0.35f, 0.65f, 0.01f ) * Band( py, 0.35f, 0.65f, 0.01f );
            c = Over( c, new Color( 0.42f, 0.14f, 0.15f ), wide * 0.7f + both * 0.3f );
            float navy = Mathf.Max( Band( px, 0.08f, 0.14f, 0.01f ), Band( py, 0.08f, 0.14f, 0.01f ) );
            c = Over( c, new Color( 0.13f, 0.15f, 0.25f ), navy * 0.7f );
            float cream = Mathf.Max( Band( px, 0.495f, 0.505f, 0.003f ), Band( py, 0.495f, 0.505f, 0.003f ) );
            c = Over( c, new Color( 0.75f, 0.68f, 0.48f ), cream * 0.8f );
            float w = Weave( x, y );
            // Worn on the seats and arms: lighter, pilled.
            c = Color.Lerp( c, Gray( c ) * 1.2f, 0.15f + 0.15f * Fbm( x, y, 0.1f, 111, 0.4f, 0.4f, 3 ) );
            return new Px( c * w, w );
        }

        static Px FloralFabric( float x, float y ) {
            Color c = new( 0.56f, 0.44f, 0.46f );
            Vector2 d = Cell( x, y, 0.2f, 0.2f, true, out Vector2Int id );
            float rose = Flower( d, 0.045f, 6 );
            float inner = Flower( d * 1.8f, 0.045f, 5 );
            c = Over( c, new Color( 0.38f, 0.45f, 0.34f ), Mathf.Max( Ellipse( d - new Vector2( -0.05f, -0.04f ), 0.035f, 0.013f, 0.6f ), Ellipse( d - new Vector2( 0.05f, -0.035f ), 0.03f, 0.012f, -0.5f ) ) );
            c = Over( c, new Color( 0.76f, 0.56f, 0.52f ), rose );
            c = Over( c, new Color( 0.62f, 0.34f, 0.36f ), inner );
            float w = Weave( x, y );
            return new Px( c * w, w + rose * 0.3f );
        }

        static Px Drape( float x, float y ) {
            // Heavy mauve drapes, tone-on-tone damask.
            Px p = Hall( x * 0.8f + 0.03f, y * 0.8f );
            Color c = Color.Lerp( new Color( 0.42f, 0.24f, 0.28f ), new Color( 0.5f, 0.3f, 0.34f ), p.H * 2f );
            return new Px( c * Weave( x, y ), p.H );
        }

        static Px Gingham( float x, float y ) {
            float a = Band( Frac( x / 0.02f ), 0f, 0.5f, 0.01f ), b = Band( Frac( y / 0.02f ), 0f, 0.5f, 0.01f );
            Color c = Color.Lerp( new Color( 0.88f, 0.84f, 0.74f ), new Color( 0.66f, 0.2f, 0.18f ), 0.45f * a + 0.45f * b );
            return new Px( c * Weave( x, y ), 0f );
        }

        static Px StarFabric( float x, float y ) {
            Color c = new( 0.32f, 0.4f, 0.55f );
            Vector2 d = Cell( x, y, 0.125f, 0.125f, true, out Vector2Int id );
            float st = Star( d, 0.022f );
            c = Over( c, new Color( 0.86f, 0.8f, 0.5f ), st );
            return new Px( c * Weave( x, y ), st * 0.3f );
        }

        // Your patchwork quilt: squares from old clothes, a stitched grid.
        static Px Quilt( float x, float y ) {
            int ix = Mathf.FloorToInt( x / 0.17f ), iy = Mathf.FloorToInt( y / 0.17f );
            float fx = Frac( x / 0.17f ), fy = Frac( y / 0.17f );
            Color[] pal = { new( 0.62f, 0.3f, 0.26f ), new( 0.3f, 0.42f, 0.58f ), new( 0.78f, 0.7f, 0.46f ), new( 0.36f, 0.5f, 0.36f ), new( 0.7f, 0.66f, 0.6f ), new( 0.52f, 0.36f, 0.5f ) };
            int k = Mathf.FloorToInt( Hash( ( ix % 4 + 4 ) % 4, ( iy % 4 + 4 ) % 4, 121 ) * pal.Length ) % pal.Length;
            Color c = pal[k];
            int pat = ( ix + iy * 3 ) % 3;
            if ( pat == 0 ) { c = Over( c, Color.white, 0.18f * Band( Frac( x / 0.03f ), 0f, 0.5f, 0.02f ) ); }
            else if ( pat == 1 ) { c = Over( c, Color.white, 0.2f * Disc( new Vector2( Frac( x / 0.03f ) - 0.5f, Frac( y / 0.03f ) - 0.5f ) * 0.03f, 0.005f ) ); }
            float e = Mathf.Min( Mathf.Min( fx, 1f - fx ), Mathf.Min( fy, 1f - fy ) ) * 0.17f;
            float h = Smooth( 0f, 0.025f, e );   // puffy patches
            if ( e < 0.003f ) { bool stitch = Frac( ( fx + fy ) * 0.17f / 0.008f ) < 0.5f; c = stitch ? new Color( 0.85f, 0.82f, 0.74f ) : c * 0.6f; }
            return new Px( c * Weave( x, y ) * ( 0.85f + 0.15f * h ), h );
        }

        // ---- Rugs ----

        static Px Oriental( float x, float y, float w, float h ) {
            float ex = Mathf.Min( x, w - x ), ey = Mathf.Min( y, h - y ), e = Mathf.Min( ex, ey );
            Color red = new( 0.48f, 0.16f, 0.14f ), navy = new( 0.14f, 0.17f, 0.28f ), cream = new( 0.78f, 0.7f, 0.55f ), gold = new( 0.66f, 0.5f, 0.26f );
            Color c;
            if ( e < 0.03f ) { c = navy; }
            else if ( e < 0.04f ) { c = cream; }
            else if ( e < 0.16f ) {
                // Border band of little diamonds.
                float along = ex < ey ? y : x;
                float t = Frac( along / 0.12f ), u = ( e - 0.04f ) / 0.12f;
                float dia = Mathf.Abs( t - 0.5f ) * 2f + Mathf.Abs( u - 0.5f ) * 2f;
                c = dia < 0.7f ? ( dia < 0.35f ? gold : cream ) : navy;
            } else if ( e < 0.17f ) { c = cream; }
            else {
                // Field with a central medallion.
                Vector2 d = new( ( x - w * 0.5f ) / ( w * 0.5f - 0.17f ), ( y - h * 0.5f ) / ( h * 0.5f - 0.17f ) );
                float md = Mathf.Abs( d.x ) + Mathf.Abs( d.y );
                c = red;
                if ( md < 0.55f ) { c = md < 0.35f ? ( md < 0.15f ? gold : navy ) : cream; }
                else if ( md < 0.6f ) { c = navy; }
                else {
                    Vector2 fd = Cell( x, y, 0.15f, 0.15f, true, out _ );
                    c = Over( c, navy, Flower( fd, 0.035f, 4 ) );
                    c = Over( c, gold, Disc( fd, 0.008f ) );
                }
                // Corner spandrels.
                if ( Mathf.Abs( d.x ) > 0.75f && Mathf.Abs( d.y ) > 0.75f ) { c = Color.Lerp( c, navy, 0.7f ); }
            }
            float pile = 0.9f + 0.1f * Hash( Mathf.FloorToInt( x * 300f ), Mathf.FloorToInt( y * 300f ), 131 );
            c *= pile;
            // Worn bald down the walking path, and faded.
            float wear = Mathf.Clamp01( Fbm( x, y, 0.25f, 132, 0f, 0f, 3 ) + 0.1f ) * 0.35f;
            c = Color.Lerp( c, Gray( c ) * 1.15f, 0.25f + wear );
            return new Px( c, pile );
        }

        static Px Braided( float x, float y, float w, float h ) {
            // Concentric braided bands around a rounded rectangle.
            float rx = w * 0.5f, ry = h * 0.5f, r = 0.9f;
            Vector2 p = new( Mathf.Abs( x - rx ), Mathf.Abs( y - ry ) );
            Vector2 q = new( Mathf.Max( p.x - ( rx - r ), 0f ), Mathf.Max( p.y - ( ry - r ), 0f ) );
            float dist = r - q.magnitude;   // distance in from the edge, roughly
            if ( p.x < rx - r ) { dist = Mathf.Min( dist, ry - p.y ); }
            if ( p.y < ry - r ) { dist = Mathf.Min( dist, rx - p.x ); }
            dist = Mathf.Min( dist, Mathf.Min( rx - p.x, ry - p.y ) );
            float band = dist / 0.035f;
            int bi = Mathf.FloorToInt( band );
            float bt = Frac( band );
            Color[] pal = { new( 0.42f, 0.3f, 0.2f ), new( 0.3f, 0.36f, 0.28f ), new( 0.52f, 0.28f, 0.2f ), new( 0.62f, 0.56f, 0.44f ), new( 0.28f, 0.3f, 0.36f ) };
            Color c = pal[( ( bi % 5 ) + 5 ) % 5];
            // The braid: diagonal lumps along each band.
            float along = Mathf.Atan2( y - ry, x - rx ) * 6f + ( x + y ) * 25f;
            float lump = Mathf.Sin( bt * Mathf.PI ) * ( 0.75f + 0.25f * Mathf.Sin( along + ( bi & 1 ) * 2f ) );
            c *= 0.65f + 0.4f * lump;
            c = Color.Lerp( c, Gray( c ) * 1.1f, 0.25f );
            return new Px( c, lump );
        }

        static Px Runner( float x, float y, float w, float h ) {
            float e = Mathf.Min( y, h - y );
            Color c;
            if ( e < 0.04f ) { c = new Color( 0.22f, 0.12f, 0.1f ); }
            else if ( e < 0.055f ) { c = new Color( 0.7f, 0.6f, 0.42f ); }
            else if ( e < 0.11f ) { float t = Frac( x / 0.09f ); c = Mathf.Abs( t - 0.5f ) < 0.25f - ( e - 0.055f ) * 3f ? new Color( 0.6f, 0.44f, 0.22f ) : new Color( 0.22f, 0.24f, 0.32f ); }
            else {
                c = new Color( 0.42f, 0.16f, 0.14f );
                Vector2 d = new( Frac( x / 0.45f ) * 0.45f - 0.225f, y - h * 0.5f );
                float md = Mathf.Abs( d.x ) / 0.18f + Mathf.Abs( d.y ) / 0.2f;
                if ( md < 1f ) { c = md < 0.55f ? ( md < 0.25f ? new Color( 0.66f, 0.52f, 0.28f ) : new Color( 0.2f, 0.22f, 0.32f ) ) : new Color( 0.62f, 0.52f, 0.38f ); }
            }
            float pile = 0.9f + 0.1f * Hash( Mathf.FloorToInt( x * 250f ), Mathf.FloorToInt( y * 250f ), 141 );
            float worn = Smooth( 0.15f, 0.0f, Mathf.Abs( y - h * 0.5f ) ) * 0.25f;   // the middle, where everyone walks
            c = Color.Lerp( c * pile, Gray( c ) * 1.25f, 0.2f + worn );
            return new Px( c, pile );
        }

        static Px Coir( float x, float y ) {
            float e = Mathf.Min( Mathf.Min( x, 0.8f - x ), Mathf.Min( y, 0.55f - y ) );
            float f = Hash( Mathf.FloorToInt( x * 160f ), Mathf.FloorToInt( y * 160f ), 151 );
            Color c = new Color( 0.5f, 0.36f, 0.2f ) * ( 0.75f + 0.4f * f );
            if ( e < 0.04f ) { c = new Color( 0.18f, 0.13f, 0.1f ) * ( 0.8f + 0.3f * f ); }
            // Mud by the middle.
            c *= 1f - 0.3f * Mathf.Clamp01( 1f - Vector2.Distance( new Vector2( x, y ), new Vector2( 0.4f, 0.24f ) ) * 4f ) * ( 0.6f + 0.4f * Fbm( x, y, 0.05f, 152, 0f, 0f, 3 ) );
            return new Px( c, f );
        }

        // ---- Stains ----

        static Px WaterStain( float x, float y ) {
            Vector2 d = new Vector2( x - 0.5f, y - 0.5f );
            float a = Mathf.Atan2( d.y, d.x );
            float r = d.magnitude + 0.06f * Fbm( Mathf.Cos( a ) * 0.4f + 2f, Mathf.Sin( a ) * 0.4f + 2f, 0.12f, 161, 0f, 0f, 4 ) + 0.03f * Fbm( x, y, 0.06f, 162, 0f, 0f, 3 );
            float alpha = 0f;
            // Concentric tide lines from every time it leaked.
            foreach ( float ring in new[] { 0.42f, 0.36f, 0.31f, 0.22f } ) { alpha = Mathf.Max( alpha, ( 1f - Smooth( 0f, 0.012f, Mathf.Abs( r - ring ) ) ) * ( ring > 0.4f ? 0.75f : 0.5f ) ); }
            alpha = Mathf.Max( alpha, 0.28f * ( 1f - Smooth( 0.0f, 0.42f, r ) ) );
            alpha *= 0.85f + 0.3f * Fbm( x, y, 0.04f, 163, 0f, 0f, 3 );
            alpha *= 1f - Smooth( 0.42f, 0.47f, r );
            Color c = Color.Lerp( new Color( 0.34f, 0.22f, 0.09f ), new Color( 0.2f, 0.12f, 0.05f ), Mathf.Clamp01( alpha ) );
            c.a = Mathf.Clamp01( alpha * 1.25f );
            return new Px( c );
        }

        static Px Streak( float x, float y ) {
            // Drips running down from the top edge (a window sill above).
            float yy = 1.2f - y;
            float cols = 0f;
            for ( int i = 0; i < 5; i++ ) {
                float cx = 0.08f + i * 0.11f + ( Hash( i, 0, 171 ) - 0.5f ) * 0.06f;
                float len = 0.35f + Hash( i, 1, 171 ) * 0.75f;
                float wdt = 0.012f + Hash( i, 2, 171 ) * 0.03f;
                float wob = Mathf.Sin( yy * 9f + i ) * 0.008f;
                float s = ( 1f - Smooth( wdt * 0.6f, wdt, Mathf.Abs( x - cx - wob ) ) ) * ( 1f - Smooth( len * 0.7f, len, yy ) );
                cols = Mathf.Max( cols, s );
            }
            float top = 1f - Smooth( 0f, 0.12f, yy );
            float a = Mathf.Max( cols * 0.55f, top * 0.45f ) * ( 0.8f + 0.3f * Fbm( x, y, 0.05f, 172, 0f, 0f, 3 ) );
            return new Px( new Color( 0.24f, 0.18f, 0.08f, Mathf.Clamp01( a * 1.3f ) ) );
        }

        static Px Ghost( float x, float y ) {
            // Where a picture hung for years: the paper under it never faded.
            float e = Mathf.Min( Mathf.Min( x, 1f - x ), Mathf.Min( y, 1f - y ) );
            float a = Smooth( 0.0f, 0.06f, e ) * 0.45f;
            return new Px( new Color( 1f, 0.97f, 0.9f, a ) );
        }
    }
}
