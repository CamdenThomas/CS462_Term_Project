using UnityEngine;
using TroUble.Data;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// A mug on the kitchen island. Knock it off and it falls away from you and smashes on the floor: loud, and
    /// whoever hears comes to sweep it up (a while). Then it's gone until the next morning, when there's a mug
    /// there again.
    /// </summary>
    public class CupDistraction : Distraction, IInteractable {
        [Header( "Cup" )]
        [Tooltip( "What it stands on: it falls off the nearest edge, away from you." )]
        [SerializeField] private Collider surface;
        [SerializeField] private SfxCue shatterSound;
        [SerializeField] private Material shardMaterial;
        [SerializeField] private LayerMask floorMask = 1;
        [SerializeField] private float fallTime = 0.4f;
        [SerializeField] private int shardCount = 7;

        private Vector3 homePosition;
        private Quaternion homeRotation;
        private Renderer[] renderers;
        private Collider[] colliders;
        private Transform spot;
        private GameObject shards;
        private bool standing = true;
        private bool falling;
        private float fallT;
        private Vector3 fallFrom, landAt;
        private Quaternion fallRot;

        public string Prompt => "Knock the cup off";
        public float HoldTime => 0f;
        public bool Standing => standing;
        /// <summary>For tests: where it smashed.</summary>
        public Vector3 LandedAt => landAt;
        public bool ShardsShown => shards != null && shards.activeSelf;

        private void Awake() {
            homePosition = transform.position;
            homeRotation = transform.rotation;
            renderers = GetComponentsInChildren<Renderer>( true );
            colliders = GetComponentsInChildren<Collider>( true );
            spot = fixSpot;
            if ( spot == null ) { spot = new GameObject( name + "_FixSpot" ).transform; }
        }

        public bool CanInteract( IInteractor who ) => standing && !Broken && !falling;

        public void Interact( IInteractor who ) {
            if ( !CanInteract( who ) ) { return; }
            // Shoved away from you, off the nearest edge of the counter.
            Vector3 away = transform.position - who.Transform.position;
            away.y = 0f;
            if ( away.sqrMagnitude < 0.0001f ) { away = Vector3.forward; }
            away.Normalize();
            Vector3 edge = transform.position;
            if ( surface != null ) {
                Bounds b = surface.bounds;
                for ( int i = 0; i < 60 && b.Contains( new Vector3( edge.x, b.center.y, edge.z ) ); i++ ) { edge += away * 0.05f; }
            }
            Vector3 over = edge + away * 0.12f;
            float floorY = Physics.Raycast( over + Vector3.up * 0.2f, Vector3.down, out RaycastHit hit, 5f, floorMask, QueryTriggerInteraction.Ignore )
                ? hit.point.y : transform.position.y - 0.9f;
            landAt = new Vector3( over.x, floorY, over.z );
            fallFrom = transform.position;
            fallRot = transform.rotation;
            fallT = 0f;
            falling = true;
            standing = false;
            foreach ( Collider c in colliders ) { c.enabled = false; }
            // Whoever comes stands just past the mess, facing it.
            spot.position = landAt + away * 0.6f;
            spot.rotation = Quaternion.LookRotation( -away );
            fixSpot = spot;
        }

        protected override void Update() {
            base.Update();
            if ( !falling ) { return; }
            fallT += Time.deltaTime / fallTime;
            float t = Mathf.Clamp01( fallT );
            Vector3 p = Vector3.Lerp( fallFrom, landAt, t );
            p.y = Mathf.Lerp( fallFrom.y, landAt.y, t * t ) + Mathf.Sin( t * Mathf.PI ) * 0.08f;   // a little hop off the edge
            transform.SetPositionAndRotation( p, fallRot * Quaternion.Euler( 0f, 0f, 160f * t ) );
            if ( t < 1f ) { return; }
            falling = false;
            Smash();
        }

        private void Smash() {
            foreach ( Renderer r in renderers ) { r.enabled = false; }
            ShowShards( landAt );
            if ( shatterSound != null ) { shatterSound.PlayAt( landAt ); }
            Trigger();
        }

        private void ShowShards( Vector3 at ) {
            if ( shards == null ) {
                shards = new GameObject( name + "_Shards" );
                Material mat = shardMaterial != null ? shardMaterial : ( renderers.Length > 0 ? renderers[0].sharedMaterial : null );
                for ( int i = 0; i < shardCount; i++ ) {
                    GameObject s = GameObject.CreatePrimitive( PrimitiveType.Cube );
                    Destroy( s.GetComponent<Collider>() );
                    s.name = "Shard_" + i;
                    s.transform.SetParent( shards.transform, false );
                    if ( mat != null ) { s.GetComponent<Renderer>().sharedMaterial = mat; }
                }
            }
            // Scattered a little differently each time: the base in one piece where it hit, the rest flung around it.
            int k = 0;
            foreach ( Transform s in shards.transform ) {
                bool foot = k == 0;
                Vector2 off = foot ? Vector2.zero : Random.insideUnitCircle.normalized * Random.Range( 0.08f, 0.32f );
                s.localScale = foot ? new Vector3( 0.07f, 0.035f, 0.07f )
                                    : new Vector3( Random.Range( 0.035f, 0.06f ), 0.012f, Random.Range( 0.025f, 0.045f ) );
                s.SetPositionAndRotation( at + new Vector3( off.x, s.localScale.y * 0.5f, off.y ),
                    Quaternion.Euler( foot ? 0f : Random.Range( -12f, 12f ), Random.Range( 0f, 360f ), 0f ) );
                k++;
            }
            shards.SetActive( true );
        }

        protected override void OnBreak() { }

        // Swept up. The cup stays gone until tomorrow.
        protected override void OnFixed() {
            if ( shards != null ) { shards.SetActive( false ); }
        }

        protected override void OnNewDay() {
            falling = false;
            standing = true;
            transform.SetPositionAndRotation( homePosition, homeRotation );
            foreach ( Renderer r in renderers ) { r.enabled = true; }
            foreach ( Collider c in colliders ) { c.enabled = true; }
            if ( shards != null ) { shards.SetActive( false ); }
        }
    }
}
