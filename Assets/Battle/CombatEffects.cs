using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

internal sealed class CombatEffects
{
    [Serializable] private class Frame { public int x, y, w, h; public float ms; }
    [Serializable] private class Clip { public string name; public Frame[] frames; }
    [Serializable] private class Library { public Clip[] clips; }
    private const string Folder = "CombatFX/";
    private readonly Dictionary<string, Clip> clips = new();
    private readonly Dictionary<string, Texture2D> sheets = new();
    private readonly Dictionary<string, AudioClip> sounds = new();
    private readonly MonoBehaviour owner;
    private readonly AudioSource speaker;

    public CombatEffects(MonoBehaviour owner)
    {
        this.owner = owner;
        speaker = owner.gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        var library = JsonUtility.FromJson<Library>(Resources.Load<TextAsset>(Folder + "Frames").text);
        foreach (var clip in library.clips)
        {
            clips.Add(clip.name, clip);
            sheets.Add(clip.name, Resources.Load<Texture2D>(Folder + clip.name));
        }
        foreach (string name in new[] { "heal", "metal", "cast", "fire_impact", "impact", "wind", "shield_up", "fizzle" })
            sounds.Add(name, Resources.Load<AudioClip>(Folder + name));
    }

    public void Sound(string name, float volume) => speaker.PlayOneShot(sounds[name], volume);

    public void Show(RawImage target, string name, float scale = 1f)
    {
        owner.StartCoroutine(Animate(target, clips[name], sheets[name], scale));
    }

    public IEnumerator FireBolt(RawImage caster, RawImage target, float volume)
    {
        yield return Animate(target, clips["fireball-flight"], sheets["fireball-flight"], .65f, caster);
        Show(target, "fireball-impact");
        Sound("fire_impact", volume);
    }

    private IEnumerator Animate(RawImage target, Clip clip, Texture2D sheet, float scale, RawImage origin = null)
    {
        var overlay = new GameObject(clip.name, typeof(RectTransform), typeof(RawImage));
        var image = overlay.GetComponent<RawImage>();
        image.raycastTarget = false;
        image.texture = sheet;
        var rect = image.rectTransform;
        rect.SetParent(target.rectTransform, false);
        float width = Mathf.Min(target.rectTransform.rect.width, target.rectTransform.rect.height) * scale;
        var first = clip.frames[0];
        rect.sizeDelta = new Vector2(width, width * first.h / first.w);
        float start = Time.unscaledTime;
        float end = start;
        float duration = 0f;
        if (origin)
            foreach (var frame in clip.frames) duration += frame.ms / 1000f;
        foreach (var frame in clip.frames)
        {
            image.uvRect = new Rect((float)frame.x / sheet.width, 1f - (float)(frame.y + frame.h) / sheet.height,
                (float)frame.w / sheet.width, (float)frame.h / sheet.height);
            end += origin ? .28f * frame.ms / (duration * 1000f) : frame.ms / 1000f;
            while (Time.unscaledTime < end)
            {
                if (origin) rect.position = Vector3.Lerp(origin.rectTransform.position, target.rectTransform.position,
                    (Time.unscaledTime - start) / .28f);
                yield return null;
            }
        }
        UnityEngine.Object.Destroy(overlay);
    }
}
