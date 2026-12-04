using System.IO;
using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// Door faces built from the CC0 wood scans: six-panel walnut room doors, and honey-oak kitchen cabinet doors
    /// with the cathedral-arch raised panel every 90s kitchen had (a flat raised panel on the short ones over the
    /// fridge). Stiles run their grain up and down, rails across, like real frame-and-panel doors. Each texture
    /// covers one whole door face (the door meshes map their faces 0..1).
    /// </summary>
    public static class WoodGen {
        public const string Walnut = "Assets/Project/DriveAssets/Textures/CC0/Wood067_Color.jpg";
        public const string Oak = "Assets/Project/DriveAssets/Textures/CC0/Wood049_Color.jpg";

        public static void All( string dir ) {
            var walnut = Load( Walnut ); var oak = Load( Oak );
            Paint( dir + "Door_SixPanel.png", 512, 1200, 0.88f, 2.06f, ( x, y ) => SixPanel( walnut, x, y ), 18f );
            Paint( dir + "Door_Cabinet.png", 360, 520, 0.5f, 0.72f, ( x, y ) => Cathedral( oak, x, y, 0.5f, 0.72f ), 14f );
            Paint( dir + "Door_CabinetShort.png", 448, 320, 0.44f, 0.31f, ( x, y ) => FlatPanel( oak, x, y, 0.44f, 0.31f ), 14f );
            Object.DestroyImmediate( walnut ); Object.DestroyImmediate( oak );
        }

        static Texture2D Load( string path ) {
            var t = new Texture2D( 2, 2, TextureFormat.RGB24, false );
            t.LoadImage( File.ReadAllBytes( path ) );
            t.wrapMode = TextureWrapMode.Repeat;
            return t;
        }

        // The scan, as if it covered 1 m; grain runs along x in the scans. along = true turns it to run up.
        static Color Wood( Texture2D t, float x, float y, bool up, float ox = 0f ) {
            float u = up ? y : x, v = up ? x : y;
            return t.GetPixelBilinear( u + ox, v + ox * 0.37f );
        }

        // Distance inside a rectangle (negative outside).
        static float Inside( float x, float y, float x0, float y0, float x1, float y1 ) => Mathf.Min( Mathf.Min( x - x0, x1 - x ), Mathf.Min( y - y0, y1 - y ) );

        // A raised panel's height given how far inside its edge we are: a groove, the bevel, then the flat field.
        static float Raised( float d, float bevel ) {
            if ( d < 0.004f ) { return 0.15f; }
            if ( d < bevel ) { return Mathf.Lerp( 0.3f, 0.7f, ( d - 0.004f ) / ( bevel - 0.004f ) ); }
            return 0.7f;
        }

        static Px SixPanel( Texture2D w, float x, float y ) {
            const float W = 0.88f, S = 0.115f, M0 = 0.395f, M1 = 0.485f;
            float[] rowsLo = { 0.24f, 1.02f, 1.72f }, rowsHi = { 0.86f, 1.62f, 1.94f };
            float[] colsLo = { S, M1 }, colsHi = { M0, W - S };
            for ( int r = 0; r < 3; r++ ) for ( int c = 0; c < 2; c++ ) {
                float d = Inside( x, y, colsLo[c], rowsLo[r], colsHi[c], rowsHi[r] );
                if ( d < 0f ) { continue; }
                float h = Raised( d, 0.042f );
                Color col = Wood( w, x, y, true, 0.31f * ( r * 2 + c ) );
                col *= d < 0.004f ? 0.55f : d < 0.042f ? 0.9f : 1f;
                return new Px( Finish( col, x, y ), h );
            }
            // Frame: stiles (and the middle mullion) run up; rails run across.
            bool stile = x < S || x > W - S || ( x > M0 && x < M1 && y > 0.24f && y < 1.94f );
            Color f = Wood( w, x, y, stile, stile ? 0.5f : 0.77f );
            // A hairline where rail meets stile.
            float joint = Mathf.Min( Mathf.Abs( x - S ), Mathf.Abs( x - ( W - S ) ) );
            if ( !stile && joint < 0.0015f ) { f *= 0.7f; }
            float edge = Inside( x, y, 0f, 0f, W, 2.06f );
            f *= 0.85f + 0.15f * Smooth( 0f, 0.01f, edge );
            return new Px( Finish( f, x, y ), 0.5f );
        }

        static Px Cathedral( Texture2D w, float x, float y, float W, float H ) {
            const float S = 0.065f;
            // The panel's top is an arch: low at the sides, up in the middle.
            float t = ( x - W * 0.5f ) / ( W * 0.5f - S );
            float top = H - S - 0.06f + 0.06f * Mathf.Sqrt( Mathf.Max( 0f, 1f - t * t ) );
            float d = Mathf.Min( Inside( x, y, S, S, W - S, H - S ), top - y );
            if ( d >= 0f ) {
                float h = Raised( d, 0.03f );
                Color col = Wood( w, x, y, true, 0.2f );
                col *= d < 0.004f ? 0.55f : d < 0.03f ? 0.9f : 1f;
                return new Px( Finish( col, x, y ), h );
            }
            bool stile = x < S || x > W - S;
            Color f = Wood( w, x, y, stile, stile ? 0.6f : 0.15f );
            float edge = Inside( x, y, 0f, 0f, W, H );
            f *= 0.82f + 0.18f * Smooth( 0f, 0.008f, edge );
            return new Px( Finish( f, x, y ), 0.5f );
        }

        static Px FlatPanel( Texture2D w, float x, float y, float W, float H ) {
            const float S = 0.06f;
            float d = Inside( x, y, S, S, W - S, H - S );
            if ( d >= 0f ) {
                float h = Raised( d, 0.028f );
                Color col = Wood( w, x, y, false, 0.45f );
                col *= d < 0.004f ? 0.55f : d < 0.028f ? 0.9f : 1f;
                return new Px( Finish( col, x, y ), h );
            }
            bool stile = x < S || x > W - S;
            Color f = Wood( w, x, y, stile, stile ? 0.3f : 0.7f );
            float edge = Inside( x, y, 0f, 0f, W, H );
            f *= 0.82f + 0.18f * Smooth( 0f, 0.008f, edge );
            return new Px( Finish( f, x, y ), 0.5f );
        }

        // Years of hands: a little grime round where you'd grab it, and the finish yellowed.
        static Color Finish( Color c, float x, float y ) {
            c *= new Color( 1f, 0.97f, 0.9f );
            c.a = 1f;
            return c;
        }
    }
}
