using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// A conversation box across the bottom of the screen: who's talking, what they say, and your possible replies.
    /// The game is frozen while it's up. Pick a reply with its number key, or move the highlight with W/S (or the
    /// arrows) and press Enter or Use. With no replies it's just "Enter or Use to continue". The pick goes out on DialogueChosen.
    /// Only listens to channels and the InputReader, so whoever asks the question never touches UI.
    /// </summary>
    public class DialogueBoxUI : MonoBehaviour {
        [SerializeField] private DialogueChannel showDialogue;
        [SerializeField] private IntChannel dialogueChosen;
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private TMP_Text line;
        [SerializeField] private TMP_Text options;
        [SerializeField] private TMP_Text footer;
        [SerializeField] private Color highlight = new( 1f, 0.86f, 0.55f );
        [SerializeField] private Color dim = new( 0.75f, 0.75f, 0.78f );
        [Tooltip( "Seconds before a key counts, so the click that started the talk doesn't answer it." )]
        [SerializeField] private float minShowTime = 0.5f;
        [SerializeField] private float fadeTime = 0.15f;

        private DialogueInfo current;
        private bool open;
        private int selected;
        private float shownAt;
        private float lastMove;

        /// <summary>For tests: the box is up, and which reply is highlighted.</summary>
        public bool IsOpen => open;
        public int Selected => selected;

        private void OnEnable() {
            showDialogue.Subscribe( Show );
            input.InteractStarted += OnUse;
            input.Move += OnMove;
            if ( !open ) { root.SetActive( false ); group.alpha = 0f; }
        }

        private void OnDisable() {
            showDialogue.Unsubscribe( Show );
            input.InteractStarted -= OnUse;
            input.Move -= OnMove;
        }

        private void OnDestroy() { if ( open ) { GameFreeze.Unfreeze( this ); } }

        private void Show( DialogueInfo info ) {
            current = info;
            selected = 0;
            open = true;
            shownAt = Time.unscaledTime;
            speaker.text = info.Speaker;
            line.text = info.Line;
            footer.text = HasOptions
                ? $"1-{info.Options.Length}, or W/S then Enter or {input.UseKeyLabel}"
                : $"Enter or {input.UseKeyLabel} to continue";
            Redraw();
            GameFreeze.Freeze( this );
            root.SetActive( true );
            StopAllCoroutines();
            StartCoroutine( Fade( 1f ) );
        }

        private bool HasOptions => current.Options != null && current.Options.Length > 0;

        private void Update() {
            if ( !open || Keyboard.current == null || Time.unscaledTime - shownAt < minShowTime ) { return; }
            if ( Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame ) {
                Choose( HasOptions ? selected : 0 );
                return;
            }
            if ( !HasOptions ) { return; }
            for ( int i = 0; i < current.Options.Length && i < 9; i++ ) {
                if ( Keyboard.current[Key.Digit1 + i].wasPressedThisFrame || Keyboard.current[Key.Numpad1 + i].wasPressedThisFrame ) { Choose( i ); return; }
            }
        }

        private void OnMove( Vector2 v ) {
            if ( !open || !HasOptions || Mathf.Abs( v.y ) < 0.5f || Time.unscaledTime - lastMove < 0.15f ) { return; }
            lastMove = Time.unscaledTime;
            int n = current.Options.Length;
            selected = ( selected + ( v.y > 0f ? -1 : 1 ) + n ) % n;
            Redraw();
        }

        private void OnUse() {
            if ( !open || Time.unscaledTime - shownAt < minShowTime ) { return; }
            Choose( HasOptions ? selected : 0 );
        }

        /// <summary>Answer with this reply (also for tests).</summary>
        public void Choose( int index ) {
            if ( !open ) { return; }
            open = false;
            GameFreeze.Unfreeze( this );
            StopAllCoroutines();
            StartCoroutine( Fade( 0f ) );
            dialogueChosen.Raise( index );
        }

        private void Redraw() {
            if ( !HasOptions ) { options.text = string.Empty; return; }
            StringBuilder sb = new();
            for ( int i = 0; i < current.Options.Length; i++ ) {
                Color c = i == selected ? highlight : dim;
                string mark = i == selected ? "> " : "   ";
                sb.Append( $"<color=#{ColorUtility.ToHtmlStringRGB( c )}>{mark}{i + 1}.  {current.Options[i]}</color>" );
                if ( i < current.Options.Length - 1 ) { sb.Append( '\n' ); }
            }
            options.text = sb.ToString();
        }

        // Real time: the game is frozen while the box is up.
        private System.Collections.IEnumerator Fade( float target ) {
            while ( !Mathf.Approximately( group.alpha, target ) ) {
                group.alpha = Mathf.MoveTowards( group.alpha, target, Time.unscaledDeltaTime / fadeTime );
                yield return null;
            }
            if ( target <= 0f && !open ) { root.SetActive( false ); }
        }
    }
}
