using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TroUble.EditorTools {
    /// <summary>
    /// The props pass of Dress House: replaces the greybox cubes and cylinders with modeled things. The originals stay
    /// (their colliders and scripts do the work) with their renderers off, or get the new mesh in place.
    ///   Bathrooms: a rounded tub full of water (a scum line, a rubber duck), a folded shower curtain on rings, a liner,
    ///     real taps; toilets, a vanity with a sunk basin and a light bar, a pedestal sink, a towel on a bar.
    ///   Kitchen: a gas range with grates and knobs that turn, a hood, a sunk sink, cabinets full of cans, boxes, plates,
    ///     glasses and pans, every one of them in the wrong cabinet, and flatware dumped loose in a bottom cabinet beside an
    ///     empty organizer. A step can with a tied bag in it.
    ///   Padded couch and armchair; a CRT, a beige tower and an office chair in the study; a CRT and a console in the
    ///   brother's room, a slumped beanbag, heaps of clothes, the space poster torn in half. Clothes on hangers, shoes,
    ///   turned legs on the dining set, terracotta pots, rounded appliances.
    /// </summary>
    public static partial class HouseDressing {
        static Transform rootT;
        static Transform F( string name ) {
            var t = rootT.GetComponentsInChildren<Transform>( true ).FirstOrDefault( x => x.name == name );
            if ( t == null ) { L( "props: no " + name ); }
            return t;
        }
        static Transform F( string parent, string name ) {
            var t = rootT.GetComponentsInChildren<Transform>( true ).FirstOrDefault( x => x.name == name && x.parent != null && x.parent.name == parent );
            if ( t == null ) { L( "props: no " + parent + "/" + name ); }
            return t;
        }
        static Quaternion Yaw( float y ) => Quaternion.Euler( 0f, y, 0f );

        static void Props( Transform root, Transform dress ) {
            rootT = root;
            shapes.Clear();
            PropMaterials();
            Bathroom();
            HalfBath();
            Stove();
            KitchenSink();
            FitWestCounter();
            Cabinets();
            TrashCan();
            Appliances();
            Plants();
            Windows();
            Couch();
            Armchair();
            Study();
            Brother();
            Closets();
            Dining();
            WestDoors();
            foreach ( var m in shapes.Values ) { if ( m != null && !AssetDatabase.Contains( m ) ) { Object.DestroyImmediate( m ); } }
            shapes.Clear();
        }

        // ---- Materials ----

        static void Transparent( Material m, float alpha ) {
            m.SetFloat( "_Surface", 1f ); m.SetFloat( "_Blend", 0f );
            m.SetFloat( "_SrcBlend", ( float ) BlendMode.SrcAlpha ); m.SetFloat( "_DstBlend", ( float ) BlendMode.OneMinusSrcAlpha );
            m.SetFloat( "_SrcBlendAlpha", ( float ) BlendMode.One ); m.SetFloat( "_DstBlendAlpha", ( float ) BlendMode.OneMinusSrcAlpha );
            m.SetFloat( "_ZWrite", 0f );
            m.SetOverrideTag( "RenderType", "Transparent" );
            m.EnableKeyword( "_SURFACE_TYPE_TRANSPARENT" );
            m.renderQueue = ( int ) RenderQueue.Transparent;
            Color c = m.GetColor( "_BaseColor" ); c.a = alpha; m.SetColor( "_BaseColor", c ); m.SetColor( "_Color", c );
            EditorUtility.SetDirty( m );
        }
        static void Cutout( Material m ) {
            m.SetFloat( "_AlphaClip", 1f ); m.SetFloat( "_Cutoff", 0.5f );
            m.EnableKeyword( "_ALPHATEST_ON" );
            m.SetOverrideTag( "RenderType", "TransparentCutout" );
            m.renderQueue = ( int ) RenderQueue.AlphaTest;
            EditorUtility.SetDirty( m );
        }
        static void BothSides( Material m ) { m.SetFloat( "_Cull", 0f ); m.doubleSidedGI = true; EditorUtility.SetDirty( m ); }
        static void Glow( Material m, Color e ) {
            m.EnableKeyword( "_EMISSION" ); m.SetColor( "_EmissionColor", e );
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty( m );
        }

        static void PropMaterials() {
            Flat( "MH_Porcelain", new Color( 0.86f, 0.85f, 0.81f ), 0.86f );
            Flat( "MH_Chrome", new Color( 0.82f, 0.82f, 0.84f ), 0.86f, 0.72f );
            Flat( "MH_Steel", new Color( 0.62f, 0.62f, 0.63f ), 0.62f, 0.95f );
            Flat( "MH_Silver", new Color( 0.72f, 0.72f, 0.72f ), 0.72f, 1f );
            Flat( "MH_Copper", new Color( 0.72f, 0.43f, 0.27f ), 0.6f, 1f );
            Flat( "MH_CastIron", new Color( 0.05f, 0.05f, 0.05f ), 0.3f, 0.6f );
            Flat( "MH_Nonstick", new Color( 0.06f, 0.06f, 0.065f ), 0.5f, 0.2f );
            Flat( "MH_Enamel", new Color( 0.8f, 0.78f, 0.72f ), 0.72f );
            Flat( "MH_Almond", new Color( 0.72f, 0.68f, 0.58f ), 0.35f );
            Flat( "MH_BlackPlastic", new Color( 0.04f, 0.04f, 0.045f ), 0.45f );
            Flat( "MH_GreyPlastic", new Color( 0.2f, 0.2f, 0.22f ), 0.35f );
            Flat( "MH_OvenGlass", new Color( 0.02f, 0.02f, 0.025f ), 0.94f );
            Flat( "MH_ScreenOff", new Color( 0.04f, 0.06f, 0.06f ), 0.9f );
            Flat( "MH_TrashBag", new Color( 0.03f, 0.03f, 0.035f ), 0.42f );
            Flat( "MH_Tin", new Color( 0.68f, 0.68f, 0.66f ), 0.55f, 0.85f );
            Flat( "MH_Tape", new Color( 0.72f, 0.62f, 0.42f ), 0.55f );
            Flat( "MH_Rubber", new Color( 0.82f, 0.8f, 0.76f ), 0.2f );
            Flat( "MH_DuckYellow", new Color( 0.95f, 0.75f, 0.08f ), 0.6f );
            Flat( "MH_Orange", new Color( 0.95f, 0.42f, 0.08f ), 0.5f );
            Flat( "MH_Bottle_Teal", new Color( 0.2f, 0.52f, 0.52f ), 0.65f );
            Flat( "MH_Bottle_Pink", new Color( 0.85f, 0.5f, 0.6f ), 0.65f );
            Flat( "MH_Denim", new Color( 0.17f, 0.24f, 0.38f ), 0.08f );
            Flat( "MH_Cloth_Grey", new Color( 0.42f, 0.42f, 0.44f ), 0.05f );
            Flat( "MH_Cloth_Red", new Color( 0.52f, 0.14f, 0.12f ), 0.05f );
            Flat( "MH_Cloth_Yellow", new Color( 0.7f, 0.58f, 0.24f ), 0.05f );
            Flat( "MH_Cloth_Blue", new Color( 0.2f, 0.3f, 0.5f ), 0.05f );
            Flat( "MH_Cloth_Green", new Color( 0.24f, 0.38f, 0.26f ), 0.05f );
            Flat( "MH_Mug_Brown", new Color( 0.4f, 0.25f, 0.15f ), 0.75f );
            Flat( "MH_PlateBand", new Color( 0.32f, 0.42f, 0.55f ), 0.8f );
            Flat( "MH_Food_Sauce", new Color( 0.42f, 0.1f, 0.05f ), 0.5f );
            Flat( "MH_Food_Crumbs", new Color( 0.55f, 0.4f, 0.22f ), 0.2f );
            Flat( "MH_Pasta", new Color( 0.86f, 0.72f, 0.42f ), 0.2f );
            Flat( "MH_Toothbrush_A", new Color( 0.2f, 0.45f, 0.75f ), 0.5f );
            Flat( "MH_Toothbrush_B", new Color( 0.85f, 0.3f, 0.35f ), 0.5f );
            Flat( "MH_Soap", new Color( 0.88f, 0.78f, 0.62f ), 0.4f );
            Flat( "MH_PaperRoll", new Color( 0.92f, 0.91f, 0.88f ), 0.05f );
            Glow( Flat( "MH_Globe", new Color( 0.95f, 0.93f, 0.86f ), 0.7f ), new Color( 0.35f, 0.32f, 0.25f ) );
            Glow( Flat( "MH_HoodLight", new Color( 0.95f, 0.9f, 0.75f ), 0.6f ), new Color( 0.2f, 0.18f, 0.12f ) );
            Flat( "MH_ScumLine", new Color( 0.55f, 0.5f, 0.38f, 0.45f ), 0.2f, 0f, true );
            var liner = Flat( "MH_ShowerLiner", new Color( 0.88f, 0.9f, 0.9f, 0.5f ), 0.7f, 0f, true );
            BothSides( liner );
            made["Labels_Cans"] = Dress( New( "MH_Labels_Cans" ), Tex + "Labels_Cans.png", Vector2.one, lum: 0.4f, smooth: 0.45f );
            made["Labels_Boxes"] = Dress( New( "MH_Labels_Boxes" ), Tex + "Labels_Boxes.png", Vector2.one, lum: 0.42f, smooth: 0.2f );
            var curtain = Dress( New( "MH_ShowerCurtain" ), Tex + "Fabric_Shower.png", new Vector2( 2f, 2f ), lum: 0.58f, smooth: 0.35f, bump: 0.4f );
            BothSides( curtain );
            made["ShowerCurtain"] = curtain;
            made["BathMat"] = Dress( New( "MH_BathMat" ), Tex + "Plush.png", new Vector2( 4f, 4f ), lum: 0.3f, smooth: 0.02f, bump: 1f );
            made["Towel"] = Dress( New( "MH_Towel" ), Tex + "Plush.png", new Vector2( 4f, 4f ), new Color( 0.4f, 0.48f, 0.44f ), smooth: 0.02f, bump: 1f );
            var water = Dress( New( "MH_BathWater" ), Tex + "Water.png", new Vector2( 1.5f, 1.5f ), new Color( 0.3f, 0.4f, 0.37f ), smooth: 0.97f, bump: 0.5f );
            Transparent( water, 0.55f );
            made["Water"] = water;
            var torn = Dress( New( "MH_Poster_Space_Torn" ), Tex + "Poster_Space_Torn.png", Vector2.one, smooth: 0.45f );
            Color pc = made["Poster_Space"].GetColor( "_BaseColor" ); torn.SetColor( "_BaseColor", pc ); torn.SetColor( "_Color", pc );
            Cutout( torn ); BothSides( torn );
            made["PosterTorn"] = torn;
            foreach ( string n in new[] { "M_Couch", "M_Couch_Cushion", "M_Armchair", "M_Appliance", "M_Appliance_Shadow", "M_Metal", "M_Dark", "M_Wood", "M_Wood_Dark", "M_Countertop", "M_Cabinet", "M_Cabinet_Door", "M_Cardboard",
                "M_PlantSoil", "M_Fabric_Dark", "M_Fabric_Robe", "M_Bedding_Brother", "M_DressForm", "M_Mirror", "M_Crayon_Red", "M_Screen_Brother", "M_LED_Green" } ) {
                if ( !made.ContainsKey( n ) ) { made[n] = Existing( n ); }
            }
        }

        // ---- Upstairs bathroom ----

        static void Bathroom() {
            // The tub: a rounded enamel tub against the back and east walls, full to the overflow.
            var tub = F( "Bathroom", "Furn_Tub" );
            if ( tub != null ) {
                Hide( tub, "Body", "Inside", "Rod", "Curtain" );
                var p = new Parts();
                float water = 0.46f;
                p.Add( Loft( new[] {
                    Rg( 0.84f, 0.39f, 0.04f, 0f ), Rg( 0.85f, 0.4f, 0.04f, 0.02f ), Rg( 0.85f, 0.4f, 0.04f, 0.5f ), Rg( 0.85f, 0.4f, 0.05f, 0.545f ), Rg( 0.835f, 0.385f, 0.06f, 0.562f ),
                    Rg( 0.79f, 0.34f, 0.08f, 0.558f ), Rg( 0.765f, 0.315f, 0.1f, 0.53f ), Rg( 0.72f, 0.275f, 0.15f, 0.2f ), Rg( 0.66f, 0.23f, 0.15f, 0.09f ), Rg( 0.6f, 0.19f, 0.12f, 0.075f ), Rg( 0.01f, 0.01f, 0.005f, 0.075f ),
                }, 48, false, null, 45f ), made["MH_Porcelain"], Vector3.zero );
                // The water: in from the walls a hair, and a line of scum just above it.
                float t = Mathf.InverseLerp( 0.53f, 0.2f, water );
                float wx = Mathf.Lerp( 0.765f, 0.72f, t ), wz = Mathf.Lerp( 0.315f, 0.275f, t ), wr = Mathf.Lerp( 0.1f, 0.15f, t );
                p.Add( Loft( new[] { Rg( wx + 0.004f, wz + 0.004f, wr, water ), Rg( 0.01f, 0.01f, 0.005f, water ) }, 48 ), made["Water"], Vector3.zero );
                float sx = Mathf.Lerp( 0.765f, 0.72f, t - 0.03f ), sz = Mathf.Lerp( 0.315f, 0.275f, t - 0.03f );
                p.Add( Loft( new[] { Rg( wx - 0.0015f, wz - 0.0015f, wr, water + 0.001f ), Rg( sx - 0.0015f, sz - 0.0015f, wr, water + 0.012f ) }, 48 ), made["MH_ScumLine"], Vector3.zero );
                // The overflow plate at the tap end, and a drain chain.
                p.Add( S( "overflow", () => Lathe( new[] { 0f, 0f, 0.035f, 0f, 0.032f, 0.006f, 0f, 0.008f }, 24 ) ), made["MH_Chrome"], new Vector3( 0.735f, 0.5f, 0f ), Quaternion.Euler( 0f, 0f, 90f ) );
                // A rubber duck, adrift.
                var duck = new Parts();
                duck.Add( Lump( new Vector3( 0.05f, 0.032f, 0.038f ), 3, 0.05f, 2f, -0.012f ), made["MH_DuckYellow"], Vector3.zero );
                duck.Add( Lump( new Vector3( 0.024f, 0.024f, 0.024f ), 4, 0.02f, 2f ), made["MH_DuckYellow"], new Vector3( 0.03f, 0.035f, 0f ) );
                duck.Add( Lump( new Vector3( 0.016f, 0.006f, 0.012f ), 5, 0f, 1f ), made["MH_Orange"], new Vector3( 0.054f, 0.032f, 0f ) );
                p.Add( duck, new Vector3( 0.22f, water + 0.006f, 0.04f ), Quaternion.Euler( 0f, 200f, 4f ) );
                // Shampoo in the back corner.
                p.Add( S( "shampoo", () => Lathe( new[] { 0f, 0f, 0.03f, 0f, 0.034f, 0.01f, 0.034f, 0.16f, 0.022f, 0.19f, 0.012f, 0.2f, 0.012f, 0.215f, 0f, 0.218f }, 20, false, 40f ) ), made["MH_Bottle_Teal"], new Vector3( 0.78f, 0.562f, 0.35f ) );
                p.Add( S( "shampoo", null ), made["MH_Bottle_Pink"], new Vector3( 0.7f, 0.562f, 0.36f ), Yaw( 30f ), new Vector3( 0.85f, 0.8f, 0.85f ) );
                // The rod, with flanges at the walls, and the curtain on its rings.
                float rodY = 2.0f, rodZ = -0.42f;
                p.Add( Tube( new[] { new Vector3( -0.85f, rodY, rodZ ), new Vector3( 0.85f, rodY, rodZ ) }, 0.0125f, 12 ), made["MH_Chrome"], Vector3.zero );
                p.Add( S( "flange", () => Lathe( new[] { 0f, 0f, 0.03f, 0f, 0.026f, 0.012f, 0.014f, 0.02f, 0f, 0.02f }, 16 ) ), made["MH_Chrome"], new Vector3( 0.85f, rodY, rodZ ), Quaternion.Euler( 0f, 0f, 90f ) );
                float cx0 = -0.84f, cx1 = -0.1f;
                int rings = 13;
                for ( int i = 0; i < rings; i++ ) {
                    float x = Mathf.Lerp( cx0 + 0.02f, cx1 - 0.02f, i / ( rings - 1f ) );
                    p.Add( S( "cring", () => Ring3( 0.022f, 0.0028f, 16 ) ), made["MH_Chrome"], new Vector3( x, rodY - 0.012f, rodZ ), Quaternion.Euler( 0f, 0f, 90f ) );
                }
                p.Add( Curtain( cx0, cx1, rodY - 0.035f, 0.42f, rodZ - 0.03f, 0.03f, 11, 31 ), made["ShowerCurtain"], Vector3.zero );
                p.Add( Curtain( cx0 + 0.02f, cx1 - 0.06f, rodY - 0.04f, 0.6f, rodZ + 0.035f, 0.014f, 13, 37 ), made["MH_ShowerLiner"], Vector3.zero );
                Place( tub, "Tub", p );
            }
            // The tap: an escutcheon on the end wall, a curved spout, cross handles.
            var tap = F( "Furn_Tub", "Tub_Tap" );
            if ( tap != null ) {
                Hide( tap, "Plate", "Spout", "SpoutTip", "Handle_Hot", "Handle_Cold" );
                var p = new Parts();
                Material ch = made["MH_Chrome"];
                Quaternion faceIn = Quaternion.Euler( 0f, 0f, 90f );   // lathe axis (y) to -x, out of the wall
                p.Add( S( "escutcheon", () => Lathe( new[] { 0f, 0f, 0.075f, 0f, 0.072f, 0.006f, 0.05f, 0.012f, 0f, 0.012f }, 28 ) ), ch, new Vector3( 0.17f, 0f, 0f ), faceIn );
                p.Add( S( "tubspout", () => Tube( new[] { new Vector3( 0.17f, 0f, 0f ), new Vector3( 0.1f, 0f, 0f ), new Vector3( 0.03f, -0.005f, 0f ), new Vector3( -0.005f, -0.02f, 0f ), new Vector3( -0.015f, -0.035f, 0f ) }, 0.019f, 14, true, 0.014f ) ), ch, Vector3.zero );
                foreach ( float z in new[] { -0.085f, 0.085f } ) {
                    p.Add( S( "xhandle", () => {
                        var q = new Parts();
                        q.Add( Lathe( new[] { 0.016f, 0f, 0.014f, 0.035f, 0.012f, 0.045f, 0f, 0.046f }, 16 ), made["MH_Chrome"], Vector3.zero );
                        for ( int k = 0; k < 4; k++ ) {
                            float a = k * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                            q.Add( Tube( new[] { new Vector3( 0f, 0.036f, 0f ), new Vector3( Mathf.Cos( a ) * 0.035f, 0.04f, Mathf.Sin( a ) * 0.035f ) }, 0.006f, 8, true, 0.008f ), made["MH_Chrome"], Vector3.zero );
                        }
                        var (m, _) = Bake( "x", q, Matrix4x4.identity ); return m;
                    } ), ch, new Vector3( 0.165f, 0.1f, z ), faceIn );
                    p.Add( S( "xcap", () => Lathe( new[] { 0f, 0f, 0.008f, 0f, 0.007f, 0.004f, 0f, 0.005f }, 12 ) ), z < 0f ? made["M_Crayon_Red"] : made["MH_Bottle_Teal"], new Vector3( 0.118f, 0.1f, z ), faceIn );
                }
                Place( tap, "Tap", p );
            }

            // Vanity: oak carcass and doors, a cultured-marble top with the basin sunk in it, a backsplash, a faucet,
            // a toothbrush glass and soap, and a light bar of globe bulbs over the mirror. Front faces +x.
            var sink = F( "Bathroom", "Furn_Sink" );
            if ( sink != null ) {
                Hide( sink, "Cabinet", "Top", "Basin", "Faucet" );
                var p = new Parts();
                Material oak = made["M_Cabinet"], top = made["M_Countertop"];
                p.Add( RBox( new Vector3( 0.56f, 0.72f, 0.02f ), 0.002f ), oak, new Vector3( 0f, 0.44f, -0.59f ) );
                p.Add( RBox( new Vector3( 0.56f, 0.72f, 0.02f ), 0.002f ), oak, new Vector3( 0f, 0.44f, 0.59f ) );
                p.Add( RBox( new Vector3( 0.02f, 0.72f, 1.16f ), 0.002f ), oak, new Vector3( -0.27f, 0.44f, 0f ) );
                p.Add( RBox( new Vector3( 0.54f, 0.02f, 1.16f ), 0.002f ), oak, new Vector3( 0f, 0.09f, 0f ) );
                p.Add( RBox( new Vector3( 0.5f, 0.08f, 1.14f ), 0.002f ), made["M_Dark"], new Vector3( -0.02f, 0.04f, 0f ) );   // toe kick
                p.Add( RBox( new Vector3( 0.03f, 0.72f, 1.2f ), 0.004f, 2, q => q ), oak, new Vector3( 0.28f, 0.44f, 0f ) );          // face frame
                foreach ( float z in new[] { -0.29f, 0.29f } ) {
                    p.Add( FaceDoor( new Vector2( 0.52f, 0.6f ) ), made["M_Cabinet_Door"], new Vector3( 0.3f, 0.44f, z ), Yaw( -90f ) );
                    p.Add( S( "knob", () => Lathe( new[] { 0f, 0f, 0.008f, 0f, 0.006f, 0.012f, 0.013f, 0.02f, 0.011f, 0.028f, 0f, 0.03f }, 14 ) ), made["MH_Brass"], new Vector3( 0.312f, 0.62f, z + ( z < 0f ? 0.2f : -0.2f ) ), Quaternion.Euler( 0f, 0f, -90f ) );
                }
                // Top with the oval hole, its edge, and the basin under it.
                Ring hole = El( 0.17f, 0.23f, 0.84f, 0.02f );
                p.Add( Loft( new[] { Rg( 0.31f, 0.61f, 0.02f, 0.8f ), Rg( 0.31f, 0.61f, 0.02f, 0.84f ), Rg( 0.305f, 0.605f, 0.02f, 0.842f ), hole }, 64, false, ( u, g, l ) => new Vector2( RingAt( g, u * 6.283f ).x, RingAt( g, u * 6.283f ).z ), 50f ), top, Vector3.zero );
                p.Add( Loft( new[] { hole, El( 0.165f, 0.225f, 0.83f, 0.02f ), El( 0.14f, 0.19f, 0.77f, 0.02f ), El( 0.08f, 0.11f, 0.72f, 0.02f ), El( 0.01f, 0.01f, 0.715f, 0.02f ) }, 48, false, null, 50f ), made["MH_Porcelain"], Vector3.zero );
                p.Add( S( "drain", () => Lathe( new[] { 0f, 0f, 0.02f, 0f, 0.018f, 0.002f, 0f, 0.002f }, 16 ) ), made["MH_Chrome"], new Vector3( 0.02f, 0.716f, 0f ) );
                p.Add( RBox( new Vector3( 0.02f, 0.1f, 1.22f ), 0.004f ), top, new Vector3( -0.3f, 0.89f, 0f ) );
                p.Add( Centerset(), new Vector3( -0.2f, 0.842f, 0f ), Yaw( 90f ) );
                // Toothbrushes in a glass, a bar of soap in a dish.
                p.Add( Glass( false ), new Vector3( -0.2f, 0.842f, 0.38f ), Quaternion.identity );
                p.Add( Tube( new[] { new Vector3( -0.2f, 0.85f, 0.38f ), new Vector3( -0.215f, 1.02f, 0.37f ) }, 0.004f, 6 ), made["MH_Toothbrush_A"], Vector3.zero );
                p.Add( Tube( new[] { new Vector3( -0.2f, 0.85f, 0.385f ), new Vector3( -0.18f, 1.015f, 0.4f ) }, 0.004f, 6 ), made["MH_Toothbrush_B"], Vector3.zero );
                p.Add( S( "soapdish", () => Lathe( new[] { 0f, 0f, 0.045f, 0.004f, 0.05f, 0.014f, 0.045f, 0.015f, 0.04f, 0.007f, 0f, 0.006f }, 20 ) ), made["MH_Porcelain"], new Vector3( -0.18f, 0.842f, -0.38f ), Quaternion.identity, new Vector3( 1.3f, 1f, 1f ) );
                p.Add( Pillow( new Vector3( 0.07f, 0.022f, 0.045f ), 0.01f, new Vector3( 0f, 0.004f, 0f ), 4 ), made["MH_Soap"], new Vector3( -0.18f, 0.86f, -0.38f ) );
                // Light bar.
                float ly = 2.12f;
                p.Add( RBox( new Vector3( 0.05f, 0.08f, 0.78f ), 0.01f ), made["MH_Brass"], new Vector3( -0.27f, ly, 0f ) );
                for ( int i = 0; i < 4; i++ ) {
                    float z = -0.3f + i * 0.2f;
                    p.Add( S( "globe", () => Lathe( new[] { 0.012f, 0f, 0.03f, 0.008f, 0.045f, 0.035f, 0.042f, 0.065f, 0.025f, 0.085f, 0f, 0.09f }, 20 ) ), made["MH_Globe"], new Vector3( -0.225f, ly, z ), Quaternion.Euler( 0f, 0f, -90f ) );
                }
                Place( sink, "Vanity", p );
            }

            var toilet = F( "Bathroom", "Furn_Toilet" );
            if ( toilet != null ) {
                Hide( toilet, "Bowl", "Lid", "Tank" );
                var p = new Parts();
                p.Add( Toilet( -0.17f, 0.1f ), Vector3.zero, Yaw( -90f ) );
                Place( toilet, "Toilet", p );
            }

            // The bath mat: a plush, rounded mat.
            var mat = F( "Bathroom", "BathMat" );
            if ( mat != null ) {
                var p = new Parts();
                p.Add( Pillow( new Vector3( 0.9f, 0.018f, 0.52f ), 0.008f, new Vector3( 0f, 0.002f, 0f ), 6 ), made["BathMat"], Vector3.zero );
                Swap( mat, "BathMat", p );
            }

            // A towel folded over a bar on the front wall; a paper holder beside the toilet.
            var room = F( "Floor1", "Bathroom" );
            var towel = F( "Bathroom", "Towel" );
            if ( room != null && towel != null ) {
                Hide( towel.parent, "Towel" );
                Vector3 c = towel.position;
                float wallZ = Face( new Vector3( c.x, c.y, c.z + 0.6f ), Vector3.back, c.z - 0.03f );
                var p = new Parts();
                float barY = c.y + 0.34f, barZ = wallZ + 0.075f;
                p.Add( Tube( new[] { new Vector3( c.x - 0.25f, barY, barZ ), new Vector3( c.x + 0.25f, barY, barZ ) }, 0.0095f, 10 ), made["MH_Brass"], Vector3.zero );
                foreach ( float s in new[] { -1f, 1f } ) {
                    p.Add( Tube( new[] { new Vector3( c.x + s * 0.27f, barY, wallZ ), new Vector3( c.x + s * 0.27f, barY, barZ ), new Vector3( c.x + s * 0.25f, barY, barZ ) }, 0.008f, 8 ), made["MH_Brass"], Vector3.zero );
                    p.Add( S( "rosette", () => Lathe( new[] { 0f, 0f, 0.022f, 0f, 0.018f, 0.008f, 0f, 0.01f }, 16 ) ), made["MH_Brass"], new Vector3( c.x + s * 0.27f, barY, wallZ ), Quaternion.Euler( 90f, 0f, 0f ) );
                }
                p.Add( TowelOver( new Vector3( c.x, barY, barZ ), 0.42f, 0.62f, 0.48f ), made["Towel"], Vector3.zero );
                // Paper holder: on the same wall, by the toilet.
                var tl = F( "Bathroom", "Furn_Toilet" );
                if ( tl != null ) {
                    Vector3 h = new( tl.position.x - 0.2f, tl.position.y + 0.68f, wallZ );
                    p.Add( S( "tparm", () => Tube( new[] { new Vector3( -0.07f, 0f, 0f ), new Vector3( -0.07f, 0f, 0.07f ), new Vector3( 0.07f, 0f, 0.07f ), new Vector3( 0.07f, 0f, 0f ) }, 0.006f, 8 ) ), made["MH_Brass"], h );
                    p.Add( S( "tproll", () => Lathe( new[] { 0.02f, 0f, 0.058f, 0f, 0.06f, 0.003f, 0.06f, 0.107f, 0.058f, 0.11f, 0.02f, 0.11f }, 24, true ) ), made["MH_PaperRoll"], h + new Vector3( -0.055f, 0f, 0.07f ), Quaternion.Euler( 0f, 0f, -90f ) );
                    p.Add( Pillow( new Vector3( 0.105f, 0.12f, 0.002f ), 0.001f, Vector3.zero, 2 ), made["MH_PaperRoll"], h + new Vector3( 0f, -0.08f, 0.128f ), Quaternion.Euler( 8f, 0f, 0f ) );
                }
                Place( room, "Fixtures", p );
            }
        }

        // A toilet whose front faces +z: the tank's middle at tankZ, the bowl's at bowlZ. Seat and lid down, with a fuzzy
        // lid cover that matches the mat.
        static Parts Toilet( float tankZ, float bowlZ ) {
            var p = new Parts();
            Material por = made["MH_Porcelain"];
            p.Add( Loft( new[] {
                El( 0.12f, 0.17f, 0f, 0f, bowlZ - 0.02f ), El( 0.125f, 0.175f, 0.006f, 0f, bowlZ - 0.02f ), El( 0.11f, 0.15f, 0.06f, 0f, bowlZ - 0.02f ), El( 0.1f, 0.13f, 0.16f, 0f, bowlZ - 0.01f ),
                El( 0.15f, 0.2f, 0.27f, 0f, bowlZ ), El( 0.178f, 0.238f, 0.36f, 0f, bowlZ ), El( 0.18f, 0.24f, 0.392f, 0f, bowlZ ), El( 0.15f, 0.2f, 0.395f, 0f, bowlZ ), El( 0.01f, 0.01f, 0.395f, 0f, bowlZ ),
            }, 40, false, null, 55f ), por, Vector3.zero );
            // Seat, lid, cover.
            p.Add( Loft( new[] { El( 0.182f, 0.243f, 0.398f, 0f, bowlZ + 0.005f ), El( 0.186f, 0.248f, 0.41f, 0f, bowlZ + 0.005f ), El( 0.18f, 0.242f, 0.42f, 0f, bowlZ + 0.005f ), El( 0.01f, 0.01f, 0.42f, 0f, bowlZ + 0.005f ) }, 40 ), made["MH_Porcelain"], Vector3.zero );
            p.Add( Loft( new[] { El( 0.184f, 0.245f, 0.421f, 0f, bowlZ + 0.006f ), El( 0.17f, 0.23f, 0.438f, 0f, bowlZ + 0.006f ), El( 0.12f, 0.17f, 0.447f, 0f, bowlZ + 0.006f ), El( 0.01f, 0.01f, 0.45f, 0f, bowlZ + 0.006f ) }, 40 ), made["BathMat"], Vector3.zero );
            // Tank, its lid, the flush handle.
            p.Add( Pillow( new Vector3( 0.46f, 0.38f, 0.2f ), 0.03f, new Vector3( 0f, 0f, 0.006f ), 6 ), por, new Vector3( 0f, 0.6f, tankZ ) );
            p.Add( Pillow( new Vector3( 0.49f, 0.035f, 0.225f ), 0.014f, new Vector3( 0f, 0.004f, 0f ), 6 ), por, new Vector3( 0f, 0.807f, tankZ ) );
            p.Add( Pillow( new Vector3( 0.22f, 0.05f, 0.16f ), 0.02f, Vector3.zero, 4 ), por, new Vector3( 0f, 0.405f, tankZ + 0.04f ) );
            p.Add( S( "flushbase", () => Lathe( new[] { 0f, 0f, 0.014f, 0f, 0.012f, 0.012f, 0f, 0.014f }, 12 ) ), made["MH_Chrome"], new Vector3( -0.17f, 0.74f, tankZ + 0.1f ), Quaternion.Euler( 90f, 0f, 0f ) );
            p.Add( Tube( new[] { new Vector3( -0.17f, 0.74f, tankZ + 0.112f ), new Vector3( -0.12f, 0.738f, tankZ + 0.115f ) }, 0.005f, 8, true, 0.007f ), made["MH_Chrome"], Vector3.zero );
            foreach ( float x in new[] { -0.1f, 0.1f } ) { p.Add( S( "boltcap", () => Lathe( new[] { 0f, 0f, 0.014f, 0f, 0.012f, 0.012f, 0f, 0.016f }, 12 ) ), por, new Vector3( x, 0f, bowlZ - 0.02f ) ); }
            return p;
        }

        // A cabinet door face: the whole face mapped once (the door textures are whole doors), facing -z.
        static Mesh FaceDoor( Vector2 size ) => S( "facedoor" + size.x + "x" + size.y, () => {
            var m = RBox( new Vector3( size.x, size.y, 0.018f ), 0.003f, 2 );
            var v = m.vertices; var uv = new Vector2[v.Length];
            for ( int i = 0; i < v.Length; i++ ) { uv[i] = new Vector2( v[i].x / size.x + 0.5f, v[i].y / size.y + 0.5f ); }
            m.uv = uv; m.RecalculateTangents();
            return m;
        } );

        // A shower curtain hanging from x0..x1 (top at y0, bottom at y1) in waves: more folds at the gathered end.
        static Mesh Curtain( float x0, float x1, float y0, float y1, float z, float amp, int folds, int seed ) {
            var g = new MeshGen();
            float width = x1 - x0;
            g.Grid( 90, 24, ( u, v ) => {
                // Gathered toward the wall end (x1): fold phase advances faster there.
                float phase = ( u + 0.35f * u * u ) * folds * Mathf.PI * 2f;
                float y = Mathf.Lerp( y1, y0, v );
                float a = amp * ( 0.8f + 0.6f * ( 1f - v ) ) * ( 0.85f + 0.3f * MeshGen.Noise( u * 6f, v * 2f, seed ) );
                float x = x0 + u * width + ( 1f - v ) * 0.02f * Mathf.Sin( u * 9f + seed );
                float zz = z + Mathf.Sin( phase ) * a + ( 1f - v ) * ( 1f - v ) * 0.03f * MeshGen.Noise( u * 3f, 1f, seed + 3 );
                return ( new Vector3( x, y, zz ), new Vector2( u * width * 1.15f, y ) );
            }, flip: true );
            return Finish( g, true, 80f );
        }

        // A towel hung over a bar at c (bar along x): front drop and back drop.
        static Mesh TowelOver( Vector3 c, float width, float front, float back ) {
            var g = new MeshGen();
            float r = 0.014f;
            g.Grid( 20, 40, ( u, v ) => {
                float x = c.x + ( u - 0.5f ) * width;
                // v: 0 bottom of the back drop, up over the bar, down to the bottom of the front.
                float total = back + Mathf.PI * r + front;
                float s = v * total;
                Vector3 p;
                if ( s < back ) { p = new Vector3( x, c.y - back + s, c.z - r ); }
                else if ( s < back + Mathf.PI * r ) { float a = ( s - back ) / r; p = new Vector3( x, c.y + Mathf.Sin( a ) * r, c.z - Mathf.Cos( a ) * r ); }
                else { p = new Vector3( x, c.y - ( s - back - Mathf.PI * r ), c.z + r ); }
                // Soft folds and a little sag at the edges.
                float edge = Mathf.Abs( u - 0.5f ) * 2f;
                p.z += ( p.z > c.z ? 1f : -1f ) * 0.006f * Mathf.Sin( u * 18f ) * Mathf.Clamp01( ( c.y - p.y ) * 3f );
                p.y -= 0.01f * edge * edge;
                return ( p, new Vector2( u * width, s ) );
            }, flip: true );
            return Finish( g, true, 80f );
        }

        /// <summary>Where a ray from 'from' along dir meets a wall (its coordinate along dir's axis), or fallback.</summary>
        static float Face( Vector3 from, Vector3 dir, float fallback ) {
            Physics.SyncTransforms();
            foreach ( var h in Physics.RaycastAll( from, dir, 3f ).OrderBy( h => h.distance ) ) {
                if ( h.collider.isTrigger ) { continue; }
                return Mathf.Abs( dir.x ) > 0.5f ? h.point.x : Mathf.Abs( dir.z ) > 0.5f ? h.point.z : h.point.y;
            }
            L( "no wall found from " + from );
            return fallback;
        }

        // ---- Half bath: pedestal sink and toilet (the paper on its walls stays as it was) ----

        static void HalfBath() {
            var sink = F( "HalfBath", "Furn_BathSink" );
            if ( sink != null ) {
                Hide( sink, "Pedestal", "Basin", "Bowl", "Faucet" );
                var p = new Parts();
                Material por = made["MH_Porcelain"];
                p.Add( Loft( new[] { El( 0.1f, 0.11f, 0f, 0.04f ), El( 0.1f, 0.11f, 0.01f, 0.04f ), El( 0.075f, 0.08f, 0.08f, 0.04f ), El( 0.06f, 0.065f, 0.4f, 0.04f ), El( 0.08f, 0.09f, 0.66f, 0.04f ), El( 0.14f, 0.16f, 0.74f, 0.04f ) }, 32, false, null, 50f ), por, Vector3.zero );
                float cx = 0.02f;
                p.Add( Loft( new[] {
                    Rg( 0.17f, 0.22f, 0.12f, 0.73f, cx ), Rg( 0.21f, 0.27f, 0.13f, 0.82f, cx ), Rg( 0.225f, 0.28f, 0.13f, 0.875f, cx ), Rg( 0.22f, 0.275f, 0.13f, 0.89f, cx ), Rg( 0.19f, 0.245f, 0.12f, 0.888f, cx ),
                    El( 0.15f, 0.2f, 0.87f, cx - 0.02f ), El( 0.12f, 0.16f, 0.82f, cx - 0.02f ), El( 0.06f, 0.08f, 0.785f, cx - 0.02f ), El( 0.01f, 0.01f, 0.78f, cx - 0.02f ),
                }, 48, false, null, 50f ), por, Vector3.zero );
                p.Add( S( "drain", null ), made["MH_Chrome"], new Vector3( cx - 0.02f, 0.781f, 0f ) );
                p.Add( Centerset(), new Vector3( 0.18f, 0.888f, 0f ), Yaw( -90f ) );
                Place( sink, "Sink", p );
            }
            var toilet = F( "HalfBath", "Furn_Toilet" );
            if ( toilet != null ) {
                Hide( toilet, "Bowl", "Lid", "Tank", "Flush" );
                var p = new Parts();
                p.Add( Toilet( -0.27f, 0.11f ), Vector3.zero, Quaternion.identity );
                Place( toilet, "Toilet", p );
            }
        }

        // ---- Kitchen: the range and hood ----

        static void Stove() {
            var st = F( "Kitchen", "Furn_Stove" );
            if ( st == null ) { return; }
            Hide( st, "Body", "Cooktop", "Backguard", "OvenDoor", "OvenGlass", "OvenHandle", "ControlStrip" );
            var p = new Parts();
            Material en = made["MH_Enamel"], ch = made["MH_Chrome"], iron = made["MH_CastIron"];
            p.Add( Pillow( new Vector3( 0.76f, 0.86f, 0.48f ), 0.008f, Vector3.zero, 3 ), en, new Vector3( 0f, 0.47f, 0f ) );
            p.Add( RBox( new Vector3( 0.72f, 0.05f, 0.4f ), 0.004f ), made["MH_BlackPlastic"], new Vector3( 0f, 0.025f, 0.03f ) );
            p.Add( RBox( new Vector3( 0.77f, 0.018f, 0.5f ), 0.006f ), en, new Vector3( 0f, 0.906f, -0.005f ) );
            p.Add( Pillow( new Vector3( 0.76f, 0.17f, 0.05f ), 0.015f, Vector3.zero, 3 ), en, new Vector3( 0f, 0.995f, 0.215f ) );
            p.Add( RBox( new Vector3( 0.2f, 0.06f, 0.006f ), 0.003f ), made["MH_OvenGlass"], new Vector3( 0f, 1.0f, 0.188f ) );
            p.Add( RBox( new Vector3( 0.03f, 0.012f, 0.002f ), 0.001f ), made["M_LED_Green"], new Vector3( -0.04f, 1.0f, 0.1845f ) );
            p.Add( Pillow( new Vector3( 0.7f, 0.55f, 0.03f ), 0.012f, new Vector3( 0f, 0f, 0.003f ), 4 ), en, new Vector3( 0f, 0.4f, -0.252f ) );
            p.Add( RBox( new Vector3( 0.5f, 0.26f, 0.004f ), 0.01f ), made["MH_OvenGlass"], new Vector3( 0f, 0.43f, -0.268f ) );
            p.Add( RBox( new Vector3( 0.7f, 0.065f, 0.025f ), 0.008f ), en, new Vector3( 0f, 0.085f, -0.25f ) );
            p.Add( Tube( new[] { new Vector3( -0.3f, 0.655f, -0.3f ), new Vector3( 0.3f, 0.655f, -0.3f ) }, 0.011f, 12 ), ch, Vector3.zero );
            foreach ( float x in new[] { -0.26f, 0.26f } ) { p.Add( Tube( new[] { new Vector3( x, 0.655f, -0.265f ), new Vector3( x, 0.655f, -0.3f ) }, 0.008f, 8 ), ch, Vector3.zero ); }
            p.Add( Pillow( new Vector3( 0.76f, 0.14f, 0.022f ), 0.008f, Vector3.zero, 3 ), en, new Vector3( 0f, 0.83f, -0.246f ) );
            // Burner bowls and grates over each burner.
            foreach ( var b in new[] { new Vector3( -0.18f, 0f, -0.11f ), new Vector3( -0.18f, 0f, 0.1f ), new Vector3( 0.18f, 0f, -0.11f ), new Vector3( 0.18f, 0f, 0.1f ) } ) {
                p.Add( S( "dripbowl", () => Lathe( new[] { 0.09f, 0.0f, 0.085f, 0.003f, 0.06f, 0.001f, 0.045f, 0.001f }, 28 ) ), ch, new Vector3( b.x, 0.916f, b.z ) );
                p.Add( S( "grate", () => {
                    var q = new Parts(); float h = 0.118f, y = 0.945f, r = 0.006f;
                    var sq = new[] { new Vector3( -h, y, -h ), new Vector3( h, y, -h ), new Vector3( h, y, h ), new Vector3( -h, y, h ), new Vector3( -h, y, -h ) };
                    q.Add( Tube( sq, r, 8, false ), made["MH_CastIron"], Vector3.zero );
                    for ( int k = 0; k < 4; k++ ) {
                        Vector3 d = Quaternion.Euler( 0f, 45f + k * 90f, 0f ) * Vector3.forward;
                        Vector3 corner = new Vector3( Mathf.Sign( d.x ) * h, y, Mathf.Sign( d.z ) * h );
                        q.Add( Tube( new[] { corner, corner * 0.35f + new Vector3( 0f, y * 0.65f, 0f ) }, r, 8 ), made["MH_CastIron"], Vector3.zero );
                        q.Add( Tube( new[] { corner, new Vector3( corner.x, 0.916f, corner.z ) }, r, 8 ), made["MH_CastIron"], Vector3.zero );
                    }
                    var (m, _) = Bake( "x", q, Matrix4x4.identity ); return m;
                } ), iron, new Vector3( b.x, 0f, b.z ) );
            }
            Place( st, "Range", p );
            // Burner heads and knobs: their own objects get the new shapes (the knob turns when the gas is on).
            for ( int i = 1; i <= 4; i++ ) {
                var bt = st.Find( "Burner_" + i );
                if ( bt != null ) {
                    var q = new Parts();
                    q.Add( S( "burnerhead", () => Lathe( new[] { 0f, 0f, 0.045f, 0f, 0.046f, 0.008f, 0.04f, 0.012f, 0.034f, 0.013f, 0.034f, 0.018f, 0.03f, 0.021f, 0f, 0.022f }, 24, false, 35f ) ), iron, Vector3.zero );
                    Swap( bt, "Burner", q );
                }
                var kt = st.Find( "Knob_" + i );
                if ( kt != null ) {
                    var q = new Parts();
                    q.Add( S( "knob_body", () => Lathe( new[] { 0f, -0.022f, 0.02f, -0.02f, 0.023f, -0.01f, 0.023f, 0.006f, 0f, 0.006f }, 24, false, 40f ) ), made["MH_BlackPlastic"], Vector3.zero );
                    q.Add( Pillow( new Vector3( 0.009f, 0.014f, 0.036f ), 0.003f, Vector3.zero, 2 ), made["MH_BlackPlastic"], new Vector3( 0f, -0.026f, 0f ) );
                    q.Add( RBox( new Vector3( 0.0025f, 0.0015f, 0.012f ), 0.0005f, 1 ), made["MH_Porcelain"], new Vector3( 0f, -0.0335f, 0.01f ) );
                    Swap( kt, "Knob", q );
                }
            }

            // Hood: sloped front, a lip, a grease filter and a light lens underneath, two rocker switches.
            var hood = F( "Kitchen", "Furn_RangeHood" );
            if ( hood != null ) {
                Hide( hood, "Hood", "Chimney" );
                var q = new Parts();
                q.Add( Pillow( new Vector3( 0.76f, 0.18f, 0.48f ), 0.012f, Vector3.zero, 6, v => { if ( v.z < 0.1f && v.y > -0.04f ) { v.z += ( v.y + 0.04f ) / 0.13f * 0.13f * Mathf.InverseLerp( 0.1f, -0.24f, v.z ); } return v; } ), made["MH_Enamel"], new Vector3( 0f, 0.09f, 0.0f ) );
                q.Add( RBox( new Vector3( 0.5f, 0.004f, 0.28f ), 0.003f ), made["MH_GreyPlastic"], new Vector3( -0.08f, -0.001f, 0.02f ) );
                q.Add( RBox( new Vector3( 0.12f, 0.006f, 0.08f ), 0.004f ), made["MH_HoodLight"], new Vector3( 0.26f, -0.002f, -0.05f ) );
                for ( int i = 0; i < 2; i++ ) { q.Add( RBox( new Vector3( 0.022f, 0.012f, 0.008f ), 0.002f ), made["MH_BlackPlastic"], new Vector3( 0.25f + i * 0.04f, 0.012f, -0.243f ) ); }
                var chimney = hood.Find( "Chimney" );
                if ( chimney != null ) { q.Add( RBox( chimney.localScale, 0.01f ), made["MH_Enamel"], chimney.localPosition ); }
                Place( hood, "Hood", q );
            }
        }

        // ---- Kitchen sink: a hole in the counter, a steel basin, a single-lever faucet ----

        static void KitchenSink() {
            var counter = F( "Kitchen", "Furn_Counter_Back" );
            var sink = counter != null ? counter.Find( "Sink" ) : null;
            var topR = counter != null ? counter.Find( "Top_Right" ) : null;
            if ( sink == null || topR == null ) { return; }
            Hide( sink, "Rim", "Basin", "Faucet_Post", "Faucet_Spout" );
            Hide( counter, "Top_Right" );
            var under = counter.Find( "Hollow_Body_Right/Top" );
            if ( under != null ) { under.GetComponent<Renderer>().enabled = false; }
            // The counter top, rebuilt round a hole for the sink (positions in the counter's space).
            Vector3 tc = topR.localPosition, ts = topR.localScale;
            Vector3 sc = sink.localPosition;
            float hx = 0.255f, hz = 0.17f;
            float x0 = tc.x - ts.x * 0.5f, x1 = tc.x + ts.x * 0.5f, z0 = tc.z - ts.z * 0.5f, z1 = tc.z + ts.z * 0.5f, y = tc.y;
            var p = new Parts();
            Material top = made["M_Countertop"];
            void Slab( float a0, float a1, float b0, float b1 ) {
                if ( a1 - a0 < 0.001f || b1 - b0 < 0.001f ) { return; }
                p.Add( RBox( new Vector3( a1 - a0, ts.y, b1 - b0 ), 0.002f, 2 ), top, new Vector3( ( a0 + a1 ) * 0.5f, y, ( b0 + b1 ) * 0.5f ) );
            }
            Slab( x0, sc.x - hx, z0, z1 );
            Slab( sc.x + hx, x1, z0, z1 );
            Slab( sc.x - hx, sc.x + hx, z0, sc.z - hz );
            Slab( sc.x - hx, sc.x + hx, sc.z + hz, z1 );
            Place( counter, "CounterTop", p );
            // The basin and faucet, in the sink's space.
            var s = new Parts();
            float top0 = y + ts.y * 0.5f - sc.y;   // the counter's top, relative to the sink object
            s.Add( Loft( new[] {
                Rg( hx + 0.03f, hz + 0.03f, 0.04f, top0 ), Rg( hx + 0.03f, hz + 0.03f, 0.04f, top0 + 0.004f ), Rg( hx + 0.025f, hz + 0.025f, 0.035f, top0 + 0.006f ), Rg( hx - 0.004f, hz - 0.004f, 0.03f, top0 + 0.004f ),
                Rg( hx - 0.008f, hz - 0.008f, 0.035f, top0 - 0.02f ), Rg( hx - 0.02f, hz - 0.02f, 0.05f, top0 - 0.17f ), Rg( hx - 0.05f, hz - 0.05f, 0.04f, top0 - 0.178f ), Rg( 0.01f, 0.01f, 0.005f, top0 - 0.18f ),
            }, 48, false, null, 45f ), made["MH_Steel"], Vector3.zero );
            s.Add( S( "kdrain", () => Lathe( new[] { 0f, 0f, 0.045f, 0f, 0.043f, 0.004f, 0.03f, 0.002f, 0f, 0.002f }, 20 ) ), made["MH_Chrome"], new Vector3( 0f, top0 - 0.179f, 0f ) );
            Vector3 f = new( 0f, top0 + 0.006f, hz + 0.06f );
            s.Add( Pillow( new Vector3( 0.22f, 0.012f, 0.065f ), 0.006f, Vector3.zero, 3 ), made["MH_Chrome"], f + new Vector3( 0f, 0.006f, 0f ) );
            s.Add( S( "kpost", () => Lathe( new[] { 0.028f, 0f, 0.026f, 0.05f, 0.02f, 0.09f, 0.022f, 0.1f, 0f, 0.102f }, 20 ) ), made["MH_Chrome"], f + new Vector3( 0f, 0.012f, 0f ) );
            s.Add( Tube( new[] { f + new Vector3( 0f, 0.06f, -0.01f ), f + new Vector3( 0f, 0.08f, -0.06f ), f + new Vector3( 0f, 0.075f, -0.16f ), f + new Vector3( 0f, 0.06f, -0.2f ) }, 0.012f, 12, true, 0.01f ), made["MH_Chrome"], Vector3.zero );
            s.Add( Tube( new[] { f + new Vector3( 0f, 0.105f, 0f ), f + new Vector3( 0f, 0.115f, 0.08f ) }, 0.007f, 8, true, 0.005f ), made["MH_Chrome"], Vector3.zero );
            Place( sink, "Basin", s );

            // The dirty dishes: real plates, food on the top one, a fork.
            var dd = F( "Task_Dishes", "DirtyDishes" );
            if ( dd != null ) {
                for ( int i = 0; i < 3; i++ ) {
                    var pt = dd.Find( "Plate_" + i );
                    if ( pt == null ) { continue; }
                    var q = new Parts();
                    q.Add( PlateMesh( 0.12f ), made["MH_Porcelain"], new Vector3( 0f, -0.01f, 0f ) );
                    q.Add( PlateBand( 0.12f ), made["MH_PlateBand"], new Vector3( 0f, -0.01f, 0f ) );
                    if ( i == 2 ) {
                        q.Add( Lump( new Vector3( 0.05f, 0.004f, 0.035f ), 11, 0.4f, 3f ), made["MH_Food_Sauce"], new Vector3( 0.01f, 0.003f, 0.01f ), Yaw( 30f ) );
                        q.Add( Lump( new Vector3( 0.025f, 0.006f, 0.02f ), 12, 0.5f, 4f ), made["MH_Food_Crumbs"], new Vector3( -0.04f, 0.004f, -0.03f ) );
                        q.Add( Fork(), made["MH_Silver"], new Vector3( -0.08f, 0.012f, 0.04f ), Quaternion.Euler( 0f, -20f, 3f ) );
                    }
                    Swap( pt, "DirtyPlate", q );
                }
            }
        }

        // ---- Kitchen cabinets: full, and all of it in the wrong place ----

        static void Cabinets() {
            var back = F( "Kitchen", "Furn_Counter_Back" );
            var upper = F( "Kitchen", "Furn_UpperCabinets_Back" );
            var west = F( "Kitchen", "Furn_Counter_West" );
            var island = F( "Kitchen", "Furn_Island" );
            var pantry = F( "Kitchen", "Furn_PantryShelves" );
            foreach ( var host in new[] { back, upper, west, island } ) {
                if ( host == null ) { continue; }
                foreach ( Transform hb in host ) {
                    if ( !hb.name.StartsWith( "Hollow_Body" ) ) { continue; }
                    foreach ( var item in hb.Cast<Transform>().Where( c => c.name.StartsWith( "Item_" ) ).ToList() ) { Object.DestroyImmediate( item.gameObject ); }
                }
            }
            int seed = 1;
            // Lower back left: the glasses (upside down, rows), mugs; plates on the shelf.
            if ( back != null ) {
                var p = new Parts();
                for ( int i = 0; i < 5; i++ ) { p.Add( Glass( true ), new Vector3( -1.94f + i * 0.088f, 0.12f, -0.15f ), Quaternion.identity ); }
                for ( int i = 0; i < 4; i++ ) { p.Add( Glass( true ), new Vector3( -1.9f + i * 0.088f, 0.12f, -0.065f ), Quaternion.identity ); }
                p.Add( Mug( "MH_Mug_Brown", 30f ), new Vector3( -1.93f, 0.12f, 0.07f ), Quaternion.identity );
                p.Add( Mug( "MH_Ceramic_Blue", 200f ), new Vector3( -1.82f, 0.12f, 0.07f ), Quaternion.identity );
                p.Add( Mug( "MH_Porcelain", 120f ), new Vector3( -1.7f, 0.12f, 0.08f ), Quaternion.identity );
                p.Add( Plates( 8 ), new Vector3( -1.84f, 0.51f, 0.0f ), Quaternion.identity );
                p.Add( Bowls( 4 ), new Vector3( -1.58f, 0.51f, -0.03f ), Quaternion.identity );
                Inside( back.Find( "Hollow_Body_Left" ), p );
                // Lower back right (under the sink): cans and boxes on the floor, pans and plates on the shelf.
                p = new Parts();
                p.Add( Box( 0 ), new Vector3( -0.5f, 0.12f, -0.03f ), Quaternion.Euler( -90f, 8f, 0f ) * Quaternion.Euler( 0f, 0f, 0f ) );
                p.Add( Box( 2 ), new Vector3( -0.28f, 0.12f, 0.0f ), Yaw( 4f ) );
                p.Add( Box( 3 ), new Vector3( -0.16f, 0.12f, -0.02f ), Yaw( -12f ) );
                for ( int i = 0; i < 4; i++ ) { p.Add( Can( ( i * 3 ) % 8 ), new Vector3( 0.0f + i * 0.08f, 0.12f, 0.06f ), Yaw( i * 47f ) ); }
                p.Add( Can( 4 ), new Vector3( 0.04f, 0.232f, 0.06f ), Yaw( 10f ) );
                p.Add( Can( 1 ), new Vector3( 0.12f, 0.158f, -0.12f ), Quaternion.Euler( 90f, 0f, 30f ) );
                p.Add( Can( 5, true ), new Vector3( 0.4f, 0.12f, -0.1f ), Quaternion.identity );
                p.Add( Can( 5, true ), new Vector3( 0.4f, 0.165f, -0.1f ), Yaw( 40f ) );
                p.Add( Box( 6 ), new Vector3( 0.42f, 0.12f, 0.06f ), Yaw( -5f ) );
                p.Add( Plates( 6, 0.11f ), new Vector3( -0.52f, 0.51f, -0.02f ), Quaternion.identity );
                p.Add( Pan(), new Vector3( -0.18f, 0.51f, 0.0f ), Yaw( -20f ) );
                p.Add( Pan( 0.1f ), new Vector3( -0.16f, 0.556f, 0.01f ), Yaw( 160f ) );
                p.Add( Lid( 0.09f ), new Vector3( 0.4f, 0.51f, -0.02f ), Quaternion.Euler( 0f, 0f, 0f ) );
                p.Add( Bowls( 3 ), new Vector3( 0.42f, 0.54f, 0.0f ), Quaternion.identity );
                Inside( back.Find( "Hollow_Body_Right" ), p );
            }
            // Upper left: the frying pan and a saucepan, where the plates should be.
            if ( upper != null ) {
                var p = new Parts();
                p.Add( Pan(), new Vector3( -1.86f, 0.02f, 0.01f ), Quaternion.identity );
                p.Add( Saucepan(), new Vector3( -1.88f, 0.39f, 0.02f ), Yaw( 8f ) );
                p.Add( Can( 3 ), new Vector3( -1.58f, 0.39f, -0.06f ), Yaw( 140f ) );
                Inside( upper.Find( "Hollow_Body_Left" ), p );
                // Upper right: groceries on the bottom, bowls and the ladle and spatula above, two lonely glasses.
                p = new Parts();
                for ( int i = 0; i < 5; i++ ) { p.Add( Can( ( i * 5 + 2 ) % 8 ), new Vector3( 0.72f + i * 0.08f, 0.02f, 0.05f - ( i % 2 ) * 0.07f ), Yaw( i * 33f ) ); }
                p.Add( Can( 6 ), new Vector3( 0.76f, 0.132f, 0.05f ), Yaw( 70f ) );
                p.Add( Box( 1 ), new Vector3( 1.22f, 0.02f, 0.02f ), Yaw( -6f ) );
                p.Add( Box( 0 ), new Vector3( 1.42f, 0.02f, 0.04f ), Yaw( 9f ) );
                p.Add( Box( 5 ), new Vector3( 1.72f, 0.02f, 0.0f ), Quaternion.Euler( -90f, 20f, 0f ) );
                p.Add( Can( 5, true ), new Vector3( 1.92f, 0.02f, 0.02f ), Quaternion.identity );
                p.Add( Can( 5, true ), new Vector3( 1.92f, 0.065f, 0.02f ), Yaw( 30f ) );
                p.Add( Bowls( 5 ), new Vector3( 0.78f, 0.39f, 0.02f ), Quaternion.identity );
                p.Add( Ladle(), new Vector3( 1.02f, 0.39f, 0.0f ), Yaw( 10f ) );
                p.Add( Spatula(), new Vector3( 1.32f, 0.39f, -0.06f ), Yaw( -15f ) );
                p.Add( Glass( false ), new Vector3( 1.8f, 0.39f, 0.03f ), Quaternion.identity );
                p.Add( Glass( true ), new Vector3( 1.9f, 0.39f, -0.04f ), Quaternion.identity );
                p.Add( Box( 7 ), new Vector3( 1.62f, 0.39f, 0.05f ), Yaw( 4f ) );
                Inside( upper.Find( "Hollow_Body_Right" ), p );
                // Over the fridge: dinner plates, mugs, a lid.
                p = new Parts();
                p.Add( Plates( 5 ), new Vector3( 2.44f, 0.42f, -0.02f ), Quaternion.identity );
                p.Add( Plates( 4, 0.11f ), new Vector3( 2.74f, 0.42f, -0.04f ), Quaternion.identity );
                p.Add( Lid( 0.1f ), new Vector3( 3.0f, 0.42f, -0.06f ), Quaternion.identity );
                p.Add( Mug( "MH_Ceramic_Blue", 40f ), new Vector3( 2.38f, 0.59f, -0.05f ), Quaternion.identity );
                p.Add( Mug( "MH_Mug_Brown", 260f ), new Vector3( 2.5f, 0.59f, 0.02f ), Quaternion.identity );
                p.Add( Box( 4 ), new Vector3( 2.85f, 0.59f, -0.08f ), Quaternion.Euler( -90f, 0f, 0f ) );
                Inside( upper.Find( "Hollow_Body_OverFridge" ), p );
            }
            // West run (fronts face +x): the flatware, dumped in the bottom of the end cabinets; pans and cans.
            if ( west != null ) {
                var p = new Parts();
                Quaternion front = Yaw( -90f );
                p.Add( Organizer(), new Vector3( 0.02f, 0.12f, -1.12f ), Yaw( 90f ) );
                p.Add( Heap( new Vector3( 0.06f, 0.12f, -0.62f ), 0.14f, 0.26f, 34, seed++, 90f ), Matrix4x4.identity );
                p.Add( Heap( new Vector3( 0.0f, 0.127f, -1.1f ), 0.1f, 0.14f, 6, seed++, 0f ), Matrix4x4.identity );
                p.Add( Box( 1 ), new Vector3( 0.05f, 0.51f, -1.2f ), front * Quaternion.Euler( -90f, 0f, 0f ) );
                p.Add( Box( 0 ), new Vector3( 0.05f, 0.58f, -1.2f ), front * Quaternion.Euler( -90f, 10f, 0f ) );
                p.Add( Box( 4 ), new Vector3( 0.0f, 0.51f, -0.7f ), front );
                p.Add( Box( 7 ), new Vector3( 0.02f, 0.51f, -0.48f ), front * Yaw( 6f ) );
                p.Add( Pan(), new Vector3( -0.02f, 0.12f, 0.05f ), Yaw( 90f ) );
                p.Add( Saucepan( false ), new Vector3( 0.02f, 0.12f, 0.45f ), Yaw( 70f ) );
                p.Add( Lid( 0.09f ), new Vector3( 0.03f, 0.12f, 0.7f ), Quaternion.Euler( 0f, 0f, 75f ) );
                for ( int i = 0; i < 8; i++ ) { p.Add( Can( i ), new Vector3( 0.12f - ( i / 4 ) * 0.09f, 0.51f, -0.15f + ( i % 4 ) * 0.085f ), Yaw( i * 51f ) ); }
                p.Add( Can( 2 ), new Vector3( 0.12f, 0.622f, -0.15f ), Yaw( 20f ) );
                p.Add( Can( 5, true ), new Vector3( 0.04f, 0.51f, 0.62f ), Quaternion.identity );
                p.Add( Heap( new Vector3( 0.05f, 0.12f, 1.1f ), 0.12f, 0.16f, 16, seed++, 0f ), Matrix4x4.identity );
                p.Add( Ladle(), new Vector3( 0.0f, 0.135f, 0.98f ), Yaw( 75f ) );
                p.Add( Spatula(), new Vector3( 0.1f, 0.14f, 1.0f ), Yaw( 110f ) );
                p.Add( Plates( 7 ), new Vector3( 0.03f, 0.51f, 1.05f ), Quaternion.identity );
                p.Add( Mug( "MH_Porcelain", 90f ), new Vector3( 0.15f, 0.51f, 1.28f ), Quaternion.identity );
                p.Add( Mug( "MH_Mug_Brown", 160f ), new Vector3( -0.08f, 0.51f, 1.29f ), Quaternion.identity );
                Inside( west.Find( "Hollow_Body" ), p );
            }
            // Island (fronts face +z): plates and glasses on the left, groceries and pans on the right.
            if ( island != null ) {
                var p = new Parts();
                Quaternion front = Yaw( 180f );
                p.Add( Plates( 9 ), new Vector3( -0.7f, 0.12f, -0.1f ), Quaternion.identity );
                p.Add( Plates( 6, 0.11f ), new Vector3( -0.4f, 0.12f, 0.05f ), Quaternion.identity );
                for ( int i = 0; i < 6; i++ ) { p.Add( Glass( i % 3 != 0 ), new Vector3( -0.88f + i * 0.09f, 0.51f, 0.15f - ( i % 2 ) * 0.1f ), Quaternion.identity ); }
                p.Add( Bowls( 4 ), new Vector3( -0.25f, 0.51f, -0.2f ), Quaternion.identity );
                p.Add( Box( 1 ), new Vector3( 0.2f, 0.12f, -0.2f ), front * Yaw( 5f ) );
                p.Add( Box( 6 ), new Vector3( 0.42f, 0.12f, -0.18f ), front * Yaw( -8f ) );
                for ( int i = 0; i < 5; i++ ) { p.Add( Can( ( i * 7 + 1 ) % 8 ), new Vector3( 0.2f + i * 0.085f, 0.12f, 0.12f ), Yaw( i * 61f ) ); }
                p.Add( Can( 0 ), new Vector3( 0.7f, 0.158f, -0.05f ), Quaternion.Euler( 90f, 0f, -20f ) );
                p.Add( Pan(), new Vector3( 0.35f, 0.51f, 0.0f ), Yaw( 30f ) );
                p.Add( Pan( 0.1f ), new Vector3( 0.36f, 0.556f, -0.02f ), Yaw( 200f ) );
                p.Add( Saucepan(), new Vector3( 0.75f, 0.51f, -0.2f ), Yaw( 120f ) );
                Inside( island.Find( "Hollow_Body" ), p );
            }
            // Pantry: the old blocks out, printed boxes and cans in; a stack of plates and a pan that don't belong.
            if ( pantry != null ) {
                Hide( pantry, "Cereal_A", "Cereal_B", "Cereal_C", "SnackBox_A", "SnackBox_B", "Can_A", "Can_B", "Can_C", "Jar", "Box_Top" );
                var p = new Parts();
                float s1 = 0.415f, s2 = 0.815f, s3 = 1.215f, s4 = 1.615f;
                p.Add( Box( 5, 1.3f ), new Vector3( -0.52f, s1, -0.02f ), Yaw( 3f ) );
                p.Add( Box( 4, 1.2f ), new Vector3( 0.3f, s1, -0.01f ), Yaw( -4f ) );
                p.Add( Plates( 10 ), new Vector3( -0.05f, s1, 0.0f ), Quaternion.identity );
                p.Add( Box( 0 ), new Vector3( -0.02f, s2, -0.03f ), Yaw( -2f ) );
                p.Add( Box( 1 ), new Vector3( 0.19f, s2, -0.03f ), Yaw( 3f ) );
                p.Add( Box( 7 ), new Vector3( 0.4f, s2, -0.02f ), Yaw( -6f ) );
                p.Add( Box( 2 ), new Vector3( 0.6f, s2, 0.0f ), Yaw( 8f ) );
                p.Add( Pan(), new Vector3( -0.5f, s2, 0.0f ), Yaw( 180f ) );
                for ( int i = 0; i < 6; i++ ) { p.Add( Can( ( i * 3 + 1 ) % 8 ), new Vector3( -0.68f + i * 0.085f, s3, -0.04f + ( i % 2 ) * 0.07f ), Yaw( i * 37f ) ); }
                p.Add( Can( 0 ), new Vector3( -0.64f, s3 + 0.112f, -0.04f ), Yaw( 15f ) );
                // A glass jar of pasta.
                p.Add( S( "jar", () => Lathe( new[] { 0f, 0f, 0.06f, 0f, 0.064f, 0.008f, 0.064f, 0.17f, 0.05f, 0.19f, 0.05f, 0.2f, 0.046f, 0.2f, 0.046f, 0.19f, 0.059f, 0.168f, 0.059f, 0.01f, 0f, 0.008f }, 28, false, 40f ) ), made["MH_Glass"], new Vector3( 0.43f, s3, -0.03f ) );
                p.Add( S( "jarpasta", () => Lump( new Vector3( 0.056f, 0.075f, 0.056f ), 21, 0.12f, 16f, -0.074f, null, 40, 28 ) ), made["MH_Pasta"], new Vector3( 0.43f, s3 + 0.082f, -0.03f ) );
                p.Add( S( "jarlid", () => Lathe( new[] { 0.052f, 0f, 0.053f, 0.022f, 0.048f, 0.026f, 0f, 0.026f }, 28 ) ), made["MH_Tin"], new Vector3( 0.43f, s3 + 0.196f, -0.03f ) );
                p.Add( CardboardBox( new Vector3( 0.5f, 0.19f, 0.22f ), true ), new Vector3( -0.08f, s4 + 0.095f, 0.01f ), Yaw( 2f ) );
                Place( pantry, "Contents", p );
            }
            // The cookie cabinet: printed boxes in place of the blocks, a real plate.
            var cookie = F( "Furn_Counter_Back", "Cabinet_Cookie" );
            if ( cookie != null ) {
                var a = cookie.Find( "SnackBox_A" ); var b = cookie.Find( "SnackBox_B" ); var pl = cookie.Find( "Prop_CookiePlate" );
                if ( a != null ) { var q = new Parts(); q.Add( Box( 5, 1.25f ), new Vector3( 0f, -a.localScale.y * 0.5f, 0f ), Quaternion.identity ); Swap( a, "SnackBox", q ); }
                if ( b != null ) { var q = new Parts(); q.Add( Box( 6, 1.1f ), new Vector3( 0f, -b.localScale.y * 0.5f, 0f ), Yaw( 8f ) ); Swap( b, "SnackBox", q ); }
                if ( pl != null ) { var q = new Parts(); q.Add( Plates( 1, 0.1f ), new Vector3( 0f, -0.01f, 0f ), Quaternion.identity ); Swap( pl, "CookiePlate", q ); }
            }
        }

        // Everything in a cabinet stays in it: each thing (a can, a stack of plates, a box lying down) is slid back inside
        // the carcass if it pokes out through the front, a side or the back, and off any partition it straddles.
        static void Inside( Transform host, Parts p ) {
            if ( host == null ) { return; }
            var walls = host.Cast<Transform>().Where( c => !c.name.StartsWith( "Model_" ) && !c.name.StartsWith( "Item_" ) && c.GetComponent<Renderer>() != null ).ToList();
            if ( walls.Count == 0 ) { Place( host, "Contents", p ); return; }
            Bounds Local( Transform t ) {
                Bounds wb = t.GetComponent<Renderer>().bounds; Bounds lb = default; bool first = true;
                for ( int k = 0; k < 8; k++ ) {
                    Vector3 c = new( ( k & 1 ) == 0 ? wb.min.x : wb.max.x, ( k & 2 ) == 0 ? wb.min.y : wb.max.y, ( k & 4 ) == 0 ? wb.min.z : wb.max.z );
                    Vector3 l = Vector3.Scale( host.InverseTransformPoint( c ), host.lossyScale );
                    if ( first ) { lb = new Bounds( l, Vector3.zero ); first = false; } else { lb.Encapsulate( l ); }
                }
                return lb;
            }
            Bounds box = Local( walls[0] );
            foreach ( var w in walls ) { box.Encapsulate( Local( w ) ); }
            const float inset = 0.028f;
            Vector3 lo = box.min + new Vector3( inset, 0f, inset ), hi = box.max - new Vector3( inset, 0f, inset );
            var dividers = walls.Where( w => w.name.StartsWith( "Partition" ) ).Select( Local ).ToList();
            int moved = 0;
            for ( int g = 0; g < p.G.Count; g++ ) {
                Bounds b = p.GroupBounds( g );
                Vector3 d = Vector3.zero;
                foreach ( int ax in new[] { 0, 2 } ) {
                    if ( b.size[ax] >= hi[ax] - lo[ax] ) { d[ax] = ( lo[ax] + hi[ax] ) * 0.5f - b.center[ax]; continue; }
                    if ( b.min[ax] < lo[ax] ) { d[ax] = lo[ax] - b.min[ax]; } else if ( b.max[ax] > hi[ax] ) { d[ax] = hi[ax] - b.max[ax]; }
                }
                b.center += d;
                foreach ( var pb in dividers ) {
                    int ax = pb.size.x < pb.size.z ? 0 : 2;
                    if ( b.max.y < pb.min.y || b.min.y > pb.max.y ) { continue; }
                    if ( b.max[ax] <= pb.min[ax] || b.min[ax] >= pb.max[ax] ) { continue; }
                    float push = b.center[ax] < pb.center[ax] ? pb.min[ax] - 0.008f - b.max[ax] : pb.max[ax] + 0.008f - b.min[ax];
                    d[ax] += push; b.center += ax == 0 ? new Vector3( push, 0f, 0f ) : new Vector3( 0f, 0f, push );
                }
                if ( d.sqrMagnitude > 1e-8f ) { p.MoveGroup( g, d ); moved++; }
            }
            if ( moved > 0 ) { L( "contents of " + host.parent.name + "/" + host.name + ": " + moved + " things slid back inside" ); }
            Place( host, "Contents", p );
        }

        // The west run was 7 cm too long for its spot: its last cabinet ran into the pantry wall. Slide the whole run
        // clear of it (the other end has room).
        static void FitWestCounter() {
            var west = F( "Kitchen", "Furn_Counter_West" );
            var col = west != null ? west.GetComponent<BoxCollider>() : null;
            if ( col == null ) { return; }
            Physics.SyncTransforms();
            float over = 0f;
            foreach ( var w in Object.FindObjectsByType<BoxCollider>( FindObjectsInactive.Exclude ) ) {
                if ( w == col || w.isTrigger || !w.name.StartsWith( "Wall" ) || w.transform.IsChildOf( west ) ) { continue; }
                Bounds a = col.bounds, wb = w.bounds;
                if ( wb.max.y < 0.2f || wb.min.x > a.max.x - 0.01f || wb.max.x < a.min.x + 0.15f ) { continue; }   // walls beside the run, not behind it
                if ( wb.min.z < a.max.z && wb.min.z > a.center.z ) { over = Mathf.Max( over, a.max.z - wb.min.z + 0.004f ); }
            }
            if ( over <= 0f ) { return; }
            west.position -= new Vector3( 0f, 0f, over );
            Physics.SyncTransforms();
            L( "west counter slid " + over.ToString( "F3" ) + " m off the pantry wall" );
        }

        // A cardboard box (size), tape down the middle; open flaps if asked.
        static Parts CardboardBox( Vector3 size, bool flapsUp ) {
            var p = new Parts();
            Material cb = made["M_Cardboard"];
            if ( flapsUp ) {
                float t = 0.004f;
                p.Add( RBox( new Vector3( size.x, t, size.z ), 0.001f ), cb, new Vector3( 0f, -size.y * 0.5f + t * 0.5f, 0f ) );
                foreach ( float s in new[] { -1f, 1f } ) {
                    p.Add( RBox( new Vector3( size.x, size.y, t ), 0.001f ), cb, new Vector3( 0f, 0f, s * ( size.z - t ) * 0.5f ) );
                    p.Add( RBox( new Vector3( t, size.y, size.z ), 0.001f ), cb, new Vector3( s * ( size.x - t ) * 0.5f, 0f, 0f ) );
                    p.Add( RBox( new Vector3( size.x, t, size.z * 0.5f ), 0.001f ), cb, new Vector3( 0f, size.y * 0.5f + Mathf.Sin( 0.6f ) * size.z * 0.25f, s * ( size.z * 0.5f + Mathf.Cos( 0.6f ) * size.z * 0.25f ) ), Quaternion.Euler( -s * 35f, 0f, 0f ) );
                }
                // Something inside: old papers.
                p.Add( RBox( new Vector3( size.x * 0.9f, size.y * 0.7f, size.z * 0.85f ), 0.004f ), made["MH_PaperRoll"], new Vector3( 0f, -size.y * 0.12f, 0f ) );
            } else {
                p.Add( RBox( size, 0.006f, 2 ), cb, Vector3.zero );
                p.Add( RBox( new Vector3( size.x + 0.002f, 0.002f, 0.05f ), 0.0008f, 1 ), made["MH_Tape"], new Vector3( 0f, size.y * 0.5f, 0f ) );
                foreach ( float s in new[] { -1f, 1f } ) { p.Add( RBox( new Vector3( 0.002f, 0.07f, 0.05f ), 0.0008f, 1 ), made["MH_Tape"], new Vector3( s * ( size.x * 0.5f ), size.y * 0.5f - 0.035f, 0f ) ); }
            }
            return p;
        }

        // ---- Trash: a step can, lid propped on an overfull, tied bag ----

        static void TrashCan() {
            var can = F( "Kitchen", "Prop_TrashCan" );
            if ( can == null ) { return; }
            HideAll( can.Find( "Shell" ) );
            var p = new Parts();
            Material al = made["MH_Almond"];
            p.Add( Loft( new[] {
                Ci( 0.0f, 0.035f ), Ci( 0.165f, 0.035f ), Ci( 0.17f, 0.04f ), Ci( 0.19f, 0.595f ), Ci( 0.2f, 0.603f ), Ci( 0.2f, 0.618f ), Ci( 0.192f, 0.622f ), Ci( 0.186f, 0.605f ), Ci( 0.164f, 0.05f ), Ci( 0f, 0.05f ),
            }, 40, false, null, 50f ), al, Vector3.zero );
            p.Add( Loft( new[] { Ci( 0.15f, 0f ), Ci( 0.176f, 0.002f ), Ci( 0.178f, 0.04f ), Ci( 0.17f, 0.045f ) }, 40 ), made["MH_GreyPlastic"], Vector3.zero );
            p.Add( Pillow( new Vector3( 0.13f, 0.02f, 0.07f ), 0.008f, Vector3.zero, 3 ), made["MH_GreyPlastic"], new Vector3( 0f, 0.03f, -0.215f ) );
            // The lid, hinged at the back, propped open.
            var lid = new Parts();
            lid.Add( S( "trashlid", () => Lathe( new[] { 0.203f, 0f, 0.202f, 0.014f, 0.17f, 0.03f, 0f, 0.036f }, 40, true ) ), al, new Vector3( 0f, 0f, -0.2f ) );
            p.Add( lid, Matrix4x4.TRS( new Vector3( 0f, 0.622f, 0.2f ), Quaternion.Euler( 68f, 0f, 0f ), Vector3.one ) );
            p.Add( RBox( new Vector3( 0.08f, 0.03f, 0.03f ), 0.006f ), made["MH_GreyPlastic"], new Vector3( 0f, 0.61f, 0.205f ) );
            Place( can, "Can", p );
            // The bag: lumpy with whatever's in it, gathered and knotted at the top.
            var bag = can.Find( "TrashBag/Bag" );
            if ( bag != null ) {
                var q = new Parts();
                q.Add( Lump( new Vector3( 0.172f, 0.27f, 0.172f ), 41, 0.13f, 2.4f, -0.245f, ( v, d ) => {
                    float t = Mathf.InverseLerp( 0.1f, 0.27f, v.y );
                    float squeeze = Mathf.Lerp( 1f, 0.12f, t * t );
                    float th = Mathf.Atan2( v.z, v.x );
                    float folds = 1f + 0.12f * t * Mathf.Sin( th * 9f );
                    v.x *= squeeze * folds; v.z *= squeeze * folds;
                    float rr = new Vector2( v.x, v.z ).magnitude;
                    if ( rr > 0.183f ) { v.x *= 0.183f / rr; v.z *= 0.183f / rr; }
                    return v;
                } ), made["MH_TrashBag"], Vector3.zero );
                Swap( bag, "Bag", q );
            }
            var knot = can.Find( "TrashBag/Knot" );
            if ( knot != null ) {
                var q = new Parts();
                q.Add( Lump( new Vector3( 0.022f, 0.02f, 0.022f ), 43, 0.2f, 3f ), made["MH_TrashBag"], Vector3.zero );
                q.Add( Lump( new Vector3( 0.05f, 0.012f, 0.03f ), 44, 0.25f, 3f ), made["MH_TrashBag"], new Vector3( 0.035f, 0.02f, 0f ), Quaternion.Euler( 0f, 0f, 35f ) );
                q.Add( Lump( new Vector3( 0.05f, 0.012f, 0.03f ), 45, 0.25f, 3f ), made["MH_TrashBag"], new Vector3( -0.035f, 0.022f, 0.01f ), Quaternion.Euler( 0f, 20f, -40f ) );
                Swap( knot, "Knot", q );
            }
        }

        // ---- Appliances: rounded edges, real handles ----

        static void Soften( Transform t, float r ) {
            if ( t == null ) { return; }
            var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
            if ( mf == null || mr == null || mf.sharedMesh == null ) { return; }
            Vector3 size = Vector3.Scale( mf.sharedMesh.bounds.size, t.localScale );
            Vector3 center = Vector3.Scale( mf.sharedMesh.bounds.center, t.localScale );
            var mat = mr.sharedMaterial;
            var q = new Parts();
            q.Add( RBox( size, r, 3 ), mat, center );
            Swap( t, "Soft", q );
        }

        static void Appliances() {
            var fridge = F( "Kitchen", "Furn_Fridge" );
            if ( fridge != null ) {
                Soften( fridge.Find( "Body" ), 0.03f );
                Soften( fridge.Find( "Door_Freezer" ), 0.02f );
                Soften( fridge.Find( "Door_Fridge" ), 0.02f );
                Hide( fridge, "Handle_Freezer", "Handle_Fridge" );
                var p = new Parts();
                foreach ( var (y0, y1) in new[] { ( 1.37f, 1.69f ), ( 0.71f, 1.15f ) } ) {
                    p.Add( Tube( new[] { new Vector3( -0.38f, y0, -0.35f ), new Vector3( -0.38f, y0 + 0.01f, -0.39f ), new Vector3( -0.38f, y1 - 0.01f, -0.39f ), new Vector3( -0.38f, y1, -0.35f ) }, 0.011f, 10 ), made["MH_Almond"], Vector3.zero );
                }
                // Magnets.
                Material[] mm = { made["M_Crayon_Red"], made["MH_Bottle_Teal"], made["MH_DuckYellow"] };
                for ( int i = 0; i < 3; i++ ) { p.Add( Pillow( new Vector3( 0.04f, 0.04f, 0.01f ), 0.008f, new Vector3( 0f, 0f, 0.003f ), 3 ), mm[i], new Vector3( 0.15f + i * 0.08f, 1.45f + ( i % 2 ) * 0.07f, -0.356f ), Quaternion.Euler( 0f, 0f, i * 25f ) ); }
                Place( fridge, "Handles", p );
            }
            var back = F( "Kitchen", "Furn_Counter_Back" );
            if ( back != null ) {
                var dw = back.Find( "Dishwasher" );
                if ( dw != null ) {
                    Soften( dw.Find( "Front" ), 0.01f );
                    Hide( dw, "Handle" );
                    var p = new Parts();
                    p.Add( Tube( new[] { new Vector3( -0.22f, 0.76f, -0.02f ), new Vector3( -0.21f, 0.76f, -0.05f ), new Vector3( 0.21f, 0.76f, -0.05f ), new Vector3( 0.22f, 0.76f, -0.02f ) }, 0.009f, 8 ), made["MH_Chrome"], Vector3.zero );
                    Place( dw, "Handle", p );
                }
                Toaster( back.Find( "Prop_Toaster" ) );
            }
            var west = F( "Kitchen", "Furn_Counter_West" );
            Microwave( west != null ? west.Find( "Prop_Microwave" ) : null );
            WasherDryer( F( "Laundry", "Furn_WasherDryer" ) );
            var router = F( "Furn_StudyDesk", "Router" );
            Soften( router, 0.012f );
            var remote = F( "Furn_CoffeeTable", "Prop_TVRemote" );
            Soften( remote, 0.008f );
        }

        // ---- Plants: terracotta pots on saucers, mounded soil; none of them through a wall ----

        static void Plants() {
            PlantLeaves();
            MoveTVPlant();
            // Every potted plant in the house: the ones under Furniture/Plants and any placed on their own.
            var plants = rootT.GetComponentsInChildren<Transform>( true ).Where( t => t.Find( "Pot" ) != null && t.Find( "Foliage" ) != null ).ToList();
            L( "plants " + plants.Count );
            foreach ( Transform pl in plants ) {
                var pot = pl.Find( "Pot" ); var soil = pl.Find( "Soil" );
                if ( pot != null ) {
                    float R = pot.localScale.x * 0.5f, H = pot.localScale.y * 2f;
                    var q = new Parts(); q.Add( Pot( R, H ), Vector3.zero, Quaternion.identity );
                    Swap( pot, "Pot", q );
                }
                if ( soil != null ) {
                    float r = soil.localScale.x * 0.5f;
                    var q = new Parts();
                    q.Add( S( "soil" + r.ToString( "F3" ), () => Lump( new Vector3( r * 0.98f, 0.02f, r * 0.98f ), 51, 0.15f, 4f, -0.004f ) ), made["M_PlantSoil"], new Vector3( 0f, -0.02f, 0f ) );
                    Swap( soil, "Soil", q );
                }
            }
            // Keep every plant's leaves out of the walls: along each axis find the free span between the nearest walls
            // either side of the pot, shrink the fronds if they are wider than it, and slide the plant into it.
            Physics.SyncTransforms();
            var walls = Object.FindObjectsByType<BoxCollider>( FindObjectsInactive.Exclude ).Where( c => !c.isTrigger && c.name.StartsWith( "Wall" ) ).Select( c => c.bounds ).ToList();
            // Blinds hang in front of a wall: leaves shouldn't go through those either.
            foreach ( var bl in rootT.GetComponentsInChildren<Transform>( true ).Where( t => t.name == "Blinds" ) ) {
                var rs = bl.GetComponentsInChildren<Renderer>( true );
                if ( rs.Length == 0 ) { continue; }
                Bounds bb = rs[0].bounds; foreach ( var r in rs ) { bb.Encapsulate( r.bounds ); }
                walls.Add( bb );
            }
            foreach ( Transform pl in plants ) {
                var pot = pl.Find( "Pot" );
                var foliage = pl.Find( "Foliage" );
                if ( pot == null ) { continue; }
                Bounds All() {
                    var rs = pl.GetComponentsInChildren<Renderer>().Where( r => r.enabled ).ToList();
                    Bounds bb = rs[0].bounds; foreach ( var r in rs ) { bb.Encapsulate( r.bounds ); }
                    return bb;
                }
                Vector3 pc = pot.position;
                for ( int axis = 0; axis < 3; axis += 2 ) {
                    int other = 2 - axis;
                    Bounds b = All();
                    float lo = float.NegativeInfinity, hi = float.PositiveInfinity;
                    foreach ( var wb in walls ) {
                        if ( wb.max.y < b.min.y + 0.05f || wb.min.y > b.max.y - 0.05f ) { continue; }
                        if ( wb.max[other] < b.min[other] + 0.02f || wb.min[other] > b.max[other] - 0.02f ) { continue; }
                        if ( wb.size[axis] > 0.6f ) { continue; }                           // a wall running this way, not across
                        if ( wb.max[axis] <= pc[axis] ) { lo = Mathf.Max( lo, wb.max[axis] ); }
                        else if ( wb.min[axis] >= pc[axis] ) { hi = Mathf.Min( hi, wb.min[axis] ); }
                    }
                    lo += 0.03f; hi -= 0.03f;
                    float width = b.max[axis] - b.min[axis];
                    if ( foliage != null && width > hi - lo ) {
                        float k = Mathf.Max( 0.6f, ( hi - lo ) / width );
                        Vector3 sc = foliage.localScale; sc[axis] *= k; foliage.localScale = sc;
                        L( "plant " + pl.name + " fronds narrowed to " + k.ToString( "F2" ) + " on " + "xyz"[axis] );
                        b = All(); width = b.max[axis] - b.min[axis];
                    }
                    float move = 0f;
                    if ( b.min[axis] < lo ) { move = lo - b.min[axis]; }
                    else if ( b.max[axis] > hi ) { move = hi - b.max[axis]; }
                    if ( Mathf.Abs( move ) > 0.001f ) {
                        if ( Mathf.Abs( move ) > 0.6f ) { L( "plant " + pl.name + " would move too far " + move ); continue; }
                        Vector3 d = Vector3.zero; d[axis] = move;
                        pl.position += d; pc += d;
                        Physics.SyncTransforms();
                        L( "plant " + pl.name + " moved " + d.ToString( "F3" ) );
                    }
                }
            }
        }

        // ---- Living room: a padded plaid couch with rolled arms; a floral armchair ----

        static void Couch() {
            var c = F( "LivingRoom", "Furn_Couch" );
            if ( c == null ) { return; }
            Hide( c, "Base", "Back", "Arm_A", "Arm_B", "Cushion_A", "Cushion_B" );
            var p = new Parts();
            Material m = made["M_Couch"], cu = made["M_Couch_Cushion"];
            p.Add( Pillow( new Vector3( 0.72f, 0.34f, 1.82f ), 0.06f, new Vector3( 0.01f, 0.01f, 0f ), 8 ), m, new Vector3( -0.1f, 0.25f, 0f ) );
            p.Add( Pillow( new Vector3( 0.26f, 0.76f, 2.0f ), 0.1f, new Vector3( 0.02f, 0.02f, 0f ), 8 ), m, new Vector3( 0.33f, 0.46f, 0f ) );
            foreach ( float s in new[] { -1f, 1f } ) {
                p.Add( Pillow( new Vector3( 0.68f, 0.5f, 0.2f ), 0.07f, new Vector3( 0f, 0f, 0.02f ), 8 ), m, new Vector3( -0.13f, 0.31f, s * 0.99f ) );
                p.Add( Tube( new[] { new Vector3( -0.47f, 0.56f, s * 1.01f ), new Vector3( 0.22f, 0.56f, s * 1.01f ) }, 0.1f, 18, true ), m, Vector3.zero );
                foreach ( float x in new[] { -0.4f, 0.36f } ) { p.Add( S( "bunfoot", () => Lathe( new[] { 0f, 0f, 0.025f, 0f, 0.032f, 0.025f, 0.026f, 0.05f, 0f, 0.05f }, 16 ) ), made["M_Wood_Dark"], new Vector3( x, 0f, s * 0.95f ) ); }
                // Seat and back cushions.
                p.Add( Pillow( new Vector3( 0.6f, 0.12f, 0.88f ), 0.05f, new Vector3( 0.01f, 0.025f, 0.012f ), 8 ), cu, new Vector3( -0.14f, 0.47f, s * 0.445f ) );
                p.Add( Pillow( new Vector3( 0.17f, 0.42f, 0.86f ), 0.07f, new Vector3( 0.04f, 0.015f, 0.015f ), 8 ), cu, new Vector3( 0.16f, 0.74f, s * 0.445f ), Quaternion.Euler( 0f, 0f, 12f ) );
            }
            // A floral throw pillow, slumped in the corner.
            p.Add( Pillow( new Vector3( 0.12f, 0.4f, 0.4f ), 0.06f, new Vector3( 0.05f, 0.01f, 0.01f ), 8 ), made["M_Armchair"], new Vector3( 0.0f, 0.68f, -0.74f ), Quaternion.Euler( 10f, 0f, 22f ) );
            Place( c, "Couch", p );
        }

        static void Armchair() {
            var c = F( "LivingRoom", "Furn_Chair" );
            if ( c == null ) { return; }
            Hide( c, "Seat", "Back" );
            var p = new Parts();
            Material m = made["M_Armchair"];
            p.Add( Pillow( new Vector3( 0.88f, 0.3f, 0.74f ), 0.05f, new Vector3( 0.01f, 0.01f, 0.01f ), 8 ), m, new Vector3( 0f, 0.21f, 0.08f ) );
            p.Add( Pillow( new Vector3( 0.62f, 0.13f, 0.62f ), 0.05f, new Vector3( 0.01f, 0.025f, 0.01f ), 8 ), m, new Vector3( 0f, 0.42f, 0.13f ) );
            p.Add( Pillow( new Vector3( 0.88f, 0.84f, 0.2f ), 0.1f, new Vector3( 0.01f, 0.02f, 0.03f ), 8 ), m, new Vector3( 0f, 0.47f, -0.35f ) );
            p.Add( Pillow( new Vector3( 0.6f, 0.46f, 0.15f ), 0.07f, new Vector3( 0.015f, 0.01f, 0.04f ), 8 ), m, new Vector3( 0f, 0.7f, -0.2f ), Quaternion.Euler( -10f, 0f, 0f ) );
            foreach ( float s in new[] { -1f, 1f } ) {
                p.Add( Pillow( new Vector3( 0.13f, 0.36f, 0.7f ), 0.05f, new Vector3( 0.015f, 0f, 0.01f ), 8 ), m, new Vector3( s * 0.375f, 0.47f, 0.09f ) );
                p.Add( Tube( new[] { new Vector3( s * 0.385f, 0.65f, -0.27f ), new Vector3( s * 0.385f, 0.65f, 0.45f ) }, 0.075f, 16, true ), m, Vector3.zero );
                foreach ( float z in new[] { -0.36f, 0.38f } ) { p.Add( S( "bunfoot", null ), made["M_Wood_Dark"], new Vector3( s * 0.36f, 0f, z ) ); }
            }
            Place( c, "Chair", p );
        }

        // ---- Study: a CRT and a beige tower, an office chair, boxes, the dress form ----

        static void Study() {
            var desk = F( "Study", "Furn_StudyDesk" );
            if ( desk != null ) {
                Hide( desk, "Monitor", "Keyboard", "Tower" );
                var p = new Parts();
                Material beige = made["MH_Almond"];
                // Monitor facing -x: a bezel, a deep tapering back, a swivel base. Built round the screen (which stays: it
                // is the part that lights up), its glass just in front of the bezel.
                Vector3 mc = new( 0.08f, 0.76f, 0.3f );
                var scr = desk.Find( "Monitor_Screen" );
                if ( scr != null ) {
                    scr.GetComponent<Renderer>().enabled = true;
                    Vector3 sl = Vector3.Scale( desk.InverseTransformPoint( scr.GetComponent<Renderer>().bounds.center ), desk.lossyScale );
                    mc = sl + new Vector3( 0.162f, -0.225f, 0f );
                    mc.y = Mathf.Min( mc.y, 0.76f );
                }
                p.Add( S( "swivel", () => Lathe( new[] { 0f, 0f, 0.1f, 0f, 0.1f, 0.012f, 0.06f, 0.022f, 0.05f, 0.04f, 0f, 0.04f }, 24 ) ), beige, mc );
                p.Add( Pillow( new Vector3( 0.07f, 0.36f, 0.42f ), 0.02f, new Vector3( 0.004f, 0f, 0f ), 4 ), beige, mc + new Vector3( -0.12f, 0.22f, 0f ) );
                p.Add( RBox( new Vector3( 0.32f, 0.3f, 0.36f ), 0.03f, 4, v => { float t = Mathf.InverseLerp( -0.16f, 0.16f, v.x ); v.y *= Mathf.Lerp( 1f, 0.6f, t ); v.z *= Mathf.Lerp( 1f, 0.6f, t ); return v; } ), beige, mc + new Vector3( 0.07f, 0.21f, 0f ) );
                p.Add( RBox( new Vector3( 0.004f, 0.012f, 0.012f ), 0.002f ), made["M_LED_Green"], mc + new Vector3( -0.157f, 0.06f, 0.17f ) );
                // Keyboard: a beige wedge with rows of keys.
                Vector3 kc = new( -0.2f, 0.75f, 0.3f );
                p.Add( RBox( new Vector3( 0.17f, 0.025f, 0.46f ), 0.006f, 3, v => { v.y += ( v.x + 0.085f ) / 0.17f * 0.012f * ( v.y > 0f ? 1f : 0f ); return v; } ), beige, kc + new Vector3( 0f, 0.012f, 0f ) );
                for ( int row = 0; row < 5; row++ ) {
                    float x = kc.x - 0.06f + row * 0.03f, y = kc.y + 0.03f + ( 4 - row ) * 0.0025f;
                    int keys = row == 0 ? 1 : 14;
                    for ( int k = 0; k < keys; k++ ) {
                        float w = row == 0 ? 0.13f : 0.022f;
                        float z = row == 0 ? kc.z : kc.z - 0.17f + k * 0.0255f + ( row % 2 ) * 0.008f;
                        p.Add( S( "key" + ( row == 0 ? "space" : "" ), () => RBox( new Vector3( 0.022f, 0.01f, w ), 0.003f, 1 ) ), made["MH_Porcelain"], new Vector3( x, y, z ) );
                    }
                }
                p.Add( Lump( new Vector3( 0.055f, 0.018f, 0.032f ), 61, 0.05f, 2f, -0.016f ), beige, new Vector3( -0.2f, 0.768f, 0.62f ) );
                p.Add( Tube( new[] { new Vector3( -0.15f, 0.76f, 0.62f ), new Vector3( 0.1f, 0.756f, 0.6f ), new Vector3( 0.2f, 0.756f, 0.5f ), new Vector3( 0.3f, 0.756f, 0.4f ) }, 0.0025f, 6 ), made["MH_GreyPlastic"], Vector3.zero );
                // The tower under the desk, facing -x.
                Vector3 tw = new( 0.1f, 0.0f, -0.6f );
                p.Add( Pillow( new Vector3( 0.45f, 0.42f, 0.19f ), 0.012f, Vector3.zero, 4 ), beige, tw + new Vector3( 0f, 0.21f, 0f ) );
                p.Add( RBox( new Vector3( 0.01f, 0.4f, 0.18f ), 0.005f ), made["MH_Porcelain"], tw + new Vector3( -0.226f, 0.21f, 0f ) );
                p.Add( RBox( new Vector3( 0.004f, 0.012f, 0.1f ), 0.002f ), made["MH_GreyPlastic"], tw + new Vector3( -0.232f, 0.34f, 0f ) );
                p.Add( RBox( new Vector3( 0.004f, 0.035f, 0.14f ), 0.002f ), made["MH_GreyPlastic"], tw + new Vector3( -0.232f, 0.27f, 0f ) );
                p.Add( RBox( new Vector3( 0.006f, 0.02f, 0.02f ), 0.004f ), made["MH_GreyPlastic"], tw + new Vector3( -0.233f, 0.1f, 0.05f ) );
                p.Add( RBox( new Vector3( 0.004f, 0.006f, 0.006f ), 0.002f ), made["M_LED_Green"], tw + new Vector3( -0.233f, 0.1f, -0.03f ) );
                Place( desk, "Computer", p );
            }
            var chair = F( "Study", "Furn_StudyChair" );
            if ( chair != null ) {
                Hide( chair, "Seat", "Back", "Post" );
                var p = new Parts();
                for ( int k = 0; k < 5; k++ ) {
                    Quaternion r = Yaw( k * 72f );
                    p.Add( Tube( new[] { new Vector3( 0f, 0.07f, 0f ), r * new Vector3( 0f, 0.06f, 0.29f ) }, 0.018f, 8, true, 0.012f ), made["MH_BlackPlastic"], Vector3.zero );
                    p.Add( Lump( new Vector3( 0.025f, 0.025f, 0.025f ), 70 + k, 0f, 1f ), made["MH_BlackPlastic"], r * new Vector3( 0f, 0.028f, 0.29f ) );
                }
                p.Add( S( "gaslift", () => Lathe( new[] { 0.03f, 0.05f, 0.03f, 0.2f, 0.02f, 0.21f, 0.02f, 0.4f, 0f, 0.41f }, 16 ) ), made["MH_Chrome"], Vector3.zero );
                p.Add( Pillow( new Vector3( 0.48f, 0.08f, 0.48f ), 0.04f, new Vector3( 0.01f, 0.02f, 0.01f ), 6 ), made["M_Fabric_Dark"], new Vector3( 0f, 0.46f, 0.02f ) );
                p.Add( Tube( new[] { new Vector3( 0f, 0.42f, -0.1f ), new Vector3( 0f, 0.42f, -0.24f ), new Vector3( 0f, 0.6f, -0.26f ) }, 0.015f, 8 ), made["MH_BlackPlastic"], Vector3.zero );
                p.Add( Pillow( new Vector3( 0.44f, 0.46f, 0.07f ), 0.035f, new Vector3( 0.01f, 0.01f, 0.02f ), 6 ), made["M_Fabric_Dark"], new Vector3( 0f, 0.82f, -0.25f ), Quaternion.Euler( -8f, 0f, 0f ) );
                Place( chair, "Chair", p );
            }
            foreach ( string b in new[] { "Boxes_A", "Boxes_B" } ) {
                var bt = F( "Study", b );
                if ( bt == null ) { continue; }
                var q = new Parts(); q.Add( CardboardBox( bt.localScale, false ), Vector3.zero, Quaternion.identity );
                Swap( bt, "CardBox", q );
            }
            var form = F( "Study", "Prop_DressForm" );
            if ( form != null ) {
                Hide( form, "Torso", "Shoulders" );
                var p = new Parts();
                // Hips, waist, bust, shoulders, as a stack of ellipses.
                p.Add( Loft( new[] {
                    El( 0.03f, 0.03f, 1.02f ), El( 0.14f, 0.11f, 1.04f ), El( 0.17f, 0.13f, 1.12f ), El( 0.16f, 0.12f, 1.22f ), El( 0.13f, 0.1f, 1.33f ), El( 0.15f, 0.115f, 1.45f ),
                    El( 0.17f, 0.13f, 1.53f ), El( 0.18f, 0.11f, 1.61f ), El( 0.16f, 0.09f, 1.66f ), El( 0.07f, 0.06f, 1.7f ), El( 0.045f, 0.045f, 1.71f ), El( 0.045f, 0.045f, 1.72f ), El( 0.01f, 0.01f, 1.72f ),
                }, 32, false, null, 60f ), made["M_DressForm"], Vector3.zero );
                Place( form, "Form", p );
            }
        }

        // ---- The brother's room ----

        static void Brother() {
            var tv = F( "BrotherRoom", "Furn_BrotherTV" );
            if ( tv != null ) {
                Hide( tv, "Set", "Console" );
                var p = new Parts();
                Material shell = made["MH_GreyPlastic"];
                // A 20-inch CRT facing +x: the bezel, a speaker grille, a deep back, rabbit ears.
                Vector3 c = new( 0f, 0.72f, -0.1f );
                p.Add( Pillow( new Vector3( 0.06f, 0.42f, 0.55f ), 0.02f, new Vector3( 0.004f, 0f, 0f ), 4 ), shell, c + new Vector3( 0.17f, 0f, 0f ) );
                p.Add( RBox( new Vector3( 0.32f, 0.38f, 0.5f ), 0.04f, 4, v => { float t = Mathf.InverseLerp( 0.16f, -0.16f, v.x ); v.y *= Mathf.Lerp( 1f, 0.62f, t ); v.z *= Mathf.Lerp( 1f, 0.6f, t ); return v; } ), shell, c + new Vector3( -0.02f, 0.0f, 0f ) );
                p.Add( RBox( new Vector3( 0.004f, 0.025f, 0.4f ), 0.002f ), made["MH_BlackPlastic"], c + new Vector3( 0.201f, -0.185f, 0f ) );
                for ( int i = 0; i < 3; i++ ) { p.Add( RBox( new Vector3( 0.006f, 0.012f, 0.02f ), 0.003f ), made["MH_BlackPlastic"], c + new Vector3( 0.202f, -0.185f, 0.21f - i * 0.03f ) ); }
                Vector3 ant = c + new Vector3( -0.02f, 0.2f, 0f );
                p.Add( S( "antbase", () => Lathe( new[] { 0f, 0f, 0.05f, 0f, 0.045f, 0.03f, 0f, 0.035f }, 16 ) ), made["MH_BlackPlastic"], ant );
                p.Add( Tube( new[] { ant + new Vector3( 0f, 0.03f, -0.01f ), ant + new Vector3( -0.08f, 0.45f, -0.22f ) }, 0.003f, 6 ), made["MH_Chrome"], Vector3.zero );
                p.Add( Tube( new[] { ant + new Vector3( 0f, 0.03f, 0.01f ), ant + new Vector3( 0.04f, 0.4f, 0.3f ) }, 0.003f, 6 ), made["MH_Chrome"], Vector3.zero );
                // The console on the shelf below: a grey slab, a cartridge slot, two buttons, two ports.
                Vector3 k = new( 0f, 0.5f, 0.38f );
                p.Add( Pillow( new Vector3( 0.22f, 0.06f, 0.25f ), 0.015f, new Vector3( 0f, 0.003f, 0f ), 4 ), made["MH_GreyPlastic"], k + new Vector3( 0f, 0.03f, 0f ) );
                p.Add( RBox( new Vector3( 0.1f, 0.012f, 0.15f ), 0.004f ), made["MH_BlackPlastic"], k + new Vector3( -0.03f, 0.063f, 0f ) );
                for ( int i = 0; i < 2; i++ ) {
                    p.Add( RBox( new Vector3( 0.02f, 0.008f, 0.03f ), 0.003f ), made["M_Crayon_Red"], k + new Vector3( 0.07f, 0.064f, -0.06f + i * 0.04f ) );
                    p.Add( RBox( new Vector3( 0.004f, 0.015f, 0.03f ), 0.002f ), made["MH_BlackPlastic"], k + new Vector3( 0.111f, 0.025f, -0.07f + i * 0.05f ) );
                }
                Place( tv, "TV", p );
            }
            var decor = F( "BrotherRoom", "Decor" );
            if ( decor == null ) { return; }
            var ctrl = decor.Find( "Controller" );
            if ( ctrl != null ) {
                var q = new Parts();
                Material g = made["MH_GreyPlastic"];
                q.Add( Pillow( new Vector3( 0.07f, 0.022f, 0.05f ), 0.01f, new Vector3( 0f, 0.003f, 0f ), 4 ), g, Vector3.zero );
                foreach ( float s in new[] { -1f, 1f } ) { q.Add( Lump( new Vector3( 0.035f, 0.013f, 0.032f ), 80, 0f, 1f ), g, new Vector3( s * 0.045f, 0f, 0.005f ) ); }
                q.Add( RBox( new Vector3( 0.022f, 0.006f, 0.006f ), 0.002f ), made["MH_BlackPlastic"], new Vector3( -0.045f, 0.013f, 0.005f ) );
                q.Add( RBox( new Vector3( 0.006f, 0.006f, 0.022f ), 0.002f ), made["MH_BlackPlastic"], new Vector3( -0.045f, 0.013f, 0.005f ) );
                q.Add( Lump( new Vector3( 0.007f, 0.004f, 0.007f ), 81, 0f, 1f ), made["M_Crayon_Red"], new Vector3( 0.04f, 0.013f, 0f ) );
                q.Add( Lump( new Vector3( 0.007f, 0.004f, 0.007f ), 82, 0f, 1f ), made["M_Crayon_Red"], new Vector3( 0.055f, 0.013f, 0.012f ) );
                Swap( ctrl, "Controller", q );
                // Its cord, across the floor and up the stand to the console.
                var cord = new Parts();
                Vector3 a = ctrl.position + ctrl.rotation * new Vector3( 0f, 0f, 0.03f );
                var tvT = F( "BrotherRoom", "Furn_BrotherTV" );
                if ( tvT != null ) {
                    Vector3 port = tvT.TransformPoint( new Vector3( 0.115f, 0.525f, 0.33f ) );
                    float floor = tvT.position.y + 0.006f;
                    cord.Add( Tube( new[] { a, new Vector3( a.x - 0.05f, floor, a.z + 0.06f ), new Vector3( ( a.x + port.x ) * 0.5f + 0.1f, floor, ( a.z + port.z ) * 0.5f + 0.15f ), new Vector3( port.x + 0.03f, floor, port.z ), new Vector3( port.x + 0.025f, port.y - 0.1f, port.z ), port }, 0.003f, 6 ), made["MH_GreyPlastic"], Vector3.zero );
                    Place( decor, "Cord", cord );
                }
            }
            var bean = decor.Find( "BeanBag" );
            if ( bean != null ) {
                var q = new Parts();
                q.Add( Lump( new Vector3( 0.4f, 0.27f, 0.38f ), 91, 0.08f, 2f, -0.2f, ( v, d ) => {
                    // Slumped: a hollow where someone sat, a fuller back.
                    float sit = Mathf.Exp( -( ( v.x + 0.05f ) * ( v.x + 0.05f ) + v.z * v.z ) / 0.04f );
                    if ( v.y > 0f ) { v.y -= sit * 0.12f; }
                    v.y += Mathf.Max( 0f, v.x ) * 0.15f * Mathf.Clamp01( v.y * 4f + 0.5f );
                    return v;
                } ), made["M_Bedding_Brother"], Vector3.zero );
                Swap( bean, "BeanBag", q );
            }
            foreach ( var (name, mats) in new[] { ( "ClothesPile_A", new[] { "MH_Denim", "MH_Cloth_Grey" } ), ( "ClothesPile_B", new[] { "MH_Cloth_Green", "MH_Cloth_Red" } ) } ) {
                var t = decor.Find( name );
                if ( t == null ) { continue; }
                Vector3 s = t.localScale * 0.5f;
                var q = new Parts();
                float floorY = -( t.position.y - 2.8f );
                q.Add( Lump( new Vector3( s.x, s.y * 1.1f, s.z ), name.GetHashCode() & 0xff, 0.25f, 3.5f, floorY, ( v, d ) => { v.y += 0.012f * Mathf.Sin( v.x * 60f + v.z * 35f ); return v; } ), made[mats[0]], Vector3.zero );
                q.Add( Lump( new Vector3( s.x * 0.6f, s.y * 0.7f, s.z * 0.5f ), 7, 0.3f, 4f, floorY ), made[mats[1]], new Vector3( s.x * 0.35f, s.y * 0.4f, -s.z * 0.2f ), Yaw( 30f ) );
                Swap( t, "Clothes", q );
            }
            TornPoster( decor );
        }

        // The space poster, torn in half on purpose: the left half stays up on the west wall (away from the window),
        // its torn edge curling off the wall, a scrap still under the tape at the top right, the rest balled up below.
        static void TornPoster( Transform decor ) {
            var old = decor.Find( "Poster_A" );
            if ( old != null ) { old.GetComponent<Renderer>().enabled = false; }
            float zc = 9.3f, yc = 4.25f, w = 0.5f, h = 0.7f;
            float wallX = Face( new Vector3( 5.6f, yc, zc ), Vector3.left, 4.575f );
            var p = new Parts();
            p.Add( S( "postertorn", () => {
                var g = new MeshGen();
                g.Grid( 20, 28, ( u, v ) => {
                    float curl = 0.03f * Mathf.SmoothStep( 0f, 1f, Mathf.InverseLerp( 0.25f, 0.5f, u ) ) * Mathf.Pow( 1f - v, 1.6f ) + 0.004f * Mathf.InverseLerp( 0.3f, 0.5f, u );
                    return ( new Vector3( 0.003f + curl, ( v - 0.5f ) * h, ( u - 0.5f ) * w ), new Vector2( u, v ) );
                } );
                return Finish( g );
            } ), made["PosterTorn"], new Vector3( wallX, yc, zc ) );
            foreach ( var (u, v, a) in new[] { ( 0.04f, 0.97f, 40f ), ( 0.04f, 0.03f, -40f ), ( 0.95f, 0.97f, -40f ) } ) {
                p.Add( RBox( new Vector3( 0.0015f, 0.02f, 0.055f ), 0.0005f, 1 ), made["MH_Tape"], new Vector3( wallX + 0.0045f, yc + ( v - 0.5f ) * h, zc + ( u - 0.5f ) * w ), Quaternion.Euler( a, 0f, 0f ) );
            }
            // The other half, crumpled on the floor under it.
            p.Add( Lump( new Vector3( 0.085f, 0.07f, 0.08f ), 101, 0.35f, 5f, -0.065f ), made["Poster_Space"], new Vector3( wallX + 0.25f, 2.8f + 0.065f, zc + 0.35f ) );
            Place( decor, "PosterTorn", p );
        }

        // ---- Closets: clothes on hangers ----

        static void Closets() {
            string[] shirtMats = { "MH_Cloth_Red", "MH_Cloth_Yellow", "MH_Cloth_Blue", "MH_Cloth_Green" };
            for ( int i = 1; i <= 4; i++ ) {
                var t = F( "YourCloset", "Shirt_" + i );
                if ( t == null ) { continue; }
                var q = new Parts();
                float top = 4.40f - t.position.y;   // the rod, relative to the shirt
                q.Add( Garment( made[shirtMats[i - 1]], 0.55f, 0.36f, 0.035f, i ), new Vector3( 0f, top, 0f ), Yaw( ( i - 2.5f ) * 4f ) );
                Swap( t, "Shirt", q );
            }
            for ( int i = 1; i <= 6; i++ ) {
                var t = F( "WalkIn", "Coat_" + i );
                if ( t == null ) { continue; }
                var mr = t.GetComponent<MeshRenderer>();
                Material m = made.TryGetValue( mr.sharedMaterial.name, out var mm ) ? mm : mr.sharedMaterial;
                var q = new Parts();
                float top = 4.65f - t.position.y;
                q.Add( Garment( m, t.localScale.y * 0.95f, 0.42f, 0.06f, i + 10 ), new Vector3( 0f, top, 0f ), Yaw( ( i % 3 - 1 ) * 5f ) );
                Swap( t, "Coat", q );
            }
            var rack = F( "Entry", "Furn_ShoeRack" );
            if ( rack != null ) {
                foreach ( string s in new[] { "Shoe_A", "Shoe_B", "Shoe_C", "Shoe_D" } ) {
                    var t = rack.Find( s );
                    if ( t == null ) { continue; }
                    Vector3 sz = t.localScale;
                    var mr = t.GetComponent<MeshRenderer>();
                    var q = new Parts();
                    q.Add( Pillow( new Vector3( sz.x, 0.02f, sz.z * 0.95f ), 0.008f, Vector3.zero, 3, v => { v.z *= 1f - 0.25f * Mathf.InverseLerp( -sz.x * 0.2f, sz.x * 0.5f, -v.x ); return v; } ), made["MH_Rubber"], new Vector3( 0f, -sz.y * 0.5f + 0.01f, 0f ) );
                    q.Add( Lump( new Vector3( sz.x * 0.5f, sz.y * 0.5f, sz.z * 0.45f ), s.GetHashCode() & 0xff, 0.04f, 2f, -sz.y * 0.5f + 0.012f, ( v, d ) => { if ( v.x > sz.x * 0.1f ) { v.y = Mathf.Min( v.y, sz.y * 0.5f * ( 1f - ( v.x - sz.x * 0.1f ) / ( sz.x * 0.4f ) ) * 0.9f + 0.002f ); } return v; } ), mr.sharedMaterial, new Vector3( 0f, 0.005f, 0f ) );
                    Swap( t, "Shoe", q );
                }
            }
        }

        // ---- Dining room and coffee table: turned legs, spindle backs, softened tops ----

        static Mesh TurnedLeg( float h, float r ) => S( "leg" + h.ToString( "F2" ) + r.ToString( "F3" ), () => Lathe( new[] {
            0f, 0f, r * 0.7f, 0f, r * 0.75f, h * 0.04f, r * 0.9f, h * 0.1f, r * 1.05f, h * 0.18f, r * 0.75f, h * 0.27f, r * 0.8f, h * 0.55f, r * 1.0f, h * 0.68f, r * 0.7f, h * 0.74f,
            r * 1.1f, h * 0.8f, r * 1.1f, h * 1f, 0f, h }, 16, false, 50f ) );

        static void Dining() {
            foreach ( var t in rootT.GetComponentsInChildren<Transform>( true ).Where( x => x.name.StartsWith( "Furn_DiningChair" ) || x.name == "Furn_DiningTable" || x.name == "Furn_CoffeeTable" ).ToList() ) {
                foreach ( Transform c in t ) {
                    if ( c.name.StartsWith( "Leg_" ) && c.GetComponent<MeshFilter>() != null ) {
                        Vector3 s = c.localScale;
                        var q = new Parts();
                        q.Add( TurnedLeg( s.y, Mathf.Min( s.x, s.z ) * 0.55f ), c.GetComponent<MeshRenderer>().sharedMaterial, new Vector3( 0f, -s.y * 0.5f, 0f ) );
                        Swap( c, "Leg", q );
                    } else if ( c.name == "Top" || c.name == "Seat" ) {
                        Soften( c, 0.012f );
                    } else if ( c.name == "Back" && t.name.StartsWith( "Furn_DiningChair" ) ) {
                        Vector3 s = c.localScale;
                        Material m = c.GetComponent<MeshRenderer>().sharedMaterial;
                        var q = new Parts();
                        q.Add( Pillow( new Vector3( s.x, 0.08f, s.z ), 0.012f, new Vector3( 0f, 0.006f, 0f ), 3, v => { v.z -= ( 1f - 4f * v.x * v.x / ( s.x * s.x ) ) * 0.015f * Mathf.Sign( c.localPosition.z ); return v; } ), m, new Vector3( 0f, s.y * 0.5f - 0.04f, 0f ) );
                        q.Add( RBox( new Vector3( s.x, 0.03f, s.z * 0.8f ), 0.008f ), m, new Vector3( 0f, -s.y * 0.5f + 0.08f, 0f ) );
                        for ( int i = 0; i < 4; i++ ) {
                            float x = ( i - 1.5f ) * s.x * 0.22f;
                            q.Add( S( "spindle", () => Lathe( new[] { 0.009f, 0f, 0.012f, 0.05f, 0.009f, 0.12f, 0.013f, 0.2f, 0.009f, 0.29f }, 10 ) ), m, new Vector3( x, -s.y * 0.5f + 0.09f, 0f ) );
                        }
                        foreach ( float sx in new[] { -1f, 1f } ) { q.Add( RBox( new Vector3( 0.035f, s.y, s.z ), 0.01f ), m, new Vector3( sx * ( s.x * 0.5f - 0.0175f ), 0f, 0f ) ); }
                        Swap( c, "ChairBack", q );
                    }
                }
            }
        }

        // ---- The west cabinet doors: all hinged at their south end, so none swings into the pantry wall ----

        static void WestDoors() {
            var counter = F( "Kitchen", "Furn_Counter_West" );
            if ( counter == null ) { return; }
            var d1 = counter.Find( "CabinetDoor_West_01" );
            float angle = DoorAngle( d1 );
            for ( int k = 2; k <= 5; k++ ) {
                var door = counter.Find( "CabinetDoor_West_0" + k );
                if ( door == null ) { continue; }
                var panel = door.Find( "Panel" ); var handle = door.Find( "Handle" );
                Bounds pb = panel.GetComponent<Renderer>().bounds;
                if ( pb.center.z > door.position.z ) { continue; }   // already hinged at its low end
                var kids = door.Cast<Transform>().Select( c => ( c, c.position, c.rotation ) ).ToList();
                float gap = door.position.z - pb.max.z;
                door.position = new Vector3( door.position.x, door.position.y, pb.min.z - gap );
                foreach ( var (c, pos, rot) in kids ) { c.position = pos; c.rotation = rot; }
                if ( handle != null ) { Vector3 hp = handle.position; hp.z = pb.min.z + pb.max.z - hp.z; handle.position = hp; }
                SetDoorAngle( door, angle );
                L( "west door " + k + " now hinged at z " + door.position.z.ToString( "F3" ) );
            }
            DoorClearance();
        }

        // Any kitchen door that would swing into a wall (or the stove's knobs) opens only as far as it can.
        static void DoorClearance() {
            Physics.SyncTransforms();
            var blockers = Object.FindObjectsByType<Collider>( FindObjectsInactive.Exclude ).Where( c => !c.isTrigger && ( c.name.StartsWith( "Wall" ) || c.name == "StoveControls" ) ).ToList();
            var kitchen = F( "Kitchen", "Furn_Counter_Back" )?.parent;
            if ( kitchen == null ) { return; }
            foreach ( var t in kitchen.GetComponentsInChildren<Transform>( true ).Where( x => x.name.StartsWith( "CabinetDoor_" ) ).ToList() ) {
                var d = DoorOf( t );
                if ( d == null ) { continue; }
                var so = new SerializedObject( d );
                var angP = so.FindProperty( "openAngle" );
                var hinge = so.FindProperty( "hinge" ).objectReferenceValue as Transform ?? t;
                var panel = t.GetComponentsInChildren<Renderer>().OrderByDescending( r => r.bounds.size.magnitude ).FirstOrDefault();
                if ( panel == null ) { continue; }
                float a0 = angP.floatValue, a = a0;
                Quaternion closed = hinge.localRotation;
                bool Hits( float ang ) {
                    hinge.localRotation = closed * Quaternion.Euler( 0f, ang, 0f );
                    Physics.SyncTransforms();
                    Bounds pb = panel.bounds; pb.Expand( -0.004f );
                    bool hit = blockers.Any( c => !c.transform.IsChildOf( t ) && c.bounds.Intersects( pb ) );
                    return hit;
                }
                while ( Mathf.Abs( a ) > 60f && Hits( a ) ) { a -= Mathf.Sign( a ) * 5f; }
                hinge.localRotation = closed;
                Physics.SyncTransforms();
                if ( a != a0 ) {
                    angP.floatValue = a; so.ApplyModifiedPropertiesWithoutUndo();
                    L( "door " + t.name + " opens " + a + " (was " + a0 + ")" );
                }
            }
        }

        static MonoBehaviour DoorOf( Transform t ) => t == null ? null : t.GetComponents<MonoBehaviour>().FirstOrDefault( m => m != null && m.GetType().Name == "Door" );
        static float DoorAngle( Transform t ) {
            var d = DoorOf( t );
            return d == null ? 95f : new SerializedObject( d ).FindProperty( "openAngle" ).floatValue;
        }
        static void SetDoorAngle( Transform t, float a ) {
            var d = DoorOf( t );
            if ( d == null ) { return; }
            var so = new SerializedObject( d );
            so.FindProperty( "openAngle" ).floatValue = a;
            var hinge = so.FindProperty( "hinge" );
            if ( hinge.objectReferenceValue != null && hinge.objectReferenceValue != t ) { L( "door " + t.name + " hinge is " + hinge.objectReferenceValue.name ); }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- The floor band: the wood edge between the storeys carries on across the foyer's front wall ----

        static void FloorBand( Transform root, Transform dress ) {
            rootT = root;
            float face = Face( new Vector3( 6.9f, 2.7f, 2.0f ), Vector3.back, 0.15f );
            var p = new Parts();
            var band = RBox( new Vector3( 3.2f, 0.2f, 0.022f ), 0.003f, 2 );
            p.Add( band, made["Wood"], new Vector3( 6.9f, 2.7f, face + 0.011f ) );
            Place( dress, "FloorBand", p );
            L( "floor band at z " + face.ToString( "F3" ) );
        }
    }
}
