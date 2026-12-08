using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Play: pick a slot. An empty slot starts a new game in it straight away. A slot with a save asks first:
/// Continue (back to the morning it was saved on), Overwrite (a new game over it), or Cancel.
/// </summary>
public class SaveSlotsPanel : MonoBehaviour
{
    public TMP_Text title;
    public SlotCard[] cards;
    [Tooltip("The question for a slot that has a save: Continue, Overwrite, Cancel.")]
    public GameObject overwritePopup;
    [Header("Game")]
    public string gameSceneName = "House";

    int pendingSlot;

    void Awake()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int slot = i;
            cards[i].index = i;
            cards[i].GetComponent<Button>().onClick.AddListener(() => OnSlotClicked(slot));
        }
    }

    void OnEnable()
    {
        if (title != null) title.text = "PLAY";
        if (overwritePopup != null) overwritePopup.SetActive(false);
        Refresh();
    }

    void Refresh()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            SlotData d = SlotSaves.Load(i);
            if (d != null)
            {
                int hours = (int)(d.playSeconds / 3600f);
                int minutes = ((int)(d.playSeconds / 60f)) % 60;
                string when = string.IsNullOrEmpty(d.dayName) ? "Week " + d.week : "Week " + d.week + "  |  " + d.dayName;
                cards[i].SetFilled(d.stageName, when,
                    "Playtime " + hours + "h" + minutes.ToString("00") + "m  |  Saved " + d.savedAt);
            }
            else
            {
                cards[i].SetEmpty();
            }
            cards[i].GetComponent<Button>().interactable = true;
            cards[i].SetHighlight(false);
        }
    }

    void OnSlotClicked(int slot)
    {
        if (!SlotSaves.Exists(slot))
        {
            StartGame(slot, true);
            return;
        }
        pendingSlot = slot;
        if (overwritePopup != null) overwritePopup.SetActive(true);
        else StartGame(slot, false);
    }

    /// <summary>The popup's Continue: carry on from that slot's save.</summary>
    public void ConfirmContinue()
    {
        if (overwritePopup != null) overwritePopup.SetActive(false);
        StartGame(pendingSlot, false);
    }

    /// <summary>The popup's Overwrite: a new game in that slot.</summary>
    public void ConfirmOverwrite()
    {
        if (overwritePopup != null) overwritePopup.SetActive(false);
        StartGame(pendingSlot, true);
    }

    /// <summary>The popup's Cancel.</summary>
    public void CancelPopup()
    {
        if (overwritePopup != null) overwritePopup.SetActive(false);
    }

    void StartGame(int slot, bool isNewGame)
    {
        if (isNewGame) SlotSaves.CreateNew(slot);
        SlotSaves.Active = slot;
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }
}
