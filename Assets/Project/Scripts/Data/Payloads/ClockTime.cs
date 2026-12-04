using UnityEngine;

namespace TroUble.Data {
    /// <summary>
    /// Payload of ClockTicked. Hour keeps counting past 24 until the player sleeps (25.5 is 1:30 AM the same
    /// night), so "how late is it" is one comparison. Use Hour24 and Minute for showing it.
    /// </summary>
    [System.Serializable]
    public struct ClockTime {
        public int Day;
        public string DayName;
        public float Hour;
        public DayPhase Phase;

        public int Hour24 => Mathf.FloorToInt( Mathf.Repeat( Hour, 24f ) );
        public int Minute => Mathf.FloorToInt( Mathf.Repeat( Hour, 1f ) * 60f );

        /// <summary>An hour without AM/PM, for tight spaces like the to-do note: 9:05.</summary>
        public static string FormatShort( float hour ) {
            int total = Mathf.RoundToInt( Mathf.Repeat( hour, 24f ) * 60f ) % ( 24 * 60 );
            int hh = total / 60 % 12 == 0 ? 12 : total / 60 % 12;
            return $"{hh}:{total % 60:00}";
        }

        /// <summary>An hour as players read it: 9:05 PM.</summary>
        public static string Format( float hour ) {
            int total = Mathf.RoundToInt( Mathf.Repeat( hour, 24f ) * 60f ) % ( 24 * 60 );
            int hh = total / 60;
            int mm = total % 60;
            int h12 = hh % 12 == 0 ? 12 : hh % 12;
            return $"{h12}:{mm:00} {( hh < 12 ? "AM" : "PM" )}";
        }
    }
}
