using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject home, settings;
    [SerializeField] private Button play, settingsKey, exit, back, decrease, increase;
    [SerializeField] private Text volumeLabel;
    [SerializeField] private Button tutorialKey;
    [SerializeField] private Text[] echoes;
    private const string VolumeKey = "settings.masterVolume";

    private void Awake()
    {
        GameSfx.BindMenuClick(play, () => SceneManager.LoadScene(GameScenes.Preparation));
        GameSfx.BindMenuClick(settingsKey, () => Show(settings, back));
        GameSfx.BindMenuClick(exit, ExitGame);
        GameSfx.BindMenuClick(tutorialKey, () => { RunSetup.BeginTutorial(); SceneManager.LoadScene(GameScenes.Battle); });
        GameSfx.BindMenuClick(back, () => Show(home, settingsKey));
        GameSfx.BindMenuClick(decrease, () => SetVolume(Mathf.RoundToInt(AudioListener.volume * 100) - 10, true));
        GameSfx.BindMenuClick(increase, () => SetVolume(Mathf.RoundToInt(AudioListener.volume * 100) + 10, true));
        SetVolume(PlayerPrefs.GetInt(VolumeKey, 100), false);
    }

    private void Start()
    {
        Show(home, null);
        for (int i = 0; i < echoes.Length; i++)
            StartCoroutine(TypingBackdrop.Animate(echoes[i], i * .43f));
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        var events = EventSystem.current;
        if (events != null && !events.currentSelectedGameObject && home.activeSelf &&
            (keyboard?.tabKey.wasPressedThisFrame == true || keyboard?.downArrowKey.wasPressedThisFrame == true ||
             keyboard?.upArrowKey.wasPressedThisFrame == true || Gamepad.current?.dpad.up.wasPressedThisFrame == true ||
             Gamepad.current?.dpad.down.wasPressedThisFrame == true))
            events.SetSelectedGameObject(play.gameObject);
        if (keyboard?.escapeKey.wasPressedThisFrame != true) return;
        if (settings.activeSelf) Show(home, settingsKey);
    }

    private void Show(GameObject page, Button focus)
    {
        home.SetActive(page == home);
        settings.SetActive(page == settings);
        EventSystem.current?.SetSelectedGameObject(focus ? focus.gameObject : null);
    }

    private void SetVolume(int value, bool save)
    {
        value = Mathf.Clamp(value, 0, 100);
        AudioListener.volume = value / 100f;
        volumeLabel.text = $"{value}%";
        if (save)
        {
            PlayerPrefs.SetInt(VolumeKey, value);
            PlayerPrefs.Save();
        }
    }

    private static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

