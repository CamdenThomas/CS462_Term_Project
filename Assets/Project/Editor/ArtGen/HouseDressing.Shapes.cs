using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TroUble.EditorTools {
    /// <summary>
    /// Shapes for the props (HouseDressing.Props.cs): surfaces of revolution and lofts between rounded rectangles
    /// (tubs, sinks, toilets, cans, plates, pans), tubes (faucets, handles, hangers), padded boxes (cushions),
    /// lumps (bags, beanbags, clothes), and the little things that fill the kitchen cabinets.
    /// Everything is in meters; UVs are in meters unless a label needs its own.
    /// </summary>
    public static partial class HouseDressing {
        const string PropAsset = MeshDir + "Props.asset";

        // ---- Parts: meshes with placement and material, baked into one mesh (a submesh per material) ----

        sealed class Parts {
            public readonly List<(Mesh mesh, Matrix4x4 m, Material mat)> L = new();
            /// <summary>Where each thing added starts in L: a nested Parts (a can, a box) is one thing.</summary>
            public readonly List<int> G = new();
            public void Add( Mesh mesh, Material mat, Vector3 pos ) => Add( mesh, mat, pos, Quaternion.identity );
            public void Add( Mesh mesh, Material mat, Vector3 pos, Quaternion rot, Vector3? scale = null ) {
                if ( mesh == null || mat == null ) { L0( "null part " + ( mesh == null ? "mesh" : mesh.name ) + " " + ( mat == null ? "mat" : mat.name ) ); return; }
                G.Add( L.Count );
                L.Add( ( mesh, Matrix4x4.TRS( pos, rot, scale ?? Vector3.one ), mat ) );
            }
            public void Add( Parts other, Matrix4x4 m ) {
                if ( other.L.Count == 0 ) { return; }
                G.Add( L.Count );
                foreach ( var p in other.L ) { L.Add( ( p.mesh, m * p.m, p.mat ) ); }
            }
            /// <summary>The bounds of thing g (in these parts' space).</summary>
            public Bounds GroupBounds( int g ) {
                int a = G[g], b = g + 1 < G.Count ? G[g + 1] : L.Count;
                Bounds r = default; bool first = true;
                for ( int i = a; i < b; i++ ) {
                    Bounds mb = L[i].mesh.bounds;
                    for ( int k = 0; k < 8; k++ ) {
                        Vector3 c = new( ( k & 1 ) == 0 ? mb.min.x : mb.max.x, ( k & 2 ) == 0 ? mb.min.y : mb.max.y, ( k & 4 ) == 0 ? mb.min.z : mb.max.z );
                        Vector3 w = L[i].m.MultiplyPoint3x4( c );
                        if ( first ) { r = new Bounds( w, Vector3.zero ); first = false; } else { r.Encapsulate( w ); }
                    }
                }
                return r;
            }
            /// <summary>Slide thing g by d.</summary>
            public void MoveGroup( int g, Vector3 d ) {
                int a = G[g], b = g + 1 < G.Count ? G[g + 1] : L.Count;
                var t = Matrix4x4.Translate( d );
                for ( int i = a; i < b; i++ ) { var e = L[i]; L[i] = ( e.mesh, t * e.m, e.mat ); }
            }
            public void Add( Parts other, Vector3 pos, Quaternion rot ) => Add( other, Matrix4x4.TRS( pos, rot, Vector3.one ) );
        }
        static void L0( string s ) => L( s );

        static readonly Dictionary<string, Mesh> shapes = new();
        static Mesh S( string key, Func<Mesh> make ) {
            if ( !shapes.TryGetValue( key, out var m ) || m == null ) { m = make(); m.name = key; shapes[key] = m; }
            return m;
        }

        static (Mesh, Material[]) Bake( string name, Parts parts, Matrix4x4 root ) {
            var mats = parts.L.Select( p => p.mat ).Distinct().ToList();
            var subs = new List<Mesh>();
            foreach ( var mat in mats ) {
                var ci = parts.L.Where( p => p.mat == mat ).Select( p => new CombineInstance { mesh = p.mesh, transform = root * p.m } ).ToArray();
                var sm = new Mesh { indexFormat = IndexFormat.UInt32 };
                sm.CombineMeshes( ci, true, true );
                subs.Add( sm );
            }
            int verts = subs.Sum( s => s.vertexCount );
            var mesh = new Mesh { name = name, indexFormat = verts < 65000 ? IndexFormat.UInt16 : IndexFormat.UInt32 };
            mesh.CombineMeshes( subs.Select( s => new CombineInstance { mesh = s, transform = Matrix4x4.identity } ).ToArray(), false, false );
            foreach ( var s in subs ) { Object.DestroyImmediate( s ); }
            mesh.RecalculateBounds();
            return ( mesh, mats.ToArray() );
        }

        // Save into Props.asset, in place if a mesh of that name is already there (references survive a rebuild).
        static Mesh Keep( Mesh mesh ) {
            if ( AssetDatabase.LoadMainAssetAtPath( PropAsset ) == null ) { AssetDatabase.CreateAsset( new Mesh { name = "Props" }, PropAsset ); }
            var existing = AssetDatabase.LoadAllAssetsAtPath( PropAsset ).OfType<Mesh>().FirstOrDefault( m => m.name == mesh.name && !AssetDatabase.IsMainAsset( m ) );
            if ( existing == null ) { AssetDatabase.AddObjectToAsset( mesh, PropAsset ); return mesh; }
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices( mesh.vertices ); existing.SetNormals( mesh.normals ); existing.SetTangents( mesh.tangents ); existing.SetUVs( 0, mesh.uv );
            existing.subMeshCount = mesh.subMeshCount;
            for ( int i = 0; i < mesh.subMeshCount; i++ ) { existing.SetTriangles( mesh.GetTriangles( i ), i ); }
            existing.RecalculateBounds();
            EditorUtility.SetDirty( existing );
            Object.DestroyImmediate( mesh );
            return existing;
        }

        /// <summary>A new child "Model_key" of host holding the parts (positions in host space). Replaces an old one.</summary>
        static GameObject Place( Transform host, string key, Parts parts, bool shadows = true ) {
            if ( host == null ) { L( "no host for " + key ); return null; }
            var old = host.Find( "Model_" + key );
            if ( old != null ) { Object.DestroyImmediate( old.gameObject ); }
            if ( parts.L.Count == 0 ) { return null; }
            Vector3 s = host.lossyScale;
            var inv = Matrix4x4.Scale( new Vector3( 1f / s.x, 1f / s.y, 1f / s.z ) );
            var (mesh, mats) = Bake( key + "_" + StableHash( PathOf( host ) ).ToString( "x8" ), parts, inv );
            var go = new GameObject( "Model_" + key );
            go.transform.SetParent( host, false );
            go.layer = host.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = Keep( mesh );
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            if ( !shadows ) { r.shadowCastingMode = ShadowCastingMode.Off; }
            var flags = GameObjectUtility.GetStaticEditorFlags( host.gameObject ) & ( StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic );
            GameObjectUtility.SetStaticEditorFlags( go, flags );
            return go;
        }

        /// <summary>Give t's own renderer these parts instead (positions in t's space, in meters, whatever t's scale).</summary>
        static void Swap( Transform t, string key, Parts parts ) {
            if ( t == null ) { L( "no swap target for " + key ); return; }
            var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
            if ( mf == null || mr == null ) { L( "swap: no renderer on " + t.name ); return; }
            Vector3 s = t.localScale;
            var inv = Matrix4x4.Scale( new Vector3( 1f / s.x, 1f / s.y, 1f / s.z ) );
            var (mesh, mats) = Bake( key + "_" + StableHash( PathOf( t ) ).ToString( "x8" ), parts, inv );
            mf.sharedMesh = Keep( mesh );
            mr.sharedMaterials = mats;
            mr.enabled = true;
        }

        static void Hide( Transform host, params string[] names ) {
            if ( host == null ) { return; }
            foreach ( string n in names ) {
                var t = host.Find( n );
                if ( t == null ) { L( "hide: no " + host.name + "/" + n ); continue; }
                foreach ( var r in t.GetComponents<Renderer>() ) { r.enabled = false; }
            }
        }

        static void HideAll( Transform t ) {
            if ( t == null ) { return; }
            foreach ( var r in t.GetComponentsInChildren<Renderer>( true ) ) { r.enabled = false; }
        }

        // ---- Mesh finishing ----

        static Mesh Finish( MeshGen g, bool twoSided = false, float smoothAngle = 60f ) {
            var m = new Mesh { indexFormat = g.Verts.Count * 2 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices( g.Verts ); m.SetUVs( 0, g.Uvs ); m.SetTriangles( g.Tris, 0 );
            m.RecalculateNormals();
            SmoothSeams( m, smoothAngle );
            if ( twoSided ) {
                var v = m.vertices; var uv = m.uv; var n = m.normals; var t = m.triangles;
                int c = v.Length;
                var v2 = v.Concat( v ).ToArray(); var uv2 = uv.Concat( uv ).ToArray(); var n2 = n.Concat( n.Select( x => -x ) ).ToArray();
                var t2 = new List<int>( t );
                for ( int i = 0; i < t.Length; i += 3 ) { t2.Add( t[i] + c ); t2.Add( t[i + 2] + c ); t2.Add( t[i + 1] + c ); }
                m.Clear();
                m.indexFormat = v2.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
                m.vertices = v2; m.uv = uv2; m.normals = n2; m.SetTriangles( t2, 0 );
            }
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        // Vertices that share a position (a lathe's seam, a rounded box's face edges) get one normal, unless the
        // surfaces meet at a real edge.
        static void SmoothSeams( Mesh m, float maxAngle ) {
            var v = m.vertices; var n = m.normals;
            var groups = new Dictionary<Vector3Int, List<int>>();
            for ( int i = 0; i < v.Length; i++ ) {
                var k = Vector3Int.RoundToInt( v[i] * 20000f );
                if ( !groups.TryGetValue( k, out var l ) ) { groups[k] = l = new List<int>(); }
                l.Add( i );
            }
            float cos = Mathf.Cos( maxAngle * Mathf.Deg2Rad );
            var o = ( Vector3[] ) n.Clone();
            foreach ( var l in groups.Values ) {
                if ( l.Count < 2 ) { continue; }
                foreach ( int i in l ) {
                    Vector3 sum = Vector3.zero;
                    foreach ( int j in l ) { if ( Vector3.Dot( n[i], n[j] ) >= cos ) { sum += n[j]; } }
                    if ( sum.sqrMagnitude > 1e-8f ) { o[i] = sum.normalized; }
                }
            }
            m.normals = o;
        }

        // ---- Lofts between rings: circles, ellipses and rounded rectangles stacked up a profile ----

        struct Ring { public float hx, hz, r, y, cx, cz; public bool ell; }
        static Ring Rg( float hx, float hz, float r, float y, float cx = 0f, float cz = 0f ) => new() { hx = hx, hz = hz, r = Mathf.Min( r, Mathf.Min( hx, hz ) ), y = y, cx = cx, cz = cz };
        static Ring El( float hx, float hz, float y, float cx = 0f, float cz = 0f ) => new() { hx = hx, hz = hz, y = y, ell = true, cx = cx, cz = cz };
        static Ring Ci( float r, float y ) => Rg( r, r, r, y );

        static Vector3 RingAt( Ring g, float th ) {
            float c = Mathf.Cos( th ), s = Mathf.Sin( th );
            if ( g.ell ) { return new Vector3( g.cx + g.hx * c, g.y, g.cz + g.hz * s ); }
            float ix = Mathf.Max( 0f, g.hx - g.r ), iz = Mathf.Max( 0f, g.hz - g.r );
            float sx = Mathf.Abs( c ) < 1e-4f ? 0f : Mathf.Sign( c ), sz = Mathf.Abs( s ) < 1e-4f ? 0f : Mathf.Sign( s );
            return new Vector3( g.cx + sx * ix + g.r * c, g.y, g.cz + sz * iz + g.r * s );
        }

        /// <summary>A surface through the rings in order (bottom to top on the outside, then down the inside: normals face
        /// out of the solid). uv(u around 0..1, ring, length along the profile) overrides the metric UVs.</summary>
        static Mesh Loft( IList<Ring> rings, int seg = 32, bool twoSided = false, Func<float, Ring, float, Vector2> uv = null, float smooth = 60f ) {
            int n = rings.Count;
            var len = new float[n];
            for ( int j = 1; j < n; j++ ) { len[j] = len[j - 1] + Vector3.Distance( RingAt( rings[j - 1], 0.785f ), RingAt( rings[j], 0.785f ) ); }
            float circ = Mathf.PI * ( rings.Max( r => r.hx ) + rings.Max( r => r.hz ) );
            var g = new MeshGen();
            g.Grid( seg, n - 1, ( u, v ) => {
                int j = Mathf.RoundToInt( v * ( n - 1 ) );
                Vector3 p = RingAt( rings[j], u * Mathf.PI * 2f );
                return ( p, uv != null ? uv( u, rings[j], len[j] ) : new Vector2( u * circ, len[j] ) );
            } );
            return Finish( g, twoSided, smooth );
        }

        static Mesh Lathe( float[] ry, int seg = 32, bool twoSided = false, float smooth = 60f ) {
            var rings = new List<Ring>();
            for ( int i = 0; i < ry.Length; i += 2 ) { rings.Add( Ci( ry[i], ry[i + 1] ) ); }
            return Loft( rings, seg, twoSided, null, smooth );
        }

        // ---- Tubes along a path ----

        static Mesh Tube( IList<Vector3> path, float rad, int seg = 10, bool caps = true, float rad1 = -1f ) {
            int n = path.Count;
            var T = new Vector3[n]; var N = new Vector3[n]; var len = new float[n];
            for ( int i = 0; i < n; i++ ) { T[i] = ( path[Mathf.Min( i + 1, n - 1 )] - path[Mathf.Max( i - 1, 0 )] ).normalized; }
            N[0] = Vector3.Cross( T[0], Mathf.Abs( T[0].y ) < 0.9f ? Vector3.up : Vector3.right ).normalized;
            for ( int i = 1; i < n; i++ ) {
                N[i] = ( N[i - 1] - Vector3.Dot( N[i - 1], T[i] ) * T[i] ).normalized;
                len[i] = len[i - 1] + Vector3.Distance( path[i - 1], path[i] );
            }
            float R( int j ) => rad1 < 0f ? rad : Mathf.Lerp( rad, rad1, len[j] / Mathf.Max( 1e-5f, len[n - 1] ) );
            var g = new MeshGen();
            g.Grid( seg, n - 1, ( u, v ) => {
                int j = Mathf.RoundToInt( v * ( n - 1 ) );
                float th = u * Mathf.PI * 2f;
                Vector3 B = Vector3.Cross( N[j], T[j] );
                return ( path[j] + ( N[j] * Mathf.Cos( th ) + B * Mathf.Sin( th ) ) * R( j ), new Vector2( u * Mathf.PI * 2f * rad, len[j] ) );
            } );
            if ( caps ) {
                foreach ( int end in new[] { 0, n - 1 } ) {
                    int c0 = g.Verts.Count;
                    g.Verts.Add( path[end] ); g.Uvs.Add( Vector2.zero );
                    Vector3 B = Vector3.Cross( N[end], T[end] );
                    for ( int i = 0; i <= seg; i++ ) {
                        float th = i / ( float ) seg * Mathf.PI * 2f;
                        g.Verts.Add( path[end] + ( N[end] * Mathf.Cos( th ) + B * Mathf.Sin( th ) ) * R( end ) );
                        g.Uvs.Add( new Vector2( Mathf.Cos( th ), Mathf.Sin( th ) ) * R( end ) );
                    }
                    for ( int i = 0; i < seg; i++ ) {
                        if ( end == 0 ) { g.Tris.AddRange( new[] { c0, c0 + 1 + i, c0 + 2 + i } ); }
                        else { g.Tris.AddRange( new[] { c0, c0 + 2 + i, c0 + 1 + i } ); }
                    }
                }
            }
            return Finish( g );
        }

        static List<Vector3> Arc( Vector3 c, Vector3 a, Vector3 b, float r, float from, float to, int n ) {
            var l = new List<Vector3>();
            for ( int i = 0; i <= n; i++ ) {
                float t = Mathf.Lerp( from, to, i / ( float ) n ) * Mathf.Deg2Rad;
                l.Add( c + ( a * Mathf.Cos( t ) + b * Mathf.Sin( t ) ) * r );
            }
            return l;
        }

        static Mesh Ring3( float r, float tube, int seg = 16 ) {
            var path = Arc( Vector3.zero, Vector3.right, Vector3.forward, r, 0f, 360f, seg );
            return Tube( path, tube, 6, false );
        }

        // ---- Boxes, cushions, lumps ----

        static Mesh RBox( Vector3 size, float r, int n = 3, Func<Vector3, Vector3> shape = null ) {
            var g = new MeshGen();
            g.RoundedBox( size, Mathf.Max( 0.0005f, Mathf.Min( r, Mathf.Min( size.x, Mathf.Min( size.y, size.z ) ) * 0.49f ) ), n, shape );
            return Finish( g );
        }

        /// <summary>A padded box: rounded, every face pushed out in the middle by bulge (per axis).</summary>
        static Mesh Pillow( Vector3 size, float r, Vector3 bulge, int n = 8, Func<Vector3, Vector3> after = null ) {
            Vector3 h = size * 0.5f;
            return RBox( size, r, n, p => {
                Vector3 q = new( Mathf.Clamp( p.x / h.x, -1f, 1f ), Mathf.Clamp( p.y / h.y, -1f, 1f ), Mathf.Clamp( p.z / h.z, -1f, 1f ) );
                p.x += Mathf.Sign( p.x ) * bulge.x * ( 1f - q.y * q.y ) * ( 1f - q.z * q.z );
                p.y += Mathf.Sign( p.y ) * bulge.y * ( 1f - q.x * q.x ) * ( 1f - q.z * q.z );
                p.z += Mathf.Sign( p.z ) * bulge.z * ( 1f - q.x * q.x ) * ( 1f - q.y * q.y );
                return after != null ? after( p ) : p;
            } );
        }

        /// <summary>A sphere of these radii, pushed about by noise (amount, scale), flat below floorY (local).</summary>
        static Mesh Lump( Vector3 radii, int seed, float amount, float freq, float floorY = -9f, Func<Vector3, Vector3, Vector3> shape = null, int nu = 28, int nv = 18 ) {
            var g = new MeshGen();
            g.Grid( nu, nv, ( u, v ) => {
                float th = u * Mathf.PI * 2f, ph = v * Mathf.PI;
                Vector3 d = new( Mathf.Sin( ph ) * Mathf.Cos( th ), -Mathf.Cos( ph ), Mathf.Sin( ph ) * Mathf.Sin( th ) );
                float k = 1f + amount * ( MeshGen.Noise( d.x * freq + 11f, d.y * freq + 3f, seed ) * 0.6f + MeshGen.Noise( d.z * freq + 5f, d.y * freq * 1.3f + 17f, seed + 7 ) * 0.4f );
                Vector3 p = Vector3.Scale( d * k, radii );
                if ( shape != null ) { p = shape( p, d ); }
                if ( p.y < floorY ) { p.y = floorY + ( p.y - floorY ) * 0.05f; }
                return ( p, new Vector2( u * 2f, v ) );
            } );
            return Finish( g, false, 80f );
        }

        // ---- Printed packaging ----

        // A box whose faces show the box art: front and back the cell's front, the sides and ends its side strip.
        static Mesh PrintedBox( int kind, Vector3 size ) {
            var m = RBox( size, 0.0015f, 1 );
            int col = kind % 4, row = kind / 4;
            float u0 = col * 0.25f, u1 = u0 + 0.2f, us = u1 + 0.05f, v0 = row * 0.5f, v1 = v0 + 0.5f;
            var v = m.vertices; var n = m.normals; var uv = new Vector2[v.Length];
            Vector3 h = size * 0.5f;
            for ( int i = 0; i < v.Length; i++ ) {
                Vector3 q = new( v[i].x / h.x * 0.5f + 0.5f, v[i].y / h.y * 0.5f + 0.5f, v[i].z / h.z * 0.5f + 0.5f );
                Vector3 a = new( Mathf.Abs( n[i].x ), Mathf.Abs( n[i].y ), Mathf.Abs( n[i].z ) );
                if ( a.z >= a.x && a.z >= a.y ) { float x = n[i].z < 0f ? q.x : 1f - q.x; uv[i] = new Vector2( Mathf.Lerp( u0, u1, x ), Mathf.Lerp( v0, v1, q.y ) ); }
                else if ( a.x >= a.y ) { float z = n[i].x > 0f ? q.z : 1f - q.z; uv[i] = new Vector2( Mathf.Lerp( u1, us, z ), Mathf.Lerp( v0, v1, q.y ) ); }
                else { uv[i] = new Vector2( Mathf.Lerp( u1, us, q.x ), Mathf.Lerp( v0 + 0.01f, v0 + 0.06f, q.z ) ); }
            }
            m.uv = uv;
            m.RecalculateTangents();
            return m;
        }

        static readonly Vector3[] BoxSizes = {
            new( 0.19f, 0.28f, 0.07f ), new( 0.19f, 0.27f, 0.07f ), new( 0.12f, 0.19f, 0.06f ), new( 0.15f, 0.1f, 0.04f ),
            new( 0.2f, 0.22f, 0.07f ), new( 0.19f, 0.14f, 0.06f ), new( 0.16f, 0.14f, 0.05f ), new( 0.16f, 0.25f, 0.06f ),
        };

        static Parts Can( int kind, bool tuna = false ) {
            float r = tuna ? 0.043f : 0.038f, h = tuna ? 0.045f : 0.112f, y0 = 0.007f, y1 = h - 0.007f;
            string k = "can" + kind + ( tuna ? "t" : "" );
            float v0 = kind / 8f, v1 = ( kind + 1 ) / 8f;
            var rings = tuna ? new[] { Ci( r, y0 ), Ci( r, y1 ) }
                : new[] { Ci( r, y0 ), Ci( r, 0.03f ), Ci( r + 0.0012f, 0.034f ), Ci( r, 0.038f ), Ci( r, 0.074f ), Ci( r + 0.0012f, 0.078f ), Ci( r, 0.082f ), Ci( r, y1 ) };
            Mesh label = S( k + "_l", () => Loft( rings, 32, false, ( u, g, l ) => new Vector2( u, Mathf.Lerp( v0, v1, Mathf.InverseLerp( y0, y1, g.y ) * 0.8f + 0.1f ) ) ) );
            Mesh ends = S( ( tuna ? "cant" : "can" ) + "_e", () => {
                var g = new MeshGen();
                var bottom = Lathe( new[] { 0f, 0.003f, r - 0.005f, 0.003f, r - 0.003f, 0f, r + 0.001f, 0.003f, r, y0 } );
                var top = Lathe( new[] { r, y1, r + 0.0012f, h - 0.002f, r - 0.0008f, h, r - 0.004f, h - 0.002f, r - 0.005f, h - 0.0035f, 0f, h - 0.0035f } );
                var p = new Parts();
                p.Add( bottom, made["MH_Tin"], Vector3.zero ); p.Add( top, made["MH_Tin"], Vector3.zero );
                var (mm, _) = Bake( "x", p, Matrix4x4.identity );
                return mm;
            } );
            var parts = new Parts();
            parts.Add( label, made["Labels_Cans"], Vector3.zero );
            parts.Add( ends, made["MH_Tin"], Vector3.zero );
            return parts;
        }

        static Parts Box( int kind, float scale = 1f ) {
            var p = new Parts();
            Vector3 size = BoxSizes[kind] * scale;
            p.Add( S( "box" + kind + "_" + scale.ToString( "F2" ), () => PrintedBox( kind, size ) ), made["Labels_Boxes"], new Vector3( 0f, size.y * 0.5f, 0f ) );
            return p;
        }

        static Mesh GlassMesh() => S( "glass", () => Lathe( new[] { 0f, 0f, 0.029f, 0f, 0.031f, 0.003f, 0.036f, 0.11f, 0.0335f, 0.11f, 0.0315f, 0.014f, 0f, 0.012f }, 24, false, 40f ) );
        static Mesh MugMesh() => S( "mug", () => {
            var body = Lathe( new[] { 0f, 0f, 0.037f, 0f, 0.04f, 0.004f, 0.041f, 0.094f, 0.0375f, 0.095f, 0.036f, 0.009f, 0f, 0.008f }, 24, false, 40f );
            var handle = Tube( Arc( new Vector3( 0.041f, 0.05f, 0f ), Vector3.up, Vector3.right, 0.026f, -80f, 80f, 10 ), 0.006f, 8, false );
            var p = new Parts(); p.Add( body, made["MH_Porcelain"], Vector3.zero ); p.Add( handle, made["MH_Porcelain"], Vector3.zero );
            var (m, _) = Bake( "x", p, Matrix4x4.identity ); return m;
        } );
        static Mesh PlateMesh( float r ) => S( "plate" + r.ToString( "F3" ), () => Lathe( new[] { 0f, 0.004f, 0.05f, 0.004f, 0.052f, 0f, 0.057f, 0f, 0.059f, 0.004f, 0.08f, 0.008f, r * 0.95f, 0.02f, r, 0.024f, r - 0.004f, 0.026f, r * 0.92f, 0.021f, 0.08f, 0.011f, 0f, 0.011f }, 36, false, 35f ) );
        static Mesh PlateBand( float r ) => S( "plateband" + r.ToString( "F3" ), () => Lathe( new[] { r - 0.0045f, 0.0252f, r - 0.009f, 0.0228f }, 36 ) );
        static Mesh BowlMesh() => S( "bowl", () => Lathe( new[] { 0f, 0f, 0.03f, 0f, 0.032f, 0.006f, 0.068f, 0.03f, 0.078f, 0.058f, 0.0745f, 0.06f, 0.065f, 0.032f, 0.028f, 0.009f, 0f, 0.009f }, 32, false, 35f ) );

        static Parts Plates( int n, float r = 0.125f, bool band = true ) {
            var p = new Parts();
            for ( int i = 0; i < n; i++ ) {
                Vector3 at = new( Mathf.Sin( i * 2.1f ) * 0.002f, i * 0.0145f, Mathf.Cos( i * 1.7f ) * 0.002f );
                p.Add( PlateMesh( r ), made["MH_Porcelain"], at );
                if ( band ) { p.Add( PlateBand( r ), made["MH_PlateBand"], at ); }
            }
            return p;
        }

        static Parts Bowls( int n ) {
            var p = new Parts();
            for ( int i = 0; i < n; i++ ) { p.Add( BowlMesh(), made["MH_Porcelain"], new Vector3( 0f, i * 0.018f, 0f ) ); }
            return p;
        }

        static Parts Glass( bool upsideDown ) {
            var p = new Parts();
            p.Add( GlassMesh(), made["MH_Glass"], upsideDown ? new Vector3( 0f, 0.11f, 0f ) : Vector3.zero, upsideDown ? Quaternion.Euler( 180f, 0f, 0f ) : Quaternion.identity );
            return p;
        }

        static Parts Mug( string mat, float yaw ) {
            var p = new Parts();
            p.Add( MugMesh(), made[mat], Vector3.zero, Quaternion.Euler( 0f, yaw, 0f ) );
            return p;
        }

        // A frying pan: steel outside, black inside, the handle along +x.
        static Parts Pan( float r = 0.12f ) {
            var p = new Parts();
            p.Add( S( "pan_o" + r, () => Lathe( new[] { 0f, 0f, r * 0.78f, 0f, r * 0.82f, 0.004f, r, 0.045f, r - 0.0015f, 0.047f }, 36 ) ), made["MH_Steel"], Vector3.zero );
            p.Add( S( "pan_i" + r, () => Lathe( new[] { r - 0.0015f, 0.047f, r - 0.004f, 0.045f, r * 0.8f - 0.004f, 0.007f, 0f, 0.006f }, 36 ) ), made["MH_Nonstick"], Vector3.zero );
            p.Add( S( "pan_h" + r, () => Tube( new[] { new Vector3( r - 0.01f, 0.038f, 0f ), new Vector3( r + 0.04f, 0.048f, 0f ), new Vector3( r + 0.17f, 0.066f, 0f ) }, 0.012f, 10, true, 0.014f ) ), made["MH_BlackPlastic"], Vector3.zero );
            return p;
        }

        // A saucepan with a copper bottom (and its lid on, sometimes).
        static Parts Saucepan( bool lid = true ) {
            float r = 0.085f, h = 0.1f;
            var p = new Parts();
            p.Add( S( "sauce_o", () => Lathe( new[] { 0f, 0f, r - 0.006f, 0f, r, 0.006f, r, h, r + 0.002f, h + 0.002f, r - 0.002f, h + 0.001f, r - 0.003f, 0.008f, 0f, 0.007f }, 32, false, 40f ) ), made["MH_Steel"], Vector3.zero );
            p.Add( S( "sauce_cu", () => Lathe( new[] { r + 0.0009f, 0.004f, r + 0.0009f, 0.032f }, 32 ) ), made["MH_Copper"], Vector3.zero );
            p.Add( S( "sauce_h", () => Tube( new[] { new Vector3( r - 0.005f, 0.085f, 0f ), new Vector3( r + 0.05f, 0.092f, 0f ), new Vector3( r + 0.18f, 0.105f, 0f ) }, 0.011f, 10, true, 0.013f ) ), made["MH_BlackPlastic"], Vector3.zero );
            if ( lid ) { p.Add( Lid( r + 0.004f ), new Vector3( 0f, h, 0f ), Quaternion.identity ); }
            return p;
        }

        static Parts Lid( float r ) {
            var p = new Parts();
            p.Add( S( "lid" + r.ToString( "F3" ), () => Lathe( new[] { r, 0f, r - 0.004f, 0.006f, r * 0.7f, 0.024f, 0f, 0.031f }, 32, true ) ), made["MH_Steel"], Vector3.zero );
            p.Add( S( "lidknob", () => Lathe( new[] { 0.012f, 0f, 0.014f, 0.012f, 0.018f, 0.018f, 0.016f, 0.024f, 0f, 0.025f }, 16 ) ), made["MH_BlackPlastic"], new Vector3( 0f, 0.029f, 0f ) );
            return p;
        }

        // Flatware, lying flat along +x from the end of the handle.
        static Mesh Knife() => S( "knife", () => {
            var p = new Parts();
            p.Add( Pillow( new Vector3( 0.095f, 0.01f, 0.017f ), 0.004f, new Vector3( 0f, 0.001f, 0.001f ), 4 ), made["MH_Silver"], new Vector3( 0.0475f, 0.005f, 0f ) );
            p.Add( RBox( new Vector3( 0.11f, 0.0016f, 0.019f ), 0.0007f, 4, q => { float t = Mathf.InverseLerp( -0.02f, 0.055f, q.x ); q.z = q.z * Mathf.Lerp( 1f, 0.15f, t * t ) + 0.006f * t * t; return q; } ), made["MH_Silver"], new Vector3( 0.15f, 0.004f, 0f ) );
            var (m, _) = Bake( "x", p, Matrix4x4.identity ); return m;
        } );
        static Mesh Fork() => S( "fork", () => {
            var p = new Parts();
            p.Add( Pillow( new Vector3( 0.11f, 0.006f, 0.015f ), 0.0028f, new Vector3( 0f, 0.0008f, 0f ), 4 ), made["MH_Silver"], new Vector3( 0.055f, 0.003f, 0f ) );
            p.Add( RBox( new Vector3( 0.035f, 0.004f, 0.009f ), 0.0015f, 2 ), made["MH_Silver"], new Vector3( 0.12f, 0.004f, 0f ) );
            p.Add( RBox( new Vector3( 0.022f, 0.003f, 0.024f ), 0.001f, 2 ), made["MH_Silver"], new Vector3( 0.145f, 0.006f, 0f ) );
            for ( int i = 0; i < 4; i++ ) { p.Add( RBox( new Vector3( 0.036f, 0.0025f, 0.0035f ), 0.001f, 1 ), made["MH_Silver"], new Vector3( 0.173f, 0.008f, -0.009f + i * 0.006f ), Quaternion.Euler( 0f, 0f, 6f ) ); }
            var (m, _) = Bake( "x", p, Matrix4x4.identity ); return m;
        } );
        static Mesh Spoon() => S( "spoon", () => {
            var p = new Parts();
            p.Add( Pillow( new Vector3( 0.12f, 0.006f, 0.014f ), 0.0028f, new Vector3( 0f, 0.0008f, 0f ), 4 ), made["MH_Silver"], new Vector3( 0.06f, 0.003f, 0f ) );
            p.Add( Loft( new[] { El( 0.001f, 0.001f, 0f ), El( 0.016f, 0.011f, 0.002f ), El( 0.025f, 0.018f, 0.006f ), El( 0.028f, 0.02f, 0.009f ) }, 20, true ), made["MH_Silver"], new Vector3( 0.15f, 0.001f, 0f ) );
            var (m, _) = Bake( "x", p, Matrix4x4.identity ); return m;
        } );

        /// <summary>Loose flatware heaped in an area (half sizes hx, hz round c), as if dumped in a drawer.</summary>
        static Parts Heap( Vector3 c, float hx, float hz, int count, int seed, float yaw0 = 0f ) {
            var p = new Parts();
            var rng = new System.Random( seed );
            float R() => ( float ) rng.NextDouble();
            var cells = new Dictionary<Vector2Int, float>();
            for ( int i = 0; i < count; i++ ) {
                // Denser in the middle.
                float x = ( R() + R() - 1f ) * hx, z = ( R() + R() - 1f ) * hz;
                var cell = new Vector2Int( Mathf.FloorToInt( x / 0.05f ), Mathf.FloorToInt( z / 0.05f ) );
                cells.TryGetValue( cell, out float hgt );
                cells[cell] = hgt + 0.0045f;
                Mesh m = ( i % 3 ) switch { 0 => Fork(), 1 => Spoon(), _ => Knife() };
                float yaw = yaw0 + ( R() - 0.5f ) * 140f + ( R() > 0.5f ? 180f : 0f );
                var rot = Quaternion.Euler( ( R() - 0.5f ) * 10f, yaw, ( R() - 0.5f ) * 12f );
                // Centered on the piece's middle, not its handle end.
                Vector3 at = c + new Vector3( x, hgt, z ) - rot * new Vector3( 0.095f, 0f, 0f );
                p.Add( m, made["MH_Silver"], at, rot );
            }
            return p;
        }

        // An empty plastic flatware organizer (the flatware is everywhere but in it).
        static Parts Organizer() {
            var p = new Parts();
            Material m = made["MH_Almond"];
            p.Add( RBox( new Vector3( 0.3f, 0.006f, 0.36f ), 0.003f ), m, new Vector3( 0f, 0.003f, 0f ) );
            foreach ( float x in new[] { -0.149f, 0.149f } ) { p.Add( RBox( new Vector3( 0.004f, 0.045f, 0.36f ), 0.0015f ), m, new Vector3( x, 0.0225f, 0f ) ); }
            foreach ( float z in new[] { -0.179f, 0.179f, -0.08f } ) { p.Add( RBox( new Vector3( 0.3f, 0.045f, 0.004f ), 0.0015f ), m, new Vector3( 0f, 0.0225f, z ) ); }
            foreach ( float x in new[] { -0.075f, 0f, 0.075f } ) { p.Add( RBox( new Vector3( 0.004f, 0.04f, 0.26f ), 0.0015f ), m, new Vector3( x, 0.02f, 0.05f ) ); }
            return p;
        }

        static Parts Ladle() {
            var p = new Parts();
            p.Add( S( "ladle_b", () => Lathe( new[] { 0f, 0f, 0.03f, 0.008f, 0.042f, 0.035f, 0.041f, 0.037f, 0f, 0.004f }, 20, true ) ), made["MH_Steel"], Vector3.zero, Quaternion.Euler( 0f, 0f, 75f ) );
            p.Add( S( "ladle_h", () => Tube( new[] { new Vector3( 0.035f, 0.035f, 0f ), new Vector3( 0.1f, 0.04f, 0f ), new Vector3( 0.28f, 0.035f, 0f ), new Vector3( 0.3f, 0.045f, 0f ) }, 0.005f, 8 ) ), made["MH_Steel"], Vector3.zero );
            return p;
        }

        static Parts Spatula() {
            var p = new Parts();
            p.Add( RBox( new Vector3( 0.075f, 0.003f, 0.065f ), 0.004f, 2 ), made["MH_BlackPlastic"], new Vector3( 0.035f, 0.004f, 0f ) );
            p.Add( S( "spat_h", () => Tube( new[] { new Vector3( 0.07f, 0.004f, 0f ), new Vector3( 0.12f, 0.012f, 0f ), new Vector3( 0.3f, 0.014f, 0f ) }, 0.007f, 8 ) ), made["MH_BlackPlastic"], Vector3.zero );
            return p;
        }

        // ---- Faucets ----

        // A two-handle bathroom faucet facing +z from the back of the basin (crystal knobs, very 1990).
        static Parts Centerset() {
            var p = new Parts();
            Material ch = made["MH_Chrome"];
            p.Add( Pillow( new Vector3( 0.16f, 0.022f, 0.055f ), 0.01f, new Vector3( 0f, 0.004f, 0f ), 4 ), ch, new Vector3( 0f, 0.011f, 0f ) );
            p.Add( S( "cs_spout", () => Tube( new[] { new Vector3( 0f, 0.02f, 0f ), new Vector3( 0f, 0.045f, 0.01f ), new Vector3( 0f, 0.05f, 0.05f ), new Vector3( 0f, 0.04f, 0.085f ) }, 0.011f, 10, true, 0.009f ) ), ch, Vector3.zero );
            foreach ( float x in new[] { -0.06f, 0.06f } ) {
                p.Add( S( "cs_stem", () => Lathe( new[] { 0.014f, 0f, 0.012f, 0.012f, 0.008f, 0.016f, 0f, 0.017f }, 16 ) ), ch, new Vector3( x, 0.02f, 0f ) );
                p.Add( S( "cs_knob", () => Lathe( new[] { 0f, 0f, 0.014f, 0.002f, 0.019f, 0.014f, 0.017f, 0.024f, 0f, 0.026f }, 8, false, 20f ) ), made["MH_Glass"], new Vector3( x, 0.034f, 0f ) );
            }
            return p;
        }

        // ---- Shared pieces ----

        static Parts Garment( Material cloth, float len, float width, float thick, int seed ) {
            var p = new Parts();
            // The body: a padded slab, shoulders sloping down from the collar.
            float top = -0.03f;
            p.Add( Pillow( new Vector3( thick, len, width ), thick * 0.45f, new Vector3( thick * 0.25f, 0f, 0f ), 6, q => {
                float s = Mathf.Abs( q.z ) / ( width * 0.5f );
                if ( q.y > len * 0.5f - 0.08f ) { q.y -= 0.07f * s * s; }
                q.x += 0.006f * Mathf.Sin( q.y * 40f + seed ) * ( 1f - Mathf.Abs( q.z ) / width );
                return q;
            } ), cloth, new Vector3( 0f, top - len * 0.5f, 0f ) );
            // Sleeves, hanging at the sides.
            foreach ( float side in new[] { -1f, 1f } ) {
                p.Add( Pillow( new Vector3( thick * 0.8f, len * 0.55f, 0.075f ), thick * 0.35f, new Vector3( thick * 0.2f, 0f, 0.008f ), 4 ), cloth,
                    new Vector3( 0f, top - 0.08f - len * 0.27f, side * ( width * 0.5f + 0.01f ) ), Quaternion.Euler( side * 6f, 0f, 0f ) );
            }
            // The hanger: a wire triangle and a hook over the rod.
            Material wire = made["MH_Chrome"];
            p.Add( S( "hanger", () => {
                var tri = new List<Vector3> { new( 0f, -0.06f, -0.2f ), new( 0f, 0f, 0f ), new( 0f, -0.06f, 0.2f ), new( 0f, -0.065f, 0.19f ), new( 0f, -0.065f, -0.19f ), new( 0f, -0.06f, -0.2f ) };
                var hook = Arc( new Vector3( 0f, 0.035f, 0f ), Vector3.up, Vector3.forward, 0.02f, -180f, 90f, 12 );
                hook.Insert( 0, new Vector3( 0f, 0f, 0f ) );
                var q = new Parts(); q.Add( Tube( tri, 0.0022f, 6, false ), wire, Vector3.zero ); q.Add( Tube( hook, 0.0022f, 6, true ), wire, Vector3.zero );
                var (m, _) = Bake( "x", q, Matrix4x4.identity ); return m;
            } ), wire, new Vector3( 0f, 0f, 0f ) );
            return p;
        }

        // A potted-plant pot: tapered terracotta with a rolled rim, on a saucer. H tall, R across at the rim.
        static Parts Pot( float R, float H ) {
            var p = new Parts();
            float h = H * 0.5f;
            p.Add( S( "pot" + R.ToString( "F3" ) + H.ToString( "F3" ), () => Lathe( new[] {
                0f, -h + 0.004f, R * 0.66f, -h + 0.004f, R * 0.7f, -h, R * 0.72f, -h + 0.01f, R * 0.88f, h - H * 0.2f, R * 0.98f, h - H * 0.2f, R, h - H * 0.18f, R, h - 0.004f,
                R - 0.004f, h, R * 0.9f, h - 0.002f, R * 0.88f, h - H * 0.12f, 0f, h - H * 0.12f }, 32, false, 40f ) ), made["MH_Terracotta"], Vector3.zero );
            p.Add( S( "saucer" + R.ToString( "F3" ), () => Lathe( new[] { 0f, 0f, R * 0.8f, 0f, R * 0.86f, 0.004f, R * 0.95f, 0.022f, R * 0.93f, 0.024f, R * 0.84f, 0.008f, 0f, 0.008f }, 32 ) ), made["MH_Terracotta"], new Vector3( 0f, -h - 0.004f, 0f ) );
            return p;
        }
    }
}
