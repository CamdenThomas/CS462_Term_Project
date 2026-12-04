using TMPro;
using UnityEngine;
using UnityEngine.UI;
using TroUble.Data;
using TroUble.Events;
using TroUble.Input;

namespace TroUble.UI {
    /// <summary>
    /// The crosshair dot, the hold ring around it, and the prompt under it ("Click: Open", "Hold C: Hide in vent").
    /// The key names come from the current bindings, so a player who rebinds Use to E sees "E: Open".
    /// Only listens to channels and the InputReader; it never touches the player.
    /// Sits on the HUD canvas, not on the prompt it hides, so it keeps listening while the prompt is off.
    /// </summary>
    public class InteractionPromptUI : MonoBehaviour {
        [SerializeField] private FocusChannel focusChanged;
        [SerializeField] private FloatChannel interactProgress;
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject promptRoot;
        [SerializeField] private TMP_Text label;

        [Header( "Crosshair" )]
        [SerializeField] private Image dot;
        [SerializeField] private Image ring;
        [SerializeField] private float idleDotSize = 6f;
        [SerializeField] private float focusDotSize = 12f;
        [SerializeField] private Color idleDotColor = new Color( 1f, 0.96f, 0.84f, 0.45f );
        [SerializeField] private Color focusDotColor = new Color( 1f, 0.96f, 0.84f, 1f );

        private FocusInfo current;

        private void Awake() {
            // Round sprites made in code: the repo keeps no PNGs under Assets/Project (they live on Drive).
            dot.sprite = MakeCircle( 64, 0f );
            ring.sprite = MakeCircle( 128, 0.78f );
            ring.type = Image.Type.Filled;
            ring.fillMethod = Image.FillMethod.Radial360;
            ring.fillOrigin = (int)Image.Origin360.Top;
            ring.fillClockwise = true;
        }

        private void OnEnable() {
            focusChanged.Subscribe( OnFocus );
            interactProgress.Subscribe( OnProgress );
            input.BindingsChanged += Redraw;
            OnFocus( new FocusInfo() );
            OnProgress( 0f );
        }

        private void OnDisable() {
            focusChanged.Unsubscribe( OnFocus );
            interactProgress.Unsubscribe( OnProgress );
            input.BindingsChanged -= Redraw;
        }

        private void OnFocus( FocusInfo info ) {
            current = info;
            Redraw();
        }

        private void Redraw() {
            bool on = current.HasFocus;
            promptRoot.SetActive( on );
            float size = on ? focusDotSize : idleDotSize;
            dot.rectTransform.sizeDelta = new Vector2( size, size );
            dot.color = on ? focusDotColor : idleDotColor;
            if ( !on ) { return; }

            string hold = current.HoldTime > 0f ? "Hold " : string.Empty;
            label.text = $"{hold}{KeyFor( current.Input )}: {current.Prompt}";
            if ( !string.IsNullOrEmpty( current.AltPrompt ) ) {
                label.text += $"\n<size=80%>{KeyFor( current.AltInput )}: {current.AltPrompt}</size>";
            }
        }

        private string KeyFor( PromptInput which ) {
            return which == PromptInput.Crouch ? input.CrouchKeyLabel : input.UseKeyLabel;
        }

        private void OnProgress( float progress ) {
            ring.fillAmount = progress;
            ring.enabled = progress > 0f;
        }

        // A soft-edged disc, or a ring when hole > 0 (hole = inner radius as a fraction of the outer one).
        private static Sprite MakeCircle( int size, float hole ) {
            Texture2D tex = new Texture2D( size, size, TextureFormat.RGBA32, false );
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size / 2f;
            float inner = r * hole;
            Color32[] pixels = new Color32[size * size];
            for ( int y = 0; y < size; y++ ) {
                for ( int x = 0; x < size; x++ ) {
                    float d = Vector2.Distance( new Vector2( x + 0.5f, y + 0.5f ), new Vector2( r, r ) );
                    float a = Mathf.Clamp01( r - d );                       // fade the outer edge over a pixel
                    if ( hole > 0f ) { a = Mathf.Min( a, Mathf.Clamp01( d - inner ) ); }
                    pixels[y * size + x] = new Color32( 255, 255, 255, (byte)( a * 255 ) );
                }
            }
            tex.SetPixels32( pixels );
            tex.Apply();
            return Sprite.Create( tex, new Rect( 0, 0, size, size ), new Vector2( 0.5f, 0.5f ), 100f );
        }
    }
}
