using System.Collections.Generic;
using System.Linq;
using System.Text;
using TroUble.Interaction;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TroUble.EditorTools {
    /// <summary>
    /// Checks the house for the mistakes that are easy to make blocking it out by hand (TroUble > Art > Audit House):
    ///   Corner notches: two walls (or two baseboards, or railings) meeting at an L, each stopping at the other's
    ///     centre line, leave a square hole at the outside corner. Fix Corner Notches lengthens one of them to fill it.
    ///   Door swings: a door or cabinet door that, opened, passes through another door (open or shut) or a wall.
    ///   Coplanar faces: two boxes with different materials sharing a face plane (they flicker, "z-fighting").
    /// Only axis-aligned boxes are checked, which is everything the greybox is built from.
    /// </summary>
    public static class HouseAudit {
        [MenuItem( "TroUble/Art/Audit House" )]
        public static void AuditMenu() { Debug.Log( Report() ); }

        [MenuItem( "TroUble/Art/Fix Corner Notches" )]
        public static void FixMenu() {
            Debug.Log( FixNotches() );
            EditorSceneManager.MarkSceneDirty( UnityEngine.SceneManagement.SceneManager.GetActiveScene() );
        }

        static string P( Transform t ) => t.parent == null ? t.name : P( t.parent ) + "/" + t.name;

        // ---- Corner notches ----

        struct Notch { public Transform A, B; public Rect R; public float Y0, Y1; public bool ExtendB; public float To; }

        // Sets of boxes that should meet cleanly: the walls (and railings) of each floor, and the baseboards.
        static List<List<Transform>> NotchSets() {
            var root = GameObject.Find( "House_Greybox" ).transform;
            var walls = new List<Transform>(); var bases = new List<Transform>();
            foreach ( string f in new[] { "Floor0", "Floor1" } ) {
                Transform fl = root.Find( f );
                foreach ( string g in new[] { "ExteriorWalls", "InteriorWalls", "Railings" } ) {
                    Transform grp = fl.Find( g );
                    if ( grp == null ) { continue; }
                    foreach ( Transform t in grp ) { if ( t.name.StartsWith( "Wall_" ) && t.name != "Wall_Entry_Front_Skin" || t.name.StartsWith( "Rail_" ) || t.name == "UnderStair_FrontWall" ) { walls.Add( t ); } }
                }
                Transform b = fl.Find( "Trim/Baseboards" );
                if ( b != null ) { foreach ( Transform t in b ) { bases.Add( t ); } }
            }
            return new List<List<Transform>> { walls, bases };
        }

        static Bounds Box( Transform t ) => new( t.position, new Vector3( Mathf.Abs( t.lossyScale.x ), Mathf.Abs( t.lossyScale.y ), Mathf.Abs( t.lossyScale.z ) ) );

        static List<Notch> FindNotches() {
            var found = new List<Notch>();
            const float eps = 0.006f, min = 0.002f, max = 0.4f;
            foreach ( var set in NotchSets() ) {
                var boxes = set.Select( t => ( t, b: Box( t ) ) ).ToList();
                foreach ( var (ta, a) in boxes ) {
                    if ( a.size.x <= a.size.z ) { continue; }   // A runs along x
                    foreach ( var (tb, b) in boxes ) {
                        if ( b.size.z <= b.size.x || ta == tb ) { continue; }   // B runs along z
                        float y0 = Mathf.Max( a.min.y, b.min.y ), y1 = Mathf.Min( a.max.y, b.max.y );
                        if ( y1 - y0 < 0.05f ) { continue; }
                        foreach ( bool aMax in new[] { false, true } ) {
                            float eA = aMax ? a.max.x : a.min.x;
                            float xr0, xr1;
                            if ( aMax ) { if ( !( eA >= b.min.x - eps && eA < b.max.x - min ) ) { continue; } xr0 = eA; xr1 = b.max.x; }
                            else { if ( !( eA <= b.max.x + eps && eA > b.min.x + min ) ) { continue; } xr0 = b.min.x; xr1 = eA; }
                            foreach ( bool bMax in new[] { false, true } ) {
                                float eB = bMax ? b.max.z : b.min.z;
                                float zr0, zr1;
                                if ( !bMax ) { if ( !( eB > a.min.z + min && eB <= a.max.z + eps ) ) { continue; } zr0 = a.min.z; zr1 = eB; }
                                else { if ( !( eB < a.max.z - min && eB >= a.min.z - eps ) ) { continue; } zr0 = eB; zr1 = a.max.z; }
                                if ( xr1 - xr0 < min || zr1 - zr0 < min || xr1 - xr0 > max || zr1 - zr0 > max ) { continue; }
                                // Covered by some third box?
                                Vector3 c = new( ( xr0 + xr1 ) * 0.5f, ( y0 + y1 ) * 0.5f, ( zr0 + zr1 ) * 0.5f );
                                if ( boxes.Any( o => o.t != ta && o.t != tb && o.b.Contains( c ) ) ) { continue; }
                                // Fill it by lengthening the interior one (the exterior walls stay put), or B.
                                bool extendB = !tb.parent.name.StartsWith( "Exterior" ) || ta.parent.name.StartsWith( "Exterior" );
                                found.Add( new Notch { A = ta, B = tb, R = Rect.MinMaxRect( xr0, zr0, xr1, zr1 ), Y0 = y0, Y1 = y1, ExtendB = extendB,
                                    To = extendB ? ( bMax ? a.max.z : a.min.z ) : ( aMax ? b.max.x : b.min.x ) } );
                            }
                        }
                    }
                }
            }
            return found;
        }

        /// <summary>Fill every corner notch. Returns what it changed.</summary>
        public static string FixNotches() {
            var sb = new StringBuilder();
            for ( int pass = 0; pass < 3; pass++ ) {
                var notches = FindNotches();
                if ( notches.Count == 0 ) { break; }
                foreach ( var n in notches ) {
                    Transform t = n.ExtendB ? n.B : n.A;
                    Bounds b = Box( t );
                    Vector3 min = b.min, max = b.max;
                    if ( n.ExtendB ) { if ( n.To < min.z ) { min.z = n.To; } else { max.z = n.To; } }
                    else { if ( n.To < min.x ) { min.x = n.To; } else { max.x = n.To; } }
                    Undo.RecordObject( t, "Fix corner notch" );
                    SetWorldBox( t, min, max );
                    sb.AppendLine( $"filled {n.R.width * 100f:F1} x {n.R.height * 100f:F1} cm notch at ({n.R.center.x:F2}, {n.R.center.y:F2}) by lengthening {P( t )}" );
                }
            }
            return sb.Length == 0 ? "no corner notches" : sb.ToString();
        }

        // An axis-aligned, unrotated box: move and scale it to these world bounds.
        static void SetWorldBox( Transform t, Vector3 min, Vector3 max ) {
            Vector3 size = max - min, centre = ( min + max ) * 0.5f;
            Vector3 ps = t.parent != null ? t.parent.lossyScale : Vector3.one;
            t.position = centre;
            t.localScale = new Vector3( size.x / ps.x, size.y / ps.y, size.z / ps.z );
        }

        // ---- Door swings ----

        struct Obb { public Vector3 C; public Vector3[] Ax; public Vector3 H; }

        static Obb PanelAt( Door d, float angle ) {
            var so = new SerializedObject( d );
            var hinge = so.FindProperty( "hinge" ).objectReferenceValue as Transform ?? d.transform;
            var panel = d.transform.Find( "Panel" );
            Quaternion turn = Quaternion.AngleAxis( angle, hinge.up );
            Vector3 c = hinge.position + turn * ( panel.position - hinge.position );
            Quaternion r = turn * panel.rotation;
            return new Obb { C = c, Ax = new[] { r * Vector3.right, r * Vector3.up, r * Vector3.forward }, H = Vector3.Scale( panel.lossyScale, Vector3.one * 0.5f ) - Vector3.one * 0.002f };
        }

        static Obb FromBounds( Bounds b ) => new() { C = b.center, Ax = new[] { Vector3.right, Vector3.up, Vector3.forward }, H = b.extents - Vector3.one * 0.002f };

        static bool Overlap( Obb a, Obb b ) {
            var axes = new List<Vector3>( a.Ax ); axes.AddRange( b.Ax );
            foreach ( var x in a.Ax ) foreach ( var y in b.Ax ) { var c = Vector3.Cross( x, y ); if ( c.sqrMagnitude > 1e-6f ) { axes.Add( c.normalized ); } }
            foreach ( var ax in axes ) {
                float ra = 0f, rb = 0f;
                for ( int i = 0; i < 3; i++ ) { ra += a.H[i] * Mathf.Abs( Vector3.Dot( a.Ax[i], ax ) ); rb += b.H[i] * Mathf.Abs( Vector3.Dot( b.Ax[i], ax ) ); }
                if ( Mathf.Abs( Vector3.Dot( b.C - a.C, ax ) ) > ra + rb ) { return false; }
            }
            return true;
        }

        static float Angle( Door d ) => new SerializedObject( d ).FindProperty( "openAngle" ).floatValue;

        static List<string> DoorSwings() {
            var issues = new List<string>();
            var doors = Object.FindObjectsByType<Door>( FindObjectsInactive.Include ).Where( d => d.transform.Find( "Panel" ) != null ).ToList();
            // Other doors, shut and open.
            foreach ( var a in doors ) {
                foreach ( var b in doors ) {
                    if ( a == b ) { continue; }
                    for ( float t = 0.25f; t <= 1.001f; t += 0.25f ) {
                        Obb pa = PanelAt( a, Angle( a ) * t );
                        if ( Overlap( pa, PanelAt( b, 0f ) ) ) { issues.Add( $"{a.name} opening ({t * 100:F0}%) hits {b.name} (shut)" ); break; }
                        if ( string.CompareOrdinal( a.name, b.name ) < 0 && Overlap( pa, PanelAt( b, Angle( b ) * t ) ) ) { issues.Add( $"{a.name} and {b.name} hit each other opening together ({t * 100:F0}%)" ); break; }
                    }
                }
            }
            // Walls and furniture (not the door's own cabinet, nor the wall it hangs in).
            var statics = Object.FindObjectsByType<MeshRenderer>( FindObjectsInactive.Exclude )
                .Where( r => r.GetComponentInParent<Door>() == null && r.bounds.size.sqrMagnitude > 0.0004f && r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off ).ToList();
            foreach ( var d in doors ) {
                Obb shut = PanelAt( d, 0f );
                Transform cabinet = d.transform.parent;
                foreach ( float t in new[] { 0.5f, 1f } ) {
                    Obb open = PanelAt( d, Angle( d ) * t );
                    foreach ( var r in statics ) {
                        if ( cabinet != null && r.transform.IsChildOf( cabinet ) && !d.GetComponent<Door>().ParentsUse ) { continue; }
                        Obb o = FromBounds( r.bounds );
                        if ( Overlap( shut, o ) ) { continue; }   // touches it shut: it's the frame or the wall it's in
                        if ( Overlap( open, o ) ) { issues.Add( $"{d.name} opening ({t * 100:F0}%) hits {P( r.transform )}" ); }
                    }
                }
            }
            return issues.Distinct().ToList();
        }

        // ---- Coplanar faces ----

        static List<string> Coplanar() {
            var issues = new List<string>();
            var rs = Object.FindObjectsByType<MeshRenderer>( FindObjectsInactive.Exclude )
                .Where( r => r.sharedMaterial != null && r.sharedMaterial.renderQueue < 3000 )
                .Where( r => { var e = r.transform.eulerAngles; return Mathf.Abs( Mathf.DeltaAngle( e.x, Mathf.Round( e.x / 90f ) * 90f ) ) < 0.1f && Mathf.Abs( Mathf.DeltaAngle( e.y, Mathf.Round( e.y / 90f ) * 90f ) ) < 0.1f && Mathf.Abs( Mathf.DeltaAngle( e.z, Mathf.Round( e.z / 90f ) * 90f ) ) < 0.1f; } )
                .Where( r => { var mf = r.GetComponent<MeshFilter>(); return mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount <= 64; } )
                .ToList();
            // Faces keyed by axis, sign and plane (to the half millimetre).
            var faces = new Dictionary<(int, int, int), List<(MeshRenderer r, Rect rect)>>();
            foreach ( var r in rs ) {
                Bounds b = r.bounds;
                for ( int ax = 0; ax < 3; ax++ ) {
                    if ( b.size[ax] < 0.0005f ) { continue; }
                    for ( int s = -1; s <= 1; s += 2 ) {
                        float plane = s < 0 ? b.min[ax] : b.max[ax];
                        int u = ( ax + 1 ) % 3, v = ( ax + 2 ) % 3;
                        var key = ( ax, s, Mathf.RoundToInt( plane * 2000f ) );
                        if ( !faces.TryGetValue( key, out var list ) ) { faces[key] = list = new(); }
                        list.Add( ( r, Rect.MinMaxRect( b.min[u], b.min[v], b.max[u], b.max[v] ) ) );
                    }
                }
            }
            foreach ( var kv in faces ) {
                var l = kv.Value;
                for ( int i = 0; i < l.Count; i++ ) for ( int j = i + 1; j < l.Count; j++ ) {
                    if ( l[i].r.sharedMaterial == l[j].r.sharedMaterial ) { continue; }
                    Rect a = l[i].rect, b = l[j].rect;
                    float w = Mathf.Min( a.xMax, b.xMax ) - Mathf.Max( a.xMin, b.xMin ), h = Mathf.Min( a.yMax, b.yMax ) - Mathf.Max( a.yMin, b.yMin );
                    if ( w <= 0.02f || h <= 0.02f ) { continue; }
                    // Covered by something else pressed against it (a slab under a box's bottom face): never seen.
                    var (ax, sg, pl) = kv.Key;
                    int u = ( ax + 1 ) % 3, v = ( ax + 2 ) % 3;
                    Vector3 c = Vector3.zero, half = Vector3.zero;
                    c[ax] = pl / 2000f + sg * 0.002f; half[ax] = 0.001f;
                    c[u] = ( Mathf.Max( a.xMin, b.xMin ) + Mathf.Min( a.xMax, b.xMax ) ) * 0.5f; half[u] = w * 0.45f;
                    c[v] = ( Mathf.Max( a.yMin, b.yMin ) + Mathf.Min( a.yMax, b.yMax ) ) * 0.5f; half[v] = h * 0.45f;
                    Transform ti = l[i].r.transform, tj = l[j].r.transform;
                    if ( Physics.OverlapBox( c, half, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore ).Any( x => x.transform != ti && x.transform != tj ) ) { continue; }
                    { issues.Add( $"{P( l[i].r.transform )} [{l[i].r.sharedMaterial.name}] and {P( l[j].r.transform )} [{l[j].r.sharedMaterial.name}] share a face ({w * 100f:F0} x {h * 100f:F0} cm)" ); }
                }
            }
            return issues;
        }

        public static string Report() {
            var sb = new StringBuilder( "House audit\n" );
            var n = FindNotches();
            sb.AppendLine( $"Corner notches: {n.Count}" );
            foreach ( var x in n ) { sb.AppendLine( $"  {x.R.width * 100f:F1} x {x.R.height * 100f:F1} cm at ({x.R.center.x:F2}, {x.R.center.y:F2}) y {x.Y0:F2}-{x.Y1:F2}: {P( x.A )} / {P( x.B )}" ); }
            var d = DoorSwings();
            sb.AppendLine( $"Door swings: {d.Count}" );
            foreach ( var x in d ) { sb.AppendLine( "  " + x ); }
            var c = Coplanar();
            sb.AppendLine( $"Coplanar faces: {c.Count}" );
            foreach ( var x in c ) { sb.AppendLine( "  " + x ); }
            return sb.ToString();
        }
    }
}
