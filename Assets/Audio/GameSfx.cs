using UnityEngine;

internal static class GameSfx
{
    private static AudioSource source;
    private static AudioClip menuClick;
    private static AudioClip typing;

    internal static void BindMenuClick(UnityEngine.UI.Button button, System.Action action)
    {
        button.onClick.AddListener(() => { PlayMenuClick(); action(); });
    }

    internal static void PlayMenuClick()
    {
        if (menuClick == null) menuClick = Resources.Load<AudioClip>("SFX/switch_001");
        Play(menuClick, .65f);
    }

    internal static void PlayTyping()
    {
        if (typing == null) typing = Resources.Load<AudioClip>("SFX/freesound_community-mech-keyboard-02-102918");
        Play(typing, .25f);
    }

    private static void Play(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (source == null)
        {
            var player = new GameObject("Game SFX");
            source = player.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            Object.DontDestroyOnLoad(player);
        }

        source.PlayOneShot(clip, volume);
    }
}
