using System.Collections;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.UI {
    /// <summary>
    /// Hides HUD pieces while the morning card is up, so the day and the alarm float over a clean view of the ceiling.
    /// They fade back in when the card closes and you get up. Ordinary cards are opaque, so they don't need this.
    /// </summary>
    public class HideDuringWakeUp : MonoBehaviour {
        [SerializeField] private CardChannel showCard;
        [SerializeField] private VoidEventChannel cardClosed;
        [Tooltip( "What to hide. Empty = this object." )]
        [SerializeField] private GameObject[] targets;
        [SerializeField] private float fadeBackTime = 0.5f;

        private CanvasGroup[] groups;
        private bool hiding;
        private Coroutine fading;

        private void Awake() {
            GameObject[] list = targets != null && targets.Length > 0 ? targets : new[] { gameObject };
            groups = new CanvasGroup[list.Length];
            for ( int i = 0; i < list.Length; i++ ) {
                if ( list[i] == null ) { continue; }
                // GetComponent returns a fake null in the editor, so no ?? here.
                CanvasGroup g = list[i].GetComponent<CanvasGroup>();
                if ( g == null ) { g = list[i].AddComponent<CanvasGroup>(); }
                groups[i] = g;
            }
        }

        private void OnEnable() {
            showCard.Subscribe( OnShow );
            cardClosed.Subscribe( OnClosed );
            // This scene may have loaded after the morning card went up.
            if ( DayCardUI.WakeUpShowing ) { OnShow( new CardInfo { WakeUp = true } ); }
        }

        private void OnDisable() {
            showCard.Unsubscribe( OnShow );
            cardClosed.Unsubscribe( OnClosed );
            if ( hiding ) { SetAlpha( 1f ); hiding = false; }
        }

        private void OnShow( CardInfo card ) {
            if ( !card.WakeUp ) { return; }
            hiding = true;
            if ( fading != null ) { StopCoroutine( fading ); fading = null; }
            SetAlpha( 0f );
        }

        private void OnClosed() {
            if ( !hiding ) { return; }
            hiding = false;
            if ( fading != null ) { StopCoroutine( fading ); }
            fading = StartCoroutine( FadeBack() );
        }

        private IEnumerator FadeBack() {
            float a = 0f;
            while ( a < 1f ) {
                a = Mathf.MoveTowards( a, 1f, Time.unscaledDeltaTime / fadeBackTime );
                SetAlpha( a );
                yield return null;
            }
            fading = null;
        }

        private void SetAlpha( float a ) {
            foreach ( CanvasGroup g in groups ) {
                if ( g != null ) { g.alpha = a; }
            }
        }
    }
}
