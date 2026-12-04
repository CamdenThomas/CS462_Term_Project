using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using TroUble.Data;
using TroUble.Events;
using TroUble.Interaction;

namespace TroUble.Player {
    /// <summary>
    /// The thing in your hand, low and to the right of your view: a copy of its meshes (no colliders, no scripts),
    /// shrunk to fit. Put this on an empty object under the camera where the hand is. It bobs a little as you walk,
    /// and is put away while you're hidden or lying down.
    /// </summary>
    public class HeldItemView : MonoBehaviour {
        [SerializeField] private Inventory inventory;
        [SerializeField] private HandsChannel handsChanged;
        [Tooltip( "The held copy is scaled so its biggest side is no more than this (metres)." )]
        [SerializeField] private float maxSize = 0.2f;
        [SerializeField] private PlayerController body;
        [SerializeField] private float bobAmount = 0.008f;

        private GameObject shown;
        private ItemData shownItem;
        private Vector3 restPosition;
        private float bobPhase;

        /// <summary>For tests: the copy in the hand, or null.</summary>
        public GameObject Shown => shown;

        private void Awake() { restPosition = transform.localPosition; }
        private void OnEnable() { handsChanged.Subscribe( OnHands ); Show( inventory != null ? inventory.Held : null ); }
        private void OnDisable() { handsChanged.Unsubscribe( OnHands ); }

        private void OnHands( HandsInfo info ) { Show( info.Held ); }

        private void LateUpdate() {
            if ( shown == null || body == null ) { return; }
            // Tucked in a vent or lying in bed, the hand isn't out in front of you.
            bool away = body.Mode == MoveMode.Hidden;
            if ( shown.activeSelf == away ) { shown.SetActive( !away ); }
            float speed = body.Velocity.magnitude;
            bobPhase += Time.deltaTime * speed * 4f;
            float k = Mathf.Clamp01( speed / 3f );
            transform.localPosition = restPosition + new Vector3( Mathf.Cos( bobPhase * 0.5f ) * 0.5f, Mathf.Abs( Mathf.Sin( bobPhase ) ) ) * ( bobAmount * k );
        }

        private void Show( ItemData item ) {
            ItemPickup source = inventory != null && inventory.HeldSource != null ? inventory.HeldSource : ItemPickup.FindFor( item );
            if ( item == shownItem && ( item == null || shown != null ) ) { return; }
            if ( shown != null ) { Destroy( shown ); }
            shown = null;
            shownItem = item;
            if ( item == null || source == null ) { return; }
            shown = Copy( source.gameObject );
        }

        // A bare copy of the meshes, centred on the hand and scaled to fit.
        private GameObject Copy( GameObject original ) {
            var root = new GameObject( "Held_" + original.name );
            root.transform.SetParent( transform, false );
            var parts = new List<(MeshFilter, MeshRenderer)>();
            foreach ( MeshRenderer r in original.GetComponentsInChildren<MeshRenderer>( true ) ) {
                if ( r.TryGetComponent( out MeshFilter f ) && f.sharedMesh != null ) { parts.Add( ( f, r ) ); }
            }
            if ( parts.Count == 0 ) { return root; }

            Matrix4x4 toLocal = original.transform.worldToLocalMatrix;
            Bounds bounds = default;
            bool first = true;
            var made = new List<Transform>();
            foreach ( var (f, r) in parts ) {
                var part = new GameObject( r.name );
                part.transform.SetParent( root.transform, false );
                // Each part keeps its place relative to the original's root.
                Matrix4x4 m = toLocal * r.transform.localToWorldMatrix;
                part.transform.localPosition = m.GetColumn( 3 );
                part.transform.localRotation = m.rotation;
                part.transform.localScale = m.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
                var mr = part.AddComponent<MeshRenderer>();
                mr.sharedMaterials = r.sharedMaterials;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                made.Add( part.transform );
                foreach ( Vector3 corner in Corners( f.sharedMesh.bounds ) ) {
                    Vector3 p = m.MultiplyPoint3x4( corner );
                    if ( first ) { bounds = new Bounds( p, Vector3.zero ); first = false; } else { bounds.Encapsulate( p ); }
                }
            }
            // Centre it on the hand, shrink big things (a trash bag) to fit.
            float biggest = Mathf.Max( bounds.size.x, bounds.size.y, bounds.size.z );
            float scale = biggest > maxSize ? maxSize / biggest : 1f;
            foreach ( Transform t in made ) { t.localPosition -= bounds.center; }
            root.transform.localScale = Vector3.one * scale;
            root.transform.localRotation = Quaternion.Euler( -15f, -25f, 0f );
            return root;
        }

        private static IEnumerable<Vector3> Corners( Bounds b ) {
            for ( int i = 0; i < 8; i++ ) {
                yield return new Vector3( ( i & 1 ) == 0 ? b.min.x : b.max.x, ( i & 2 ) == 0 ? b.min.y : b.max.y, ( i & 4 ) == 0 ? b.min.z : b.max.z );
            }
        }
    }
}
