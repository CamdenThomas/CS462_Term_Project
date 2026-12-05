using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TroUble.EditorTools {
    /// <summary>
    /// More of the props pass: the toaster, microwave, washer and dryer modeled properly, real-looking windows
    /// (casing, jambs, two sashes, glass, a sash lock), and the houseplants' leaves (in the two plant prefabs).
    /// </summary>
    public static partial class HouseDressing {
        const string PlantBush = "Assets/Project/Prefabs/Level/Prop_Plant_Bush.prefab";
        const string PlantPalm = "Assets/Project/Prefabs/Level/Prop_Plant_Palm.prefab";

        // ---- Toaster: a chrome two-slice with the slots in the top, a lever and a dial on the side ----

        static void Toaster( Transform toaster ) {
            if ( toaster == null ) { return; }
            Hide( toaster, "Body", "Slot_A", "Slot_B" );
            var p = new Parts();
            Material ch = made["MH_Chrome"], blk = made["MH_BlackPlastic"];
            float top = 0.181f;
            p.Add( RBox( new Vector3( 0.268f, 0.014f, 0.178f ), 0.005f ), blk, new Vector3( 0f, 0.007f, 0f ) );
            p.Add( RBox( new Vector3( 0.255f, top - 0.014f, 0.166f ), 0.02f, 4 ), ch, new Vector3( 0f, 0.014f + ( top - 0.014f ) * 0.5f, 0f ) );
            foreach ( float z in new[] { -0.036f, 0.036f } ) {
                p.Add( RBox( new Vector3( 0.19f, 0.004f, 0.04f ), 0.004f ), made["MH_GreyPlastic"], new Vector3( 0f, top - 0.0005f, z ) );
                p.Add( RBox( new Vector3( 0.172f, 0.004f, 0.025f ), 0.002f ), blk, new Vector3( 0f, top + 0.0005f, z ) );
            }
            // The side: a black panel with the lever track, the lever, a browning dial.
            p.Add( RBox( new Vector3( 0.008f, 0.135f, 0.12f ), 0.004f ), blk, new Vector3( 0.1295f, 0.098f, 0f ) );
            p.Add( RBox( new Vector3( 0.002f, 0.095f, 0.008f ), 0.001f ), made["M_Dark"], new Vector3( 0.1338f, 0.11f, 0.03f ) );
            p.Add( RBox( new Vector3( 0.034f, 0.016f, 0.03f ), 0.006f ), blk, new Vector3( 0.148f, 0.152f, 0.03f ) );
            p.Add( S( "toastdial", () => Lathe( new[] { 0f, 0f, 0.014f, 0f, 0.014f, 0.01f, 0.012f, 0.014f, 0f, 0.015f }, 18 ) ), blk, new Vector3( 0.1335f, 0.06f, -0.03f ), Quaternion.Euler( 0f, 0f, -90f ) );
            // Crumb tray lip at the front, the cord off the back.
            p.Add( RBox( new Vector3( 0.12f, 0.01f, 0.006f ), 0.002f ), blk, new Vector3( 0f, 0.02f, -0.085f ) );
            p.Add( Tube( new[] { new Vector3( -0.08f, 0.02f, 0.083f ), new Vector3( -0.1f, 0.008f, 0.11f ), new Vector3( -0.15f, 0.004f, 0.14f ), new Vector3( -0.21f, 0.004f, 0.16f ) }, 0.003f, 6 ), made["MH_GreyPlastic"], Vector3.zero );
            Place( toaster, "Body", p );
        }

        // ---- Microwave: an almond box, a door with a dark window, a keypad and a green clock ----

        static void Microwave( Transform mw ) {
            if ( mw == null ) { return; }
            var body = mw.Find( "Body" );
            Material shell = body != null ? body.GetComponent<Renderer>().sharedMaterial : made["MH_Almond"];
            Hide( mw, "Body", "Controls", "Glass" );
            // The old soft body mesh would still sit inside: it's hidden, so that's fine.
            var p = new Parts();
            p.Add( RBox( new Vector3( 0.335f, 0.258f, 0.545f ), 0.014f, 3 ), shell, new Vector3( -0.012f, 0.137f, 0.005f ) );
            p.Add( RBox( new Vector3( 0.022f, 0.25f, 0.415f ), 0.007f ), shell, new Vector3( 0.163f, 0.137f, -0.068f ) );
            p.Add( RBox( new Vector3( 0.004f, 0.158f, 0.29f ), 0.01f ), made["MH_OvenGlass"], new Vector3( 0.1745f, 0.142f, -0.082f ) );
            p.Add( RBox( new Vector3( 0.01f, 0.19f, 0.022f ), 0.005f ), made["MH_GreyPlastic"], new Vector3( 0.176f, 0.137f, 0.118f ) );
            // Control panel.
            p.Add( RBox( new Vector3( 0.012f, 0.246f, 0.112f ), 0.004f ), made["MH_GreyPlastic"], new Vector3( 0.159f, 0.137f, 0.205f ) );
            p.Add( RBox( new Vector3( 0.003f, 0.034f, 0.084f ), 0.002f ), made["M_Dark"], new Vector3( 0.1655f, 0.222f, 0.205f ) );
            p.Add( RBox( new Vector3( 0.002f, 0.012f, 0.046f ), 0.001f ), made["M_LED_Green"], new Vector3( 0.1675f, 0.222f, 0.205f ) );
            for ( int r = 0; r < 4; r++ ) for ( int c = 0; c < 3; c++ ) {
                p.Add( S( "mwkey", () => RBox( new Vector3( 0.004f, 0.016f, 0.024f ), 0.002f, 1 ) ), made["MH_Porcelain"], new Vector3( 0.1665f, 0.178f - r * 0.026f, 0.177f + c * 0.028f ) );
            }
            p.Add( RBox( new Vector3( 0.005f, 0.022f, 0.08f ), 0.003f ), made["M_Crayon_Red"], new Vector3( 0.167f, 0.054f, 0.205f ) );
            // Feet.
            foreach ( float x in new[] { -0.15f, 0.13f } ) foreach ( float z in new[] { -0.23f, 0.24f } ) {
                p.Add( S( "mwfoot", () => Lathe( new[] { 0f, 0f, 0.012f, 0f, 0.012f, 0.008f, 0f, 0.008f }, 10 ) ), made["MH_BlackPlastic"], new Vector3( x, 0f, z ) );
            }
            Place( mw, "Microwave", p );
        }

        // ---- Washer and dryer: front loaders, white enamel, porthole doors, a control console at the back ----

        static void WasherDryer( Transform wd ) {
            if ( wd == null ) { return; }
            foreach ( string half in new[] { "Washer", "Dryer" } ) {
                var h = wd.Find( half );
                if ( h == null ) { continue; }
                var bodyT = h.Find( "Body" );
                Material white = bodyT != null ? bodyT.GetComponent<Renderer>().sharedMaterial : made["MH_Enamel"];
                Hide( h, "Body", "Panel", "Display", "DoorRing", "DoorGlass" );
                bool washer = half == "Washer";
                var p = new Parts();
                Material ch = made["MH_Chrome"], blk = made["MH_BlackPlastic"], grey = made["MH_GreyPlastic"];
                p.Add( RBox( new Vector3( 0.585f, 0.835f, 0.94f ), 0.03f, 4 ), white, new Vector3( 0.018f, 0.4625f, 0f ) );
                p.Add( RBox( new Vector3( 0.61f, 0.026f, 0.958f ), 0.01f, 3 ), white, new Vector3( 0.012f, 0.892f, 0f ) );
                p.Add( RBox( new Vector3( 0.52f, 0.046f, 0.9f ), 0.004f ), made["M_Dark"], new Vector3( 0.04f, 0.023f, 0f ) );
                p.Add( RBox( new Vector3( 0.003f, 0.004f, 0.88f ), 0.001f ), made["M_Dark"], new Vector3( -0.2755f, 0.125f, 0f ) );
                foreach ( float x in new[] { -0.22f, 0.24f } ) foreach ( float z in new[] { -0.4f, 0.4f } ) {
                    p.Add( S( "wdfoot", () => Lathe( new[] { 0f, 0f, 0.022f, 0f, 0.02f, 0.01f, 0.012f, 0.014f, 0.012f, 0.05f, 0f, 0.05f }, 12 ) ), blk, new Vector3( x, 0f, z ) );
                }
                // The door: a white ring, a chrome trim, a dark glass bowl, a handle.
                Vector3 dc = new( -0.2745f, 0.45f, 0f );
                Quaternion outward = Quaternion.Euler( 0f, 0f, 90f );   // lathe axis (y) to -x
                p.Add( S( "wddoor", () => Lathe( new[] { 0.262f, 0f, 0.262f, 0.022f, 0.25f, 0.04f, 0.215f, 0.048f, 0.205f, 0.04f }, 48, false, 50f ) ), white, dc, outward );
                p.Add( S( "wdtrim", () => Lathe( new[] { 0.207f, 0.038f, 0.204f, 0.052f, 0.19f, 0.058f, 0.178f, 0.05f }, 48, false, 50f ) ), ch, dc, outward );
                p.Add( S( "wdglass", () => Lathe( new[] { 0.18f, 0.048f, 0.14f, 0.078f, 0.07f, 0.094f, 0f, 0.098f }, 40, false, 60f ) ), made["MH_OvenGlass"], dc, outward );
                p.Add( RBox( new Vector3( 0.032f, 0.1f, 0.03f ), 0.01f ), white, dc + new Vector3( -0.035f, 0f, 0.245f ) );
                p.Add( RBox( new Vector3( 0.006f, 0.07f, 0.012f ), 0.003f ), grey, dc + new Vector3( -0.052f, 0f, 0.245f ) );
                // Hinge side bumps.
                foreach ( float y in new[] { 0.16f, -0.16f } ) { p.Add( RBox( new Vector3( 0.03f, 0.05f, 0.03f ), 0.01f ), white, dc + new Vector3( -0.012f, y, -0.255f ) ); }
                // Washer: the detergent drawer, top left.
                if ( washer ) {
                    p.Add( RBox( new Vector3( 0.012f, 0.09f, 0.27f ), 0.004f ), white, new Vector3( -0.276f, 0.795f, -0.29f ) );
                    p.Add( RBox( new Vector3( 0.004f, 0.014f, 0.13f ), 0.003f ), made["M_Dark"], new Vector3( -0.283f, 0.768f, -0.29f ) );
                }
                // Console at the back, leaning toward you a little, with a big dial, a display and buttons.
                Vector3 cc = new( 0.235f, 0.985f, 0f );
                Quaternion lean = Quaternion.Euler( 0f, 0f, -8f );
                p.Add( RBox( new Vector3( 0.14f, 0.17f, 0.95f ), 0.025f, 4 ), white, cc, lean );
                Vector3 face = cc + lean * new Vector3( -0.07f, 0f, 0f );
                p.Add( RBox( new Vector3( 0.004f, 0.12f, 0.9f ), 0.006f ), grey, face + new Vector3( -0.001f, 0f, 0f ), lean );
                p.Add( S( "wddial", () => Lathe( new[] { 0f, 0f, 0.05f, 0f, 0.05f, 0.008f, 0.042f, 0.012f, 0.04f, 0.03f, 0.034f, 0.036f, 0f, 0.037f }, 32, false, 50f ) ), white, face + new Vector3( -0.003f, 0f, 0.3f ), lean * outward );
                p.Add( RBox( new Vector3( 0.006f, 0.04f, 0.008f ), 0.002f ), grey, face + lean * new Vector3( -0.04f, 0.022f, 0.3f ), lean );
                p.Add( RBox( new Vector3( 0.004f, 0.05f, 0.17f ), 0.004f ), made["M_Dark"], face + new Vector3( -0.004f, 0f, -0.05f ), lean );
                p.Add( RBox( new Vector3( 0.002f, 0.016f, 0.06f ), 0.001f ), made["M_LED_Green"], face + new Vector3( -0.0065f, 0f, -0.05f ), lean );
                for ( int i = 0; i < 4; i++ ) {
                    p.Add( S( "wdbutton", () => Lathe( new[] { 0f, 0f, 0.012f, 0f, 0.012f, 0.006f, 0f, 0.007f }, 14 ) ), made["MH_Porcelain"], face + new Vector3( -0.003f, -0.01f, -0.22f - i * 0.045f ), lean * outward );
                }
                p.Add( RBox( new Vector3( 0.003f, 0.018f, 0.09f ), 0.002f ), ch, face + new Vector3( -0.004f, 0f, 0.12f ), lean );
                Place( h, "Machine", p );
            }
        }

        // ---- Windows: painted on the wall, so they get depth the other way: casing, jambs and sashes stand out from
        // the wall around the sky, with two panes of glass and a lock on the meeting rail ----

        static void Windows() {
            var glass = Flat( "MH_WindowGlass", new Color( 0.7f, 0.78f, 0.82f, 0.14f ), 0.96f, 0f, true );
            Transparent( glass, 0.14f );
            Material trimDefault = made.TryGetValue( "M_Trim", out var tm ) ? tm : ( made["M_Trim"] = Existing( "M_Trim" ) );
            int n = 0;
            foreach ( var w in rootT.GetComponentsInChildren<Transform>( true ).Where( t => t.name.StartsWith( "Window_" ) && t.Find( "Sky" ) != null ).ToList() ) {
                var sky = w.Find( "Sky" );
                Vector3 ss = sky.localScale;
                int thin = ss.x < ss.z ? 0 : 2;
                int across = thin == 0 ? 2 : 0;
                var sill = w.Find( "Sill" );
                float sign = sill != null && sill.localPosition[thin] < 0f ? -1f : 1f;
                float W = ss[across], H = ss.y;
                if ( W < 0.3f || H < 0.3f ) { continue; }
                Vector3 nrm = Vector3.zero; nrm[thin] = sign;
                Quaternion rot = Quaternion.LookRotation( nrm, Vector3.up );   // canonical: +x across, +y up, +z into the room
                // The sky's back face is the wall face, near enough: everything stands out from there.
                Vector3 back = sky.localPosition; back[thin] -= sign * ss[thin] * 0.5f;
                var fa = w.Find( "Frame_A" );
                Material trim = fa != null && fa.GetComponent<Renderer>() != null ? fa.GetComponent<Renderer>().sharedMaterial : trimDefault;
                Hide( w, "Frame_A", "Frame_B", "Frame_Top", "Frame_Bottom", "Mullion_H", "Mullion_V" );
                var q = new Parts();
                float cw = 0.075f, D = 0.062f;
                // A deep casing all round (it reads as the wall's thickness), a little cap on the head.
                foreach ( float s in new[] { -1f, 1f } ) {
                    q.Add( RBox( new Vector3( cw, H + cw + 0.02f, D ), 0.006f, 2 ), trim, new Vector3( s * ( W * 0.5f + cw * 0.5f ), cw * 0.5f - 0.01f, D * 0.5f ) );
                }
                q.Add( RBox( new Vector3( W + cw * 2f + 0.02f, 0.085f, D ), 0.006f, 2 ), trim, new Vector3( 0f, H * 0.5f + 0.0425f, D * 0.5f ) );
                q.Add( RBox( new Vector3( W + cw * 2f + 0.05f, 0.018f, D + 0.014f ), 0.005f, 2 ), trim, new Vector3( 0f, H * 0.5f + 0.094f, ( D + 0.014f ) * 0.5f ) );
                // Two sashes: the upper behind, the lower in front, meeting in the middle.
                void Sash( float y0, float y1, float z, bool lower ) {
                    float sw = 0.042f, rail = lower ? 0.06f : 0.048f, meet = 0.032f, d = 0.014f;
                    float cy = ( y0 + y1 ) * 0.5f, sh = y1 - y0;
                    foreach ( float s in new[] { -1f, 1f } ) { q.Add( RBox( new Vector3( sw, sh, d ), 0.003f ), trim, new Vector3( s * ( W * 0.5f - sw * 0.5f ), cy, z ) ); }
                    float outer = lower ? y0 + rail * 0.5f : y1 - rail * 0.5f;
                    float inner = lower ? y1 - meet * 0.5f : y0 + meet * 0.5f;
                    q.Add( RBox( new Vector3( W - sw * 2f + 0.002f, rail, d ), 0.003f ), trim, new Vector3( 0f, outer, z ) );
                    q.Add( RBox( new Vector3( W - sw * 2f + 0.002f, meet, d + ( lower ? 0.004f : 0f ) ), 0.003f ), trim, new Vector3( 0f, inner, z + ( lower ? 0.002f : 0f ) ) );
                    q.Add( RBox( new Vector3( W - 0.03f, sh - 0.02f, 0.003f ), 0.001f, 1 ), glass, new Vector3( 0f, cy, z - 0.002f ) );
                }
                Sash( -0.016f, H * 0.5f, 0.034f, false );
                Sash( -H * 0.5f, 0.016f, 0.049f, true );
                // The sash lock on the meeting rail, and two lifts on the bottom rail.
                q.Add( RBox( new Vector3( 0.06f, 0.012f, 0.012f ), 0.004f ), made["MH_Brass"], new Vector3( 0f, 0.004f, 0.064f ) );
                q.Add( Tube( new[] { new Vector3( 0.012f, 0.008f, 0.068f ), new Vector3( 0.04f, 0.01f, 0.074f ) }, 0.0035f, 6, true, 0.005f ), made["MH_Brass"], Vector3.zero );
                foreach ( float s in new[] { -0.3f, 0.3f } ) {
                    q.Add( Tube( new[] { new Vector3( s * W, -H * 0.5f + 0.02f, 0.056f ), new Vector3( s * W, -H * 0.5f + 0.02f, 0.068f ), new Vector3( s * W, -H * 0.5f + 0.045f, 0.068f ) }, 0.004f, 6 ), made["MH_Brass"], Vector3.zero );
                }
                var p = new Parts();
                p.Add( q, Matrix4x4.TRS( back, rot, Vector3.one ) );
                Place( w, "Window", p, false );
                if ( sill != null ) { Soften( sill, 0.008f ); }
                n++;
            }
            L( "windows " + n );
        }

        // ---- Houseplant leaves: curved, folded, drooping blades with veins, and real stems (edited in the prefabs) ----

        static Mesh LeafMesh( float width, float length, int seed ) => S( "leaf" + width.ToString( "F3" ) + "x" + length.ToString( "F3" ) + "_" + seed, () => {
            var g = new MeshGen();
            float droop = 0.22f + 0.08f * ( seed % 3 );
            g.Grid( 8, 16, ( u, v ) => {
                float t = v;
                float shape = Mathf.Pow( Mathf.Sin( Mathf.PI * Mathf.Clamp( t * 0.96f + 0.02f, 0f, 1f ) ), 0.7f ) * Mathf.Lerp( 0.35f, 1f, Mathf.Clamp01( t * 6f ) );
                float half = width * 0.5f * shape;
                float a = u * 2f - 1f;
                float x = a * half + 0.006f * Mathf.Sin( t * 9f + seed ) * Mathf.Abs( a );
                float y = Mathf.Abs( a ) * half * 0.38f                       // folded up along the midrib
                        - length * droop * t * t                              // the tip droops
                        + 0.004f * Mathf.Sin( t * 23f + seed * 1.7f ) * Mathf.Abs( a );
                float z = -length * 0.5f + t * length;
                // A little twist toward the tip.
                float tw = ( seed % 2 == 0 ? 1f : -1f ) * 0.35f * t;
                float xr = x * Mathf.Cos( tw ) - y * Mathf.Sin( tw ), yr = x * Mathf.Sin( tw ) + y * Mathf.Cos( tw );
                return ( new Vector3( xr, yr, z ), new Vector2( u, t ) );
            } );
            return Finish( g, true, 70f );
        } );

        static void PlantLeaves() {
            var stem = Flat( "MH_PlantStem", new Color( 0.22f, 0.3f, 0.12f ), 0.3f );
            var leafMat = Dress( New( "MH_PlantLeaf" ), Tex + "Leaf.png", Vector2.one, tint: new Color( 0.12f, 0.26f, 0.09f ), smooth: 0.5f, bump: 0.7f );
            made["Leaf"] = leafMat;
            foreach ( string path in new[] { PlantBush, PlantPalm } ) {
                var root = PrefabUtility.LoadPrefabContents( path );
                int leaves = 0;
                foreach ( var r in root.GetComponentsInChildren<MeshRenderer>( true ) ) {
                    var t = r.transform;
                    var mf = t.GetComponent<MeshFilter>();
                    if ( mf == null ) { continue; }
                    if ( r.name == "Leaf" ) {
                        Vector3 s = t.localScale;
                        int seed = ( int ) ( StableHash( PathOf( t ) ) & 0x7f );
                        var q = new Parts();
                        q.Add( LeafMesh( s.x, s.z, seed % 6 ), made["Leaf"], Vector3.zero );
                        Swap( t, "Leaf", q );
                        leaves++;
                    } else if ( r.name == "Stem" ) {
                        Vector3 s = t.localScale;
                        Bounds mb = mf.sharedMesh.bounds;
                        float h = mb.size.y * s.y, rad = Mathf.Max( 0.004f, mb.size.x * s.x * 0.5f );
                        float y0 = mb.min.y * s.y;
                        var q = new Parts();
                        q.Add( Tube( new[] { new Vector3( 0f, y0, 0f ), new Vector3( 0.01f, y0 + h * 0.5f, 0.004f ), new Vector3( 0f, y0 + h, 0f ) }, rad * 1.2f, 8, true, rad * 0.7f ), stem, Vector3.zero );
                        Swap( t, "Stem", q );
                    }
                }
                PrefabUtility.SaveAsPrefabAsset( root, path );
                PrefabUtility.UnloadPrefabContents( root );
                L( "plant prefab " + System.IO.Path.GetFileNameWithoutExtension( path ) + ": " + leaves + " leaves" );
            }
        }

        // The living-room plant sat inside the armchair: it goes in the other corner, past the TV.
        static void MoveTVPlant() {
            var pl = F( "Plant_TVCorner" );
            if ( pl == null ) { return; }
            Physics.SyncTransforms();
            float wz = Face( new Vector3( 0.9f, 0.4f, 4.0f ), Vector3.forward, 4.93f );
            float wx = Face( new Vector3( 1.2f, 0.4f, wz - 0.4f ), Vector3.left, 0.13f );
            pl.position = new Vector3( wx + 0.34f, pl.position.y, wz - 0.34f );
            L( "TV plant now at " + pl.position.ToString( "F2" ) );
        }
    }
}
