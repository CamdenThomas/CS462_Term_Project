using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// One save slot: where the week is up to, saved at the start of every morning (the DayDirector's checkpoint).
/// Continuing a slot starts that morning again with everything that happened before it: the story so far, the
/// meters, the traits. A new slot (day 0, nothing else) is a fresh week. An ending wipes the slot (a new life).
/// </summary>
[Serializable]
public class SlotData
{
    public string stageName = "CHILDHOOD";
    public int week = 1;
    public int suspicion = 0;
    public float playSeconds = 0f;
    public string savedAt = "";

    [Header("Progress (the morning it resumes on)")]
    public int day = 0;
    public string dayName = "";
    public float hunger = -1f;
    public float energy = -1f;
    public float fun = -1f;
    public float suspicionMeter = 0f;
    public List<int> traits = new List<int>();
    public List<string> flags = new List<string>();
    public List<string> shownBeats = new List<string>();
    public List<string> usedFlavor = new List<string>();
    [Tooltip("Getting caught late meant one more chore on this morning's list.")]
    public bool choreToday = false;
    [Tooltip("What happened yesterday (JSON of DayDirector.DayLog), for the school card and the morning's meters.")]
    public string yesterday = "";

    /// <summary>Anything to resume, or a fresh week.</summary>
    public bool HasProgress => day > 0 || flags.Count > 0 || !string.IsNullOrEmpty(yesterday);
}

public static class SlotSaves
{
    public const int SlotCount = 3;
    const string ActiveKey = "ActiveSlot";

    static string Key(int slot) { return "UISlot_" + slot; }

    /// <summary>The slot being played (picked in the main menu).</summary>
    public static int Active
    {
        get { return PlayerPrefs.GetInt(ActiveKey, 0); }
        set { PlayerPrefs.SetInt(ActiveKey, value); PlayerPrefs.Save(); }
    }

    public static bool Exists(int slot) { return PlayerPrefs.HasKey(Key(slot)); }

    public static SlotData Load(int slot)
    {
        if (!Exists(slot)) return null;
        return JsonUtility.FromJson<SlotData>(PlayerPrefs.GetString(Key(slot)));
    }

    public static void Save(int slot, SlotData data)
    {
        data.savedAt = DateTime.Now.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);
        PlayerPrefs.SetString(Key(slot), JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    public static void CreateNew(int slot) { Save(slot, new SlotData()); }

    public static void Delete(int slot)
    {
        PlayerPrefs.DeleteKey(Key(slot));
        PlayerPrefs.Save();
    }

    public static void DeleteAll()
    {
        for (int i = 0; i < SlotCount; i++) Delete(i);
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/Clear Save Slots")]
    static void ClearFromMenu()
    {
        DeleteAll();
        Debug.Log("Save slots cleared.");
    }
#endif
}
