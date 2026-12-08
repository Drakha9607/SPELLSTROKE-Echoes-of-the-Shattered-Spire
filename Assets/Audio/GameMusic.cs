using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameMusic : MonoBehaviour
{
    private static GameMusic instance;
    private readonly AudioSource[] tracks = new AudioSource[3];
    private readonly float[] levels = new float[3];
    private int activeTrack = -1;
    private bool casting;
    private float focusGain = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        if (instance != null) return;
        var player = new GameObject("Game Music");
        DontDestroyOnLoad(player);
        instance = player.AddComponent<GameMusic>();
        instance.AddTrack(0, "Impact Lento");
        instance.AddTrack(1, "Darkness is Coming");
        instance.AddTrack(2, "Final Battle of the Dark Wizards");
        SceneManager.sceneLoaded += instance.OnSceneLoaded;
    }

    private void AddTrack(int index, string title)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.volume = 0f;
        source.clip = Resources.Load<AudioClip>("BGM/" + title);
        tracks[index] = source;
    }

    private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Additive || scene.name == GameScenes.Battle) return;
        casting = false;
        SelectTrack(scene.name == GameScenes.MainMenu || scene.name == GameScenes.Preparation ? 0 : -1);
    }

    internal static void BeginWave(bool finalWave) => instance?.SelectTrack(finalWave ? 2 : 1);

    internal static void SetCasting(bool value)
    {
        if (instance != null) instance.casting = value;
    }

    private void SelectTrack(int index)
    {
        activeTrack = index;
        if (index >= 0 && !tracks[index].isPlaying) tracks[index].Play();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        const float castGain = .35f;
        focusGain = Mathf.MoveTowards(focusGain, casting ? castGain : 1f,
            dt * (1f - castGain) / (casting ? .25f : .8f));
        for (int i = 0; i < tracks.Length; i++)
        {
            var source = tracks[i];
            levels[i] = Mathf.MoveTowards(levels[i], i == activeTrack ? 1f : 0f, dt / 1.5f);
            source.volume = .45f * levels[i] * focusGain;
            if (i != activeTrack && levels[i] == 0f && source.isPlaying) source.Stop();
        }
    }
}
