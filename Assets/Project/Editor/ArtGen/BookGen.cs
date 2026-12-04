using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static TroUble.EditorTools.TexGen;
using Object = UnityEngine.Object;

namespace TroUble.EditorTools {
    /// <summary>
    /// Fills the bookcases: rows of real-looking books (one atlas of 32 spines: cloth hardbacks with gilt bands,
    /// paperbacks, a few leather ones, all a bit sun-faded), some leaning, some stacked flat, bookends, and the odd
    /// things people keep on shelves. One combined mesh for all the books in a case; the knick-knacks are small
    /// primitives with no colliders. Deterministic: the same case always gets the same shelves.
    /// </summary>
    public static class BookGen {
        const int Cols = 16, Rows = 2;
        const float CellW = 1f / Cols, Y0 = 0.08f, CellH = 0.44f, Gap = 0.02f, PagesH = 0.06f;

        // ================= The spine atlas =================

        public static void Atlas( string dir ) {
            Paint( dir + "Books.png", 1024, 1024, 1f, 1f, Spine, 0f );
        }

        static Rect CellRect( int i ) {
            int c = i % Cols, r = i / Cols;
            return new Rect( c * CellW, Y0 + r * ( CellH + Gap ), CellW, CellH );
        }

        static Px Spine( float x, float y ) {
            if ( y < PagesH ) {
                // Page edges: fine lines, a little uneven.
                float line = 0.85f + 0.15f * Mathf.Sin( y * 2400f + Fbm( x, y, 0.02f, 5, 1f, 0f, 2 ) * 6f );
                return new Px( new Color( 0.86f, 0.82f, 0.7f ) * line );
            }
            int col = Mathf.FloorToInt( x / CellW ), row = -1;
            for ( int r = 0; r < Rows; r++ ) { float b = Y0 + r * ( CellH + Gap ); if ( y >= b && y < b + CellH ) { row = r; } }
            if ( row < 0 || col >= Cols ) { return new Px( new Color( 0.2f, 0.18f, 0.16f ) ); }
            int i = row * Cols + col;
            Rect cell = CellRect( i );
            float u = ( x - cell.x ) / cell.width, v = ( y - cell.y ) / cell.height;   // 0..1 across, 0..1 up the spine
            return new Px( Design( i, u, v ) );
        }

        static readonly Color[] Cloth = { new( 0.42f, 0.12f, 0.12f ), new( 0.16f, 0.3f, 0.2f ), new( 0.14f, 0.18f, 0.34f ), new( 0.55f, 0.42f, 0.16f ), new( 0.3f, 0.2f, 0.14f ), new( 0.18f, 0.32f, 0.36f ), new( 0.12f, 0.11f, 0.11f ), new( 0.5f, 0.28f, 0.14f ), new( 0.36f, 0.16f, 0.3f ) };
        static readonly Color[] Paper = { new( 0.88f, 0.85f, 0.76f ), new( 0.92f, 0.78f, 0.24f ), new( 0.86f, 0.46f, 0.16f ), new( 0.22f, 0.52f, 0.56f ), new( 0.84f, 0.2f, 0.18f ), new( 0.94f, 0.92f, 0.88f ), new( 0.2f, 0.2f, 0.22f ) };
        static readonly Color Gold = new( 0.78f, 0.63f, 0.3f );

        // Text on a spine: dashes along its length (words), in one or two lines.
        static float Words( float u, float v, float v0, float v1, int seed, int lines ) {
            if ( v < v0 || v > v1 ) { return 0f; }
            float ink = 0f;
            for ( int l = 0; l < lines; l++ ) {
                float uc = lines == 1 ? 0.5f : 0.36f + 0.28f * l;
                if ( Mathf.Abs( u - uc ) > 0.09f ) { continue; }
                float t = ( v - v0 ) / ( v1 - v0 ) * 14f;
                int k = Mathf.FloorToInt( t );
                bool gap = Hash( k, l, seed ) < 0.22f;
                float f = t - k;
                if ( !gap && f > 0.08f && f < 0.92f ) { ink = 1f; }
            }
            return ink;
        }

        // Cover faces sample here: plain base color, no bands or text.
        public static Vector2 Plain( int i ) { Rect c = CellRect( i ); return new Vector2( c.x + c.width * 0.5f, c.y + c.height * 0.2f ); }
        public static Rect Cell( int i ) { Rect c = CellRect( i ); return new Rect( c.x + c.width * 0.04f, c.y, c.width * 0.92f, c.height ); }
        public static Rect Pages => new( 0.02f, 0.005f, 0.96f, PagesH - 0.01f );

        static Color Design( int i, float u, float v ) {
            float kind = Hash( i, 0, 41 );
            Color c;
            if ( kind < 0.55f ) {
                // Cloth hardback: gilt bands top and bottom, a label for the title, the author lower down.
                c = Cloth[Mathf.FloorToInt( Hash( i, 1, 41 ) * Cloth.Length )];
                c *= 0.92f + 0.08f * Hash( Mathf.FloorToInt( u * 30f ), Mathf.FloorToInt( v * 200f ), i );   // cloth weave
                bool bandsTop = Hash( i, 2, 41 ) > 0.3f;
                foreach ( float b in new[] { 0.06f, 0.085f, 0.915f, 0.94f } ) { if ( bandsTop && Mathf.Abs( v - b ) < 0.006f ) { c = Gold; } }
                bool label = Hash( i, 3, 41 ) > 0.5f;
                if ( label && v > 0.58f && v < 0.84f && u > 0.12f && u < 0.88f ) { c = Color.Lerp( c, new Color( 0.12f, 0.1f, 0.09f ), 0.85f ); }
                if ( Words( u, v, 0.62f, 0.8f, i, 1 + ( i & 1 ) ) > 0f ) { c = Gold; }
                if ( Words( u, v, 0.32f, 0.44f, i + 7, 1 ) > 0f ) { c = Gold * 0.9f; }
                if ( new Vector2( ( u - 0.5f ) * 0.2f, v - 0.14f ).magnitude < 0.012f ) { c = Gold * 0.8f; }
            } else if ( kind < 0.86f ) {
                // Paperback: a bright spine, a colored band with the title, the author in black.
                c = Paper[Mathf.FloorToInt( Hash( i, 4, 41 ) * Paper.Length )];
                Color band = Paper[Mathf.FloorToInt( Hash( i, 5, 41 ) * Paper.Length )];
                if ( band == c ) { band = Cloth[i % Cloth.Length]; }
                if ( v > 0.7f && v < 0.93f ) { c = band; }
                Color ink = Lum( c ) > 0.45f ? new Color( 0.1f, 0.09f, 0.09f ) : new Color( 0.95f, 0.93f, 0.88f );
                if ( Words( u, v, 0.73f, 0.9f, i, 1 ) > 0f ) { c = Lum( band ) > 0.45f ? new Color( 0.1f, 0.09f, 0.09f ) : new Color( 0.95f, 0.93f, 0.88f ); }
                if ( Words( u, v, 0.3f, 0.52f, i + 3, 1 ) > 0f ) { c = ink; }
                if ( v < 0.07f && v > 0.03f && Mathf.Abs( u - 0.5f ) < 0.25f ) { c = Cloth[( i + 3 ) % Cloth.Length]; }   // publisher's mark
                // Creases where it's been read with the spine bent.
                if ( Hash( i, 6, 41 ) > 0.4f && Mathf.Abs( Mathf.Sin( v * 60f + i ) ) > 0.995f ) { c = Color.Lerp( c, Color.white, 0.5f ); }
            } else {
                // Leather: raised bands with gilt, a red title label.
                c = new Color( 0.3f, 0.17f, 0.1f ) * ( 0.85f + 0.2f * Fbm( u * 0.2f, v, 0.05f, i, 0f, 0f, 3 ) );
                for ( int b = 0; b < 4; b++ ) {
                    float bv = 0.2f + b * 0.2f;
                    float d = Mathf.Abs( v - bv );
                    if ( d < 0.018f ) { c *= 1.25f - d * 14f; }
                    if ( Mathf.Abs( d - 0.022f ) < 0.003f ) { c = Gold; }
                }
                if ( v > 0.65f && v < 0.75f && u > 0.12f && u < 0.88f ) { c = new Color( 0.45f, 0.1f, 0.08f ); if ( Words( u, v, 0.66f, 0.74f, i, 1 ) > 0f ) { c = Gold; } }
            }
            // A round spine catches less light at its edges; the tops are sun-faded.
            c *= 0.72f + 0.28f * Mathf.Sin( Mathf.Clamp01( u ) * Mathf.PI );
            c = Color.Lerp( c, Gray( c ) * new Color( 1.05f, 1f, 0.85f ), 0.25f * Smooth( 0.4f, 1f, v ) * Hash( i, 7, 41 ) );
            c.a = 1f;
            return c;
        }

        // ================= Filling a case =================

        /// <summary>The shared pieces Fill needs from HouseDressing.</summary>
        public struct Kit {
            public Material Books;
            public Func<string, Material> Mat;     // material by name: M_* in Art/Materials, MH_* made on demand
            public Func<string, Mesh, Mesh> Store;  // save a mesh as a sub-asset (name -> stored mesh)
        }

        /// <summary>Clear a bookcase (old block "books" and anything filled before) and fill it again.</summary>
        /// <summary>reserveShelf (index, or -1): leaves room at that shelf's left end for the turned figurine.</summary>
        public static void Fill( Transform bookcase, Kit kit, int seed, bool topItems, int reserveShelf = -1 ) {
            foreach ( Transform t in bookcase.Cast<Transform>().ToArray() ) {
                if ( t.name.StartsWith( "Books_" ) || t.name == "Contents" ) { Object.DestroyImmediate( t.gameObject ); }
            }
            var shelves = bookcase.Cast<Transform>().Where( t => t.name.StartsWith( "Shelf_" ) ).OrderBy( t => t.localPosition.y ).ToList();
            Transform sideA = bookcase.Find( "Side_A" ), sideB = bookcase.Find( "Side_B" ), back = bookcase.Find( "Back" );
            // The case's own axes: width runs between the sides, depth from the back out.
            Vector3 W = ( sideB.localPosition - sideA.localPosition ); W.y = 0f;
            bool alongX = Mathf.Abs( W.x ) > Mathf.Abs( W.z );
            W = alongX ? Vector3.right : Vector3.forward;
            Vector3 D = alongX ? ( back.localPosition.z < 0f ? Vector3.forward : Vector3.back ) : ( back.localPosition.x < 0f ? Vector3.right : Vector3.left );
            float Along( Transform t, Vector3 axis ) => Vector3.Dot( t.localPosition, axis );
            float HalfOf( Transform t, Vector3 axis ) => Mathf.Abs( Vector3.Dot( t.localScale, new Vector3( Mathf.Abs( axis.x ), Mathf.Abs( axis.y ), Mathf.Abs( axis.z ) ) ) ) * 0.5f;
            float wMin = Mathf.Min( Along( sideA, W ), Along( sideB, W ) ) + HalfOf( sideA, W );
            float wMax = Mathf.Max( Along( sideA, W ), Along( sideB, W ) ) - HalfOf( sideB, W );
            float dBack = Along( back, D ) + HalfOf( back, D );
            float dFront = Along( shelves[0], D ) + HalfOf( shelves[0], D );
            float top = back.localPosition.y + back.localScale.y * 0.5f;

            var contents = new GameObject( "Contents" ).transform;
            contents.SetParent( bookcase, false );
            var rng = new System.Random( seed );
            float R( float a, float b ) => a + ( float ) rng.NextDouble() * ( b - a );
            var mesh = new BookMesh();
            for ( int s = 0; s < shelves.Count; s++ ) {
                float y0 = shelves[s].localPosition.y + shelves[s].localScale.y * 0.5f;
                float y1 = s + 1 < shelves.Count ? shelves[s + 1].localPosition.y - shelves[s + 1].localScale.y * 0.5f : top;
                if ( y1 - y0 < 0.12f ) { continue; }
                float start = wMin + 0.004f;
                if ( s == reserveShelf ) {
                    Duck( contents, kit, W * ( wMin + 0.07f ) + Vector3.up * y0 + D * ( ( dBack + dFront ) * 0.5f ), W, D, turned: true );
                    start += 0.14f;
                }
                FillShelf( contents, kit, mesh, W, D, start, wMax - 0.004f, y0, y1, dBack + 0.005f, dFront, R, rng );
            }
            if ( topItems ) {
                float yTop = shelves[^1].localPosition.y + shelves[^1].localScale.y * 0.5f;
                if ( yTop > top - 0.01f ) {
                    float mid = ( dBack + dFront ) * 0.5f;
                    Clock( contents, kit, W * ( wMin + 0.22f ) + Vector3.up * yTop + D * mid, W, D );
                    Vase( contents, kit, W * ( wMax - 0.14f ) + Vector3.up * yTop + D * mid, 0.2f, "MH_Ceramic_Blue" );
                }
            }
            var go = new GameObject( "Books" );
            go.transform.SetParent( contents, false );
            go.AddComponent<MeshFilter>().sharedMesh = kit.Store( "Books_" + bookcase.name, mesh.ToMesh( "Books_" + bookcase.name ) );
            go.AddComponent<MeshRenderer>().sharedMaterial = kit.Books;
        }

        // One shelf, left to right: runs of books, a stack lying flat, bookends, and things.
        static void FillShelf( Transform parent, Kit kit, BookMesh mesh, Vector3 W, Vector3 D, float w0, float w1, float y0, float y1, float dBack, float dFront,
            Func<float, float, float> R, System.Random rng ) {
            float h = y1 - y0, depth = dFront - dBack;
            float x = w0;
            int guard = 0;
            var things = new List<Func<float, float>>();   // returns the width it used
            Vector3 P( float w, float y, float d ) => W * w + Vector3.up * y + D * d;
            float front = dFront - 0.008f;
            // Every shelf gets at least one thing that isn't a book, somewhere along it.
            bool hadThing = false;
            float forceAt = w0 + ( w1 - w0 ) * R( 0.15f, 0.6f );
            while ( x < w1 - 0.03f && guard++ < 20 ) {
                double pick = rng.NextDouble();
                float room = w1 - x;
                if ( !hadThing && x >= forceAt && room > 0.16f ) { pick = 0.99; }
                if ( pick < 0.55f || room < 0.12f ) {
                    // A run of upright books, the last one maybe leaning on the rest.
                    int n = rng.Next( 4, 13 );
                    float runH = Mathf.Min( h - 0.025f, R( 0.2f, 0.3f ) );
                    for ( int k = 0; k < n && x < w1 - 0.02f; k++ ) {
                        float t = R( 0.016f, 0.05f ), bh = Mathf.Min( h - 0.02f, runH * R( 0.78f, 1.04f ) ), bd = Mathf.Min( depth - 0.01f, R( 0.13f, 0.21f ) );
                        if ( x + t > w1 ) { break; }
                        mesh.Book( P( x + t * 0.5f, y0 + bh * 0.5f, front - bd * 0.5f - R( 0f, 0.012f ) ), W, Vector3.up, D, t, bh, bd, rng.Next( 32 ) );
                        x += t + R( 0f, 0.002f );
                    }
                    if ( rng.NextDouble() < 0.45f && w1 - x > 0.09f ) {
                        // Leaning: its inner top corner rests on the last book.
                        float t = R( 0.02f, 0.04f ), bh = Mathf.Min( h - 0.03f, R( 0.18f, 0.26f ) ), bd = Mathf.Min( depth - 0.01f, R( 0.13f, 0.2f ) ), th = R( 10f, 22f ) * Mathf.Deg2Rad;
                        Vector3 uh = -W * Mathf.Sin( th ) + Vector3.up * Mathf.Cos( th ), ut = W * Mathf.Cos( th ) + Vector3.up * Mathf.Sin( th );
                        Vector3 p0 = P( x + bh * Mathf.Sin( th ), y0, front - bd * 0.5f );
                        mesh.Book( p0 + uh * bh * 0.5f + ut * t * 0.5f, ut, uh, D, t, bh, bd, rng.Next( 32 ) );
                        x += bh * Mathf.Sin( th ) + t * Mathf.Cos( th ) + 0.01f;
                    } else if ( rng.NextDouble() < 0.5f && w1 - x > 0.05f ) {
                        Bookend( parent, kit, P( x + 0.006f, y0, ( dBack + dFront ) * 0.5f ), W, D, Mathf.Min( 0.15f, h - 0.03f ), depth * 0.6f );
                        x += 0.02f;
                    }
                    x += R( 0.01f, 0.05f );
                } else if ( pick < 0.72f && room > 0.26f ) {
                    // A stack lying flat, spines out, maybe something on top.
                    int n = rng.Next( 3, 7 );
                    float len = R( 0.19f, 0.25f ), y = y0;
                    for ( int k = 0; k < n && y < y1 - 0.08f; k++ ) {
                        float t = R( 0.022f, 0.045f ), bd = Mathf.Min( depth - 0.01f, R( 0.14f, 0.2f ) ), l = len * R( 0.88f, 1f );
                        mesh.Book( P( x + len * 0.5f + R( -0.01f, 0.01f ), y + t * 0.5f, front - bd * 0.5f - R( 0f, 0.01f ) ), Vector3.up, W, D, t, l, bd, rng.Next( 32 ) );
                        y += t;
                    }
                    if ( y1 - y > 0.12f && rng.NextDouble() < 0.6f ) { Thing( parent, kit, rng, P( x + len * 0.5f, y, ( dBack + dFront ) * 0.5f ), W, D, y1 - y, 0.2f ); hadThing = true; }
                    x += len + R( 0.02f, 0.05f );
                } else {
                    // Something that isn't a book.
                    float used = Thing( parent, kit, rng, P( x + 0.07f, y0, ( dBack + dFront ) * 0.5f ), W, D, h, room );
                    hadThing = true;
                    x += used + R( 0.02f, 0.06f );
                }
            }
        }

        // ---- Things on shelves ----

        static GameObject Prim( Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material m, Quaternion? rot = null ) {
            var g = GameObject.CreatePrimitive( type );
            Object.DestroyImmediate( g.GetComponent<Collider>() );
            g.name = name;
            g.transform.SetParent( parent, false );
            g.transform.localPosition = pos;
            g.transform.localRotation = rot ?? Quaternion.identity;
            g.transform.localScale = scale;
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
            return g;
        }

        static Transform Group( Transform parent, string name, Vector3 pos ) {
            var g = new GameObject( name ).transform;
            g.SetParent( parent, false );
            g.localPosition = pos;
            return g;
        }

        // Returns the width used (0.14 or so).
        static float Thing( Transform parent, Kit kit, System.Random rng, Vector3 at, Vector3 W, Vector3 D, float h, float room ) {
            int which = rng.Next( 9 );
            if ( h < 0.2f && ( which == 0 || which == 5 ) ) { which = 2; }
            if ( which == 8 && room < 0.28f ) { which = 2; }
            if ( which == 3 && room < 0.17f ) { which = 6; }
            switch ( which ) {
                case 0: Vase( parent, kit, at, Mathf.Min( 0.2f, h - 0.03f ), rng.Next( 2 ) == 0 ? "MH_Ceramic_Blue" : "MH_Terracotta" ); return 0.1f;
                case 1: SnowGlobe( parent, kit, at ); return 0.09f;
                case 2: Duck( parent, kit, at, W, D ); return 0.1f;
                case 3: Tapes( parent, kit, at - W * 0.05f, W, D, rng.Next( 3, 6 ), Mathf.Min( 0.19f, h - 0.02f ) ); return 0.15f;
                case 4: Plant( parent, kit, at ); return 0.12f;
                case 5: Trophy( parent, kit, at, Mathf.Min( 0.24f, h - 0.02f ) ); return 0.1f;
                case 6: Jar( parent, kit, at ); return 0.1f;
                case 7: Candles( parent, kit, at, W ); return 0.12f;
                default: GameBox( parent, kit, at + W * 0.06f, W, D ); return 0.26f;
            }
        }

        static void Vase( Transform p, Kit k, Vector3 at, float h, string mat ) {
            var g = Group( p, "Vase", at );
            Prim( g, PrimitiveType.Sphere, "Body", Vector3.up * h * 0.32f, new Vector3( 0.085f, h * 0.62f, 0.085f ), k.Mat( mat ) );
            Prim( g, PrimitiveType.Cylinder, "Neck", Vector3.up * h * 0.75f, new Vector3( 0.04f, h * 0.18f, 0.04f ), k.Mat( mat ) );
            Prim( g, PrimitiveType.Cylinder, "Lip", Vector3.up * h * 0.93f, new Vector3( 0.055f, 0.008f, 0.055f ), k.Mat( mat ) );
        }

        static void SnowGlobe( Transform p, Kit k, Vector3 at ) {
            var g = Group( p, "SnowGlobe", at );
            Prim( g, PrimitiveType.Cylinder, "Base", Vector3.up * 0.015f, new Vector3( 0.07f, 0.015f, 0.07f ), k.Mat( "M_Wood_Dark" ) );
            Prim( g, PrimitiveType.Cube, "House", Vector3.up * 0.045f, new Vector3( 0.022f, 0.022f, 0.022f ), k.Mat( "M_Accent_Red" ) );
            Prim( g, PrimitiveType.Sphere, "Glass", Vector3.up * 0.062f, Vector3.one * 0.07f, k.Mat( "MH_Glass" ) );
        }

        // A china duck, painted. One of them on the study shelf looks at the wall.
        static void Duck( Transform p, Kit k, Vector3 at, Vector3 W, Vector3 D, bool turned = false ) {
            var g = Group( p, turned ? "Figurine" : "Duck", at );
            g.localRotation = Quaternion.LookRotation( turned ? -D : D, Vector3.up );
            Prim( g, PrimitiveType.Sphere, "Body", new Vector3( 0f, 0.03f, -0.005f ), new Vector3( 0.06f, 0.05f, 0.085f ), k.Mat( "M_Porcelain" ) );
            Prim( g, PrimitiveType.Sphere, "Head", new Vector3( 0f, 0.072f, 0.026f ), Vector3.one * 0.038f, k.Mat( "M_Porcelain" ) );
            Prim( g, PrimitiveType.Cube, "Beak", new Vector3( 0f, 0.07f, 0.05f ), new Vector3( 0.014f, 0.006f, 0.018f ), k.Mat( "M_Crayon_Orange" ) );
            foreach ( float s in new[] { -1f, 1f } ) { Prim( g, PrimitiveType.Sphere, "Eye", new Vector3( 0.012f * s, 0.078f, 0.04f ), Vector3.one * 0.006f, k.Mat( "M_Dark" ) ); }
        }

        static void Tapes( Transform p, Kit k, Vector3 at, Vector3 W, Vector3 D, int n, float h ) {
            var g = Group( p, "Tapes", at );
            for ( int i = 0; i < n; i++ ) {
                Vector3 c = W * ( i * 0.028f ) + Vector3.up * h * 0.5f;
                Prim( g, PrimitiveType.Cube, "Tape", c, Abs( W * 0.025f + Vector3.up * h + D * 0.105f ), k.Mat( "M_Dark" ) );
                Prim( g, PrimitiveType.Cube, "Label", c + D * 0.0526f + Vector3.up * h * 0.1f, Abs( W * 0.018f + Vector3.up * h * 0.5f + D * 0.001f ), k.Mat( i % 2 == 0 ? "M_Pillow" : "M_Crayon_Yellow" ) );
            }
        }

        static void Plant( Transform p, Kit k, Vector3 at ) {
            var g = Group( p, "Plant", at );
            Prim( g, PrimitiveType.Cylinder, "Pot", Vector3.up * 0.04f, new Vector3( 0.08f, 0.04f, 0.08f ), k.Mat( "MH_Terracotta" ) );
            Prim( g, PrimitiveType.Sphere, "Leaves", Vector3.up * 0.11f, new Vector3( 0.1f, 0.07f, 0.1f ), k.Mat( "M_Crayon_Green" ) );
            Prim( g, PrimitiveType.Sphere, "Leaves", new Vector3( 0.02f, 0.14f, 0.01f ), new Vector3( 0.06f, 0.06f, 0.06f ), k.Mat( "M_Crayon_Green" ) );
        }

        static void Trophy( Transform p, Kit k, Vector3 at, float h ) {
            var g = Group( p, "Trophy", at );
            Prim( g, PrimitiveType.Cube, "Base", Vector3.up * 0.02f, new Vector3( 0.07f, 0.04f, 0.07f ), k.Mat( "M_Wood_Dark" ) );
            Prim( g, PrimitiveType.Cylinder, "Stem", Vector3.up * ( 0.04f + h * 0.18f ), new Vector3( 0.014f, h * 0.18f, 0.014f ), k.Mat( "MH_Brass" ) );
            Prim( g, PrimitiveType.Cylinder, "Cup", Vector3.up * ( 0.04f + h * 0.48f ), new Vector3( 0.06f, h * 0.14f, 0.06f ), k.Mat( "MH_Brass" ) );
            Prim( g, PrimitiveType.Sphere, "Ball", Vector3.up * ( 0.04f + h * 0.72f ), Vector3.one * 0.035f, k.Mat( "MH_Brass" ) );
        }

        static void Jar( Transform p, Kit k, Vector3 at ) {
            var g = Group( p, "Marbles", at );
            Prim( g, PrimitiveType.Cylinder, "Jar", Vector3.up * 0.055f, new Vector3( 0.07f, 0.055f, 0.07f ), k.Mat( "MH_Glass" ) );
            string[] cols = { "M_Crayon_Blue", "M_Crayon_Red", "M_Crayon_Green", "M_Crayon_Yellow", "M_Crayon_Purple" };
            for ( int i = 0; i < 9; i++ ) {
                float a = i * 2.4f, r = 0.015f + 0.008f * ( i % 2 );
                Prim( g, PrimitiveType.Sphere, "Marble", new Vector3( Mathf.Cos( a ) * r, 0.01f + 0.012f * ( i / 3 ), Mathf.Sin( a ) * r ), Vector3.one * 0.016f, k.Mat( cols[i % cols.Length] ) );
            }
        }

        static void Candles( Transform p, Kit k, Vector3 at, Vector3 W ) {
            var g = Group( p, "Candles", at );
            Prim( g, PrimitiveType.Cylinder, "Candle", Vector3.up * 0.07f, new Vector3( 0.03f, 0.07f, 0.03f ), k.Mat( "M_Pillow" ) );
            Prim( g, PrimitiveType.Cylinder, "Candle", W * 0.045f + Vector3.up * 0.045f, new Vector3( 0.03f, 0.045f, 0.03f ), k.Mat( "M_Pillow" ) );
            Prim( g, PrimitiveType.Cylinder, "Holder", Vector3.up * 0.004f, new Vector3( 0.13f, 0.004f, 0.06f ), k.Mat( "MH_Brass" ), Quaternion.FromToRotation( Vector3.right, W ) );
        }

        static void GameBox( Transform p, Kit k, Vector3 at, Vector3 W, Vector3 D ) {
            var g = Group( p, "BoardGame", at );
            Prim( g, PrimitiveType.Cube, "Box", Vector3.up * 0.025f, Abs( W * 0.25f + Vector3.up * 0.05f + D * 0.2f ), k.Mat( "M_Accent_Red" ) );
            Prim( g, PrimitiveType.Cube, "Lid", Vector3.up * 0.051f, Abs( W * 0.2f + Vector3.up * 0.002f + D * 0.14f ), k.Mat( "M_Crayon_Yellow" ) );
        }

        static void Bookend( Transform p, Kit k, Vector3 at, Vector3 W, Vector3 D, float h, float d ) {
            var g = Group( p, "Bookend", at );
            Prim( g, PrimitiveType.Cube, "Upright", Vector3.up * h * 0.5f, Abs( W * 0.006f + Vector3.up * h + D * d ), k.Mat( "MH_Brass" ) );
            Prim( g, PrimitiveType.Cube, "Foot", W * -0.03f + Vector3.up * 0.002f, Abs( W * 0.06f + Vector3.up * 0.004f + D * d ), k.Mat( "MH_Brass" ) );
        }

        static void Clock( Transform p, Kit k, Vector3 at, Vector3 W, Vector3 D ) {
            var g = Group( p, "MantelClock", at );
            g.localRotation = Quaternion.LookRotation( D, Vector3.up );
            Prim( g, PrimitiveType.Cube, "Case", new Vector3( 0f, 0.07f, 0f ), new Vector3( 0.2f, 0.14f, 0.08f ), k.Mat( "M_Wood_Dark" ) );
            Prim( g, PrimitiveType.Sphere, "Top", new Vector3( 0f, 0.14f, 0f ), new Vector3( 0.2f, 0.07f, 0.08f ), k.Mat( "M_Wood_Dark" ) );
            Prim( g, PrimitiveType.Cylinder, "Face", new Vector3( 0f, 0.085f, 0.041f ), new Vector3( 0.09f, 0.002f, 0.09f ), k.Mat( "M_Pillow" ), Quaternion.Euler( 90f, 0f, 0f ) );
            // Stopped at 3:17.
            Prim( g, PrimitiveType.Cube, "Hour", new Vector3( 0.012f, 0.085f, 0.044f ), new Vector3( 0.025f, 0.004f, 0.001f ), k.Mat( "M_Dark" ), Quaternion.Euler( 0f, 0f, -5f ) );
            Prim( g, PrimitiveType.Cube, "Minute", new Vector3( 0.008f, 0.076f, 0.045f ), new Vector3( 0.004f, 0.036f, 0.001f ), k.Mat( "M_Dark" ), Quaternion.Euler( 0f, 0f, 25f ) );
        }

        /// <summary>The figurine on the study shelf that faces the wall.</summary>
        public static void TurnedFigurine( Transform bookcase, Kit kit, Vector3 localAt ) {
            var contents = bookcase.Find( "Contents" );
            Transform sideA = bookcase.Find( "Side_A" ), sideB = bookcase.Find( "Side_B" ), back = bookcase.Find( "Back" );
            Vector3 W = Mathf.Abs( sideB.localPosition.x - sideA.localPosition.x ) > 0.01f ? Vector3.right : Vector3.forward;
            Vector3 D = W == Vector3.right ? ( back.localPosition.z < 0f ? Vector3.forward : Vector3.back ) : ( back.localPosition.x < 0f ? Vector3.right : Vector3.left );
            Duck( contents, kit, localAt, W, D, turned: true );
        }

        static Vector3 Abs( Vector3 v ) => new( Mathf.Abs( v.x ), Mathf.Abs( v.y ), Mathf.Abs( v.z ) );

        // ---- The books' combined mesh ----

        class BookMesh {
            readonly List<Vector3> v = new(); readonly List<Vector2> uv = new(); readonly List<int> tri = new();

            // A book centred at c: thickness along T, height along H, depth along Dd (the spine faces +Dd).
            public void Book( Vector3 c, Vector3 T, Vector3 H, Vector3 Dd, float t, float h, float d, int cell ) {
                Rect spine = Cell( cell ); Vector2 plain = Plain( cell ); Rect pages = Pages;
                Vector3 Pt( float st, float sh, float sd ) => c + T * ( st * t * 0.5f ) + H * ( sh * h * 0.5f ) + Dd * ( sd * d * 0.5f );
                // Spine (front) and back.
                Face( Pt( -1, -1, 1 ), Pt( 1, -1, 1 ), Pt( -1, 1, 1 ), Pt( 1, 1, 1 ), Dd,
                    new( spine.xMin, spine.yMin ), new( spine.xMax, spine.yMin ), new( spine.xMin, spine.yMax ), new( spine.xMax, spine.yMax ) );
                Face( Pt( -1, -1, -1 ), Pt( 1, -1, -1 ), Pt( -1, 1, -1 ), Pt( 1, 1, -1 ), -Dd, plain, plain, plain, plain );
                // Covers.
                foreach ( float s in new[] { -1f, 1f } ) {
                    Face( Pt( s, -1, -1 ), Pt( s, -1, 1 ), Pt( s, 1, -1 ), Pt( s, 1, 1 ), T * s, plain, plain, plain, plain );
                }
                // Page edges top and bottom: lines run front to back.
                foreach ( float s in new[] { -1f, 1f } ) {
                    Face( Pt( -1, s, -1 ), Pt( -1, s, 1 ), Pt( 1, s, -1 ), Pt( 1, s, 1 ), H * s,
                        new( pages.xMin, pages.yMin ), new( pages.xMax, pages.yMin ), new( pages.xMin, pages.yMax ), new( pages.xMax, pages.yMax ) );
                }
            }

            // Four corners (u0v0, u1v0, u0v1, u1v1), wound to face n.
            void Face( Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud ) {
                int s = v.Count;
                v.AddRange( new[] { a, b, c, d } ); uv.AddRange( new[] { ua, ub, uc, ud } );
                if ( Vector3.Dot( Vector3.Cross( b - a, c - a ), n ) > 0f ) { tri.AddRange( new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 } ); }
                else { tri.AddRange( new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 } ); }
            }

            public Mesh ToMesh( string name ) {
                var m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices( v ); m.SetUVs( 0, uv ); m.SetTriangles( tri, 0 );
                m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
                return m;
            }
        }
    }
}
