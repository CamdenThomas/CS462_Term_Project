using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// One card in the ending gallery. Found: the picture and the ending's name. Not found yet: a dark card called "???".
/// Clicking a "???" card shows its hint where the picture would be, until the gallery is closed (Setup hides it
/// again), so every visit you have to ask again. A slot with no ending behind it yet says Coming soon.
/// </summary>
public class EndingCard : MonoBehaviour
{
    public GameObject lockedView;
    public Image thumb;
    public TMP_Text nameLabel;
    [Tooltip("Optional: the hint's text, over the picture. Left empty, one is made from the name label.")]
    public TMP_Text hintLabel;

    public const string Unknown = "???";

    string hint;
    bool unlocked;
    bool revealed;

    /// <summary>For tests: the hint is showing.</summary>
    public bool HintShowing => hintLabel != null && hintLabel.gameObject.activeSelf;

    void Awake()
    {
        if (!TryGetComponent(out Button button)) button = gameObject.AddComponent<Button>();
        button.onClick.AddListener(Click);
        MakeHintLabel();
    }

    public void Setup(string endingName, string hint, Sprite sprite, bool unlocked)
    {
        MakeHintLabel();
        this.hint = hint;
        this.unlocked = unlocked;
        revealed = false;
        if (lockedView != null) lockedView.SetActive(false);
        if (sprite != null) thumb.sprite = sprite;
        thumb.gameObject.SetActive(true);
        thumb.color = unlocked ? Color.white : Color.black;
        nameLabel.text = unlocked ? endingName : Unknown;
        Show();
    }

    /// <summary>Clicked: a locked card shows its hint (or hides it again).</summary>
    public void Click()
    {
        if (unlocked) return;
        revealed = !revealed;
        Show();
    }

    /// <summary>Hide the hint (the gallery closed).</summary>
    public void Conceal()
    {
        revealed = false;
        Show();
    }

    void Show()
    {
        if (hintLabel == null) return;
        hintLabel.text = hint;
        hintLabel.gameObject.SetActive(!unlocked && revealed && !string.IsNullOrEmpty(hint));
    }

    // The hint sits over the picture, in the name's font, wrapped and centred.
    void MakeHintLabel()
    {
        if (hintLabel != null || nameLabel == null || thumb == null) return;
        hintLabel = Instantiate(nameLabel, thumb.transform);
        hintLabel.name = "Hint";
        RectTransform r = hintLabel.rectTransform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.offsetMin = new Vector2(20f, 15f);
        r.offsetMax = new Vector2(-20f, -15f);
        hintLabel.margin = Vector4.zero;
        hintLabel.fontStyle = FontStyles.Normal;
        hintLabel.alignment = TextAlignmentOptions.Center;
        hintLabel.textWrappingMode = TextWrappingModes.Normal;
        hintLabel.enableAutoSizing = true;
        hintLabel.fontSizeMin = 16f;
        hintLabel.fontSizeMax = 30f;
        hintLabel.color = new Color(0.86f, 0.82f, 0.74f);
        hintLabel.raycastTarget = false;
        hintLabel.gameObject.SetActive(false);
    }
}
