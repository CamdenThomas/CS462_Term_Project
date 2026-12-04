using System.Collections.Generic;
using UnityEngine;
using TroUble.Data;

namespace TroUble.Interaction {
    /// <summary>
    /// A television. It's on while anyone is watching it: a parent sitting at a couch waypoint that points here turns it
    /// on, and getting up turns it off with a click. That click is a tell: from upstairs, it means Dad is up.
    /// A set left on in an empty room (your brother's) just starts on.
    /// </summary>
    public class TVSet : MonoBehaviour {
        [Tooltip( "Everything that only exists while it's on: the screen's light, its sound." )]
        [SerializeField] private GameObject[] whileOn = new GameObject[0];
        [SerializeField] private Renderer screen;
        [Tooltip( "What the screen looks like switched off." )]
        [SerializeField] private Material offScreen;
        [SerializeField] private SfxCue click;
        [Tooltip( "On from the start with nobody watching: a set left on in an empty room." )]
        [SerializeField] private bool leftOn;

        private readonly HashSet<Object> watchers = new();
        private Material onScreen;
        private bool shown;
        private bool started;

        public bool IsOn => leftOn || watchers.Count > 0;

        private void Awake() {
            if ( screen != null ) { onScreen = screen.sharedMaterial; }
            Apply( IsOn, false );
            started = true;
        }

        /// <summary>Someone starts or stops watching. It switches (and clicks, if asked) only when that changes whether it's on.</summary>
        public void Watch( Object who, bool watching, bool clickSound = true ) {
            if ( who == null ) { return; }
            if ( watching ) { watchers.Add( who ); } else { watchers.Remove( who ); }
            Apply( IsOn, clickSound );
        }

        private void Apply( bool on, bool clickSound ) {
            if ( started && on == shown ) { return; }
            shown = on;
            foreach ( GameObject go in whileOn ) { if ( go != null ) { go.SetActive( on ); } }
            if ( screen != null && offScreen != null ) { screen.sharedMaterial = on ? onScreen : offScreen; }
            if ( clickSound && click != null ) { click.PlayAt( screen != null ? screen.transform.position : transform.position ); }
        }
    }
}
