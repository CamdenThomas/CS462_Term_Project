using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TroUble.EditorTools {
    /// <summary>
    /// Small helpers for building meshes in the editor: parametric grids, rounded boxes, and saving to an asset
    /// that keeps its GUID when rebuilt (so scene references survive a regenerate).
    /// </summary>
    public class MeshGen {
        public readonly List<Vector3> Verts = new();
        public readonly List<Vector2> Uvs = new();
        public readonly List<int> Tris = new();

        /// <summary>
        /// A grid over (u, v) in [0,1]²: at(u, v) gives the point and its texture coordinate. Front faces are wound so
        /// the normal points along cross(dP/dv, dP/du); flip if it comes out inside-out. doubleSided adds a back copy.
        /// </summary>
        public void Grid( int nu, int nv, Func<float, float, (Vector3 pos, Vector2 uv)> at, bool flip = false ) {
            int start = Verts.Count;
            for ( int j = 0; j <= nv; j++ ) {
                for ( int i = 0; i <= nu; i++ ) {
                    var (p, uv) = at( i / ( float ) nu, j / ( float ) nv );
                    Verts.Add( p ); Uvs.Add( uv );
                }
            }
            for ( int j = 0; j < nv; j++ ) {
                for ( int i = 0; i < nu; i++ ) {
                    int a = start + j * ( nu + 1 ) + i, b = a + 1, c = a + nu + 1, d = c + 1;
                    if ( flip ) { Tris.AddRange( new[] { a, b, c, b, d, c } ); }
                    else { Tris.AddRange( new[] { a, c, b, b, c, d } ); }
                }
            }
        }

        /// <summary>A box of this size (centred), every edge rounded by radius, n subdivisions per face.</summary>
        public void RoundedBox( Vector3 size, float radius, int n, Func<Vector3, Vector3> shape = null ) {
            Vector3 half = size * 0.5f;
            Vector3 inner = new( Mathf.Max( 0f, half.x - radius ), Mathf.Max( 0f, half.y - radius ), Mathf.Max( 0f, half.z - radius ) );
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach ( Vector3 nrm in normals ) {
                // Two axes across the face, chosen so the face winds outward.
                Vector3 a = nrm.x != 0f ? Vector3.forward : Vector3.right;
                Vector3 b = Vector3.Cross( nrm, a );
                Grid( n, n, ( u, v ) => {
                    Vector3 onCube = Vector3.Scale( nrm + a * ( u * 2f - 1f ) + b * ( v * 2f - 1f ), half );
                    Vector3 clamped = new( Mathf.Clamp( onCube.x, -inner.x, inner.x ), Mathf.Clamp( onCube.y, -inner.y, inner.y ), Mathf.Clamp( onCube.z, -inner.z, inner.z ) );
                    Vector3 dir = onCube - clamped;
                    Vector3 p = dir.sqrMagnitude < 1e-10f ? onCube : clamped + dir.normalized * radius;
                    if ( shape != null ) { p = shape( p ); }
                    Vector2 uv = new( Vector3.Dot( p, a ), Vector3.Dot( p, b ) );
                    return ( p, uv );
                }, flip: true );
            }
        }

        /// <summary>Weld duplicate positions (the rounded-box seams) so normals come out smooth.</summary>
        public Mesh ToMesh( string name, bool doubleSided = false, bool weld = false ) {
            var verts = new List<Vector3>( Verts ); var uvs = new List<Vector2>( Uvs ); var tris = new List<int>( Tris );
            if ( weld ) {
                var map = new Dictionary<Vector3Int, int>();
                var remap = new int[verts.Count];
                var nv = new List<Vector3>(); var nuv = new List<Vector2>();
                for ( int i = 0; i < verts.Count; i++ ) {
                    var key = Vector3Int.RoundToInt( verts[i] * 10000f );
                    if ( !map.TryGetValue( key, out int idx ) ) { idx = nv.Count; map[key] = idx; nv.Add( verts[i] ); nuv.Add( uvs[i] ); }
                    remap[i] = idx;
                }
                for ( int i = 0; i < tris.Count; i++ ) { tris[i] = remap[tris[i]]; }
                verts = nv; uvs = nuv;
            }
            var m = new Mesh { name = name };
            m.indexFormat = verts.Count * ( doubleSided ? 2 : 1 ) > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices( verts ); m.SetUVs( 0, uvs ); m.SetTriangles( tris, 0 );
            m.RecalculateNormals();
            if ( doubleSided ) {
                var n = new List<Vector3>(); m.GetNormals( n );
                int count = verts.Count;
                var v2 = new List<Vector3>( verts ); v2.AddRange( verts );
                var uv2 = new List<Vector2>( uvs ); uv2.AddRange( uvs );
                var n2 = new List<Vector3>( n ); foreach ( var x in n ) { n2.Add( -x ); }
                var t2 = new List<int>( tris );
                for ( int i = 0; i < tris.Count; i += 3 ) { t2.Add( tris[i] + count ); t2.Add( tris[i + 2] + count ); t2.Add( tris[i + 1] + count ); }
                m.Clear();
                m.indexFormat = v2.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
                m.SetVertices( v2 ); m.SetUVs( 0, uv2 ); m.SetNormals( n2 ); m.SetTriangles( t2, 0 );
            }
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Save as an asset, overwriting in place if it exists so its GUID (and every reference) is kept.</summary>
        public static Mesh Save( Mesh mesh, string path ) {
            System.IO.Directory.CreateDirectory( System.IO.Path.GetDirectoryName( path ) );
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>( path );
            if ( existing == null ) { AssetDatabase.CreateAsset( mesh, path ); return mesh; }
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices( mesh.vertices ); existing.SetNormals( mesh.normals ); existing.SetTangents( mesh.tangents );
            existing.SetUVs( 0, mesh.uv ); existing.SetTriangles( mesh.triangles, 0 );
            existing.RecalculateBounds();
            EditorUtility.SetDirty( existing );
            return existing;
        }

        // Smooth value noise, for wrinkles and lumps that stay the same every rebuild.
        public static float Noise( float x, float y, int seed ) {
            int xi = Mathf.FloorToInt( x ), yi = Mathf.FloorToInt( y );
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * ( 3f - 2f * xf ), v = yf * yf * ( 3f - 2f * yf );
            float a = Hash( xi, yi, seed ), b = Hash( xi + 1, yi, seed ), c = Hash( xi, yi + 1, seed ), d = Hash( xi + 1, yi + 1, seed );
            return Mathf.Lerp( Mathf.Lerp( a, b, u ), Mathf.Lerp( c, d, u ), v ) * 2f - 1f;
        }

        public static float Fbm( float x, float y, int seed, int octaves = 3 ) {
            float sum = 0f, amp = 0.5f, f = 1f;
            for ( int i = 0; i < octaves; i++ ) { sum += Noise( x * f, y * f, seed + i * 31 ) * amp; amp *= 0.5f; f *= 2f; }
            return sum;
        }

        private static float Hash( int x, int y, int seed ) {
            unchecked {
                uint h = ( uint ) ( x * 374761393 + y * 668265263 + seed * 2147483647 );
                h = ( h ^ ( h >> 13 ) ) * 1274126177u;
                return ( ( h ^ ( h >> 16 ) ) & 0xFFFFFF ) / ( float ) 0xFFFFFF;
            }
        }
    }
}
