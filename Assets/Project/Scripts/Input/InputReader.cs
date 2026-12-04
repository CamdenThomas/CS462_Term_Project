using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TroUble.Input {
    /// <summary>
    /// The only class that touches the Input System. Everyone else listens to its C# events.
    /// Also owns key rebinding: the Settings Controls tab asks it to rebind, and it saves the result.
    /// </summary>
    [CreateAssetMenu( menuName = "TroUble/Input Reader" )]
    public class InputReader : ScriptableObject, InputSystem_Actions.IPlayerActions {
        private const string BindingsKey = "TroUble.Bindings";
        private const string KeyboardMouse = "Keyboard&Mouse";

        private InputSystem_Actions inputActions;
        private InputActionRebindingExtensions.RebindingOperation rebinding;

        /// <summary>True while waiting for the player to press a key for a rebind.</summary>
        public static bool IsRebinding { get; private set; }

        /// <summary>The frame a rebind finished. Escape cancels a rebind, so menus skip Escape on this frame.</summary>
        public static int RebindEndedFrame { get; private set; } = -1;

        public event Action<Vector2> Move;
        public event Action<Vector2> Look;
        public event Action<bool> SprintChanged;
        public event Action<bool> CrouchChanged;
        public event Action InteractStarted;
        public event Action InteractCanceled;
        public event Action RestartPressed;
        public event Action EatStarted;
        public event Action EatCanceled;
        public event Action PocketPressed;
        public event Action DropPressed;

        /// <summary>Raised after any rebind or reset, so prompts and keycaps can redraw their key names.</summary>
        public event Action BindingsChanged;

        private void OnEnable() {
            Setup();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
#endif
        }

        private void OnDisable() {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
#endif
            if ( inputActions == null ) { return; }
            inputActions.Player.RemoveCallbacks( this );
            DisableAll();
        }

        private void Setup() {
            if ( inputActions != null && Application.isPlaying ) { inputActions.Dispose(); }
            inputActions = new InputSystem_Actions();
            LoadBindings();
            inputActions.Player.AddCallbacks( this );
            EnableGameplay();
        }

#if UNITY_EDITOR
        // Domain reload is off, so this asset's OnEnable doesn't run again when Play starts, and the
        // Input System disables and destroys every action when Play ends. Rebuild them on every Play.
        private void OnPlayModeChanged( UnityEditor.PlayModeStateChange state ) {
            if ( state == UnityEditor.PlayModeStateChange.EnteredPlayMode ) { Setup(); }
        }
#endif

        public void OnMove( InputAction.CallbackContext context ) { Move?.Invoke( context.ReadValue<Vector2>() ); }
        public void OnLook( InputAction.CallbackContext context ) { Look?.Invoke( context.ReadValue<Vector2>() ); }

        // Buttons report started (pressed), performed, then canceled (released). Only started and canceled matter.
        public void OnSprint( InputAction.CallbackContext context ) {
            if ( context.started ) { SprintChanged?.Invoke( true ); }
            else if ( context.canceled ) { SprintChanged?.Invoke( false ); }
        }

        public void OnCrouch( InputAction.CallbackContext context ) {
            if ( context.started ) { CrouchChanged?.Invoke( true ); }
            else if ( context.canceled ) { CrouchChanged?.Invoke( false ); }
        }

        public void OnInteract( InputAction.CallbackContext context ) {
            if ( context.started ) { InteractStarted?.Invoke(); }
            else if ( context.canceled ) { InteractCanceled?.Invoke(); }
        }

        public void OnRestart( InputAction.CallbackContext context ) {
            if ( context.started ) { RestartPressed?.Invoke(); }
        }

        // The thing in your hand: hold to eat it, put it in a pocket (or take it back out), drop it.
        public void OnEat( InputAction.CallbackContext context ) {
            if ( context.started ) { EatStarted?.Invoke(); }
            else if ( context.canceled ) { EatCanceled?.Invoke(); }
        }

        public void OnPocket( InputAction.CallbackContext context ) {
            if ( context.started ) { PocketPressed?.Invoke(); }
        }

        public void OnDrop( InputAction.CallbackContext context ) {
            if ( context.started ) { DropPressed?.Invoke(); }
        }

        // In the input asset but not used by the game. The interface still requires them.
        public void OnAttack( InputAction.CallbackContext context ) { }
        public void OnJump( InputAction.CallbackContext context ) { }
        public void OnPrevious( InputAction.CallbackContext context ) { }
        public void OnNext( InputAction.CallbackContext context ) { }

        public void EnableGameplay() { inputActions.UI.Disable(); inputActions.Player.Enable(); }
        public void EnableUI() { inputActions.Player.Disable(); inputActions.UI.Enable(); }
        public void DisableAll() { inputActions.Player.Disable(); inputActions.UI.Disable(); }

        // ---- Key names ----

        /// <summary>The key or button that uses things, as players should read it: "Click", "E".</summary>
        public string UseKeyLabel => BindingLabel( "Interact", null );

        /// <summary>The crouch key, as players should read it: "C".</summary>
        public string CrouchKeyLabel => BindingLabel( "Crouch", null );

        /// <summary>
        /// The keyboard-and-mouse key for an action, or for one part of a composite ("up" of Move).
        /// </summary>
        public string BindingLabel( string actionName, string part ) {
            InputAction action = inputActions.FindAction( actionName );
            int index = BindingIndex( action, part );
            if ( index < 0 ) { return "?"; }
            return PathLabel( action.bindings[index].effectivePath );
        }

        private static string PathLabel( string path ) {
            if ( string.IsNullOrEmpty( path ) ) { return "None"; }
            switch ( path ) {
                case "<Mouse>/leftButton": return "Click";
                case "<Mouse>/rightButton": return "Right Click";
                case "<Mouse>/middleButton": return "Middle Click";
                case "<Mouse>/forwardButton": return "Mouse 4";
                case "<Mouse>/backButton": return "Mouse 5";
                case "<Keyboard>/leftShift": return "Shift";
                case "<Keyboard>/rightShift": return "R Shift";
                case "<Keyboard>/leftCtrl": return "Ctrl";
                case "<Keyboard>/rightCtrl": return "R Ctrl";
                case "<Keyboard>/leftAlt": return "Alt";
                case "<Keyboard>/leftMeta": return "Cmd";
            }
            return InputControlPath.ToHumanReadableString( path, InputControlPath.HumanReadableStringOptions.OmitDevice );
        }

        // The first keyboard-and-mouse binding of the action, or of the named composite part.
        private static int BindingIndex( InputAction action, string part ) {
            if ( action == null ) { return -1; }
            bool wantPart = !string.IsNullOrEmpty( part );
            for ( int i = 0; i < action.bindings.Count; i++ ) {
                InputBinding b = action.bindings[i];
                if ( b.isComposite ) { continue; }
                if ( b.groups == null || !b.groups.Contains( KeyboardMouse ) ) { continue; }
                if ( wantPart != b.isPartOfComposite ) { continue; }
                if ( wantPart && !string.Equals( b.name, part, StringComparison.OrdinalIgnoreCase ) ) { continue; }
                return i;
            }
            return -1;
        }

        // ---- Rebinding ----

        /// <summary>
        /// Wait for the player to press a key or mouse button and bind it to the action (or composite part).
        /// Escape cancels. A key already used by another action swaps with it, so nothing is ever left unbound.
        /// onDone runs either way.
        /// </summary>
        public void StartRebind( string actionName, string part, Action onDone ) {
            CancelRebind();
            InputAction action = inputActions.FindAction( actionName );
            int index = BindingIndex( action, part );
            if ( index < 0 ) { onDone?.Invoke(); return; }

            string oldPath = action.bindings[index].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();   // the Input System only rebinds disabled actions
            IsRebinding = true;

            rebinding = action.PerformInteractiveRebinding( index )
                .WithControlsHavingToMatchPath( "<Keyboard>" )
                .WithControlsHavingToMatchPath( "<Mouse>" )
                .WithExpectedControlType( "Button" )
                .WithControlsExcluding( "<Keyboard>/anyKey" )
                .WithControlsExcluding( "<Mouse>/press" )
                .WithCancelingThrough( "<Keyboard>/escape" )
                .OnMatchWaitForAnother( 0.1f )
                .OnComplete( op => {
                    SwapConflict( action, index, oldPath );
                    FinishRebind( action, wasEnabled, onDone );
                } )
                .OnCancel( op => FinishRebind( action, wasEnabled, onDone ) );
            rebinding.Start();
        }

        public void CancelRebind() {
            if ( rebinding != null ) { rebinding.Cancel(); }
        }

        private void FinishRebind( InputAction action, bool wasEnabled, Action onDone ) {
            rebinding?.Dispose();
            rebinding = null;
            IsRebinding = false;
            RebindEndedFrame = Time.frameCount;
            if ( wasEnabled ) { action.Enable(); }
            SaveBindings();
            BindingsChanged?.Invoke();
            onDone?.Invoke();
        }

        // If another Player binding already used the new key, give it this binding's old key.
        private void SwapConflict( InputAction changed, int changedIndex, string oldPath ) {
            string newPath = changed.bindings[changedIndex].effectivePath;
            if ( newPath == oldPath ) { return; }
            foreach ( InputAction other in inputActions.Player.Get().actions ) {
                if ( other.name == "Attack" ) { continue; }     // unused template action
                for ( int i = 0; i < other.bindings.Count; i++ ) {
                    if ( other == changed && i == changedIndex ) { continue; }
                    InputBinding b = other.bindings[i];
                    if ( b.isComposite || b.groups == null || !b.groups.Contains( KeyboardMouse ) ) { continue; }
                    if ( b.effectivePath != newPath ) { continue; }
                    other.ApplyBindingOverride( i, oldPath );
                }
            }
        }

        /// <summary>Put every key back to the defaults from the input asset.</summary>
        public void ResetBindings() {
            CancelRebind();
            inputActions.RemoveAllBindingOverrides();
            SaveBindings();
            BindingsChanged?.Invoke();
        }

        private void SaveBindings() {
            PlayerPrefs.SetString( BindingsKey, inputActions.SaveBindingOverridesAsJson() );
            PlayerPrefs.Save();
        }

        private void LoadBindings() {
            string json = PlayerPrefs.GetString( BindingsKey, string.Empty );
            if ( !string.IsNullOrEmpty( json ) ) { inputActions.LoadBindingOverridesFromJson( json ); }
        }
    }
}
