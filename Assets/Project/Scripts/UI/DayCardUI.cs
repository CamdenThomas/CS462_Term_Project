using System.Collections;
using TMPro;
using UnityEngine;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// The full-screen black card between parts of the day ("MONDAY", "SCHOOL", "MONDAY IS OVER", "CAUGHT").
    /// Fades in, freezes the game, waits for the Use key, then fades out and raises CardClosed.
    /// Only listens to channels and the InputReader, so DayDirector never touches UI.
    /// </summary>
    public class DayCardUI : MonoBehaviour {
        [SerializeField] private CardChannel showCard;
        [SerializeField] private VoidEventChannel cardClosed;
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text footer;
        [SerializeField] private float fadeTime = 0.35f;
        [Tooltip( "Seconds before a press counts, so a held or double click doesn't skip the card unread." )]
        [SerializeField] private float minShowTime = 0.8f;
        [Tooltip( "Start the scene already black, so the house never flashes before the first card. "
            + "If no card comes within a second, it fades away on its own." )]
        [SerializeField] private bool startBlack = true;

        private bool open;
        private float shownAt;
        private Coroutine fading;

        private void OnEnable() {
            showCard.Subscribe( Show );
            input.InteractStarted += OnUse;
            group.alpha = startBlack ? 1f : 0f;
            root.SetActive( startBlack );
            if ( startBlack ) {
                title.text = string.Empty;
                body.text = string.Empty;
                footer.text = string.Empty;
                StartCoroutine( ClearIfNoCard() );
            }
        }

        private IEnumerator ClearIfNoCard() {
            yield return new WaitForSecondsRealtime( 1f );
            if ( !open ) { FadeTo( 0f ); }
        }

        private void OnDisable() {
            showCard.Unsubscribe( Show );
            input.InteractStarted -= OnUse;
        }

        private void OnDestroy() {
            if ( open ) { GameFreeze.Unfreeze( this ); }
        }

        private void Show( CardInfo card ) {
            title.text = card.Title;
            body.text = card.Body;
            footer.text = $"{input.UseKeyLabel} to continue";
            open = true;
            shownAt = Time.unscaledTime;
            GameFreeze.Freeze( this );
            root.SetActive( true );
            FadeTo( 1f );
        }

        private void OnUse() {
            if ( !open || Time.unscaledTime - shownAt < minShowTime ) { return; }
            open = false;
            GameFreeze.Unfreeze( this );
            FadeTo( 0f );
            cardClosed.Raise();
        }

        private void FadeTo( float target ) {
            if ( fading != null ) { StopCoroutine( fading ); }
            fading = StartCoroutine( Fade( target ) );
        }

        // Real time: the game is frozen while the card is up.
        private IEnumerator Fade( float target ) {
            while ( !Mathf.Approximately( group.alpha, target ) ) {
                group.alpha = Mathf.MoveTowards( group.alpha, target, Time.unscaledDeltaTime / fadeTime );
                yield return null;
            }
            if ( target <= 0f ) { root.SetActive( false ); }
            fading = null;
        }
    }
}
