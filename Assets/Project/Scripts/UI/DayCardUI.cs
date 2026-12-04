using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// The full-screen black card between parts of the day ("SCHOOL", "MONDAY IS OVER", "CAUGHT").
    /// Fades in, freezes the game, waits for the Use key, then fades out and raises CardClosed.
    /// The morning card (CardInfo.WakeUp) is different: once the player is in bed behind the black, the backdrop
    /// thins to a dim veil, so the day and the alarm text float over the view of the ceiling, and Use gets you up.
    /// Only listens to channels and the InputReader, so DayDirector never touches UI.
    /// </summary>
    public class DayCardUI : MonoBehaviour {
        [SerializeField] private CardChannel showCard;
        [SerializeField] private VoidEventChannel cardClosed;
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup group;
        [Tooltip( "The black behind the text. A wake-up card thins it to wakeBackdropAlpha." )]
        [SerializeField] private Graphic backdrop;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private TMP_Text footer;
        [SerializeField] private float fadeTime = 0.35f;
        [Tooltip( "Seconds before a press counts, so a held or double click doesn't skip the card unread." )]
        [SerializeField] private float minShowTime = 0.8f;
        [Tooltip( "Start the scene already black, so the house never flashes before the first card. "
            + "If no card comes within a second, it fades away on its own." )]
        [SerializeField] private bool startBlack = true;

        [Header( "Waking up" )]
        [Tooltip( "Seconds of black before the eyes open (the director puts you in bed during it)." )]
        [SerializeField] private float wakeBlackTime = 0.6f;
        [Tooltip( "Seconds the eyes take to open." )]
        [SerializeField] private float wakeOpenTime = 1.4f;
        [Tooltip( "How dark the veil over the ceiling stays while the text is up." )]
        [SerializeField, Range( 0f, 1f )] private float wakeBackdropAlpha = 0.2f;

        private bool open;
        private float shownAt;
        private Coroutine fading;
        private Coroutine waking;
        /// <summary>The morning card is up right now (for HUD pieces from a scene that loaded after it was raised).</summary>
        public static bool WakeUpShowing { get; private set; }

        private float backdropAlpha = 1f;   // how dark the backdrop is on an ordinary card (as set up in the scene)

        private void Awake() { if ( backdrop != null ) { backdropAlpha = backdrop.color.a; } }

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
            WakeUpShowing = false;
            if ( open ) { GameFreeze.Unfreeze( this ); }
        }

        private void Show( CardInfo card ) {
            title.text = card.Title;
            body.text = card.Body;
            footer.text = card.WakeUp ? $"{input.UseKeyLabel} to get up" : $"{input.UseKeyLabel} to continue";
            if ( waking != null ) { StopCoroutine( waking ); waking = null; }
            SetBackdrop( backdropAlpha );
            WakeUpShowing = card.WakeUp;
            if ( card.WakeUp ) { waking = StartCoroutine( OpenEyes() ); }
            open = true;
            shownAt = Time.unscaledTime;
            GameFreeze.Freeze( this );
            root.SetActive( true );
            FadeTo( 1f );
        }

        private void OnUse() {
            if ( !open || Time.unscaledTime - shownAt < minShowTime ) { return; }
            open = false;
            WakeUpShowing = false;
            GameFreeze.Unfreeze( this );
            FadeTo( 0f );
            cardClosed.Raise();
        }

        // Black first (being put in bed happens behind it), then the backdrop thins, like eyes opening.
        private IEnumerator OpenEyes() {
            yield return new WaitForSecondsRealtime( wakeBlackTime );
            float a = backdropAlpha;
            float speed = Mathf.Max( 0.01f, backdropAlpha - wakeBackdropAlpha ) / wakeOpenTime;
            while ( a > wakeBackdropAlpha ) {
                a = Mathf.MoveTowards( a, wakeBackdropAlpha, speed * Time.unscaledDeltaTime );
                SetBackdrop( a );
                yield return null;
            }
            waking = null;
        }

        private void SetBackdrop( float alpha ) {
            if ( backdrop == null ) { return; }
            Color c = backdrop.color;
            c.a = alpha;
            backdrop.color = c;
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
