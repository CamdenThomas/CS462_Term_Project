using System.Collections.Generic;
using TMPro;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// The corner note about what you're carrying: what's in your hand (with its keys: eat, pocket, drop), what's in
    /// your pockets, chocolate on your pants, and short one-off messages ("Your pockets are full"). Hidden when
    /// there's nothing to say.
    /// </summary>
    public class CarryingUI : MonoBehaviour {
        [SerializeField] private HandsChannel handsChanged;
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text label;
        [Tooltip( "Seconds a one-off message stays." )]
        [SerializeField] private float noteTime = 2.5f;
        [SerializeField] private Color stainColor = new( 0.92f, 0.62f, 0.4f );

        private HandsInfo latest;
        private string note;
        private float noteUntil;

        /// <summary>For tests: the text as shown.</summary>
        public string Text => label != null ? label.text : "";

        private void OnEnable() {
            handsChanged.Subscribe( OnHands );
            if ( input != null ) { input.BindingsChanged += Refresh; }
            root.SetActive( false );
        }

        private void OnDisable() {
            handsChanged.Unsubscribe( OnHands );
            if ( input != null ) { input.BindingsChanged -= Refresh; }
        }

        private void OnHands( HandsInfo info ) {
            latest = info;
            if ( !string.IsNullOrEmpty( info.Note ) ) {
                note = info.Note;
                noteUntil = Time.unscaledTime + noteTime;
            }
            Refresh();
        }

        private void Update() {
            if ( note != null && Time.unscaledTime >= noteUntil ) {
                note = null;
                Refresh();
            }
        }

        private string Key( string action, string fallback ) => input != null ? input.BindingLabel( action, null ) : fallback;

        private void Refresh() {
            List<string> lines = new();
            if ( latest.Held != null ) {
                List<string> keys = new();
                if ( latest.Held.HungerRelief > 0f || latest.Held.BoredomRelief > 0f ) { keys.Add( $"Hold {Key( "Eat", "F" )} eat" ); }
                if ( latest.Held.Small ) { keys.Add( $"{Key( "Pocket", "Q" )} pocket" ); }
                keys.Add( $"{Key( "Drop", "G" )} drop" );
                lines.Add( $"In hand: {latest.Held.DisplayName}   <size=80%><alpha=#AA>{string.Join( "  ", keys )}<alpha=#FF></size>" );
            }
            int pocketCount = latest.Pockets?.Count ?? 0;
            if ( pocketCount > 0 ) {
                List<string> names = new();
                foreach ( ItemData item in latest.Pockets ) { names.Add( item.DisplayName ); }
                string takeOut = latest.Held == null ? $"   <size=80%><alpha=#AA>{Key( "Pocket", "Q" )} take out<alpha=#FF></size>" : "";
                lines.Add( $"Pockets: {string.Join( ", ", names )} ({pocketCount}/{latest.PocketSlots}){takeOut}" );
            }
            if ( latest.Stained ) { lines.Add( $"<color=#{ColorUtility.ToHtmlStringRGB( stainColor )}>Chocolate on your pants</color>" ); }
            if ( note != null ) { lines.Add( $"<i><alpha=#CC>{note}<alpha=#FF></i>" ); }
            root.SetActive( lines.Count > 0 );
            label.text = string.Join( "\n", lines );
        }
    }
}
