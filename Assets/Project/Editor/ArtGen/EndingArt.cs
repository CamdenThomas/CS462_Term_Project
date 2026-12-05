using UnityEditor;
using UnityEngine;
using static TroUble.EditorTools.TexGen;

namespace TroUble.EditorTools {
    /// <summary>
    /// The pictures on the ending cards in the main menu's gallery, painted in code.
    ///   Up In Smoke (the gas leak): the house at night with its roof on fire, smoke rolling up into the dark, the
    ///   family standing small on the lawn watching it, and fire-truck lights at the edge of the picture.
    /// Saved in DriveAssets/UI/Endings as sprites (synced through Drive: run ./push after rebuilding).
    /// </summary>
    public static class EndingArt {
        public const string Dir = "Assets/Project/DriveAssets/UI/Endings/";
        public const string GasLeak = Dir + "Ending_GasLeak.png";

        [MenuItem( "TroUble/Art/Rebuild Ending Pictures" )]
        public static void Rebuild() {
            Paint( GasLeak, 800, 500, 1.6f, 1f, Smoke, 0f );
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset( GasLeak, ImportAssetOptions.ForceSynchronousImport );
            var ti = AssetImporter.GetAtPath( GasLeak ) as TextureImporter;
            if ( ti != null ) {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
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
