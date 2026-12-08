using UnityEngine;

/// <summary>
/// The ending gallery: one card per slot. Found endings show their picture and name; the rest are "???" and show
/// their hint when clicked. A slot with no ending behind it yet (no name) says Coming soon. Hints never stay up:
/// closing the gallery hides them.
/// </summary>
public class GalleryPanel : MonoBehaviour
{
    [System.Serializable]
    public class EndingInfo
    {
        [Tooltip("Empty = no ending in this slot yet (Coming soon).")]
        public string endingName;
        public Sprite sprite;
        public string hint;
    }

    public const string ComingSoon = "Coming soon";

    public EndingCard[] cards;
    public EndingInfo[] endings;

    void OnEnable() { Refresh(); }

    void OnDisable()
    {
        foreach (EndingCard card in cards) if (card != null) card.Conceal();
    }

    public void Refresh()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            EndingInfo info = i < endings.Length ? endings[i] : null;
            bool real = info != null && !string.IsNullOrEmpty(info.endingName);
            string hint = !real ? ComingSoon : string.IsNullOrEmpty(info.hint) ? "" : info.hint;
            cards[i].Setup(real ? info.endingName : EndingCard.Unknown, hint, real ? info.sprite : null, real && EndingSaves.IsUnlocked(i));
        }
    }
}
