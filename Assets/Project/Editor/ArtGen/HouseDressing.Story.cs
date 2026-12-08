using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using TroUble.Core;
using Object = UnityEngine.Object;

namespace TroUble.EditorTools {
    /// <summary>
    /// The parts of the house the week's story changes (each with a StoryFlagProp that flips it behind a card):
    ///   The hall picture Dad takes down after you ask him who's in it (Picture_Hall_3, flag hall_picture_gone):
    ///     a nail and a square of brighter wallpaper where it was.
    ///   The sign your brother tapes to his door on Thursday: KEEP OUT. THIS MEANS YOU. if you sold him out to Mom
    ///     (sign_keep_out), NO SNITCHES. if you told on him (sign_no_snitches). On the door, so it swings with it.
    /// Part of Dress House, or on its own (TroUble > Art > Story Props), which also repaints the height marks by your closet door
    /// and the signs. Re-running it is safe.
    /// </summary>
    public static partial class HouseDressing {
        [MenuItem( "TroUble/Art/Story Props" )]
        public static void StoryPropsMenu() {
            log = "";
            WallDecals.Story( Tex );
            foreach ( string name in new[] { "Decal_HeightMarks", WallDecals.SignKeepOut, WallDecals.SignNoSnitches } ) {
                TexGen.Import( Tex + name + ".png", false, true, true );
            }
            var root = GameObject.Find( "House_Greybox" ).transform;
            var dress = root.Find( "Dressing" );
            Physics.SyncTransforms();
            StoryProps( root, dress );
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty( UnityEngine.SceneManagement.SceneManager.GetActiveScene() );
        }

        static void StoryProps( Transform root, Transform dress ) {
            const string Holder = "Story", SignA = "Sign_KeepOut", SignB = "Sign_NoSnitches";
            Transform all( string n ) => root.GetComponentsInChildren<Transform>( true ).FirstOrDefault( t => t.name == n );
            // Clear the last run.
            var old = dress.Find( Holder );
            if ( old != null ) { Object.DestroyImmediate( old.gameObject ); }
            Transform door = all( "Door_Brother" );
            if ( door != null ) {
                foreach ( string n in new[] { SignA, SignB } ) {
                    var s = door.Find( n );
                    if ( s != null ) { Object.DestroyImmediate( s.gameObject ); }
                }
            }
            var holder = new GameObject( Holder ).transform; holder.SetParent( dress, false );

            // ---- The hall picture that's gone ----
            Transform picture = all( "Picture_Hall_3" );
            if ( picture == null ) { L( "no Picture_Hall_3" ); }
            else {
                var gone = new GameObject( "HallPicture_Gone" ); gone.transform.SetParent( holder, false );
                // Measure the wall with the picture out of the way.
                picture.gameObject.SetActive( false );
                Physics.SyncTransforms();
                Vector3 at = picture.position;
                Material ghost = made.TryGetValue( "Ghost", out Material g ) ? g : AssetDatabase.LoadAssetAtPath<Material>( HMat + "MH_Ghost_Frame.mat" );
                var patch = Quad( gone.transform, "Ghost_Frame_Ray", ghost, new Vector3( at.x, at.y, 6.33f - 0.002f ), Vector3.back, Vector3.up, new Vector2( 0.42f, 0.52f ), "Ghost" );
                patch.transform.position += Vector3.back * 0.0015f;   // over the wallpaper, under nothing
                var nail = GameObject.CreatePrimitive( PrimitiveType.Cylinder );
                nail.name = "Nail";
                Object.DestroyImmediate( nail.GetComponent<Collider>() );
                nail.transform.SetParent( gone.transform, false );
                nail.transform.position = new Vector3( at.x, at.y + 0.14f, patch.transform.position.z - 0.008f );
                nail.transform.rotation = Quaternion.Euler( 90f, 0f, 0f );
                nail.transform.localScale = new Vector3( 0.007f, 0.008f, 0.007f );
                var nr = nail.GetComponent<MeshRenderer>();
                nr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>( "Assets/Project/Art/Materials/M_Metal.mat" );
                nr.shadowCastingMode = ShadowCastingMode.Off;
                picture.gameObject.SetActive( true );
                Physics.SyncTransforms();
                patch.SetActive( false ); nail.SetActive( false );
                Flip( gone, "hall_picture_gone", new[] { patch, nail }, new[] { picture.gameObject } );
            }

            // ---- The sign on your brother's door (hall side, on the panel, so it swings with the door) ----
            if ( door == null ) { L( "no Door_Brother" ); }
            else {
                Transform panel = door.Find( "Panel" );
                Vector3 c = panel != null ? panel.GetComponent<Renderer>().bounds.center : door.position;
                foreach ( var (name, flag, tex) in new[] { ( SignA, "sign_keep_out", WallDecals.SignKeepOut ), ( SignB, "sign_no_snitches", WallDecals.SignNoSnitches ) } ) {
                    Material m = Decal( "MH_" + tex.Replace( "Decal_", "" ), Tex + tex + ".png", Color.white );
                    var sign = Quad( door, name, m, new Vector3( c.x, 4.32f, c.z - 0.02f ), Vector3.back, Vector3.up, new Vector2( WallDecals.SignW, WallDecals.SignH ), "Sign" );
                    sign.SetActive( false );
                    var flip = new GameObject( "DoorSign_" + flag ); flip.transform.SetParent( holder, false );
                    Flip( flip, flag, new[] { sign }, new GameObject[0] );
                }
            }
            L( "story props built" );
        }

        static void Flip( GameObject on, string flag, GameObject[] show, GameObject[] hide ) {
            var prop = on.AddComponent<StoryFlagProp>();
            var so = new SerializedObject( prop );
            so.FindProperty( "flag" ).stringValue = flag;
            var s = so.FindProperty( "showWhenSet" ); s.arraySize = show.Length;
            for ( int i = 0; i < show.Length; i++ ) { s.GetArrayElementAtIndex( i ).objectReferenceValue = show[i]; }
            var h = so.FindProperty( "hideWhenSet" ); h.arraySize = hide.Length;
            for ( int i = 0; i < hide.Length; i++ ) { h.GetArrayElementAtIndex( i ).objectReferenceValue = hide[i]; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
