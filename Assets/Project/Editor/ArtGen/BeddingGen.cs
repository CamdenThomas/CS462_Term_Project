using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TroUble.EditorTools {
    /// <summary>
    /// Turns the three beds' boxes into bedding: a mattress with rounded edges, a quilted duvet that rolls over the
    /// edge and hangs down the sides and foot, the top sheet folded back over it at the head, and puffy pillows.
    /// Your bed's rumpled blanket (shown until you make the bed) gets a bunched, kicked-back version.
    /// The objects stay where they are (the make-the-bed task switches them), only their meshes change.
    /// Meshes go to Art/Meshes/Bedding. Rerun after moving a bed: TroUble > Art > Rebuild Bedding.
    /// </summary>
    public static class BeddingGen {
        private const string Dir = "Assets/Project/Art/Meshes/Bedding/";

        [MenuItem( "TroUble/Art/Rebuild Bedding" )]
        public static void Rebuild() {
            Bed( "Furn_YourBed", "Your", 11, tuck: 0.38f, messy: 0.25f );
            Bed( "Furn_BrotherBed", "Brother", 23, tuck: 0.40f, messy: 0.55f );
            Bed( "Furn_ParentsBed", "Parents", 37, tuck: 0.42f, messy: 0.1f );
            var yours = Find( "Furn_YourBed" );
            var messyBlanket = yours != null ? yours.Find( "Blanket_Messy" ) : null;
            if ( messyBlanket != null ) { Rumpled( yours, messyBlanket, 53 ); }
            var parents = Find( "Furn_ParentsBed" );
            foreach ( var n in new[] { "SleepLump_Mom", "SleepLump_Dad" } ) {
                var lump = parents != null ? parents.Find( n ) : null;
                if ( lump == null ) { continue; }
                // A body under the duvet: a long soft mound that rises out of the duvet (its lower part is below the
                // duvet's surface), shoulders higher than the legs, a slight dip at the waist.
                var g = new MeshGen();
                g.RoundedBox( new Vector3( 0.56f, 0.24f, 1.5f ), 0.12f, 16, p => {
                    float along = Mathf.InverseLerp( -0.75f, 0.75f, p.z );          // 0 feet .. 1 shoulders
                    float h = Mathf.Lerp( 0.35f, 0.85f, Mathf.SmoothStep( 0f, 1f, along ) ) - 0.12f * Mathf.Exp( -Mathf.Pow( along - 0.55f, 2f ) / 0.01f );
                    float w = Mathf.Lerp( 0.6f, 1f, Mathf.SmoothStep( 0f, 1f, along ) );
                    float side = Mathf.Abs( p.x ) / 0.28f;
                    float y = p.y > 0f ? p.y * h * ( 1f - 0.5f * side * side ) : p.y * 0.2f;
                    return new Vector3( p.x * w * 1.15f, y, p.z );
                } );
                Apply( lump, MeshGen.Save( g.ToMesh( n, weld: true ), Dir + "SM_" + n + ".asset" ) );
                lump.localPosition = new Vector3( lump.localPosition.x, 0.565f, lump.localPosition.z );
                lump.localRotation = Quaternion.identity;   // head end toward the headboard
            }
            AssetDatabase.SaveAssets();
        }

        public static void Batch() {
            var scene = EditorSceneManager.OpenScene( "Assets/Project/Scenes/House.unity" );
            Rebuild();
            EditorSceneManager.MarkSceneDirty( scene );
            EditorSceneManager.SaveScene( scene );
            EditorApplication.Exit( 0 );
        }

        private static Transform Find( string n ) => Object.FindObjectsByType<Transform>( FindObjectsInactive.Include, FindObjectsSortMode.None ).FirstOrDefault( t => t.name == n );

        // Put the mesh on this object with no scale (the mesh has real sizes now). The mesh is in the object's
        // own space, so position and rotation stay.
        private static void Apply( Transform t, Mesh mesh ) {
            t.GetComponent<MeshFilter>().sharedMesh = mesh;
            t.localScale = Vector3.one;
        }

        private struct Frame { public float hx, cz, hz, top; }

        private static void Bed( string rootName, string tag, int seed, float tuck, float messy ) {
            var root = Find( rootName );
            if ( root == null ) { Debug.LogWarning( "No " + rootName ); return; }
            var mattress = root.Find( "Mattress" );
            // Read the mattress size from the box it was (scale) or from its bounds if already rebuilt.
            Vector3 size = mattress.localScale == Vector3.one ? mattress.GetComponent<MeshFilter>().sharedMesh.bounds.size : mattress.localScale;
            var g = new MeshGen();
            g.RoundedBox( size, 0.045f, 10, p => {
                // A slightly domed top, as a sprung mattress is.
                if ( p.y > 0f ) { float k = 1f - Mathf.Pow( Mathf.Abs( p.x ) / ( size.x * 0.5f ), 4f ) * 0.5f - Mathf.Pow( Mathf.Abs( p.z ) / ( size.z * 0.5f ), 4f ) * 0.5f; p.y += 0.012f * k; }
                return p;
            } );
            Apply( mattress, MeshGen.Save( g.ToMesh( "Mattress_" + tag, weld: true ), Dir + "SM_Mattress_" + tag + ".asset" ) );

            // The mattress in the bed's own space: duvet, fold and pillows are built from it.
            Vector3 c = root.InverseTransformPoint( mattress.position );
            var f = new Frame { hx = size.x * 0.5f, cz = c.z, hz = size.z * 0.5f, top = c.y + size.y * 0.5f + 0.012f };

            var blanket = root.Find( "Blanket" );
            blanket.SetLocalPositionAndRotation( Vector3.zero, Quaternion.identity );
            float headEnd = f.cz + f.hz - tuck;
            Apply( blanket, MeshGen.Save( Duvet( f, headEnd, seed, messy, 0f ), Dir + "SM_Duvet_" + tag + ".asset" ) );

            // The top sheet turned down over the duvet's head end.
            // It's a child of the duvet, so when the duvet is hidden (bed unmade) the fold goes with it.
            var fold = blanket.Find( "SheetFold" );
            if ( fold == null ) {
                fold = new GameObject( "SheetFold", typeof( MeshFilter ), typeof( MeshRenderer ) ).transform;
                fold.SetParent( blanket, false );
            }
            fold.SetLocalPositionAndRotation( Vector3.zero, Quaternion.identity );
            fold.localScale = Vector3.one;
            fold.GetComponent<MeshRenderer>().sharedMaterial = mattress.GetComponent<MeshRenderer>().sharedMaterial;
            GameObjectUtility.SetStaticEditorFlags( fold.gameObject, GameObjectUtility.GetStaticEditorFlags( blanket.gameObject ) );
            fold.GetComponent<MeshFilter>().sharedMesh = MeshGen.Save( Fold( f, headEnd, seed ), Dir + "SM_SheetFold_" + tag + ".asset" );

            int k = 0;
            foreach ( Transform p in root ) {
                if ( !p.name.StartsWith( "Pillow" ) ) { continue; }
                Vector3 ps = p.localScale == Vector3.one ? p.GetComponent<MeshFilter>().sharedMesh.bounds.size : p.localScale;
                var pg = new MeshGen();
                Vector3 dims = new( ps.x, Mathf.Max( ps.y, 0.13f ) + 0.04f, ps.z + 0.04f );
                int s = seed + 100 + k++;
                pg.RoundedBox( dims, dims.y * 0.48f, 16, q => Pillow( q, dims, s ) );
                Apply( p, MeshGen.Save( pg.ToMesh( "Pillow", weld: true ), Dir + $"SM_Pillow_{tag}_{k}.asset" ) );
                // Resting on the mattress, a little sunk in.
                Vector3 lp = root.InverseTransformPoint( p.position );
                p.position = root.TransformPoint( new Vector3( lp.x, f.top + dims.y * 0.5f * 0.75f - 0.01f, lp.z ) );
            }
        }

        // Thin, seamed edges and a soft belly; a dent where a head has been.
        private static Vector3 Pillow( Vector3 q, Vector3 dims, int seed ) {
            float ex = Mathf.Abs( q.x ) / ( dims.x * 0.5f ), ez = Mathf.Abs( q.z ) / ( dims.z * 0.5f );
            float edge = Mathf.Max( Mathf.Pow( ex, 3f ), Mathf.Pow( ez, 3f ) );
            float corner = Mathf.Pow( ex * ez, 2f );
            q.y *= 1f - 0.62f * edge - 0.2f * corner;
            q.x *= 1f - 0.06f * corner; q.z *= 1f - 0.08f * corner;   // corners pull in a little ("dog ears")
            if ( q.y > 0f ) {
                float dent = Mathf.Exp( -( q.x * q.x ) / 0.03f - ( q.z * q.z ) / 0.01f );
                q.y -= dent * dims.y * 0.18f;
                q.y += MeshGen.Fbm( q.x * 6f, q.z * 6f, seed ) * 0.008f;
            }
            return q;
        }

        // Cloth over the mattress. p runs across (x), q along (z, foot to head). Inside the top it lies flat
        // (quilted); past the edge it rolls over a rounded corner and hangs.
        private static (float pos, float drop) Wrap( float s, float half, float r, float o, float maxHang ) {
            float flat = half - r;
            float e = Mathf.Abs( s ) - flat;
            if ( e <= 0f ) { return ( s, 0f ); }
            float sign = Mathf.Sign( s );
            float arc = ( r + o ) * Mathf.PI * 0.5f;
            if ( e < arc ) {
                float th = e / ( r + o );
                return ( sign * ( flat + ( r + o ) * Mathf.Sin( th ) ), ( r + o ) * ( 1f - Mathf.Cos( th ) ) );
            }
            float hang = Mathf.Min( e - arc, maxHang );
            // Past the hang length the hem flares out a little instead of going on down.
            float flare = Mathf.Max( 0f, e - arc - maxHang );
            return ( sign * ( half + o + flare * 0.4f ), r + o + hang );
        }

        private static Mesh Duvet( Frame f, float headEnd, int seed, float messy, float _ ) {
            const float r = 0.06f, o = 0.025f, hang = 0.17f, quilt = 0.34f;
            float sideHang = r * 1.6f + hang + 0.02f;
            float pMin = -( f.hx + sideHang ), pMax = f.hx + sideHang;
            float foot = f.cz - f.hz;
            float qMin = foot - sideHang, qMax = headEnd;
            var g = new MeshGen();
            g.Grid( 90, 90, ( u, v ) => {
                float p = Mathf.Lerp( pMin, pMax, u ), q = Mathf.Lerp( qMin, qMax, v );
                var (x, dx) = Wrap( p, f.hx, r, o, hang );
                float z = q, dz = 0f;
                if ( q < foot + r ) { var w = Wrap( q - ( foot + f.hz ), f.hz, r, o, hang ); z = w.pos + foot + f.hz; dz = w.drop; }
                // Corners round off (the cloth falls in a cone over the mattress corner, not a point).
                float drop = Mathf.Sqrt( dx * dx + dz * dz );
                float y = f.top + o - Mathf.Min( drop, r + o + hang );
                // Puffy, quilted top that relaxes toward the edges.
                float flatness = Mathf.Clamp01( 1f - drop / 0.03f );
                float gx = Mathf.Repeat( x / quilt + 0.5f, 1f ) - 0.5f, gz = Mathf.Repeat( ( z - headEnd ) / quilt, 1f ) - 0.5f;
                float tuft = Mathf.Exp( -( gx * gx + gz * gz ) / 0.012f );
                float seamX = Mathf.Exp( -gx * gx / 0.002f ), seamZ = Mathf.Exp( -gz * gz / 0.002f );
                float puff = 0.035f * ( 1f - 0.55f * Mathf.Max( seamX, seamZ ) - 0.3f * tuft );
                y += puff * flatness;
                // Lumps and wrinkles; messier beds have more.
                float wr = MeshGen.Fbm( x * 2.2f, z * 2.2f, seed ) * ( 0.012f + 0.04f * messy );
                y += wr * flatness;
                // Folds in the hanging parts: vertical ripples, pushed out from the side.
                float hangAmt = Mathf.Clamp01( ( drop - r ) / hang );
                if ( dx > 0f ) { x += Mathf.Sign( x ) * hangAmt * ( 0.012f * Mathf.Sin( z * 23f + seed ) + 0.01f * MeshGen.Noise( z * 6f, seed, seed ) ); }
                if ( dz > 0f ) { z -= hangAmt * ( 0.012f * Mathf.Sin( x * 21f + seed * 0.7f ) + 0.01f * MeshGen.Noise( x * 6f, seed + 3, seed ) ); }
                // The head edge rolls up a little where it meets the fold.
                float toHead = qMax - q;
                y += 0.018f * Mathf.Exp( -toHead * toHead / 0.0015f ) * flatness;
                return ( new Vector3( x, y, z ), new Vector2( p, q ) );
            }, flip: false );
            return g.ToMesh( "Duvet", doubleSided: true );
        }

        // The sheet folded down over the duvet's head end: a band with a rolled edge, hanging a little over the
        // mattress sides.
        private static Mesh Fold( Frame f, float headEnd, int seed ) {
            const float r = 0.06f, o = 0.045f, hang = 0.12f, width = 0.24f;
            float sideHang = r * 1.6f + hang;
            var g = new MeshGen();
            g.Grid( 70, 14, ( u, v ) => {
                float p = Mathf.Lerp( -( f.hx + sideHang ), f.hx + sideHang, u );
                float q = Mathf.Lerp( headEnd - width, headEnd + 0.03f, v );
                var (x, dx) = Wrap( p, f.hx, r, o + 0.012f, hang );
                float y = f.top + o + 0.04f - Mathf.Min( dx, r + o + hang );
                float flat = Mathf.Clamp01( 1f - dx / 0.03f );
                // Rolled over at the head side: the last bit curls down onto the duvet's rolled edge.
                float t = Mathf.InverseLerp( headEnd - 0.02f, headEnd + 0.03f, q );
                y -= t * t * 0.035f * flat;
                y += MeshGen.Fbm( x * 4f, q * 4f, seed + 9 ) * 0.006f * flat;
                if ( dx > 0f ) { x += Mathf.Sign( x ) * 0.008f * Mathf.Sin( q * 30f ); }
                return ( new Vector3( x, y, q ), new Vector2( p, q ) );
            }, flip: false );
            return g.ToMesh( "SheetFold", doubleSided: true );
        }

        // Kicked off in your sleep: the blanket's head half is thrown back on itself toward the foot, in a heap,
        // and one side has slid most of the way off.
        private static void Rumpled( Transform root, Transform blanket, int seed ) {
            var mattress = root.Find( "Mattress" );
            Vector3 size = mattress.GetComponent<MeshFilter>().sharedMesh.bounds.size;
            Vector3 c = root.InverseTransformPoint( mattress.position );
            var f = new Frame { hx = size.x * 0.5f, cz = c.z, hz = size.z * 0.5f, top = c.y + size.y * 0.5f + 0.012f };
            blanket.SetLocalPositionAndRotation( Vector3.zero, Quaternion.identity );
            const float r = 0.06f, o = 0.02f, hang = 0.2f;
            float side = r * 1.6f + hang + 0.05f;
            float foot = f.cz - f.hz;
            float qMin = foot - side, qMax = f.cz + 0.2f;
            var g = new MeshGen();
            g.Grid( 90, 90, ( u, v ) => {
                float p = Mathf.Lerp( -( f.hx + side ), f.hx + side * 0.4f, u );
                float q = Mathf.Lerp( qMin, qMax, v );
                var (x, dx) = Wrap( p, f.hx, r, o, hang );
                float z = q, dz = 0f;
                if ( q < foot + r ) { var w = Wrap( q - ( foot + f.hz ), f.hz, r, o, hang ); z = w.pos + foot + f.hz; dz = w.drop; }
                float drop = Mathf.Sqrt( dx * dx + dz * dz );
                float y = f.top + o - Mathf.Min( drop, r + o + hang );
                float flat = Mathf.Clamp01( 1f - drop / 0.03f );
                // The thrown-back heap: a long ridge across the bed at about a third from the head end of the
                // blanket, plus big lumps.
                float ridgeZ = qMax - 0.32f + 0.08f * Mathf.Sin( x * 3f );
                float ridge = Mathf.Exp( -( z - ridgeZ ) * ( z - ridgeZ ) / 0.012f ) * 0.11f;
                float heap = Mathf.Max( 0f, MeshGen.Fbm( x * 1.6f, z * 1.6f, seed, 4 ) ) * 0.14f;
                float creases = Mathf.Abs( MeshGen.Noise( x * 7f + z * 3f, z * 7f, seed + 5 ) ) * 0.025f;
                y += ( ridge + heap + creases ) * flat;
                // Past the ridge the cloth is the folded-over layer: it thins out to the head edge.
                if ( z > ridgeZ ) { y -= ( z - ridgeZ ) * 0.08f * flat; }
                float hangAmt = Mathf.Clamp01( ( drop - r ) / hang );
                if ( dx > 0f ) { x += Mathf.Sign( x ) * hangAmt * 0.02f * Mathf.Sin( z * 17f + 2f ); }
                if ( dz > 0f ) { z -= hangAmt * 0.02f * Mathf.Sin( x * 15f ); }
                return ( new Vector3( x, y, z ), new Vector2( p, q ) );
            }, flip: false );
            Apply( blanket, MeshGen.Save( g.ToMesh( "Blanket_Rumpled", doubleSided: true ), Dir + "SM_Blanket_Rumpled.asset" ) );
        }
    }
}
