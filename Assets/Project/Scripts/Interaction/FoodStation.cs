using UnityEngine;
using TroUble.Data;
using TroUble.Events;

namespace TroUble.Interaction {
    /// <summary>
    /// A meal on the table: breakfast in the morning, dinner in the evening. It is served (its props show and you can
    /// hold Use to eat it) from FromHour until UntilHour, once a day. Eating raises ItemEaten with the meal, and
    /// PlayerStats fills Hunger by the meal's HungerRelief.
    /// </summary>
    public class FoodStation : MonoBehaviour, IInteractable {
        [Tooltip( "The meal: its DisplayName goes on the prompt (\"Eat breakfast\"), its HungerRelief fills you up." )]
        [SerializeField] private ItemData meal;
        [SerializeField] private float fromHour = 6.5f;
        [SerializeField] private float untilHour = 7.833f;
        [SerializeField] private float eatTime = 4f;
        [Tooltip( "The bowl, plate, glass: shown while the meal is served." )]
        [SerializeField] private GameObject[] whileServed;
        [SerializeField] private SfxCue eatSound;

        [Header( "Channels" )]
        [SerializeField] private ClockChannel clockTicked;
        [SerializeField] private ItemChannel itemEaten;

        private int day = int.MinValue;
        private float hour;
        private int eatenOnDay = int.MinValue;
        private int shown = -1;     // -1 unknown, 0 hidden, 1 served

        private bool Served => hour >= fromHour && hour < untilHour && eatenOnDay != day;

        public string Prompt => $"Eat {meal.DisplayName}";
        public float HoldTime => eatTime;

        private void OnEnable() { clockTicked.Subscribe( OnClock ); }
        private void OnDisable() { clockTicked.Unsubscribe( OnClock ); }

        private void OnClock( ClockTime time ) {
            day = time.Day;
            hour = time.Hour;
            Refresh();
        }

        public bool CanInteract( IInteractor who ) { return Served; }

        public void Interact( IInteractor who ) {
            if ( !Served ) { return; }
            eatenOnDay = day;
            if ( eatSound != null ) { eatSound.PlayAt( transform.position ); }
            itemEaten.Raise( meal );
            Refresh();
        }

        private void Refresh() {
            int state = Served ? 1 : 0;
            if ( state == shown ) { return; }
            shown = state;
            foreach ( GameObject go in whileServed ) {
                if ( go != null ) { go.SetActive( state == 1 ); }
            }
        }
    }
}
