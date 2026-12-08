using UnityEngine;

namespace TroUble.Core {
    /// <summary>
    /// Something in the house that changes with the week's story: once a story flag is set, these things show up
    /// and those go away. The sign on your brother's door (Thursday, depending on what you did), the hall picture
    /// that's gone after you ask Dad about it (a nail and a brighter square of wallpaper instead).
    /// It checks whenever DayDirector's story moves on, which is behind a black card, so nothing changes in front of
    /// you. Put it on an object that stays active (not one of its own lists).
    /// </summary>
    public class StoryFlagProp : MonoBehaviour {
        [Tooltip( "Empty = the one in the scene." )]
        [SerializeField] private DayDirector director;
        [Tooltip( "A story flag: a beat's Sets Flag, or an answer's." )]
        [SerializeField] private string flag;
        [Tooltip( "Hidden until the flag is set, shown after." )]
        [SerializeField] private GameObject[] showWhenSet = new GameObject[0];
        [Tooltip( "Shown until the flag is set, hidden after." )]
        [SerializeField] private GameObject[] hideWhenSet = new GameObject[0];

        private void OnEnable() {
            if ( director == null ) { director = FindAnyObjectByType<DayDirector>(); }
            if ( director != null ) { director.StoryChanged += Refresh; }
            Refresh();
        }

        private void OnDisable() {
            if ( director != null ) { director.StoryChanged -= Refresh; }
        }

        private void Refresh() {
            bool set = director != null && director.HasFlag( flag );
            foreach ( GameObject go in showWhenSet ) { if ( go != null && go.activeSelf != set ) { go.SetActive( set ); } }
            foreach ( GameObject go in hideWhenSet ) { if ( go != null && go.activeSelf == set ) { go.SetActive( !set ); } }
        }
    }
}
