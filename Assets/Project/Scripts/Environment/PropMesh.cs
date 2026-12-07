using System.Collections.Generic;
using UnityEngine;

namespace TroUble.Environment {
    /// <summary>
    /// Gives this object's MeshFilter a prop shape built in code (PropMeshes): the bleach jug, the hairdryer, or a
    /// cord through a list of points. Works in the editor too, so you see the shape without pressing Play.
    /// The MeshRenderer's materials go in submesh order (see each shape in PropMeshes).
    /// A picture for the label (the jug's third material) can come from a PNG saved as a .bytes file, so it lives in
    /// Git with the code instead of in the Drive folder.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent( typeof( MeshFilter ) )]
    public class PropMesh : MonoBehaviour {
        public enum Shape { BleachJug, Hairdryer, Cord }

        [SerializeField] private Shape shape;
        [Header( "Cord only" )]
        [Tooltip( "Points the cord passes through, in this object's local space." )]
        [SerializeField] private List<Vector3> cordPoints = new();
        [SerializeField] private float cordRadius = 0.0035f;
        [Header( "Label (optional)" )]
        [Tooltip( "A PNG renamed to .bytes. Shown on the material at Label Slot." )]
        [SerializeField] private TextAsset labelImage;
        [SerializeField] private int labelSlot = 2;

        private Mesh mesh;
        private Texture2D label;

        private void OnEnable() { Build(); }

        private void OnValidate() {
            // OnValidate can't touch the mesh filter directly in every case; rebuild on the next editor tick.
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall += () => { if ( this != null && isActiveAndEnabled ) { Build(); } };
#endif
        }

        private void OnDisable() { Release(); }

        private void Build() {
            PropMeshes.Data data = shape switch {
                Shape.BleachJug => PropMeshes.BleachJug(),
                Shape.Hairdryer => PropMeshes.Hairdryer(),
                _ => PropMeshes.Cord( cordPoints, cordRadius )
            };
            Release();
            mesh = new Mesh { name = $"{shape} (built)", hideFlags = HideFlags.DontSave };
            mesh.vertices = data.Vertices;
            mesh.normals = data.Normals;
            mesh.uv = data.Uvs;
            mesh.subMeshCount = data.Submeshes.Length;
            for ( int i = 0; i < data.Submeshes.Length; i++ ) { mesh.SetTriangles( data.Submeshes[i], i ); }
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            ApplyLabel();
        }

        private void ApplyLabel() {
            if ( labelImage == null || !TryGetComponent( out MeshRenderer rend ) ) { return; }
            label = new Texture2D( 2, 2, TextureFormat.RGBA32, true ) {
                name = $"{labelImage.name} (label)", hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp, anisoLevel = 4
            };
            if ( !label.LoadImage( labelImage.bytes ) ) { return; }
            var block = new MaterialPropertyBlock();
            rend.GetPropertyBlock( block, labelSlot );
            block.SetTexture( "_BaseMap", label );   // URP Lit
            block.SetTexture( "_MainTex", label );   // anything older
            rend.SetPropertyBlock( block, labelSlot );
        }

        private void Release() {
            if ( mesh != null ) {
                if ( Application.isPlaying ) { Destroy( mesh ); } else { DestroyImmediate( mesh ); }
                mesh = null;
            }
            if ( label != null ) {
                if ( Application.isPlaying ) { Destroy( label ); } else { DestroyImmediate( label ); }
                label = null;
            }
        }
    }
}
