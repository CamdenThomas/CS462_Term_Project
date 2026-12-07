using System;
using System.Collections.Generic;
using UnityEngine;

namespace TroUble.Environment {
    /// <summary>
    /// Small props built in code instead of from model files: lofted and lathed shapes with smooth normals and
    /// UVs, one submesh per material. Each Build returns plain arrays so the shape can be checked outside Unity.
    /// Units are metres; every prop sits on its origin (y = 0 is what it rests on).
    /// </summary>
    public static class PropMeshes {
        public class Data {
            public Vector3[] Vertices;
            public Vector3[] Normals;
            public Vector2[] Uvs;
            public int[][] Submeshes;
        }

        // ------------------------------------------------------------------ bleach jug
        // A one-gallon jug: a boxy body with rounded corners that narrows at the shoulder to a neck set toward the
        // front, a ridged screw cap, a handle on the back, and a printed label wrapped round the front (-x).
        // Submeshes: 0 white plastic, 1 cap, 2 label (the label texture's full 0..1 UV square).
        public static Data BleachJug() {
            var b = new Builder( 3 );
            const int sides = 48;
            // height, half depth (x), half width (z), squareness, centre x
            float[,] body = {
                { 0.000f, 0.040f, 0.068f, 4.0f, 0.000f },
                { 0.006f, 0.047f, 0.076f, 4.5f, 0.000f },
                { 0.018f, 0.050f, 0.080f, 5.0f, 0.000f },
                { 0.200f, 0.050f, 0.080f, 5.0f, 0.000f },
                { 0.224f, 0.046f, 0.073f, 4.0f, -0.002f },
                { 0.248f, 0.036f, 0.054f, 3.0f, -0.008f },
                { 0.268f, 0.026f, 0.033f, 2.4f, -0.014f },
                { 0.282f, 0.021f, 0.021f, 2.0f, -0.018f },
                { 0.300f, 0.021f, 0.021f, 2.0f, -0.018f },
                { 0.300f, 0.000f, 0.000f, 2.0f, -0.018f },
            };
            var rings = new List<Vector3[]>();
            for ( int i = 0; i < body.GetLength( 0 ); i++ ) {
                rings.Add( SuperRing( body[i, 0], body[i, 1], body[i, 2], body[i, 3], body[i, 4], sides, 0f ) );
            }
            b.Loft( rings, 0, vScale: 1f );
            b.Cap( new Vector3( 0f, 0f, 0f ), rings[0], 0, down: true );

            // The cap: ridged round the side, a soft edge on top.
            const float capX = -0.018f;
            var cap = new List<Vector3[]> {
                Ring( capX, 0.296f, 0.0275f, sides * 2, 30, 0.0012f ),
                Ring( capX, 0.324f, 0.0275f, sides * 2, 30, 0.0012f ),
                Ring( capX, 0.328f, 0.0245f, sides * 2, 0, 0f ),
                Ring( capX, 0.329f, 0.0200f, sides * 2, 0, 0f ),
            };
            b.Loft( cap, 1, vScale: 1f );
            b.Cap( new Vector3( capX, 0.329f, 0f ), cap[cap.Count - 1], 1, down: false );
            b.Cap( new Vector3( capX, 0.296f, 0f ), cap[0], 1, down: true );

            // The handle: a tube looping off the back, both ends sunk into the body.
            b.Tube( new List<Vector3> {
                new( 0.022f, 0.268f, 0f ), new( 0.052f, 0.262f, 0f ), new( 0.077f, 0.240f, 0f ),
                new( 0.085f, 0.205f, 0f ), new( 0.076f, 0.174f, 0f ), new( 0.052f, 0.158f, 0f ), new( 0.036f, 0.154f, 0f ),
            }, 0.0125f, 0.019f, 20, 0, caps: true );

            // The label: a patch of the front face, lifted a hair off it. U runs left to right as you face it.
            const float a0 = Mathf.PI - 1.05f, a1 = Mathf.PI + 1.05f, h0 = 0.040f, h1 = 0.190f;
            const int lu = 48, lv = 6;
            var label = new List<Vector3[]>();
            for ( int j = 0; j <= lv; j++ ) {
                float h = Mathf.Lerp( h0, h1, j / ( float ) lv );
                var ring = new Vector3[lu + 1];
                for ( int i = 0; i <= lu; i++ ) {
                    float t = Mathf.Lerp( a0, a1, i / ( float ) lu );
                    ring[i] = SuperPoint( h, 0.0535f, 0.0835f, 5f, 0f, t );
                }
                label.Add( ring );
            }
            b.Grid( label, 2, flipU: false );
            return b.Done();
        }

        // ------------------------------------------------------------------ hairdryer
        // A 90s hairdryer lying on its side: barrel along +x (nozzle at +x), handle out along -z, a switch on the
        // handle and a strain relief where the cord comes out. It rests on y = 0.
        // Submeshes: 0 body colour, 1 dark plastic (nozzle, back grille, switch, cord boot).
        public static Data Hairdryer() {
            var b = new Builder( 2 );
            const int sides = 40;
            const float cy = 0.046f;   // barrel centre height: it lies on its rim
            // Body: x, radius
            float[,] barrel = {
                { -0.080f, 0.034f }, { -0.078f, 0.041f }, { -0.072f, 0.045f }, { -0.060f, 0.046f },
                { 0.020f, 0.046f }, { 0.045f, 0.043f }, { 0.066f, 0.037f }, { 0.074f, 0.0355f },
            };
            var rings = new List<Vector3[]>();
            for ( int i = 0; i < barrel.GetLength( 0 ); i++ ) { rings.Add( XRing( barrel[i, 0], cy, barrel[i, 1], sides ) ); }
            b.Loft( rings, 0, vScale: 1f );

            // Nozzle: a dark concentrator with a lip, its mouth a dark recess.
            float[,] nozzle = {
                { 0.072f, 0.0345f }, { 0.100f, 0.0305f }, { 0.114f, 0.0300f }, { 0.118f, 0.0315f },
                { 0.121f, 0.0300f }, { 0.121f, 0.0230f }, { 0.112f, 0.0225f }, { 0.112f, 0.0000f },
            };
            rings = new List<Vector3[]>();
            for ( int i = 0; i < nozzle.GetLength( 0 ); i++ ) { rings.Add( XRing( nozzle[i, 0], cy, nozzle[i, 1], sides ) ); }
            b.Loft( rings, 1, vScale: 1f );

            // Back grille: a dark dish with rings pressed into it.
            rings = new List<Vector3[]>();
            float[,] grille = {
                { -0.0790f, 0.0345f }, { -0.0815f, 0.0330f }, { -0.0810f, 0.0280f }, { -0.0820f, 0.0240f },
                { -0.0810f, 0.0190f }, { -0.0820f, 0.0150f }, { -0.0810f, 0.0100f }, { -0.0825f, 0.0000f },
            };
            for ( int i = 0; i < grille.GetLength( 0 ); i++ ) { rings.Add( XRing( grille[i, 0], cy, grille[i, 1], sides ) ); }
            b.Loft( rings, 1, vScale: 1f );

            // Handle: a rounded bar from under the barrel out along -z, tapering a little, capped at the end.
            var handle = new List<Vector3[]>();
            float[,] path = {   // x, y, z, half width (x), half height (y)
                { -0.022f, 0.040f, 0.010f, 0.019f, 0.016f },
                { -0.024f, 0.038f, -0.030f, 0.019f, 0.016f },
                { -0.030f, 0.035f, -0.080f, 0.0185f, 0.0155f },
                { -0.036f, 0.032f, -0.122f, 0.0175f, 0.0148f },
                { -0.037f, 0.032f, -0.130f, 0.0150f, 0.0125f },
                { -0.0375f, 0.032f, -0.1325f, 0.0080f, 0.0070f },
            };
            for ( int i = 0; i < path.GetLength( 0 ); i++ ) {
                handle.Add( ZRing( path[i, 0], path[i, 1], path[i, 2], path[i, 3], path[i, 4], 4f, sides ) );
            }
            b.Loft( handle, 0, vScale: 1f );
            b.Cap( new Vector3( -0.0375f, 0.032f, -0.1325f ), handle[handle.Count - 1], 0, down: false, axis: new Vector3( 0f, 0f, -1f ) );

            // Switch: a little dark slider on top of the handle.
            var sw = new List<Vector3[]>();
            sw.Add( YRing( -0.028f, 0.0490f, -0.062f, 0.0065f, 0.012f, 5f, 24 ) );
            sw.Add( YRing( -0.028f, 0.0535f, -0.062f, 0.0060f, 0.0115f, 5f, 24 ) );
            sw.Add( YRing( -0.028f, 0.0545f, -0.062f, 0.0050f, 0.0100f, 5f, 24 ) );
            b.Loft( sw, 1, vScale: 1f );
            b.Cap( new Vector3( -0.028f, 0.0545f, -0.062f ), sw[2], 1, down: false );

            // Cord boot at the end of the handle.
            b.Tube( new List<Vector3> { new( -0.0375f, 0.032f, -0.125f ), new( -0.0385f, 0.031f, -0.150f ) }, 0.0070f, 0.0070f, 16, 1, caps: true, endRadius: 0.0045f );
            return b.Done();
        }

        // ------------------------------------------------------------------ cord
        /// <summary>A round cord through the points (a smooth curve through every one), capped at both ends.</summary>
        public static Data Cord( IList<Vector3> points, float radius, int sides = 10 ) {
            var b = new Builder( 1 );
            if ( points != null && points.Count >= 2 ) { b.Tube( points, radius, radius, sides, 0, caps: true, samplesPerSpan: 10 ); }
            return b.Done();
        }

        // ------------------------------------------------------------------ shape helpers

        // A superellipse ring round the y axis at height h. squareness 2 = ellipse, higher = boxier.
        private static Vector3[] SuperRing( float h, float a, float bz, float n, float cx, int sides, float start ) {
            var ring = new Vector3[sides + 1];
            for ( int i = 0; i <= sides; i++ ) {
                float t = start + i / ( float ) sides * Mathf.PI * 2f;
                ring[i] = SuperPoint( h, a, bz, n, cx, t );
            }
            return ring;
        }

        private static Vector3 SuperPoint( float h, float a, float bz, float n, float cx, float t ) {
            float c = Mathf.Cos( t ), s = Mathf.Sin( t );
            float e = 2f / n;
            return new Vector3( cx + a * Mathf.Sign( c ) * Mathf.Pow( Mathf.Abs( c ), e ), h, bz * Mathf.Sign( s ) * Mathf.Pow( Mathf.Abs( s ), e ) );
        }

        // A round ring round the y axis, optionally ridged (ridges bumps of depth).
        private static Vector3[] Ring( float cx, float h, float r, int sides, int ridges, float depth ) {
            var ring = new Vector3[sides + 1];
            for ( int i = 0; i <= sides; i++ ) {
                float t = i / ( float ) sides * Mathf.PI * 2f;
                float rr = ridges > 0 ? r + depth * Mathf.Clamp( Mathf.Sin( t * ridges ) * 3f, -1f, 1f ) * 0.5f : r;
                ring[i] = new Vector3( cx + rr * Mathf.Cos( t ), h, rr * Mathf.Sin( t ) );
            }
            return ring;
        }

        // A round ring round the x axis (a lathe along x), centred at height cy.
        private static Vector3[] XRing( float x, float cy, float r, int sides ) {
            var ring = new Vector3[sides + 1];
            for ( int i = 0; i <= sides; i++ ) {
                float t = i / ( float ) sides * Mathf.PI * 2f;
                ring[i] = new Vector3( x, cy + r * Mathf.Cos( t ), r * Mathf.Sin( t ) );
            }
            return ring;
        }

        // A superellipse ring round the z axis (a cross-section of something running along z).
        private static Vector3[] ZRing( float x, float y, float z, float hx, float hy, float n, int sides ) {
            var ring = new Vector3[sides + 1];
            float e = 2f / n;
            for ( int i = 0; i <= sides; i++ ) {
                float t = i / ( float ) sides * Mathf.PI * 2f;
                float c = Mathf.Cos( t ), s = Mathf.Sin( t );
                ring[i] = new Vector3( x + hx * Mathf.Sign( s ) * Mathf.Pow( Mathf.Abs( s ), e ), y + hy * Mathf.Sign( c ) * Mathf.Pow( Mathf.Abs( c ), e ), z );
            }
            return ring;
        }

        // A superellipse ring round the y axis centred at (x, z).
        private static Vector3[] YRing( float x, float y, float z, float hx, float hz, float n, int sides ) {
            var ring = SuperRing( y, hx, hz, n, x, sides, 0f );
            for ( int i = 0; i < ring.Length; i++ ) { ring[i].z += z; }
            return ring;
        }

        // ------------------------------------------------------------------ builder

        private class Builder {
            private readonly List<Vector3> v = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int>[] tris;
            // Groups of vertices that sit on the same spot of a smooth surface (a loft's seam): their normals are averaged.
            private readonly List<(int, int)> welds = new();

            public Builder( int submeshes ) {
                tris = new List<int>[submeshes];
                for ( int i = 0; i < submeshes; i++ ) { tris[i] = new List<int>(); }
            }

            // Rings stacked one after another (each closed: last point = first). Faces point outward when a ring
            // runs counter-clockwise seen from where the rings are heading... in practice: rings built by the
            // helpers above, stacked in increasing order, face outward.
            public void Loft( List<Vector3[]> rings, int sub, float vScale ) {
                int n = rings[0].Length;
                int start = v.Count;
                float vAcc = 0f;
                for ( int j = 0; j < rings.Count; j++ ) {
                    if ( j > 0 ) { vAcc += ( Center( rings[j] ) - Center( rings[j - 1] ) ).magnitude + 0.001f; }
                    for ( int i = 0; i < n; i++ ) {
                        v.Add( rings[j][i] );
                        uv.Add( new Vector2( i / ( float ) ( n - 1 ), vAcc * vScale ) );
                    }
                    welds.Add( ( start + j * n, start + j * n + n - 1 ) );
                }
                for ( int j = 0; j < rings.Count - 1; j++ ) {
                    for ( int i = 0; i < n - 1; i++ ) {
                        int a = start + j * n + i, bb = a + 1, c = a + n, d = c + 1;
                        Quad( sub, a, bb, c, d );
                    }
                }
            }

            // An open grid of rows (for a label): u across each row, v up the rows.
            public void Grid( List<Vector3[]> rows, int sub, bool flipU ) {
                int n = rows[0].Length;
                int start = v.Count;
                for ( int j = 0; j < rows.Count; j++ ) {
                    // U by distance along the row, so the picture isn't squeezed where the points bunch up.
                    var along = new float[n];
                    for ( int i = 1; i < n; i++ ) { along[i] = along[i - 1] + ( rows[j][i] - rows[j][i - 1] ).magnitude; }
                    for ( int i = 0; i < n; i++ ) {
                        v.Add( rows[j][i] );
                        float u = along[n - 1] > 0f ? along[i] / along[n - 1] : i / ( float ) ( n - 1 );
                        uv.Add( new Vector2( flipU ? 1f - u : u, j / ( float ) ( rows.Count - 1 ) ) );
                    }
                }
                for ( int j = 0; j < rows.Count - 1; j++ ) {
                    for ( int i = 0; i < n - 1; i++ ) {
                        int a = start + j * n + i, bb = a + 1, c = a + n, d = c + 1;
                        Quad( sub, a, bb, c, d );
                    }
                }
            }

            private void Quad( int sub, int a, int bb, int c, int d ) {
                tris[sub].Add( a ); tris[sub].Add( c ); tris[sub].Add( bb );
                tris[sub].Add( bb ); tris[sub].Add( c ); tris[sub].Add( d );
            }

            // A flat fan closing a ring. down = facing -axis.
            public void Cap( Vector3 centre, Vector3[] ring, int sub, bool down, Vector3? axis = null ) {
                int c = v.Count;
                v.Add( centre ); uv.Add( new Vector2( 0.5f, 0.5f ) );
                int start = v.Count;
                for ( int i = 0; i < ring.Length; i++ ) { v.Add( ring[i] ); uv.Add( new Vector2( 0.5f, 0.5f ) ); }
                Vector3 want = ( axis ?? Vector3.up ) * ( down ? -1f : 1f );
                for ( int i = 0; i < ring.Length - 1; i++ ) {
                    int a = start + i, bb = start + i + 1;
                    Vector3 nrm = Vector3.Cross( v[a] - v[c], v[bb] - v[c] );   // Unity faces: clockwise = front
                    if ( Vector3.Dot( nrm, want ) > 0f ) { tris[sub].Add( c ); tris[sub].Add( bb ); tris[sub].Add( a ); }
                    else { tris[sub].Add( c ); tris[sub].Add( a ); tris[sub].Add( bb ); }
                }
            }

            // A round tube along a smooth curve through the points. radiusZ != radius makes it oval (wider sideways).
            public void Tube( IList<Vector3> pts, float radius, float radiusWide, int sides, int sub, bool caps,
                              int samplesPerSpan = 6, float endRadius = -1f ) {
                var path = new List<Vector3>();
                for ( int i = 0; i < pts.Count - 1; i++ ) {
                    Vector3 p0 = pts[Mathf.Max( 0, i - 1 )], p1 = pts[i], p2 = pts[i + 1], p3 = pts[Mathf.Min( pts.Count - 1, i + 2 )];
                    for ( int k = 0; k < samplesPerSpan; k++ ) { path.Add( CatmullRom( p0, p1, p2, p3, k / ( float ) samplesPerSpan ) ); }
                }
                path.Add( pts[pts.Count - 1] );

                // Frames carried along the path so the tube doesn't twist.
                Vector3 t0 = ( path[1] - path[0] ).normalized;
                Vector3 nrm = Mathf.Abs( Vector3.Dot( t0, Vector3.forward ) ) > 0.9f ? Vector3.Cross( t0, Vector3.up ).normalized : Vector3.Cross( t0, Vector3.forward ).normalized;
                var rings = new List<Vector3[]>();
                for ( int j = 0; j < path.Count; j++ ) {
                    Vector3 t = ( path[Mathf.Min( j + 1, path.Count - 1 )] - path[Mathf.Max( j - 1, 0 )] ).normalized;
                    nrm = ( nrm - t * Vector3.Dot( nrm, t ) ).normalized;
                    Vector3 bin = Vector3.Cross( t, nrm );
                    float r = endRadius > 0f ? Mathf.Lerp( radius, endRadius, j / ( float ) ( path.Count - 1 ) ) : radius;
                    float rw = endRadius > 0f ? Mathf.Lerp( radiusWide, endRadius, j / ( float ) ( path.Count - 1 ) ) : radiusWide;
                    var ring = new Vector3[sides + 1];
                    for ( int i = 0; i <= sides; i++ ) {
                        float a = i / ( float ) sides * Mathf.PI * 2f;
                        // Wound so the faces point outward for Unity (see Loft).
                        ring[i] = path[j] + nrm * ( Mathf.Cos( a ) * r ) - bin * ( Mathf.Sin( a ) * rw );
                    }
                    rings.Add( ring );
                }
                int first = v.Count;
                Loft( rings, sub, vScale: 1f );
                FixWinding( first, sub, path[0], path[path.Count - 1] );
                if ( caps ) {
                    Cap( path[0], rings[0], sub, down: true, axis: ( path[1] - path[0] ).normalized );
                    Cap( path[path.Count - 1], rings[rings.Count - 1], sub, down: false, axis: ( path[path.Count - 1] - path[path.Count - 2] ).normalized );
                }
            }

            // If the tube's first face points inward, turn all its faces round.
            private void FixWinding( int firstVertex, int sub, Vector3 a, Vector3 b ) {
                List<int> t = tris[sub];
                int from = -1;
                for ( int i = 0; i < t.Count; i += 3 ) { if ( t[i] >= firstVertex ) { from = i; break; } }
                if ( from < 0 ) { return; }
                // Use a face in the middle of the tube.
                int mid = from + ( ( t.Count - from ) / 6 ) * 3;
                Vector3 p0 = v[t[mid]], p1 = v[t[mid + 1]], p2 = v[t[mid + 2]];
                Vector3 faceN = Vector3.Cross( p1 - p0, p2 - p0 );
                Vector3 centre = ( p0 + p1 + p2 ) / 3f;
                Vector3 axisPoint = ClosestOnSegments( centre );
                if ( Vector3.Dot( faceN, centre - axisPoint ) < 0f ) {
                    for ( int i = from; i < t.Count; i += 3 ) { ( t[i + 1], t[i + 2] ) = ( t[i + 2], t[i + 1] ); }
                }
                Vector3 ClosestOnSegments( Vector3 p ) {
                    // Nearest ring centre stands in for the axis.
                    Vector3 best = a; float bd = float.MaxValue;
                    for ( int k = firstVertex; k < v.Count; k += 1 ) {
                        float d = ( v[k] - p ).sqrMagnitude;
                        if ( d < bd ) { bd = d; }
                    }
                    // Ring centre of the face's own ring: average of the ring the first vertex of the face is on.
                    return RingCentreOf( t[mid] );
                }
            }

            private Vector3 RingCentreOf( int vertex ) {
                foreach ( (int s, int e) in welds ) {
                    if ( vertex >= s && vertex <= e ) {
                        Vector3 c = Vector3.zero;
                        for ( int k = s; k < e; k++ ) { c += v[k]; }
                        return c / ( e - s );
                    }
                }
                return v[vertex];
            }

            private static Vector3 Center( Vector3[] ring ) {
                Vector3 c = Vector3.zero;
                for ( int i = 0; i < ring.Length - 1; i++ ) { c += ring[i]; }
                return c / ( ring.Length - 1 );
            }

            private static Vector3 CatmullRom( Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t ) {
                float t2 = t * t, t3 = t2 * t;
                return 0.5f * ( 2f * p1 + ( p2 - p0 ) * t + ( 2f * p0 - 5f * p1 + 4f * p2 - p3 ) * t2 + ( 3f * p1 - p0 - 3f * p2 + p3 ) * t3 );
            }

            public Data Done() {
                // Smooth normals: each face adds its (area-weighted) normal to its corners; seams share theirs.
                var n = new Vector3[v.Count];
                foreach ( List<int> t in tris ) {
                    for ( int i = 0; i < t.Count; i += 3 ) {
                        Vector3 fn = Vector3.Cross( v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]] );
                        n[t[i]] += fn; n[t[i + 1]] += fn; n[t[i + 2]] += fn;
                    }
                }
                foreach ( (int s, int e) in welds ) {
                    Vector3 sum = n[s] + n[e];
                    n[s] = sum; n[e] = sum;
                }
                for ( int i = 0; i < n.Length; i++ ) { n[i] = n[i].sqrMagnitude > 1e-20f ? n[i].normalized : Vector3.up; }
                var subs = new int[tris.Length][];
                for ( int i = 0; i < tris.Length; i++ ) { subs[i] = tris[i].ToArray(); }
                return new Data { Vertices = v.ToArray(), Normals = n, Uvs = uv.ToArray(), Submeshes = subs };
            }
        }
    }
}
