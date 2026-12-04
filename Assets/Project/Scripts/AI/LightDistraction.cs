using UnityEngine;
using TroUble.Interaction;

namespace TroUble.AI {
    /// <summary>
    /// A room light that bothers whoever is watching TV in there: flip it while Dad's on the couch and he gets up,
    /// puts it back the way he had it and sits down again. Short and mild. When nobody's watching, flipping it is
    /// just flipping a light. Goes on the switch, next to its LightSwitch.
    /// </summary>
    public class LightDistraction : Distraction {
        [Header( "Light" )]
        [SerializeField] private LightSwitch lightSwitch;

        private bool wanted;

        protected override void OnEnable() {
            base.OnEnable();
            if ( lightSwitch != null ) { lightSwitch.Flipped += OnFlipped; }
        }

        protected override void OnDisable() {
            base.OnDisable();
            if ( lightSwitch != null ) { lightSwitch.Flipped -= OnFlipped; }
        }

        // Only someone settled in front of the TV cares.
        protected override bool Wants( ParentAI parent ) => parent.IsSitting && parent.Watching != null;

        private void OnFlipped( bool on ) {
            if ( Broken || !SomeoneWants() ) { return; }
            wanted = !on;
            Trigger();
        }

        protected override void Update() {
            // Whoever minded has got up and gone (dinner, bed) before getting round to it: never mind.
            if ( Broken && Responder == null && !SomeoneWants() && WaitedOut ) { Forget(); return; }
            base.Update();
        }

        private float brokeAt;
        private bool WaitedOut => Time.time - brokeAt > noticeDelay + 0.5f;

        protected override void OnBreak() { brokeAt = Time.time; }

        protected override void OnFixing() {
            if ( lightSwitch != null ) { lightSwitch.SetOn( wanted ); }
        }

        protected override void OnFixed() { }
    }
}
