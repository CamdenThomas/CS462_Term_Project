using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TroUble.EditorTools {
    /// <summary>
    /// Dresses the greybox house as a dated, lived-in 90s home (TroUble > Art > Dress House; run Rebuild House
    /// Textures first). Re-running it is safe: it rebuilds everything it made in place.
    ///   Shell: every wall, ceiling, slab and floor box gets a mesh with UVs in world meters, so wallpaper lines up
    ///     wall to wall and sits at the right height (chair rails, borders), and each side of a wall takes the
    ///     paper of the room it faces (the outside gets siding).
    ///   Furniture boxes made of wood, fabric, laminate or tile get UVs in meters too, so patterns aren't stretched.
    ///   Materials get their textures, tinted to keep the brightness the lighting was tuned for.
    ///   Doors: six-panel walnut room doors, honey-oak cathedral cabinet doors (their faces mapped whole), walnut trim.
    ///   Dressing: carpet in the bedrooms, curtains, thrift-store art (and the marks where pictures used to hang),
    ///     water stains, drip marks, sun-faded halos round the windows and darker patches where furniture stood, outlets,
    ///     a walnut cap on the stair railing, the pencil height marks by your closet door, the torn paper in it, and the bookcases.
    ///   Story props: what the week's story changes in the house (HouseDressing.Story.cs).
    /// </summary>
    public static partial class HouseDressing {
        const string Tex = HouseTextures.Dir, CC0 = "Assets/Project/DriveAssets/Textures/CC0/", Mat = "Assets/Project/Art/Materials/", HMat = Mat + "House/";
        const string MeshDir = "Assets/Project/Art/Meshes/House/";
        const string ShellAsset = MeshDir + "HouseShell.asset", BoxAsset = MeshDir + "BoxUV.asset", DressAsset = MeshDir + "Dressing.asset";

        // ---- Rooms: which paper is on which side of a wall ----

        struct Room { public string Name; public int Floor; public Rect R; public string Style; }
        // The halls, foyer and stairs share the living room's paper. Under the open stairwell it has no ceiling grime at
        // the top (WP_LivingLow), and upstairs over the stairwell it's the floral alone, carrying on up (WP_LivingUpper).
        static readonly Room[] Rooms = {
            R( "Closet_UnderStairs", 0, 7.3f, 8.5f, 2.5f, 5f, "WP_LivingLow" ),
            R( "Foyer", 0, 5f, 8.5f, 0f, 2.5f, "WP_LivingLow" ),
            R( "Foyer_Stairs", 0, 5f, 7.3f, 2.5f, 5f, "WP_Living" ),
            R( "HalfBath", 0, 10.3f, 12f, 0f, 2.2f, "WP_Bath" ),
            R( "Laundry", 0, 8.5f, 12f, 0f, 5f, "Paint_Laundry" ),
            R( "Living", 0, 0f, 5f, 0f, 5f, "WP_Living" ),
            R( "Pantry", 0, 0f, 1.8f, 8.4f, 10f, "Paint_Closet" ),
            R( "Kitchen", 0, 0f, 7.3f, 5f, 10f, "WP_Kitchen" ),
            R( "Dining", 0, 7.3f, 12f, 5f, 10f, "WP_Dining" ),
            R( "Void_Entry", 1, 5.3f, 8.5f, 0f, 2.5f, "WP_LivingUpper" ),
            R( "Void_Stairs", 1, 7.3f, 8.5f, 2.5f, 5f, "WP_LivingUpper" ),
            R( "WalkIn", 1, 0f, 2.2f, 3.4f, 5f, "Paint_Closet" ),
            R( "Parents", 1, 0f, 5.3f, 0f, 5f, "WP_Parents" ),
            R( "Landing", 1, 5.3f, 8.5f, 0f, 5f, "WP_Living" ),
            R( "Study", 1, 8.5f, 12f, 0f, 5f, "WP_Study" ),
            R( "YourCloset", 1, 0f, 1.8f, 5f, 6.4f, "WP_Closet" ),
            R( "Yours", 1, 0f, 4.5f, 5f, 10f, "WP_Yours" ),
            R( "Hall", 1, 4.5f, 12f, 5f, 6.4f, "WP_Living" ),
            R( "Brother", 1, 4.5f, 8.5f, 6.4f, 10f, "WP_Brother" ),
            R( "Bath", 1, 8.5f, 12f, 6.4f, 10f, "WP_BathUp" ),
        };
        static Room R( string n, int f, float x0, float x1, float z0, float z1, string s ) => new() { Name = n, Floor = f, R = Rect.MinMaxRect( x0, z0, x1, z1 ), Style = s };

        static string StyleAt( Vector3 p ) {
            if ( p.x < 0f || p.x > 12f || p.z < 0f || p.z > 10f ) { return "Siding"; }
            int floor = p.y < 2.7f ? 0 : 1;
            foreach ( Room r in Rooms ) { if ( r.Floor == floor && r.R.Contains( new Vector2( p.x, p.z ) ) ) { return r.Style; } }
            return "Paint_Closet";
        }

        static readonly Dictionary<string, Material> styles = new();
        static string log = "";
        public static string Log => log;
        static void L( string s ) { log += s + "\n"; }

        [MenuItem( "TroUble/Art/Dress House" )]
        public static void DressMenu() {
            Dress();
            EditorSceneManager.MarkSceneDirty( UnityEngine.SceneManagement.SceneManager.GetActiveScene() );
        }

        /// <summary>Dress the open House scene (save it after).</summary>
        public static void Dress() {
            log = "";
            Folder( HMat ); Folder( MeshDir );
            var root = GameObject.Find( "House_Greybox" ).transform;
            Materials();
            var dress = root.Find( "Dressing" );
            if ( dress != null ) { Object.DestroyImmediate( dress.gameObject ); }
            Removals( root );
            Shell( root );
            Pictures( root );
            Rugs( root );
            Doors( root );
            Trim( root );
            dress = new GameObject( "Dressing" ).transform;
            dress.SetParent( root, false );
            Physics.SyncTransforms();
            Carpets( dress );
            Curtains( root, dress );
            HallArt( dress );
            Stains( dress );
            Railing( root, dress );
            Closet( dress );
            SunFade( root, dress );
            Outlets( dress );
            ShadowCap( dress );
            Shelves( root );
            Boxes( root );
            FloorBand( root, dress );
            Props( root, dress );
            StoryProps( root, dress );
            AssetDatabase.SaveAssets();
        }

        static void Folder( string path ) {
            path = path.TrimEnd( '/' );
            if ( AssetDatabase.IsValidFolder( path ) ) { return; }
            string parent = Path.GetDirectoryName( path ).Replace( '\\', '/' );
            Folder( parent );
            AssetDatabase.CreateFolder( parent, Path.GetFileName( path ) );
        }

        // ================= Materials =================

        static Texture2D T( string path ) {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>( path );
            if ( t == null ) { L( "MISSING texture " + path ); }
            return t;
        }

        static readonly Dictionary<string, Color> avgCache = new();
        // The texture's average color, read from the file (imported textures aren't readable).
        static Color Avg( string path ) {
            if ( avgCache.TryGetValue( path, out Color c ) ) { return c; }
            var t = new Texture2D( 2, 2 );
            t.LoadImage( File.ReadAllBytes( path ) );
            Color sum = Color.clear; int n = 0;
            for ( int y = 0; y < t.height; y += 4 ) for ( int x = 0; x < t.width; x += 4 ) { sum += t.GetPixel( x, y ); n++; }
            c = sum / n; c.a = 1f;
            Object.DestroyImmediate( t );
            avgCache[path] = c;
            return c;
        }

        static void NormalImport( string path ) {
            var ti = AssetImporter.GetAtPath( path ) as TextureImporter;
            if ( ti != null && ti.textureType != TextureImporterType.NormalMap ) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
        }

        /// <summary>Put a texture on a material. tint: the average color it should come out as (null = keep the texture's own
        /// colors but match lum). tiling: repeats per UV unit (UVs are meters).</summary>
        static Material Dress( Material m, string tex, Vector2 tiling, Color? tint = null, float lum = -1f, float smooth = -1f, float bump = 1f, string normal = null ) {
            var t = T( tex );
            m.SetTexture( "_BaseMap", t ); m.SetTexture( "_MainTex", t );
            m.SetTextureScale( "_BaseMap", tiling ); m.SetTextureScale( "_MainTex", tiling );
            Color avg = Avg( tex ), baseCol;
            if ( tint.HasValue ) {
                Color want = tint.Value;
                baseCol = new Color( want.r / Mathf.Max( 0.02f, avg.r ), want.g / Mathf.Max( 0.02f, avg.g ), want.b / Mathf.Max( 0.02f, avg.b ) );
            } else if ( lum > 0f ) {
                float k = lum / Mathf.Max( 0.02f, TexGen.Lum( avg ) );
                baseCol = new Color( k, k, k );
            } else { baseCol = Color.white; }
            float max = Mathf.Max( baseCol.r, Mathf.Max( baseCol.g, baseCol.b ) );
            if ( max > 1f ) { baseCol /= max; }
            baseCol.a = 1f;
            m.SetColor( "_BaseColor", baseCol ); m.SetColor( "_Color", baseCol );
            if ( smooth >= 0f ) { m.SetFloat( "_Smoothness", smooth ); }
            normal ??= TexGen.NormalPath( tex );
            if ( File.Exists( normal ) ) {
                NormalImport( normal );
                m.SetTexture( "_BumpMap", T( normal ) ); m.SetFloat( "_BumpScale", bump );
                m.EnableKeyword( "_NORMALMAP" );
            } else { m.SetTexture( "_BumpMap", null ); m.DisableKeyword( "_NORMALMAP" ); }
            EditorUtility.SetDirty( m );
            return m;
        }

        internal static Material Existing( string name ) {
            var m = AssetDatabase.LoadAssetAtPath<Material>( Mat + name + ".mat" );
            if ( m == null ) {
                string guid = AssetDatabase.FindAssets( name + " t:Material", new[] { "Assets/Project/Art" } ).FirstOrDefault( g => System.IO.Path.GetFileNameWithoutExtension( AssetDatabase.GUIDToAssetPath( g ) ) == name );
                if ( guid != null ) { m = AssetDatabase.LoadAssetAtPath<Material>( AssetDatabase.GUIDToAssetPath( guid ) ); }
            }
            if ( m == null ) { L( "MISSING material " + name ); }
            return m;
        }

        internal static Material New( string name ) {
            string path = HMat + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>( path );
            if ( m == null ) { m = new Material( Shader.Find( "Universal Render Pipeline/Lit" ) ); AssetDatabase.CreateAsset( m, path ); }
            m.SetFloat( "_Smoothness", 0.12f );
            return m;
        }

        // Alpha-blended, no shadows: stains and the ghosts of frames.
        static Material Decal( string name, string tex, Color tint ) {
            var m = New( name );
            m.SetFloat( "_Surface", 1f ); m.SetFloat( "_Blend", 0f );
            m.SetFloat( "_SrcBlend", ( float ) BlendMode.SrcAlpha ); m.SetFloat( "_DstBlend", ( float ) BlendMode.OneMinusSrcAlpha );
            m.SetFloat( "_SrcBlendAlpha", ( float ) BlendMode.One ); m.SetFloat( "_DstBlendAlpha", ( float ) BlendMode.OneMinusSrcAlpha );
            m.SetFloat( "_ZWrite", 0f );
            m.SetOverrideTag( "RenderType", "Transparent" );
            m.EnableKeyword( "_SURFACE_TYPE_TRANSPARENT" );
            m.renderQueue = ( int ) RenderQueue.Transparent;
            m.SetShaderPassEnabled( "ShadowCaster", false );
            m.SetShaderPassEnabled( "DepthOnly", false );
            var t = T( tex );
            m.SetTexture( "_BaseMap", t ); m.SetTexture( "_MainTex", t );
            m.SetColor( "_BaseColor", tint );
            m.SetFloat( "_Smoothness", 0f );
            EditorUtility.SetDirty( m );
            return m;
        }

        // A plain colored material (glass: see-through).
        static Material Flat( string name, Color c, float smooth, float metal = 0f, bool glass = false ) {
            var m = New( name );
            m.SetColor( "_BaseColor", c ); m.SetColor( "_Color", c );
            m.SetFloat( "_Smoothness", smooth ); m.SetFloat( "_Metallic", metal );
            if ( glass ) {
                m.SetFloat( "_Surface", 1f ); m.SetFloat( "_Blend", 0f );
                m.SetFloat( "_SrcBlend", ( float ) BlendMode.SrcAlpha ); m.SetFloat( "_DstBlend", ( float ) BlendMode.OneMinusSrcAlpha );
                m.SetFloat( "_ZWrite", 0f );
                m.SetOverrideTag( "RenderType", "Transparent" );
                m.EnableKeyword( "_SURFACE_TYPE_TRANSPARENT" );
                m.renderQueue = ( int ) RenderQueue.Transparent;
            }
            EditorUtility.SetDirty( m );
            made[name] = m;
            return m;
        }

        static readonly Dictionary<string, Material> made = new();

        static void Materials() {
            styles.Clear(); made.Clear();
            Vector2 wall = new( 1f, 1f / HouseTextures.WallH );
            // Walls: about as bright as the old flat walls (lum ~0.47), a little lower so the paper reads.
            foreach ( string wp in new[] { "WP_Living", "WP_Kitchen", "WP_Dining", "WP_Parents", "WP_Yours", "WP_Bath", "WP_BathUp", "WP_Brother", "WP_Closet" } ) {
                styles[wp] = Dress( New( "MH_" + wp ), Tex + wp + ".png", wall, lum: wp == "WP_Closet" ? 0.38f : 0.44f, smooth: wp.StartsWith( "WP_Bath" ) ? 0.3f : 0.1f, bump: 0.6f );
            }
            // The study's hunter green stays dark (it's meant to be a gloomy den).
            styles["WP_Study"] = Dress( New( "MH_WP_Study" ), Tex + "WP_Study.png", wall, lum: 0.26f, smooth: 0.15f, bump: 0.6f );
            // The living room paper's two stairwell versions, exactly as bright, so they read as one paper.
            Color livingBase = styles["WP_Living"].GetColor( "_BaseColor" );
            styles["WP_LivingLow"] = Dress( New( "MH_WP_LivingLow" ), Tex + "WP_LivingLow.png", wall, smooth: 0.1f, bump: 0.6f );
            styles["WP_LivingUpper"] = Dress( New( "MH_WP_LivingUpper" ), Tex + "WP_LivingUpper.png", new Vector2( 1f, 1f / HouseTextures.UpperH ), smooth: 0.1f, bump: 0.6f );
            foreach ( string k in new[] { "WP_LivingLow", "WP_LivingUpper" } ) { styles[k].SetColor( "_BaseColor", livingBase ); styles[k].SetColor( "_Color", livingBase ); }
            // Plain paint: the laundry keeps its old seamed roll (it looks right as it is); the rest are smooth.
            styles["Paint_Laundry"] = Dress( New( "MH_Paint_Laundry" ), Tex + "WP_Paint.png", wall, new Color( 0.5f, 0.48f, 0.4f ), smooth: 0.12f, bump: 0.5f );
            styles["Paint_Study"] = Dress( New( "MH_Paint_Study" ), Tex + "WP_PaintSmooth.png", wall, new Color( 0.44f, 0.46f, 0.38f ), smooth: 0.12f, bump: 0.5f );
            styles["Paint_Closet"] = Dress( New( "MH_Paint_Closet" ), Tex + "WP_PaintSmooth.png", wall, new Color( 0.48f, 0.46f, 0.41f ), smooth: 0.1f, bump: 0.5f );
            styles["Siding"] = Dress( New( "MH_Siding" ), Tex + "WP_PaintSmooth.png", wall, new Color( 0.42f, 0.47f, 0.5f ), smooth: 0.1f, bump: 0.5f );
            styles["Edge"] = styles["Paint_Closet"];   // tops and undersides of walls

            // Floors and ceilings (UVs in meters).
            made["Wood"] = Dress( Existing( "M_Floor_Wood" ), CC0 + "WoodFloor051_Color.jpg", new Vector2( 0.5f, 0.5f ), new Color( 0.26f, 0.18f, 0.11f ), smooth: 0.35f, bump: 0.8f, normal: CC0 + "WoodFloor051_NormalGL.jpg" );
            made["Ceiling"] = Dress( Existing( "M_Ceiling" ), CC0 + "Plaster003_Color.jpg", new Vector2( 0.6f, 0.6f ), new Color( 0.39f, 0.37f, 0.31f ), smooth: 0.05f, bump: 1.2f, normal: CC0 + "Plaster003_NormalGL.jpg" );
            made["Lino"] = Dress( Existing( "M_Floor_Tile_Kitchen" ), Tex + "Lino_Kitchen.png", new Vector2( 1f / 0.6f, 1f / 0.6f ), lum: 0.3f, smooth: 0.4f );
            made["Vinyl"] = Dress( Existing( "M_Floor_Tile_Laundry" ), Tex + "Vinyl_Laundry.png", Vector2.one, lum: 0.3f, smooth: 0.3f );
            made["BathFloor"] = Dress( Existing( "M_Floor_Tile_Bath" ), Tex + "Tile_BathFloor.png", new Vector2( 2f, 2f ), lum: 0.42f, smooth: 0.45f );
            made["Stairs"] = Dress( Existing( "M_Stairs" ), CC0 + "Carpet016_Color.jpg", new Vector2( 1.5f, 1.5f ), new Color( 0.3f, 0.2f, 0.19f ), smooth: 0.02f, bump: 1f, normal: CC0 + "Carpet016_NormalGL.jpg" );
            foreach ( var (n, c) in new[] { ( "Yours", new Color( 0.3f, 0.38f, 0.4f ) ), ( "Brother", new Color( 0.33f, 0.27f, 0.2f ) ), ( "Parents", new Color( 0.42f, 0.35f, 0.34f ) ), ( "Study", new Color( 0.4f, 0.37f, 0.3f ) ) } ) {
                made["Carpet_" + n] = Dress( New( "MH_Carpet_" + n ), CC0 + "Carpet016_Color.jpg", new Vector2( 1.2f, 1.2f ), c, smooth: 0.02f, bump: 1f, normal: CC0 + "Carpet016_NormalGL.jpg" );
            }

            // Furniture: keep each material's old color as the average, add the pattern.
            void Keep( string name, string tex, float tile, float smooth = -1f, float bump = 0.7f ) {
                var m = Existing( name );
                if ( m == null ) { return; }
                Color was = OldColor( m );
                Dress( m, tex, new Vector2( tile, tile ), was, smooth: smooth, bump: bump );
            }
            Keep( "M_Wood", Tex + "WoodGrain.png", 1.2f, 0.3f );
            Keep( "M_Wood_Dark", Tex + "WoodGrain.png", 1.4f, 0.35f );
            Keep( "M_Countertop", Tex + "Laminate.png", 2f, 0.35f );
            // Honey oak cabinets (cathedral doors), walnut doors and trim: CC0 scans.
            Color honey = new( 0.5f, 0.33f, 0.16f ), walnut = new( 0.21f, 0.125f, 0.075f );
            Dress( Existing( "M_Cabinet" ), WoodGen.Oak, Vector2.one, honey, smooth: 0.38f, bump: 0.5f, normal: CC0 + "Wood049_NormalGL.jpg" );
            Dress( Existing( "M_Cabinet_Door" ), Tex + "Door_Cabinet.png", Vector2.one, honey, smooth: 0.38f, bump: 1f );
            made["CabinetShort"] = Dress( New( "MH_CabinetDoor_Short" ), Tex + "Door_CabinetShort.png", Vector2.one, honey, smooth: 0.38f, bump: 1f );
            Dress( Existing( "M_Wood_Door" ), Tex + "Door_SixPanel.png", Vector2.one, walnut, smooth: 0.4f, bump: 1f );
            Dress( Existing( "M_Door_Front" ), Tex + "Door_SixPanel.png", Vector2.one, walnut, smooth: 0.4f, bump: 1f );
            Flat( "MH_RailCap", new Color( 0.5f, 0.52f, 0.44f ), 0.35f );   // the railing's cap, painted to go with the floral
            made["RailCap"] = made["MH_RailCap"];
            made["Walnut"] = Dress( New( "MH_Trim_Walnut" ), WoodGen.Walnut, Vector2.one, walnut * 1.1f, smooth: 0.4f, bump: 0.5f, normal: CC0 + "Wood067_NormalGL.jpg" );
            // Fabrics take their pattern's own colors, at the old brightness.
            void Fabric( string name, string tex, float tile ) {
                var m = Existing( name );
                if ( m == null ) { return; }
                Dress( m, tex, new Vector2( tile, tile ), lum: TexGen.Lum( OldColor( m ) ) * 1.15f, smooth: 0.05f, bump: 0.6f );
            }
            Fabric( "M_Couch", Tex + "Fabric_Plaid.png", 2.5f );
            Fabric( "M_Couch_Cushion", Tex + "Fabric_Plaid.png", 2.5f );
            Fabric( "M_Armchair", Tex + "Fabric_Floral.png", 2.5f );
            Fabric( "M_Bedding_Yours", Tex + "Fabric_Quilt.png", 1f / 0.68f );
            Fabric( "M_Bedding_Brother", Tex + "Fabric_Stars.png", 2f );
            Fabric( "M_Bedding_Parents", Tex + "Fabric_Floral.png", 2f );

            // Rugs: one texture per rug (the box's top face spans it).
            made["Rug_Living"] = Dress( New( "MH_Rug_Living" ), Tex + "Rug_Oriental.png", Vector2.one, lum: 0.2f, smooth: 0.02f, bump: 0.8f );
            made["Rug_Dining"] = Dress( New( "MH_Rug_Dining" ), Tex + "Rug_Braided.png", Vector2.one, lum: 0.2f, smooth: 0.02f, bump: 1f );
            made["Rug_Hall"] = Dress( Existing( "M_Rug_Hall" ), Tex + "Rug_Runner.png", Vector2.one, lum: 0.2f, smooth: 0.02f, bump: 0.8f );
            made["Doormat"] = Dress( Existing( "M_Doormat" ), Tex + "Doormat.png", Vector2.one, lum: 0.18f, smooth: 0f, bump: 1f );
            made["Rug_Yours"] = Dress( New( "MH_Rug_Yours" ), Tex + "Fabric_Stars.png", new Vector2( 2f, 2f ), lum: 0.24f, smooth: 0.02f );
            made["Rug_Parents"] = Dress( New( "MH_Rug_Parents" ), Tex + "Rug_Oriental.png", Vector2.one, new Color( 0.2f, 0.18f, 0.2f ), smooth: 0.02f, bump: 0.8f );

            // Curtains.
            made["Drape"] = Dress( New( "MH_Drape" ), Tex + "Fabric_Drape.png", new Vector2( 2f, 2f ), lum: 0.22f, smooth: 0.08f, bump: 0.5f );
            made["Gingham"] = Dress( New( "MH_Curtain_Kitchen" ), Tex + "Fabric_Gingham.png", new Vector2( 5f, 5f ), lum: 0.38f, smooth: 0.05f );
            made["Floral"] = Dress( New( "MH_Curtain_Parents" ), Tex + "Fabric_Floral.png", new Vector2( 2.5f, 2.5f ), lum: 0.3f, smooth: 0.05f );
            made["Stars"] = Dress( New( "MH_Curtain_Yours" ), Tex + "Fabric_Stars.png", new Vector2( 2f, 2f ), lum: 0.26f, smooth: 0.05f );

            // Pictures.
            foreach ( string p in PhotoGen.ArtNames ) {
                made[p] = Dress( New( "MH_" + p ), Tex + p + ".png", Vector2.one, smooth: 0.25f );
            }
            foreach ( string p in new[] { "Poster_Space", "Poster_Skate", "Poster_Dino" } ) {
                made[p] = Dress( New( "MH_" + p ), Tex + p + ".png", Vector2.one, lum: 0.3f, smooth: 0.5f );
            }
            foreach ( string p in new[] { "Painting_Living", "Painting_Foyer", "Painting_Dining" } ) {
                made[p] = Dress( New( "MH_" + p ), Tex + p + ".png", Vector2.one, smooth: 0.25f );
            }
            made["Stain"] = Decal( "MH_Stain_Water", Tex + "Stain_Water.png", new Color( 0.7f, 0.6f, 0.5f, 1f ) );
            made["Streak"] = Decal( "MH_Stain_Streak", Tex + "Stain_Streak.png", new Color( 0.7f, 0.62f, 0.5f, 1f ) );
            made["Ghost"] = Decal( "MH_Ghost_Frame", Tex + "Ghost_Frame.png", new Color( 1f, 0.95f, 0.84f, 0.38f ) );
            made["Marks"] = Decal( "MH_HeightMarks", Tex + "Decal_HeightMarks.png", Color.white );
            made["Tear"] = Decal( "MH_Tear", Tex + "Decal_Tear.png", new Color( 0.62f, 0.58f, 0.52f, 1f ) );
            made["Fade"] = Decal( "MH_SunFade", Tex + "Decal_Fade.png", new Color( 1f, 0.97f, 0.88f, 0.2f ) );
            made["Unfaded"] = Decal( "MH_Unfaded", Tex + "Decal_Patch.png", new Color( 0.32f, 0.27f, 0.22f, 0.2f ) );
            made["Outlet"] = Dress( New( "MH_Outlet" ), Tex + "Plate_Outlet.png", Vector2.one, lum: 0.45f, smooth: 0.45f, bump: 0.6f );
            made["Books"] = Dress( New( "MH_Books" ), Tex + "Books.png", Vector2.one, smooth: 0.2f );
            // Switch plates: almond plastic, like the outlets.
            foreach ( string g in AssetDatabase.FindAssets( "M_SwitchPlate t:Material" ) ) {
                var sp = AssetDatabase.LoadAssetAtPath<Material>( AssetDatabase.GUIDToAssetPath( g ) );
                if ( sp == null || sp.name != "M_SwitchPlate" ) { continue; }
                sp.SetColor( "_BaseColor", new Color( 0.62f, 0.57f, 0.46f ) ); sp.SetColor( "_Color", new Color( 0.62f, 0.57f, 0.46f ) ); sp.SetFloat( "_Smoothness", 0.45f );
                EditorUtility.SetDirty( sp );
            }
            // Bits on the shelves.
            Flat( "MH_Ceramic_Blue", new Color( 0.24f, 0.34f, 0.5f ), 0.75f );
            Flat( "MH_Terracotta", new Color( 0.5f, 0.26f, 0.15f ), 0.1f );
            Flat( "MH_Brass", new Color( 0.62f, 0.47f, 0.2f ), 0.6f, 0.9f );
            Flat( "MH_Glass", new Color( 0.82f, 0.88f, 0.9f, 0.22f ), 0.92f, 0f, true );
        }

        // The flat color a material had before it got a texture (stored, so re-running doesn't compound).
        static Color OldColor( Material m ) {
            string key = "TroUble_OldColor";
            string path = AssetDatabase.GetAssetPath( m );
            var ai = AssetImporter.GetAtPath( path );
            if ( ai != null && !string.IsNullOrEmpty( ai.userData ) && ai.userData.StartsWith( key ) ) {
                var parts = ai.userData.Substring( key.Length + 1 ).Split( ',' );
                return new Color( float.Parse( parts[0], System.Globalization.CultureInfo.InvariantCulture ), float.Parse( parts[1], System.Globalization.CultureInfo.InvariantCulture ), float.Parse( parts[2], System.Globalization.CultureInfo.InvariantCulture ) );
            }
            Color c = m.GetColor( "_BaseColor" );
            if ( ai != null ) {
                ai.userData = key + ":" + string.Join( ",", new[] { c.r, c.g, c.b }.Select( f => f.ToString( System.Globalization.CultureInfo.InvariantCulture ) ) );
                ai.SaveAndReimport();
            }
            return c;
        }

        // ================= Meshes =================

        static readonly Vector3[] FaceN = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        static Vector3 FacePoint( Vector3 n, float u, float v ) {
            Vector3 a = n.x != 0f ? Vector3.forward : Vector3.right;
            Vector3 b = Vector3.Cross( n, a );
            return ( n + a * ( u * 2f - 1f ) + b * ( v * 2f - 1f ) ) * 0.5f;
        }

        /// <summary>
        /// A unit cube (like Unity's) with UVs from uvOf(face, local corner). A face can be cut into strips across its
        /// width (cutsOf: u positions, 0..1) so each strip takes its own material: matOf(face, u at the strip's middle).
        /// Faces sharing a material share a submesh. Returns the mesh and the materials in submesh order.
        /// </summary>
        static (Mesh, Material[]) Cube( string name, Func<int, Vector3, Material, Vector2> uvOf, Func<int, float, Material> matOf, Func<int, List<float>> cutsOf = null ) {
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var norms = new List<Vector3>();
            var groups = new List<(Material m, List<int> tris)>();
            for ( int f = 0; f < 6; f++ ) {
                Vector3 n = FaceN[f];
                var us = new List<float> { 0f };
                if ( cutsOf != null ) { us.AddRange( cutsOf( f ) ); }
                us.Add( 1f );
                for ( int k = 0; k < us.Count - 1; k++ ) {
                    float u0 = us[k], u1 = us[k + 1];
                    if ( u1 - u0 < 1e-4f ) { continue; }
                    int start = verts.Count;
                    Material m = matOf( f, ( u0 + u1 ) * 0.5f );
                    foreach ( Vector3 c in new[] { FacePoint( n, u0, 0f ), FacePoint( n, u1, 0f ), FacePoint( n, u0, 1f ), FacePoint( n, u1, 1f ) } ) {
                        verts.Add( c ); norms.Add( n ); uvs.Add( uvOf( f, c, m ) );
                    }
                    int gi = groups.FindIndex( g => g.m == m );
                    if ( gi < 0 ) { groups.Add( ( m, new List<int>() ) ); gi = groups.Count - 1; }
                    groups[gi].tris.AddRange( new[] { start, start + 1, start + 2, start + 1, start + 3, start + 2 } );
                }
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices( verts ); mesh.SetNormals( norms ); mesh.SetUVs( 0, uvs );
            mesh.subMeshCount = groups.Count;
            for ( int i = 0; i < groups.Count; i++ ) { mesh.SetTriangles( groups[i].tris, i ); }
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return ( mesh, groups.Select( g => g.m ).ToArray() );
        }

        // Meshes live as sub-assets of one file each; rebuilding updates them in place so references hold.
        internal static Mesh Store( string assetPath, Mesh mesh ) {
            var main = AssetDatabase.LoadMainAssetAtPath( assetPath );
            if ( main == null ) {
                var holder = new Mesh { name = Path.GetFileNameWithoutExtension( assetPath ) };
                AssetDatabase.CreateAsset( holder, assetPath );
            }
            var existing = AssetDatabase.LoadAllAssetsAtPath( assetPath ).OfType<Mesh>().FirstOrDefault( m => m.name == mesh.name && !AssetDatabase.IsMainAsset( m ) );
            if ( existing == null ) { AssetDatabase.AddObjectToAsset( mesh, assetPath ); return mesh; }
            existing.Clear();
            existing.SetVertices( mesh.vertices ); existing.SetNormals( mesh.normals ); existing.SetUVs( 0, mesh.uv );
            existing.subMeshCount = mesh.subMeshCount;
            for ( int i = 0; i < mesh.subMeshCount; i++ ) { existing.SetTriangles( mesh.GetTriangles( i ), i ); }
            existing.RecalculateTangents(); existing.RecalculateBounds();
            EditorUtility.SetDirty( existing );
            Object.DestroyImmediate( mesh );
            return existing;
        }

        static bool IsCube( MeshFilter f, string ourAsset ) {
            if ( f == null || f.sharedMesh == null ) { return false; }
            if ( f.sharedMesh.name == "Cube" && AssetDatabase.GetAssetPath( f.sharedMesh ).StartsWith( "Library/" ) ) { return true; }
            return AssetDatabase.GetAssetPath( f.sharedMesh ) == ourAsset;
        }

        // ---- The shell: walls, ceilings, slabs, floors ----

        static void Shell( Transform root ) {
            Material wallM = Existing( "M_Wall" ), ceilM = Existing( "M_Ceiling" ), woodM = Existing( "M_Floor_Wood" );
            int count = 0;
            foreach ( string floor in new[] { "Floor0", "Floor1" } ) {
                Transform f = root.Find( floor );
                foreach ( MeshRenderer r in f.GetComponentsInChildren<MeshRenderer>( true ) ) {
                    var mf = r.GetComponent<MeshFilter>();
                    if ( !IsCube( mf, ShellAsset ) ) { continue; }
                    string kind = mf.sharedMesh.name.StartsWith( "Shell_" ) ? mf.sharedMesh.name.Split( '_' )[1]
                        : r.name.StartsWith( "Rail_" ) ? "Rail"
                        : r.sharedMaterial == wallM ? "Wall"
                        : r.sharedMaterial == ceilM ? "Ceil"
                        : r.sharedMaterial == woodM && r.name.StartsWith( "Slab" ) ? "Slab"
                        : r.name.StartsWith( "Floor_" ) ? "Floor" : null;
                    if ( kind == null ) { continue; }
                    Transform t = r.transform;
                    Material keep = kind == "Floor" ? ( r.name.Contains( "Kitchen" ) ? made["Lino"] : r.name.Contains( "Laundry" ) ? made["Vinyl"] : made["BathFloor"] ) : null;
                    // World-space face centers and directions.
                    Material MatOf( int fi, float u ) {
                        Vector3 n = t.TransformDirection( FaceN[fi] ).normalized;
                        Vector3 center = t.TransformPoint( FacePoint( FaceN[fi], u, 0.5f ) );
                        switch ( kind ) {
                            case "Wall":
                                if ( Mathf.Abs( n.y ) > 0.5f ) { return styles["Edge"]; }
                                float baseY = center.y < 2.7f ? 0f : 2.8f;
                                return styles[StyleAt( new Vector3( center.x, baseY + 1.2f, center.z ) + n * 0.3f )];
                            case "Rail": return Mathf.Abs( n.y ) > 0.5f ? made["RailCap"] : styles["WP_LivingUpper"];   // a half wall papered in the floral alone
                            case "Ceil": return made["Ceiling"];
                            case "Slab": return n.y > 0.5f ? made["Wood"] : n.y < -0.5f ? made["Ceiling"] : made["Wood"];
                            default: return keep;
                        }
                    }
                    // A wall face that runs through two rooms is cut where the rooms meet.
                    List<float> CutsOf( int fi ) {
                        var cuts = new List<float>();
                        Vector3 n = t.TransformDirection( FaceN[fi] ).normalized;
                        if ( kind != "Wall" || Mathf.Abs( n.y ) > 0.5f ) { return cuts; }
                        Vector3 p0 = t.TransformPoint( FacePoint( FaceN[fi], 0f, 0.5f ) ), p1 = t.TransformPoint( FacePoint( FaceN[fi], 1f, 0.5f ) );
                        bool alongX = Mathf.Abs( p1.x - p0.x ) > Mathf.Abs( p1.z - p0.z );
                        float w0 = alongX ? p0.x : p0.z, w1 = alongX ? p1.x : p1.z;
                        int fl = ( p0.y + p1.y ) * 0.5f < 2.7f ? 0 : 1;
                        foreach ( Room rm in Rooms ) {
                            if ( rm.Floor != fl ) { continue; }
                            foreach ( float c in alongX ? new[] { rm.R.xMin, rm.R.xMax } : new[] { rm.R.yMin, rm.R.yMax } ) {
                                float u = ( c - w0 ) / ( w1 - w0 );
                                if ( u > 0.01f && u < 0.99f && !cuts.Any( x => Mathf.Abs( x - u ) < 0.005f ) ) { cuts.Add( u ); }
                            }
                        }
                        cuts.Sort();
                        return cuts;
                    }
                    Vector2 UvOf( int fi, Vector3 local, Material m ) {
                        Vector3 n = t.TransformDirection( FaceN[fi] ).normalized;
                        Vector3 w = t.TransformPoint( local );
                        if ( Mathf.Abs( n.y ) > 0.5f ) { return new Vector2( w.x, w.z ); }
                        Vector3 right = Vector3.Cross( Vector3.up, -n );
                        // The stairwell's upper paper is measured from the ground floor, so its flowers carry on from below.
                        float baseY = m == styles["WP_LivingUpper"] ? 0f : t.TransformPoint( FaceN[fi] * 0.5f ).y < 2.7f ? 0f : 2.8f;
                        return new Vector2( Vector3.Dot( w, right ), w.y - baseY );
                    }
                    var (mesh, mats) = Cube( "Shell_" + kind + "_" + r.name + "_" + StableHash( PathOf( t ) ).ToString( "x8" ), UvOf, MatOf, CutsOf );
                    mf.sharedMesh = Store( ShellAsset, mesh );
                    r.sharedMaterials = mats;
                    count++;
                }
            }
            L( "shell boxes " + count );
            Skin( root );
        }

        // The skin over the foyer's front wall (one mesh, both storeys): papered like the walls round it.
        static void Skin( Transform root ) {
            var skin = root.GetComponentsInChildren<MeshFilter>( true ).FirstOrDefault( f => f.name == "Wall_Entry_Front_Skin" );
            if ( skin == null ) { L( "no entry skin" ); return; }
            Mesh src = skin.sharedMesh;
            Transform t = skin.transform;
            var verts = src.vertices;
            var tris = src.triangles;
            Vector3 n = t.TransformDirection( src.normals.Length > 0 ? src.normals[0] : Vector3.forward ).normalized;
            Vector3 right = Vector3.Cross( Vector3.up, -n );
            var uvs = verts.Select( v => { Vector3 w = t.TransformPoint( v ); return new Vector2( Vector3.Dot( w, right ), w.y ); } ).ToList();
            var low = new List<int>(); var high = new List<int>();
            for ( int i = 0; i < tris.Length; i += 3 ) {
                float cy = ( t.TransformPoint( verts[tris[i]] ).y + t.TransformPoint( verts[tris[i + 1]] ).y + t.TransformPoint( verts[tris[i + 2]] ).y ) / 3f;
                ( cy < 2.59f ? low : high ).AddRange( new[] { tris[i], tris[i + 1], tris[i + 2] } );
            }
            var mesh = new Mesh { name = "Shell_Skin_EntryFront" };
            mesh.SetVertices( verts ); mesh.SetNormals( src.normals ); mesh.SetUVs( 0, uvs );
            mesh.subMeshCount = 2; mesh.SetTriangles( low, 0 ); mesh.SetTriangles( high, 1 );
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            skin.sharedMesh = Store( ShellAsset, mesh );
            skin.GetComponent<MeshRenderer>().sharedMaterials = new[] { styles["WP_LivingLow"], styles["WP_LivingUpper"] };
        }

        static string PathOf( Transform t ) => t.parent == null ? t.name : PathOf( t.parent ) + "/" + t.name;
        static uint StableHash( string s ) { unchecked { uint h = 2166136261; foreach ( char c in s ) { h = ( h ^ c ) * 16777619; } return h; } }

        // ---- Furniture boxes: UVs in meters so patterns keep their size ----

        static void Boxes( Transform root ) {
            var set = new HashSet<string> { "M_Wood", "M_Wood_Dark", "M_Cabinet", "M_Couch", "M_Couch_Cushion", "M_Armchair", "M_Countertop", "M_Stairs", "MH_Trim_Walnut" };
            int count = 0;
            var cache = new Dictionary<string, Mesh>();
            foreach ( MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>( true ) ) {
                var mf = r.GetComponent<MeshFilter>();
                if ( r.sharedMaterial == null || !set.Contains( r.sharedMaterial.name ) || !IsCube( mf, BoxAsset ) ) { continue; }
                Vector3 s = r.transform.lossyScale;
                s = new Vector3( Mathf.Abs( s.x ), Mathf.Abs( s.y ), Mathf.Abs( s.z ) );
                string key = $"Box_{Mathf.RoundToInt( s.x * 1000f )}_{Mathf.RoundToInt( s.y * 1000f )}_{Mathf.RoundToInt( s.z * 1000f )}";
                if ( !cache.TryGetValue( key, out Mesh m ) ) {
                    Material only = r.sharedMaterial;
                    var (mesh, _) = Cube( key, ( fi, c, _ ) => {
                        Vector3 p = Vector3.Scale( c, s );
                        Vector3 n = FaceN[fi];
                        return n.x != 0f ? new Vector2( p.z, p.y ) : n.z != 0f ? new Vector2( p.x, p.y ) : new Vector2( p.x, p.z );
                    }, ( fi, u ) => only );
                    m = Store( BoxAsset, mesh );
                    cache[key] = m;
                }
                mf.sharedMesh = m;
                count++;
            }
            L( "furniture boxes " + count + " (" + cache.Count + " sizes)" );
        }

        // A box whose every face shows the whole texture, upright and unmirrored as seen from outside: for pictures.
        static Mesh PictureBox() {
            var (mesh, _) = Cube( "PictureBox", ( fi, c, _ ) => {
                Vector3 n = FaceN[fi];
                if ( n.y != 0f ) { return new Vector2( c.x + 0.5f, c.z + 0.5f ); }
                Vector3 right = Vector3.Cross( Vector3.up, -n );
                return new Vector2( Vector3.Dot( c, right ) + 0.5f, c.y + 0.5f );
            }, ( fi, u ) => null );
            return Store( DressAsset, mesh );
        }

        // ================= Pictures already on the walls =================

        static void Pictures( Transform root ) {
            Mesh box = PictureBox();
            void Show( string picture, string child, string mat ) {
                var p = root.GetComponentsInChildren<Transform>( true ).FirstOrDefault( t => t.name == picture );
                var c = p != null ? p.Find( child ) : null;
                if ( c == null ) { L( "no picture " + picture + "/" + child ); return; }
                c.GetComponent<MeshFilter>().sharedMesh = box;
                c.GetComponent<MeshRenderer>().sharedMaterial = made[mat];
            }
            Show( "Picture_Living", "Canvas", "Painting_Living" );
            Show( "Picture_Foyer", "Canvas", "Painting_Foyer" );
            Show( "Picture_Dining", "Canvas", "Painting_Dining" );
            Show( "Picture_Hall_1", "Photo", "Art_Chair" );
            Show( "Picture_Hall_2", "Photo", "Art_Dog" );
            // Posters: the boys' rooms.
            foreach ( var (poster, parent, mat) in new[] { ( "Poster_A", "BrotherRoom", "Poster_Space" ), ( "Poster_B", "BrotherRoom", "Poster_Skate" ), ( "Poster", "YourRoom", "Poster_Dino" ) } ) {
                var t = root.GetComponentsInChildren<Transform>( true ).FirstOrDefault( x => x.name == poster && x.GetComponentsInParent<Transform>( true ).Any( pp => pp.name == parent ) );
                if ( t == null ) { L( "no poster " + poster ); continue; }
                t.GetComponent<MeshFilter>().sharedMesh = box;
                t.GetComponent<MeshRenderer>().sharedMaterial = made[mat];
            }
        }

        static void Rugs( Transform root ) {
            foreach ( var r in root.GetComponentsInChildren<MeshRenderer>( true ) ) {
                if ( r.name == "Rug_YourRoom" ) { r.sharedMaterial = made["Rug_Yours"]; }
                if ( r.name == "Rug_Living" ) { r.sharedMaterial = made["Rug_Living"]; }
                if ( r.name == "Rug_Dining" ) { r.sharedMaterial = made["Rug_Dining"]; }
                if ( r.name == "Rug_Parents" ) { r.sharedMaterial = made["Rug_Parents"]; }
            }
        }

        // ================= Dressing =================

        // The real surface near a guessed point: cast back along the normal (walls aren't always where their names say).
        static Vector3 OnSurface( Vector3 guess, Vector3 normal, float offset ) {
            if ( Physics.Raycast( guess + normal * 0.3f, -normal, out RaycastHit hit, 0.6f, ~0, QueryTriggerInteraction.Ignore ) ) { return hit.point + normal * offset; }
            L( "no surface at " + guess );
            return guess;
        }

        static GameObject Quad( Transform parent, string name, Material m, Vector3 center, Vector3 normal, Vector3 up, Vector2 size, string meshKey ) {
            var g = new GameObject( name );
            g.transform.SetParent( parent, false );
            g.transform.position = OnSurface( center, normal, 0.003f );
            g.transform.rotation = Quaternion.LookRotation( -normal, up );   // a quad faces -forward... we want it facing `normal`
            g.transform.localScale = new Vector3( size.x, size.y, 1f );
            g.AddComponent<MeshFilter>().sharedMesh = QuadMesh( meshKey );
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g;
        }

        // A unit quad in XY facing -Z (like Unity's), UV 0..1.
        static Mesh QuadMesh( string key ) {
            var m = new Mesh { name = "Quad_" + key };
            m.SetVertices( new List<Vector3> { new( -0.5f, -0.5f, 0f ), new( 0.5f, -0.5f, 0f ), new( -0.5f, 0.5f, 0f ), new( 0.5f, 0.5f, 0f ) } );
            m.SetUVs( 0, new List<Vector2> { new( 0, 0 ), new( 1, 0 ), new( 0, 1 ), new( 1, 1 ) } );
            m.SetTriangles( new[] { 0, 2, 1, 1, 2, 3 }, 0 );
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return Store( DressAsset, m );
        }

        // Wall-to-wall carpet upstairs in the bedrooms: a thin sheet just over the slab, no collider.
        static void Carpets( Transform dress ) {
            var holder = new GameObject( "Carpets" ).transform; holder.SetParent( dress, false );
            void Carpet( string name, float x0, float x1, float z0, float z1 ) {
                var mesh = new Mesh { name = "Carpet_" + name };
                float y = 2.8f + 0.003f;
                mesh.SetVertices( new List<Vector3> { new( x0, y, z0 ), new( x1, y, z0 ), new( x0, y, z1 ), new( x1, y, z1 ) } );
                mesh.SetUVs( 0, new List<Vector2> { new( x0, z0 ), new( x1, z0 ), new( x0, z1 ), new( x1, z1 ) } );
                mesh.SetTriangles( new[] { 0, 2, 1, 1, 2, 3 }, 0 );
                mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
                var g = new GameObject( "Carpet_" + name );
                g.transform.SetParent( holder, false );
                g.AddComponent<MeshFilter>().sharedMesh = Store( DressAsset, mesh );
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = made["Carpet_" + name];
                r.shadowCastingMode = ShadowCastingMode.Off;
            }
            Carpet( "Parents", 0.13f, 5.23f, 0.13f, 4.93f );
            Carpet( "Yours", 0.13f, 4.43f, 5.08f, 9.88f );
            Carpet( "Brother", 4.58f, 8.43f, 6.48f, 9.88f );
            Carpet( "Study", 8.58f, 11.88f, 0.13f, 4.93f );
        }

        // ---- Curtains ----

        // A pleated panel w wide, h tall, hanging from its top edge; local x across, y up (0 at top), z out from the wall.
        static Mesh Panel( string name, float w, float h, int seed ) {
            var g = new MeshGen();
            int nu = Mathf.Max( 12, Mathf.RoundToInt( w / 0.012f ) ), nv = Mathf.Max( 8, Mathf.RoundToInt( h / 0.08f ) );
            g.Grid( nu, nv, ( u, v ) => {
                float x = u * w, y = -v * h;
                float pleat = Mathf.Sin( x / 0.11f * Mathf.PI * 2f + seed ) * ( 0.022f + 0.012f * v );
                float sway = MeshGen.Noise( x * 3f, v * 2f, seed ) * 0.01f * v;
                return ( new Vector3( x, y, 0.03f + pleat + sway ), new Vector2( x, y ) );
            }, flip: false );
            return Store( DressAsset, g.ToMesh( name, doubleSided: true ) );
        }

        static void Curtains( Transform root, Transform dress ) {
            var holder = new GameObject( "Curtains" ).transform; holder.SetParent( dress, false );
            var metal = Existing( "M_Metal" );
            // Window, curtain, floor-length?, panel width, rod material.
            var list = new (string win, string mat, int style, float panel)[] {
                ( "Window_Living_Front", "Drape", 0, 0.5f ),
                ( "Window_Kitchen_West", "Gingham", 2, 0f ),
                ( "Window_Kitchen_Sink", "Gingham", 2, 0f ),
                ( "Window_Dining_East", "Drape", 0, 0.48f ),
                ( "Window_Dining_Back", "Drape", 0, 0.5f ),
                ( "Window_Parents_West", "Floral", 0, 0.42f ),
                ( "Window_Parents_Front", "Floral", 0, 0.38f ),
                ( "Window_YourRoom_Back", "Stars", 1, 0.34f ),
            };
            int seed = 1;
            foreach ( var (winName, matName, style, panelW) in list ) {
                var win = root.GetComponentsInChildren<Transform>( true ).FirstOrDefault( t => t.name == winName );
                if ( win == null ) { L( "no window " + winName ); continue; }
                Bounds b = new( win.position, Vector3.zero ); bool first = true;
                foreach ( var r in win.GetComponentsInChildren<Renderer>( true ) ) { if ( first ) { b = r.bounds; first = false; } else { b.Encapsulate( r.bounds ); } }
                // Which way is the room: the thin axis, pointing toward the house's middle.
                bool alongX = b.size.x > b.size.z;
                Vector3 into = alongX ? ( b.center.z < 5f ? Vector3.forward : Vector3.back ) : ( b.center.x < 6f ? Vector3.right : Vector3.left );
                Vector3 across = alongX ? Vector3.right : Vector3.forward;
                float wallFace = alongX ? ( into.z > 0f ? b.max.z : b.min.z ) : ( into.x > 0f ? b.max.x : b.min.x );
                float floorY = b.center.y < 2.7f ? 0f : 2.8f;
                float lo = alongX ? b.min.x : b.min.z, hi = alongX ? b.max.x : b.max.z;
                float top = b.max.y + 0.12f;
                Vector3 Along( float a, float y, float out_ ) {
                    Vector3 p = across * a + Vector3.up * y;
                    if ( alongX ) { p.z = wallFace + into.z * out_; } else { p.x = wallFace + into.x * out_; }
                    return p;
                }
                var w = new GameObject( "Curtain_" + winName.Replace( "Window_", "" ) ).transform;
                w.SetParent( holder, false );
                // Rod with finials.
                var rod = GameObject.CreatePrimitive( PrimitiveType.Cylinder );
                Object.DestroyImmediate( rod.GetComponent<Collider>() );
                rod.name = "Rod"; rod.transform.SetParent( w, false );
                rod.transform.position = Along( ( lo + hi ) * 0.5f, top + 0.02f, 0.09f );
                rod.transform.rotation = Quaternion.FromToRotation( Vector3.up, across );
                rod.transform.localScale = new Vector3( 0.022f, ( hi - lo ) * 0.5f + 0.2f, 0.022f );
                rod.GetComponent<MeshRenderer>().sharedMaterial = metal;
                rod.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                foreach ( float e in new[] { lo - 0.2f, hi + 0.2f } ) {
                    var fin = GameObject.CreatePrimitive( PrimitiveType.Sphere );
                    Object.DestroyImmediate( fin.GetComponent<Collider>() );
                    fin.name = "Finial"; fin.transform.SetParent( w, false );
                    fin.transform.position = Along( e, top + 0.02f, 0.09f );
                    fin.transform.localScale = Vector3.one * 0.05f;
                    fin.GetComponent<MeshRenderer>().sharedMaterial = metal;
                    fin.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                Material m = made[matName];
                if ( style == 2 ) {
                    // A short valance across the top (the kitchen sink).
                    float vw = hi - lo + 0.3f;
                    var v = new GameObject( "Valance" ); v.transform.SetParent( w, false );
                    v.transform.position = Along( lo - 0.15f, top + 0.02f, 0.04f );
                    v.transform.rotation = Quaternion.LookRotation( into );
                    // Built along local +x; with LookRotation(into), local +x is `across` or its opposite.
                    if ( Vector3.Dot( v.transform.right, across ) < 0f ) { v.transform.position = Along( hi + 0.15f, top + 0.02f, 0.04f ); }
                    v.AddComponent<MeshFilter>().sharedMesh = Panel( $"Valance_{winName}", vw, 0.28f, seed++ );
                    var vr = v.AddComponent<MeshRenderer>(); vr.sharedMaterial = m; vr.shadowCastingMode = ShadowCastingMode.Off;
                    continue;
                }
                float bottom = style == 0 ? floorY + 0.03f : b.min.y - 0.02f;   // style 1: to the sill (clear of the desk)
                float h = top - bottom;
                for ( int side = 0; side < 2; side++ ) {
                    var p = new GameObject( side == 0 ? "Panel_A" : "Panel_B" ); p.transform.SetParent( w, false );
                    p.transform.rotation = Quaternion.LookRotation( into );
                    bool flip = Vector3.Dot( p.transform.right, across ) < 0f;
                    // Left panel starts outside the window and covers its edge; the right one mirrors it.
                    float start = side == 0 ? lo - 0.16f : hi + 0.16f - panelW;
                    float anchor = flip ? start + panelW : start;
                    p.transform.position = Along( anchor, top, 0.04f );
                    p.AddComponent<MeshFilter>().sharedMesh = Panel( $"Panel_{winName}_{side}", panelW, h, seed++ );
                    var pr = p.AddComponent<MeshRenderer>(); pr.sharedMaterial = m; pr.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        // ---- Pictures: thrift-store art, and the marks where pictures used to hang ----

        static void Framed( Transform parent, string name, Material photo, Vector3 center, Vector3 facing, Vector2 size, float tilt = 0f ) {
            var g = new GameObject( name ).transform;
            g.SetParent( parent, false );
            g.position = OnSurface( center, facing, 0.0105f );
            g.rotation = Quaternion.LookRotation( -facing ) * Quaternion.Euler( 0f, 0f, tilt );
            var frame = GameObject.CreatePrimitive( PrimitiveType.Cube );
            Object.DestroyImmediate( frame.GetComponent<Collider>() );
            frame.name = "Frame"; frame.transform.SetParent( g, false );
            frame.transform.localScale = new Vector3( size.x + 0.05f, size.y + 0.05f, 0.02f );
            frame.GetComponent<MeshRenderer>().sharedMaterial = Existing( "M_Wood_Dark" );
            var pic = GameObject.CreatePrimitive( PrimitiveType.Cube );
            Object.DestroyImmediate( pic.GetComponent<Collider>() );
            pic.name = photo != null ? "Photo" : "Back"; pic.transform.SetParent( g, false );
            pic.transform.localPosition = new Vector3( 0f, 0f, -0.0105f );
            pic.transform.localScale = new Vector3( size.x, size.y, 0.002f );
            pic.GetComponent<MeshFilter>().sharedMesh = PictureBox();
            pic.GetComponent<MeshRenderer>().sharedMaterial = photo != null ? photo : Existing( "M_Cardboard" );
            foreach ( var r in g.GetComponentsInChildren<MeshRenderer>() ) { r.shadowCastingMode = ShadowCastingMode.Off; }
        }

        static void HallArt( Transform dress ) {
            var holder = new GameObject( "Pictures" ).transform; holder.SetParent( dress, false );
            // Upstairs hall, on the wall the brother's and bathroom doors are in (z 6.33), facing the hall, around the
            // two already there (one turned to face the wall). All above the chair rail (3.76).
            Vector3 hall = Vector3.back; const float z = 6.33f - 0.012f;
            Framed( holder, "Art_Geese", made["Art_Geese"], new Vector3( 8.05f, 3.92f, z ), hall, new Vector2( 0.42f, 0.25f ), 1.5f );
            Framed( holder, "Art_HouseNight", made["Art_HouseNight"], new Vector3( 8.72f, 4.42f, z ), hall, new Vector2( 0.32f, 0.24f ), -1f );
            Framed( holder, "Art_Ship", made["Art_Ship"], new Vector3( 8.7f, 4.0f, z ), hall, new Vector2( 0.28f, 0.21f ), 0.5f );
            // Where two others used to hang: the paper underneath never faded.
            Quad( holder, "Ghost_Frame_A", made["Ghost"], new Vector3( 9.08f, 4.4f, 6.33f - 0.002f ), hall, Vector3.up, new Vector2( 0.24f, 0.3f ), "Ghost" );
            Quad( holder, "Ghost_Frame_B", made["Ghost"], new Vector3( 6.75f, 3.98f, 6.33f - 0.002f ), hall, Vector3.up, new Vector2( 0.24f, 0.3f ), "Ghost" );
            // The landing, between the stairwell and the parents' door: an empty chair, and its shadow isn't.
            // (The hall's Picture_Hall_1 is turned to face the wall, so this is the one you can see.)
            Framed( holder, "Art_Chair", made["Art_Chair"], new Vector3( 5.38f + 0.012f, 4.25f, 2.95f ), Vector3.right, new Vector2( 0.3f, 0.38f ), -0.8f );
            // Over the TV (living room, west wall): a field, and someone at the edge of the trees.
            Framed( holder, "Art_Field", made["Art_Field"], new Vector3( 0.13f + 0.012f, 1.78f, 2.5f ), Vector3.right, new Vector2( 0.8f, 0.6f ) );
            Quad( holder, "Ghost_Frame_Living", made["Ghost"], new Vector3( 0.13f, 1.86f, 1.1f ), Vector3.right, Vector3.up, new Vector2( 0.36f, 0.46f ), "Ghost" );
        }

        // ---- Stains ----

        static void Stains( Transform dress ) {
            var holder = new GameObject( "Stains" ).transform; holder.SetParent( dress, false );
            Vector3 down = Vector3.down;
            void Ceiling( string name, float x, float y, float zz, float size, float rot ) {
                var q = Quad( holder, name, made["Stain"], new Vector3( x, y - 0.003f, zz ), down, Quaternion.Euler( 0f, rot, 0f ) * Vector3.forward, new Vector2( size, size * 0.85f ), "Stain" );
            }
            Ceiling( "Stain_Kitchen", 4.1f, 2.58f, 9.15f, 0.95f, 20f );
            Ceiling( "Stain_Dining", 11.35f, 2.58f, 9.45f, 0.6f, 70f );
            Ceiling( "Stain_OverYourBed", 1.05f, 5.38f, 9.25f, 0.75f, 140f );
            Ceiling( "Stain_Bathroom", 10.6f, 5.38f, 8.35f, 1.15f, 200f );
            Ceiling( "Stain_Hall", 6.9f, 5.38f, 5.75f, 0.5f, 300f );
            // Drips under two windows that have leaked for years.
            Quad( holder, "Streak_Dining", made["Streak"], new Vector3( 9.9f, 0.44f, 9.88f - 0.003f ), Vector3.back, Vector3.up, new Vector2( 0.6f, 0.72f ), "Streak" );
            Quad( holder, "Streak_Parents", made["Streak"], new Vector3( 0.13f + 0.003f, 3.14f, 1.6f ), Vector3.right, Vector3.up, new Vector2( 0.5f, 0.68f ), "Streak" );
        }

        // ================= Fixtures =================

        // The tile backsplash came out; the kitchen paper runs down to the counter.
        static void Removals( Transform root ) {
            foreach ( var t in root.GetComponentsInChildren<Transform>( true ).Where( t => t.name == "Backsplash" && t.parent != null && t.parent.name.StartsWith( "Furn_Counter" ) ).ToArray() ) {
                L( "removed " + PathOf( t ) );
                Object.DestroyImmediate( t.gameObject );
            }
        }

        // A door leaf: the face maps the whole door texture (0..1 across, 0..1 up); edges and ends take a sliver of the frame.
        static Mesh Leaf( Vector3 size ) {
            int thin = size.x < size.z ? 0 : 2, wide = thin == 0 ? 2 : 0;
            string key = thin == 0 ? "Leaf_X" : "Leaf_Z";
            var (mesh, _) = Cube( key, ( fi, c, _ ) => {
                Vector3 n = FaceN[fi];
                float across = c[wide] + 0.5f, up = c.y + 0.5f, depth = c[thin] + 0.5f;
                if ( n[thin] != 0f ) { return new Vector2( ( n[thin] > 0f ) == ( thin == 0 ) ? across : 1f - across, up ); }   // unmirrored from outside
                if ( n[wide] != 0f ) { return new Vector2( 0.01f + depth * 0.04f, up ); }
                return new Vector2( across, 0.005f + depth * 0.02f );
            }, ( fi, u ) => null );
            return Store( DressAsset, mesh );
        }

        // Room doors: six-panel walnut. Cabinet doors: honey oak, cathedral panels (flat on the short ones).
        static void Doors( Transform root ) {
            Material room = Existing( "M_Wood_Door" ), cab = Existing( "M_Cabinet_Door" ), front = Existing( "M_Door_Front" );
            int n = 0;
            foreach ( var r in root.GetComponentsInChildren<MeshRenderer>( true ) ) {
                if ( r.name != "Panel" && !( r.sharedMaterial == front ) ) { continue; }
                var mf = r.GetComponent<MeshFilter>();
                bool isRoom = r.sharedMaterial == room || r.sharedMaterial == front, isCab = r.sharedMaterial == cab || r.sharedMaterial == made["CabinetShort"];
                if ( !isRoom && !isCab ) { continue; }
                if ( mf.sharedMesh == null || !( mf.sharedMesh.name == "Cube" || mf.sharedMesh.name.StartsWith( "Box_" ) || mf.sharedMesh.name.StartsWith( "Leaf_" ) ) ) { continue; }
                mf.sharedMesh = Leaf( r.transform.localScale );
                if ( isCab ) { r.sharedMaterial = Mathf.Abs( r.transform.lossyScale.y ) < 0.45f ? made["CabinetShort"] : cab; }
                n++;
            }
            // The bathroom vanity is a cabinet too.
            var vanity = root.GetComponentsInChildren<MeshRenderer>( true ).FirstOrDefault( x => x.name == "Cabinet" && x.transform.parent.name == "Furn_Sink" );
            if ( vanity != null ) { vanity.sharedMaterial = Existing( "M_Cabinet" ); }
            L( "door leaves " + n );
        }

        // Door casings and baseboards: walnut, to go with the doors.
        static void Trim( Transform root ) {
            int n = 0;
            foreach ( string f in new[] { "Floor0", "Floor1" } ) {
                Transform trim = root.Find( f + "/Trim" );
                if ( trim == null ) { continue; }
                foreach ( string g in new[] { "Baseboards", "DoorCasings" } ) {
                    Transform grp = trim.Find( g );
                    if ( grp == null ) { continue; }
                    foreach ( var r in grp.GetComponentsInChildren<MeshRenderer>( true ) ) { r.sharedMaterial = made["Walnut"]; n++; }
                }
            }
            L( "walnut trim " + n );
        }

        static GameObject Block( Transform parent, string name, Bounds b, Material m, bool shadows = true ) {
            var g = GameObject.CreatePrimitive( PrimitiveType.Cube );
            Object.DestroyImmediate( g.GetComponent<Collider>() );
            g.name = name;
            g.transform.SetParent( parent, false );
            g.transform.position = b.center;
            g.transform.localScale = b.size;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            if ( !shadows ) { r.shadowCastingMode = ShadowCastingMode.Off; }
            return g;
        }

        // The half walls round the stairwell: papered in the floral, a painted cap, and baseboard on the landing side.
        static void Railing( Transform root, Transform dress ) {
            var holder = new GameObject( "Railing" ).transform; holder.SetParent( dress, false );
            Transform rails = root.Find( "Floor1/Railings" );
            if ( rails == null ) { return; }
            Transform entry = rails.Find( "Rail_OverEntry" ), stairs = rails.Find( "Rail_OverStairs" );
            if ( entry == null || stairs == null ) { L( "no railings" ); return; }
            Bounds e = entry.GetComponent<Renderer>().bounds, s = stairs.GetComponent<Renderer>().bounds;
            float top = e.max.y;
            // The two caps meet at the corner without overlapping (no flicker where they'd share a top).
            Bounds capE = new(); capE.SetMinMax( new Vector3( e.min.x - 0.02f, top, e.min.z - 0.02f ), new Vector3( s.max.x + 0.02f, top + 0.045f, e.max.z + 0.02f ) );
            Bounds capS = new(); capS.SetMinMax( new Vector3( s.min.x - 0.02f, top, capE.max.z ), new Vector3( s.max.x + 0.02f, top + 0.045f, s.max.z + 0.02f ) );
            Block( holder, "Cap_OverEntry", capE, made["RailCap"] );
            Block( holder, "Cap_OverStairs", capS, made["RailCap"] );
            // Baseboard on the landing side (the other sides look down into the stairwell).
            Bounds be = new(); be.SetMinMax( new Vector3( 5.375f, 2.8f, e.max.z ), new Vector3( s.min.x - 0.015f, 2.9f, e.max.z + 0.015f ) );
            Bounds bs = new(); bs.SetMinMax( new Vector3( s.min.x - 0.015f, 2.8f, e.max.z ), new Vector3( s.min.x, 2.9f, s.max.z ) );
            Block( holder, "Base_OverEntry", be, made["Walnut"], false );
            Block( holder, "Base_OverStairs", bs, made["Walnut"], false );
        }

        // Your closet: the old paper has torn up by the ceiling, and someone measured children on the bedroom wall
        // just left of its door.
        static void Closet( Transform dress ) {
            var holder = new GameObject( "Closet" ).transform; holder.SetParent( dress, false );
            // Bedroom side of the closet wall (z 6.475, facing the room), between the door casing and the corner:
            // 0.6 m to 1.7 m up.
            Quad( holder, "HeightMarks", made["Marks"], new Vector3( 1.58f, 2.8f + 0.6f + 0.55f, 6.475f ), Vector3.forward, Vector3.up, new Vector2( WallDecals.MarksW, 1.1f ), "Marks" );
            // Back wall (z 5.075, facing the door), high up.
            Quad( holder, "Tear", made["Tear"], new Vector3( 1.15f, 5.05f, 5.075f ), Vector3.forward, Vector3.up, new Vector2( 0.5f, 0.5f ), "Tear" );
        }

        // A ring round an opening: inner edge at the window's frame, fading out to `margin` (more below the sill).
        static Mesh Halo( string name, Vector3 c, Vector3 across, Vector3 n, float w, float h, float margin ) {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3 up = Vector3.up;
            float hw = w * 0.5f, hh = h * 0.5f, mb = margin * 1.3f;
            Vector3[] inner = { c - across * hw - up * hh, c + across * hw - up * hh, c + across * hw + up * hh, c - across * hw + up * hh };
            Vector3[] outer = { c - across * ( hw + margin ) - up * ( hh + mb ), c + across * ( hw + margin ) - up * ( hh + mb ), c + across * ( hw + margin ) + up * ( hh + margin ), c - across * ( hw + margin ) + up * ( hh + margin ) };
            float run = 0f;
            for ( int k = 0; k < 4; k++ ) {
                int a = k, b = ( k + 1 ) % 4, s = v.Count;
                float len = Vector3.Distance( inner[a], inner[b] );
                v.AddRange( new[] { inner[a], inner[b], outer[a], outer[b] } );
                uv.AddRange( new[] { new Vector2( 0f, run ), new Vector2( 0f, run + len ), new Vector2( 1f, run ), new Vector2( 1f, run + len ) } );
                // Wind to face n.
                if ( Vector3.Dot( Vector3.Cross( inner[b] - inner[a], outer[a] - inner[a] ), n ) > 0f ) { tri.AddRange( new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 } ); }
                else { tri.AddRange( new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 } ); }
                run += len;
            }
            var m = new Mesh { name = name };
            m.SetVertices( v ); m.SetUVs( 0, uv ); m.SetTriangles( tri, 0 );
            m.SetNormals( Enumerable.Repeat( n, v.Count ).ToList() );
            m.RecalculateTangents(); m.RecalculateBounds();
            return Store( DressAsset, m );
        }

        // Sun-bleached paper round the windows, and darker paper where furniture kept the sun off for years.
        // Not in the laundry or the half bath.
        static void SunFade( Transform root, Transform dress ) {
            var holder = new GameObject( "SunFade" ).transform; holder.SetParent( dress, false );
            int n = 0;
            foreach ( string f in new[] { "Floor0", "Floor1" } ) {
                Transform wins = root.Find( f + "/Windows" );
                if ( wins == null ) { continue; }
                foreach ( Transform win in wins ) {
                    var sky = win.Find( "Sky" );
                    if ( sky == null ) { continue; }
                    Bounds o = sky.GetComponent<Renderer>().bounds;
                    bool alongX = o.size.x > o.size.z;
                    Vector3 into = alongX ? ( o.center.z < 5f ? Vector3.forward : Vector3.back ) : ( o.center.x < 6f ? Vector3.right : Vector3.left );
                    string style = StyleAt( o.center + into * 0.4f );
                    if ( style == "Paint_Laundry" || ( style == "WP_Bath" && o.center.y < 2.7f ) ) { continue; }
                    // The wall's face beside the window.
                    Vector3 across = alongX ? Vector3.right : Vector3.forward;
                    float hw = ( alongX ? o.size.x : o.size.z ) * 0.5f + 0.06f;
                    Vector3 beside = o.center + across * ( hw + 0.15f );
                    // Walls only: a cabinet or hood beside the window would leave the halo floating in the air.
                    var hits = Physics.RaycastAll( beside + into * 0.6f, -into, 0.8f, ~0, QueryTriggerInteraction.Ignore ).Where( h => h.collider.name.StartsWith( "Wall" ) ).OrderBy( h => h.distance ).ToList();
                    if ( hits.Count == 0 ) { L( "no wall by " + win.name ); continue; }
                    float face = Vector3.Dot( hits[0].point, into );
                    float skyBack = Vector3.Dot( o.center, into ) - Vector3.Dot( o.extents, new Vector3( Mathf.Abs( into.x ), Mathf.Abs( into.y ), Mathf.Abs( into.z ) ) );
                    if ( Mathf.Abs( face - skyBack ) > 0.05f ) { L( "sun fade " + win.name + ": wall face " + ( face - skyBack ).ToString( "F2" ) + " from the window" ); }
                    Vector3 c = o.center + into * ( face - Vector3.Dot( o.center, into ) + 0.0025f );
                    var g = new GameObject( "Fade_" + win.name.Replace( "Window_", "" ) );
                    g.transform.SetParent( holder, false );
                    g.AddComponent<MeshFilter>().sharedMesh = Halo( "Halo_" + win.name, c, across, into, hw * 2f, o.size.y + 0.12f, 0.38f );
                    var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = made["Fade"]; r.shadowCastingMode = ShadowCastingMode.Off;
                    n++;
                }
            }
            // Where furniture stood: a sideboard on the living room's back wall, a hall table under the upstairs mirror.
            Quad( holder, "Unfaded_Living", made["Unfaded"], new Vector3( 3.75f, 0.5f, 4.925f ), Vector3.back, Vector3.up, new Vector2( 1.3f, 0.95f ), "Patch" );
            Quad( holder, "Unfaded_Hall", made["Unfaded"], new Vector3( 11.0f, 2.8f + 0.42f, 5.075f ), Vector3.forward, Vector3.up, new Vector2( 1.0f, 0.82f ), "Patch" );
            L( "sun-fade halos " + n );
        }

        // Almond duplex outlets a foot off the floor (and over the counters in the kitchen), on open stretches of wall.
        static void Outlets( Transform dress ) {
            var holder = new GameObject( "Outlets" ).transform; holder.SetParent( dress, false );
            Mesh box = PictureBox();
            int n = 0;
            void Put( string name, Vector3 p, Vector3 normal ) {
                var g = new GameObject( name );
                g.transform.SetParent( holder, false );
                g.transform.position = OnSurface( p, normal, 0.003f );
                g.transform.rotation = Quaternion.LookRotation( -normal, Vector3.up );
                g.transform.localScale = new Vector3( 0.07f, 0.115f, 0.006f );
                g.AddComponent<MeshFilter>().sharedMesh = box;
                var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = made["Outlet"]; r.shadowCastingMode = ShadowCastingMode.Off;
                n++;
            }
            // Is this bit of wall clear (no furniture, no doorway, real wall behind)?
            bool Clear( Vector3 p, Vector3 normal ) {
                if ( !Physics.Raycast( p + normal * 0.3f, -normal, out RaycastHit hit, 0.4f, ~0, QueryTriggerInteraction.Ignore ) ) { return false; }
                if ( !hit.collider.name.StartsWith( "Wall_" ) ) { return false; }
                Vector3 side = Vector3.Cross( Vector3.up, normal );
                foreach ( float sx in new[] { -0.18f, 0.18f } ) { if ( !Physics.Raycast( p + side * sx + normal * 0.3f, -normal, 0.4f, ~0, QueryTriggerInteraction.Ignore ) ) { return false; } }
                var hits = Physics.OverlapBox( hit.point + normal * 0.16f, new Vector3( 0.14f, 0.12f, 0.14f ), Quaternion.LookRotation( normal ), ~0, QueryTriggerInteraction.Ignore );
                return hits.All( h => h.name.StartsWith( "Wall_" ) || h.name.StartsWith( "Floor" ) || h.name.StartsWith( "Slab" ) || h.name.StartsWith( "Base_" ) );
            }
            foreach ( Room rm in Rooms ) {
                if ( rm.Name.StartsWith( "Void" ) || rm.Name.Contains( "Closet" ) || rm.Name is "Laundry" or "HalfBath" or "Pantry" or "WalkIn" or "Kitchen" ) { continue; }
                float y = ( rm.Floor == 0 ? 0f : 2.8f ) + 0.3f;
                Vector3 centre = new( rm.R.center.x, y, rm.R.center.y );
                int placed = 0;
                foreach ( Vector3 dir in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left } ) {
                    if ( placed >= 2 ) { break; }
                    if ( !Physics.Raycast( centre, dir, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore ) || !hit.collider.name.StartsWith( "Wall_" ) ) { continue; }
                    Vector3 along = Vector3.Cross( Vector3.up, dir );
                    foreach ( float off in new[] { 0f, 0.5f, -0.5f, 1f, -1f, 1.5f, -1.5f } ) {
                        Vector3 p = new Vector3( hit.point.x, y, hit.point.z ) + along * off;
                        if ( !rm.R.Contains( new Vector2( p.x, p.z ) - new Vector2( dir.x, dir.z ) * 0.2f ) ) { continue; }
                        if ( Clear( p, -dir ) ) { Put( "Outlet_" + rm.Name + "_" + placed, p, -dir ); placed++; break; }
                    }
                }
            }
            // The kitchen: over the counters, where the backsplash was.
            Put( "Outlet_Kitchen_Back_A", new Vector3( 2.3f, 1.05f, 9.9f ), Vector3.back );
            Put( "Outlet_Kitchen_Back_B", new Vector3( 4.95f, 1.05f, 9.9f ), Vector3.back );
            Put( "Outlet_Kitchen_West", new Vector3( 0.125f, 1.05f, 5.95f ), Vector3.right );
            L( "outlets " + n );
        }

        // The low evening sun's shadow (big normal bias) opens a hairline where the wall tops meet the roof, and a
        // strip of sunlight shows along the top of the upstairs walls. A thick shadow-only slab over the roof line
        // closes it; it starts above the window heads, so sun through the windows is untouched.
        static void ShadowCap( Transform dress ) {
            var g = Block( dress, "Roof_ShadowCap", new Bounds( new Vector3( 6f, 5.6f, 5f ), new Vector3( 12.8f, 0.6f, 10.8f ) ), made["Walnut"] );
            g.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            g.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        // The two bookcases, filled; on the study's, a china figure that faces the wall.
        static void Shelves( Transform root ) {
            var kit = new BookGen.Kit {
                Books = made["Books"],
                Mat = name => made.TryGetValue( name, out var m ) ? m : Existing( name ),
                Store = ( name, mesh ) => Store( DressAsset, mesh ),
            };
            var living = root.GetComponentsInChildren<Transform>( true ).FirstOrDefault( t => t.name == "Furn_Bookshelf" );
            var study = root.GetComponentsInChildren<Transform>( true ).FirstOrDefault( t => t.name == "Furn_StudyShelf" );
            if ( living != null ) { BookGen.Fill( living, kit, 11, true, -1 ); }
            if ( study != null ) { BookGen.Fill( study, kit, 23, false, 2 ); }
        }
    }
}
