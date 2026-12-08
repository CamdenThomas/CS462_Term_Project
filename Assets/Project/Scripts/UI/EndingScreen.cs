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
/// An ending is the end of that life: the save slot is wiped. Try again starts a new one in the same slot, from
/// Monday; Main menu leaves the slot empty.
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
    [Tooltip("Ids of endings that start with a short circuit: sparks, the lights strobing, then the power dies.")]
    [SerializeField] List<string> electric = new List<string> { "hairdryer" };
    [Tooltip("Ids of endings that start with a fall: the view tips over and drops, then a thud and black.")]
    [SerializeField] List<string> falls = new List<string> { "window_fall" };
    [Tooltip("Ids of endings that start woozy: the room sways and tints, then slowly goes dark.")]
    [SerializeField] List<string> woozy = new List<string> { "bleach" };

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
        SlotSaves.Delete(SlotSaves.Active);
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
        else if (electric.Contains(ending.Id)) yield return Electric();
        else if (falls.Contains(ending.Id)) yield return Fall();
        else if (woozy.Contains(ending.Id)) yield return Woozy();
        else
        {
            float t = 0f;
            while (t < 1.2f) { t += Time.unscaledDeltaTime; cover.color = new Color(0f, 0f, 0f, t / 1.2f); yield return null; }
        }
        cover.color = Color.black;
        yield return new WaitForSecondsRealtime(0.6f);
        ShowCard(ending, slot);
    }

    // A flat sound that keeps playing while everything else is paused under it.
    void PlayOver(ProceduralSound.Kind kind)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = ProceduralSound.Get(kind);
        source.spatialBlend = 0f;
        source.ignoreListenerPause = true;
        source.volume = 1f;
        source.Play();
        AudioListener.pause = true;
    }

    // Sparks: the screen strobes blue-white and black while the arc buzzes, the view jolts, then the power's gone.
    IEnumerator Electric()
    {
        PlayOver(ProceduralSound.Kind.Zap);
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 home = cam != null ? cam.localPosition : Vector3.zero;
        Color spark = new Color(0.75f, 0.85f, 1f, 0.9f), dim = new Color(0f, 0f, 0.05f, 0.85f);
        float t = 0f, next = 0f;
        bool lit = true;
        while (t < 1.5f)
        {
            t += Time.unscaledDeltaTime;
            if (t >= next)
            {
                lit = !lit;
                next = t + Random.Range(0.03f, 0.12f);
                cover.color = lit ? spark : dim;
            }
            if (cam != null) cam.localPosition = home + Random.insideUnitSphere * 0.05f;
            yield return null;
        }
        if (cam != null) cam.localPosition = home;
        cover.color = Color.black;   // the breaker
        yield return new WaitForSecondsRealtime(0.5f);
    }

    // Out the window: the view pitches forward and rolls as it drops, the air rushes, and at the ground: black.
    IEnumerator Fall()
    {
        PlayOver(ProceduralSound.Kind.Thud);   // the thump lands 0.9 s in
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Vector3 homePos = cam != null ? cam.localPosition : Vector3.zero;
        Quaternion homeRot = cam != null ? cam.localRotation : Quaternion.identity;
        const float drop = 0.9f;
        float t = 0f;
        while (t < drop)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / drop);
            float e = u * u;   // speeding up
            if (cam != null)
            {
                cam.localRotation = homeRot * Quaternion.Euler(70f * e, 0f, 25f * e);
                cam.localPosition = homePos + Vector3.down * 3.5f * e;
            }
            cover.color = new Color(0f, 0f, 0f, 0.4f * e);
            yield return null;
        }
        cover.color = Color.black;
        // One hard jolt on impact, behind the black.
        if (cam != null) { cam.localPosition = homePos; cam.localRotation = homeRot; }
        yield return new WaitForSecondsRealtime(1.2f);
    }

    // Something you shouldn't have drunk: the room tilts back and forth, goes a sick green, and slowly fades out.
    IEnumerator Woozy()
    {
        Transform cam = Camera.main != null ? Camera.main.transform : null;
        Quaternion homeRot = cam != null ? cam.localRotation : Quaternion.identity;
        Vector3 homePos = cam != null ? cam.localPosition : Vector3.zero;
        Color sick = new Color(0.45f, 0.6f, 0.2f, 0.35f);
        const float len = 3.2f;
        float t = 0f;
        while (t < len)
        {
            t += Time.unscaledDeltaTime;
            float u = Mathf.Clamp01(t / len);
            if (cam != null)
            {
                float sway = Mathf.Sin(t * 2.2f) * 12f * u;
                cam.localRotation = homeRot * Quaternion.Euler(10f * u, 0f, sway);
                cam.localPosition = homePos + Vector3.down * 0.9f * u * u;   // sinking to the floor
            }
            cover.color = u < 0.5f ? Color.Lerp(Color.clear, sick, u / 0.5f)
                                   : Color.Lerp(sick, Color.black, (u - 0.5f) / 0.5f);
            yield return null;
        }
        if (cam != null) { cam.localPosition = homePos; cam.localRotation = homeRot; }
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

        string number = !string.IsNullOrEmpty(ending.Heading) ? ending.Heading.ToUpperInvariant()
            : slot >= 0 ? $"ENDING {slot + 1} OF {EndingSaves.Count}" : "ENDING";
        Label(card.transform, "Number", number, title, 46f, new Color(0.85f, 0.65f, 0.25f), new Vector2(0f, 250f), new Vector2(1400f, 70f));
        Label(card.transform, "Title", ending.Title.ToUpperInvariant(), title, 140f, new Color(1f, 0.96f, 0.86f), new Vector2(0f, 140f), new Vector2(1600f, 170f));
        Label(card.transform, "Text", ending.Description, body, 34f, new Color(0.86f, 0.82f, 0.74f), new Vector2(0f, -30f), new Vector2(1100f, 200f));
        // Not a game over (the end of the week): play it again rather than try again.
        Button(card.transform, "TryAgain", slot >= 0 ? "TRY AGAIN" : "PLAY AGAIN", title, new Vector2(-230f, -250f), () =>
        {
            SlotSaves.CreateNew(SlotSaves.Active);   // a new life, from Monday
            Load(SceneManager.GetActiveScene().buildIndex, null);
        });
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
