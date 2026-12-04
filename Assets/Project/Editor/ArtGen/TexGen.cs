using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TroUble.EditorTools {
    /// <summary>
    /// Painting textures in code, in meters: a texture covers wM x hM meters of surface and Paint calls you for each
    /// pixel with its (x, y) in meters. Noise here can wrap (periodic), so textures tile without seams. A height
    /// value per pixel becomes a normal map. Saved as PNGs (sRGB color; normal maps imported as normal maps).
    /// </summary>
    public static class TexGen {
        public struct Px { public Color C; public float H; public Px( Color c, float h = 0f ) { C = c; H = h; } }

        /// <summary>Paint a w x h texture spanning wM x hM meters. Returns the color texture; heightStrength > 0 also saves a normal map.</summary>
        public static Texture2D Paint( string path, int w, int h, float wM, float hM, Func<float, float, Px> at, float heightStrength = 0f, bool alpha = false ) {
            var cols = new Color[w * h];
            var hs = new float[w * h];
            for ( int j = 0; j < h; j++ ) {
                float y = ( j + 0.5f ) / h * hM;
                for ( int i = 0; i < w; i++ ) {
                    float x = ( i + 0.5f ) / w * wM;
                    Px p = at( x, y );
                    cols[j * w + i] = p.C;
                    hs[j * w + i] = p.H;
                }
            }
            var tex = new Texture2D( w, h, alpha ? TextureFormat.RGBA32 : TextureFormat.RGB24, false );
            tex.SetPixels( cols ); tex.Apply();
            Save( tex, path );
            if ( heightStrength > 0f ) {
                // Height (meters-ish, 0..1) to a tangent-space normal, wrapping at the edges so it tiles.
                var n = new Color[w * h];
                float sx = heightStrength * w / wM * 0.002f, sy = heightStrength * h / hM * 0.002f;
                for ( int j = 0; j < h; j++ ) for ( int i = 0; i < w; i++ ) {
                    float l = hs[j * w + ( i + w - 1 ) % w], r = hs[j * w + ( i + 1 ) % w];
                    float d = hs[( ( j + h - 1 ) % h ) * w + i], u = hs[( ( j + 1 ) % h ) * w + i];
                    var v = new Vector3( -( r - l ) * sx, -( u - d ) * sy, 1f ).normalized;
                    n[j * w + i] = new Color( v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, v.z * 0.5f + 0.5f );
                }
                var nt = new Texture2D( w, h, TextureFormat.RGB24, false );
                nt.SetPixels( n ); nt.Apply();
                Save( nt, NormalPath( path ) );
            }
            return tex;
        }

        public static string NormalPath( string path ) => path.Replace( ".png", "_N.png" );

        public static void Save( Texture2D tex, string path ) {
            Directory.CreateDirectory( Path.GetDirectoryName( path ) );
            File.WriteAllBytes( path, tex.EncodeToPNG() );
        }

        /// <summary>After AssetDatabase.Refresh: import settings (normal map, wrap, aniso).</summary>
        public static void Import( string path, bool normal = false, bool clamp = false, bool alpha = false, int maxSize = 2048 ) {
            AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceSynchronousImport );
            var ti = AssetImporter.GetAtPath( path ) as TextureImporter;
            if ( ti == null ) { return; }
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.sRGBTexture = !normal;
            ti.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            ti.anisoLevel = 4;
            ti.mipmapEnabled = true;
            ti.alphaIsTransparency = alpha;
            ti.alphaSource = alpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.maxTextureSize = maxSize;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }

        // ---- Noise that wraps: lattice indices taken modulo the period (0 = no wrap) ----

        public static float Hash( int x, int y, int seed ) {
            unchecked {
                uint h = ( uint ) ( x * 374761393 + y * 668265263 + seed * 1442695041 );
                h = ( h ^ ( h >> 13 ) ) * 1274126177u;
                return ( ( h ^ ( h >> 16 ) ) & 0xFFFFFF ) / ( float ) 0xFFFFFF;
            }
        }

        static int Wrap( int i, int p ) => p > 0 ? ( ( i % p ) + p ) % p : i;

        /// <summary>Value noise in -1..1. px/py: period in lattice cells (0 = none).</summary>
        public static float Noise( float x, float y, int seed, int px = 0, int py = 0 ) {
            int xi = Mathf.FloorToInt( x ), yi = Mathf.FloorToInt( y );
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * ( 3f - 2f * xf ), v = yf * yf * ( 3f - 2f * yf );
            int x0 = Wrap( xi, px ), x1 = Wrap( xi + 1, px ), y0 = Wrap( yi, py ), y1 = Wrap( yi + 1, py );
            float a = Hash( x0, y0, seed ), b = Hash( x1, y0, seed ), c = Hash( x0, y1, seed ), d = Hash( x1, y1, seed );
            return Mathf.Lerp( Mathf.Lerp( a, b, u ), Mathf.Lerp( c, d, u ), v ) * 2f - 1f;
        }

        /// <summary>Fractal noise over a surface of wM x hM meters with a base cell of `cell` meters, wrapping on the axes asked.</summary>
        public static float Fbm( float x, float y, float cell, int seed, float wM = 0f, float hM = 0f, int octaves = 4 ) {
            float sum = 0f, amp = 0.5f, f = 1f / cell;
            for ( int o = 0; o < octaves; o++ ) {
                int px = wM > 0f ? Mathf.Max( 1, Mathf.RoundToInt( wM * f ) ) : 0;
                int py = hM > 0f ? Mathf.Max( 1, Mathf.RoundToInt( hM * f ) ) : 0;
                float fx = px > 0 ? px / wM : f, fy = py > 0 ? py / hM : f;
                sum += Noise( x * fx, y * fy, seed + o * 31, px, py ) * amp;
                amp *= 0.5f; f *= 2f;
            }
            return sum;
        }

        // ---- Small helpers ----

        public static Color Hex( string h ) { ColorUtility.TryParseHtmlString( "#" + h, out Color c ); return c; }
        public static float Smooth( float e0, float e1, float x ) => Mathf.SmoothStep( 0f, 1f, Mathf.InverseLerp( e0, e1, x ) );
        public static float Lum( Color c ) => c.r * 0.2126f + c.g * 0.7152f + c.b * 0.0722f;
        public static Color Mul( Color c, float k ) => new( c.r * k, c.g * k, c.b * k, c.a );
        public static Color Gray( Color c ) { float l = Lum( c ); return new Color( l, l, l, c.a ); }
        public static float Frac( float x ) => x - Mathf.Floor( x );

        /// <summary>Distance to the nearest point of a repeating grid of cells (half-drop: every other column shifted half a cell).</summary>
        public static Vector2 Cell( float x, float y, float cw, float ch, bool halfDrop, out Vector2Int id ) {
            int cx = Mathf.FloorToInt( x / cw );
            float yy = halfDrop && ( cx & 1 ) == 1 ? y + ch * 0.5f : y;
            int cy = Mathf.FloorToInt( yy / ch );
            id = new Vector2Int( cx, cy );
            return new Vector2( x - ( cx + 0.5f ) * cw, yy - ( cy + 0.5f ) * ch );
        }
    }
}
