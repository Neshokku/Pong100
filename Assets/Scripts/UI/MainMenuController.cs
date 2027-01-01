using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum MenuScreens
{
    Main,
    Settings,
    ControlSelection,
    Audio,
    PowerSelection
}

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string matchSceneName;

    [Header("Screens")]
    [SerializeField] GameObject main;
    [SerializeField] GameObject settings;
    [SerializeField] GameObject controlSelection;
    [SerializeField] GameObject audioScreen;
    [SerializeField] GameObject powerSelection;

    [Header("Components")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] TextMeshProUGUI winAgainstRobotCounter;

    [Header("Sounds")]
    [SerializeField] AudioClip clickSound;
    [SerializeField] AudioClip startSound;

    private void Awake()
    {
        SetScreen(MenuScreens.Main);
        winAgainstRobotCounter.text = GameSettings.instance.winsAgainstRobot.ToString();
    }

    public void StartGame()
    {
        audioSource.PlayOneShot(clickSound);
        audioSource.PlayOneShot(startSound);
        SceneTransitionManager.Instance.ChangeScene(matchSceneName);
    }

    public void StartVsPlayer()
    {
        GameSettings.instance.matchType = MatchType.PlayerVSPlayer;
        StartGame();
    }

    public void StartVsCPU()
    {
        GameSettings.instance.matchType = MatchType.PlayerVSCPU;
        StartGame();
    }

    public void SetScreen(MenuScreens screen)
    {
        audioSource.PlayOneShot(clickSound);
        main.SetActive(screen == MenuScreens.Main);
        settings.SetActive(screen == MenuScreens.Settings);
        controlSelection.SetActive(screen == MenuScreens.ControlSelection);
        audioScreen.SetActive(screen == MenuScreens.Audio);
        powerSelection.SetActive(screen == MenuScreens.PowerSelection);
    }

    public void SetScreen(int screen)
    {
        SetScreen((MenuScreens)(screen));
    }
}
