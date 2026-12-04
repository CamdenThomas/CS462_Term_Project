using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TroUble.Data;
using TroUble.Events;

/// <summary>
/// Plays an ending when one is reached: a flash and a boom (for the explosion), the world stops, then a card with
/// the ending's title and text and two buttons, Try again and Main menu. Unlocks the ending in the menu's gallery.
/// It builds its own UI when needed, so it only needs the channel and the gallery order wired.
/// </summary>
public class EndingScreen : MonoBehaviour
{
    [SerializeField] EndingChannel endingReached;
    [Tooltip("The gallery's order: an ending's place in this list is its slot in the main menu's gallery.")]
    [SerializeField] List<EndingData> galleryOrder = new List<EndingData>();
    [SerializeField] string menuSceneName = "MainMenu";
    [Tooltip("Ids of endings that start with an explosion.")]
    [SerializeField] List<string> explosive = new List<string> { "gas_leak" };

    public static bool IsShowing { get; private set; }
    /// <summary>The ending that was reached, for tests.</summary>
    public static EndingData Reached { get; private set; }

    Image cover;
    GameObject card;
    bool frozen;

    void OnEnable() { if (endingReached != null) endingReached.Subscribe(OnEnding); }
    void OnDisable() { if (endingReached != null) endingReached.Unsubscribe(OnEnding); }

    void Awake() { IsShowing = false; Reached = null; }

    void OnDestroy()
    {
        // Leaving the scene (Try again, the menu, or R): let go of everything this held.
        if (frozen) GameFreeze.Unfreeze(this);
        AudioListener.pause = false;
        IsShowing = false;
    }

    void OnEnding(EndingData ending)
    {
        if (IsShowing || ending == null) return;
        IsShowing = true;
        Reached = ending;
        int slot = galleryOrder.IndexOf(ending);
        if (slot >= 0) EndingSaves.Unlock(slot);
        StartCoroutine(Play(ending, slot));
    }

    IEnumerator Play(EndingData ending, int slot)
    {
        BuildCanvas();
        GameFreeze.Freeze(this);
        frozen = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (explosive.Contains(ending.Id))
        {
            // Everything else goes quiet under the boom.
            var boom = gameObject.AddComponent<AudioSource>();
            boom.clip = ProceduralSound.Get(ProceduralSound.Kind.Boom);
            boom.spatialBlend = 0f;
            boom.ignoreListenerPause = true;
            boom.volume = 1f;
            boom.Play();
            AudioListener.pause = true;

            Transform cam = Camera.main != null ? Camera.main.transform : null;
            Vector3 home = cam != null ? cam.localPosition : Vector3.zero;
            Color white = Color.white, fire = new Color(1f, 0.5f, 0.15f, 0.75f), black = Color.black;
            float t = 0f;
            while (t < 2.6f)
            {
                t += Time.unscaledDeltaTime;
                // White out, then the fire showing through, then black.
                cover.color = t < 0.12f ? white
                    : t < 0.9f ? Color.Lerp(white, fire, (t - 0.12f) / 0.78f)
                    : Color.Lerp(fire, black, Mathf.SmoothStep(0f, 1f, (t - 0.9f) / 1.7f));
                if (cam != null)
                {
                    float shake = 0.18f * Mathf.Clamp01(1f - t / 1.2f);
                    cam.localPosition = home + Random.insideUnitSphere * shake;
                }
                yield return null;
            }
            if (cam != null) cam.localPosition = home;
        }
        else
        {
            float t = 0f;
            while (t < 1.2f) { t += Time.unscaledDeltaTime; cover.color = new Color(0f, 0f, 0f, t / 1.2f); yield return null; }
        }
        cover.color = Color.black;
        yield return new WaitForSecondsRealtime(0.6f);
        ShowCard(ending, slot);
    }

    void BuildCanvas()
    {
        var canvasGo = new GameObject("EndingCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        cover = NewImage(canvasGo.transform, "Cover", Color.clear);
        Stretch(cover.rectTransform);
        if (EventSystem.current == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }

    void ShowCard(EndingData ending, int slot)
    {
        TMP_FontAsset title = Resources.Load<TMP_FontAsset>("Fonts & Materials/Bangers-Regular SDF");
        TMP_FontAsset body = Resources.Load<TMP_FontAsset>("Fonts & Materials/Poppins-Bold SDF");
        card = new GameObject("Card", typeof(RectTransform));
        card.transform.SetParent(cover.transform.parent, false);
        Stretch((RectTransform)card.transform);

        string number = slot >= 0 ? $"ENDING {slot + 1} OF {EndingSaves.Count}" : "ENDING";
        Label(card.transform, "Number", number, title, 46f, new Color(0.85f, 0.65f, 0.25f), new Vector2(0f, 250f), new Vector2(1400f, 70f));
        Label(card.transform, "Title", ending.Title.ToUpperInvariant(), title, 140f, new Color(1f, 0.96f, 0.86f), new Vector2(0f, 140f), new Vector2(1600f, 170f));
        Label(card.transform, "Text", ending.Description, body, 34f, new Color(0.86f, 0.82f, 0.74f), new Vector2(0f, -30f), new Vector2(1100f, 200f));
        Button(card.transform, "TryAgain", "TRY AGAIN", title, new Vector2(-230f, -250f), () => Load(SceneManager.GetActiveScene().buildIndex, null));
        Button(card.transform, "Menu", "MAIN MENU", title, new Vector2(230f, -250f), () => Load(-1, menuSceneName));
    }

    void Load(int index, string name)
    {
        if (frozen) { GameFreeze.Unfreeze(this); frozen = false; }
        AudioListener.pause = false;
        Time.timeScale = 1f;
        IsShowing = false;
        if (index >= 0) SceneManager.LoadScene(index);
        else SceneManager.LoadScene(name);
    }

    static Image NewImage(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.color = color;
        return img;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
    }

    static TMP_Text Label(Transform parent, string name, string text, TMP_FontAsset font, float size, Color color, Vector2 at, Vector2 box)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = at;
        r.sizeDelta = box;
        var t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    static void Button(Transform parent, string name, string text, TMP_FontAsset font, Vector2 at, UnityEngine.Events.UnityAction onClick)
    {
        var img = NewImage(parent, name, new Color(0.96f, 0.93f, 0.82f));
        var r = img.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = at;
        r.sizeDelta = new Vector2(380f, 96f);
        var b = img.gameObject.AddComponent<UnityEngine.UI.Button>();
        var colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.82f, 0.45f);
        colors.pressedColor = new Color(0.85f, 0.6f, 0.3f);
        b.colors = colors;
        b.onClick.AddListener(onClick);
        var label = Label(img.transform, "Label", text, font, 54f, new Color(0.1f, 0.08f, 0.07f), Vector2.zero, r.sizeDelta);
        label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.sizeDelta = Vector2.zero;
    }
}
