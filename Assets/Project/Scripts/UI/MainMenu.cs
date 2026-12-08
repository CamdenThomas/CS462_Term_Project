using UnityEngine;

/// <summary>
/// The main menu's buttons: Play (the save slots), Settings, the ending gallery, Quit. Each opens its panel and
/// Back comes home.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] GameObject menuPanel;
    [SerializeField] GameObject[] otherPanels;

    public void Open(GameObject panel)
    {
        menuPanel.SetActive(false);
        foreach (var p in otherPanels) p.SetActive(false);
        panel.SetActive(true);
    }

    public void Back()
    {
        foreach (var p in otherPanels) p.SetActive(false);
        menuPanel.SetActive(true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
