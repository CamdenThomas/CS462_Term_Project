using System.Collections.Generic;
using UnityEngine;

namespace TroUble.Data {
    /// <summary>
    /// The shape of one school day: when things happen and how fast the clock runs. Hours are 24-hour floats
    /// (7.5 = 7:30 AM). Past midnight keeps counting up (26 = 2:00 AM), because the day only ends when you sleep.
    /// Tune the day here without touching code.
    /// </summary>
    [CreateAssetMenu( menuName = "TroUble/Data/Day Plan" )]
    public class DayPlan : ScriptableObject {
        [field: Header( "Morning" )]
        [field: SerializeField] public float WakeHour { get; private set; } = 6.5f;
        [field: Tooltip( "From this hour the front door says \"Go to school\"." )]
        [field: SerializeField] public float SchoolDoorOpensHour { get; private set; } = 7f;
        [field: Tooltip( "When the bus comes (what the morning card tells you)." )]
        [field: SerializeField] public float BusHour { get; private set; } = 7.667f;
        [field: Tooltip( "Still home at this hour and you missed the bus: Mom drives you." )]
        [field: SerializeField] public float MissBusHour { get; private set; } = 7.833f;

        [field: Header( "After school and evening" )]
        [field: SerializeField] public float HomeHour { get; private set; } = 15.5f;
        [field: Tooltip( "Evening starts with dinner." )]
        [field: SerializeField] public float DinnerHour { get; private set; } = 18f;
        [field: Tooltip( "Night starts here: lights out." )]
        [field: SerializeField] public float LightsOutHour { get; private set; } = 21.5f;

        [field: Header( "Sleep" )]
        [field: Tooltip( "Lying in bed from this hour lets you hold to sleep." )]
        [field: SerializeField] public float SleepFromHour { get; private set; } = 20f;
        [field: Tooltip( "Still up at this hour and you pass out where you stand (26 = 2:00 AM)." )]
        [field: SerializeField] public float PassOutHour { get; private set; } = 26f;
        [field: Tooltip( "Less sleep than this and school goes badly." )]
        [field: SerializeField] public float TiredBelowHours { get; private set; } = 7.5f;

        [field: Header( "Meters (0 to 100; Hunger, Energy and Fun are full = good)" )]
        [field: Tooltip( "Hunger drained per in-game hour, school included." )]
        [field: SerializeField] public float HungerPerHour { get; private set; } = 6f;
        [field: SerializeField] public float EnergyPerHour { get; private set; } = 3f;
        [field: Tooltip( "How fast the Boredom bar empties while nothing fun happens." )]
        [field: SerializeField] public float FunPerHour { get; private set; } = 5f;
        [field: SerializeField] public float SuspicionDecayPerHour { get; private set; } = 5f;
        [field: Tooltip( "School lunch, added when you get home." )]
        [field: SerializeField] public float SchoolLunch { get; private set; } = 35f;
        [field: Tooltip( "Fun after a day at school (recess, friends)." )]
        [field: SerializeField] public float AfterSchoolFun { get; private set; } = 60f;
        [field: Tooltip( "Hunger lost overnight." )]
        [field: SerializeField] public float OvernightHunger { get; private set; } = 25f;
        [field: Tooltip( "Energy in the morning for each hour slept (9 hours = 99)." )]
        [field: SerializeField] public float EnergyPerSleepHour { get; private set; } = 11f;
        [field: SerializeField] public float MorningFun { get; private set; } = 70f;
        [field: Tooltip( "Share of yesterday's Suspicion still there in the morning." )]
        [field: SerializeField, Range( 0f, 1f )] public float SuspicionKeptOvernight { get; private set; } = 0.5f;
        [field: Tooltip( "Suspicion the morning after being grounded." )]
        [field: SerializeField] public float SuspicionAfterGrounded { get; private set; } = 40f;

        [field: Header( "Suspicion" )]
        [field: Tooltip( "Per second, while a parent is noticing you (\"?\"), times how sure they are." )]
        [field: SerializeField] public float WatchedSuspicionPerSecond { get; private set; } = 4f;
        [field: SerializeField] public float CaughtSuspicion { get; private set; } = 30f;
        [field: SerializeField] public float MissedBusSuspicion { get; private set; } = 10f;

        [field: Header( "Dinner and the parents" )]
        [field: Tooltip( "Hours after DinnerHour that you can still sit down for dinner." )]
        [field: SerializeField] public float DinnerWindowHours { get; private set; } = 0.5f;
        [field: Tooltip( "How long family dinner lasts from DinnerHour: sitting down skips the clock to the end of it." )]
        [field: SerializeField] public float DinnerLengthHours { get; private set; } = 0.75f;
        [field: SerializeField] public float MissedDinnerSuspicion { get; private set; } = 10f;
        [field: Tooltip( "Mom's room check finds you up, not in bed." )]
        [field: SerializeField] public float RoomCheckOutOfBedSuspicion { get; private set; } = 12f;
        [field: Tooltip( "Mom's room check finds your room empty (or you hiding)." )]
        [field: SerializeField] public float RoomCheckEmptySuspicion { get; private set; } = 25f;

        [field: Header( "Clock speed: real minutes per in-game hour" )]
        [field: SerializeField] public float MorningMinutesPerHour { get; private set; } = 1.6f;
        [field: SerializeField] public float AfternoonMinutesPerHour { get; private set; } = 2f;
        [field: SerializeField] public float EveningMinutesPerHour { get; private set; } = 2f;
        [field: SerializeField] public float NightMinutesPerHour { get; private set; } = 1.5f;

        [field: Header( "Words" )]
        [field: SerializeField] public List<string> DayNames { get; private set; } =
            new() { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday" };
        [field: Tooltip( "One of these is added to the school card at random, never the same one twice in a week. Keep them " +
                         "clear of the story (Wednesday's 'library' lie), and a beat can leave them off (Replaces Flavor)." )]
        [field: SerializeField, TextArea] public List<string> SchoolFlavor { get; private set; } = new() {
            "Someone traded you half a sandwich for a rock. Good deal.",
            "Recess was cut short because of a bee.",
            "The substitute didn't know anyone's name.",
            "You saw a kid throw up on the bus. Not you, at least."
        };

        [field: Tooltip( "One of these goes on the dinner card at random, never the same one twice in a week. A beat that " +
                         "says what's for dinner leaves it off (Replaces Flavor)." )]
        [field: SerializeField, TextArea] public List<string> DinnerFlavor { get; private set; } = new() {
            "Spaghetti. Dad asks how school was. You say \"fine.\"",
            "Meatloaf again. Nobody says anything about the meatloaf.",
            "Tacos! The best night of the week.",
            "Something with broccoli in it. You eat around the broccoli.",
            "Chicken and rice. Mom tells a long story about the neighbor's dog."
        };

        public string DayName( int day ) {
            if ( DayNames.Count == 0 ) { return $"Day {day + 1}"; }
            return DayNames[( ( day % DayNames.Count ) + DayNames.Count ) % DayNames.Count];
        }

        public DayPhase PhaseAt( float hour ) {
            if ( hour < MissBusHour ) { return DayPhase.Morning; }
            if ( hour < HomeHour ) { return DayPhase.School; }
            if ( hour < DinnerHour ) { return DayPhase.AfterSchool; }
            if ( hour < LightsOutHour ) { return DayPhase.Evening; }
            return DayPhase.Night;
        }

        public float MinutesPerHour( DayPhase phase ) {
            return phase switch {
                DayPhase.Morning => MorningMinutesPerHour,
                DayPhase.AfterSchool => AfternoonMinutesPerHour,
                DayPhase.Evening => EveningMinutesPerHour,
                DayPhase.Night => NightMinutesPerHour,
                _ => AfternoonMinutesPerHour
            };
        }

        /// <summary>True from SleepFromHour until morning (hours past midnight count as late, not early).</summary>
        public bool IsSleepTime( float hour ) { return hour >= SleepFromHour || hour < WakeHour; }
    }
}
