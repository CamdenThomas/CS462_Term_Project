using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Environment {
    /// <summary>
    /// A plug-in nightlight: on in the evening, off in the morning, by the game clock. Its glow meshes go dark
    /// with it. Until the clock first ticks it keeps the state it has in the scene.
    /// </summary>
    public class NightOnly : MonoBehaviour {
        private static readonly int EmissionId = Shader.PropertyToID( "_EmissionColor" );

        [SerializeField] private Light[] lights = new Light[0];
        [Tooltip( "Meshes that glow while it is on." )]
        [SerializeField] private Renderer[] glow = new Renderer[0];
        [SerializeField, Range( 0f, 24f )] private float onHour = 19.5f;
        [SerializeField, Range( 0f, 24f )] private float offHour = 7f;
        [SerializeField] private ClockChannel clockTicked;

        private MaterialPropertyBlock block;
        private int shown = -1;

        public bool IsOn => shown == 1;

        private void OnEnable() { clockTicked.Subscribe( OnClock ); }
        private void OnDisable() { clockTicked.Unsubscribe( OnClock ); }

        private void OnClock( ClockTime time ) {
            float h = Mathf.Repeat( time.Hour, 24f );
            bool on = onHour > offHour ? h >= onHour || h < offHour : h >= onHour && h < offHour;
            Apply( on );
        }

        private void Apply( bool on ) {
            int state = on ? 1 : 0;
            if ( state == shown ) { return; }
            shown = state;
            block ??= new MaterialPropertyBlock();
            foreach ( Light light in lights ) { if ( light != null ) { light.enabled = on; } }
            foreach ( Renderer r in glow ) {
                if ( r == null ) { continue; }
                if ( on ) { r.SetPropertyBlock( null ); continue; }
                r.GetPropertyBlock( block );
                block.SetColor( EmissionId, Color.black );
                r.SetPropertyBlock( block );
            }
        }
    }
}
