using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
internal sealed class FighterSheets
{
    public Texture2D idle, attack, takeHit, death;
}

internal sealed class FighterArt
{
    private readonly RawImage image;
    private readonly FighterSheets sheets;
    private readonly bool faceLeft;
    private float started;
    public Pose CurrentPose { get; private set; }
    public float AnimationAge => Time.unscaledTime - started;

    public readonly struct Pose
    {
        private readonly Texture2D sheet;
        private readonly bool faceLeft, loop;

        public Pose(Texture2D sheet, bool faceLeft, bool loop)
        {
            this.sheet = sheet;
            this.faceLeft = faceLeft;
            this.loop = loop;
        }

        public void Draw(RawImage image, float age)
        {
            if (!sheet) return;
            if (image.texture != sheet) image.texture = sheet;
            int count = Mathf.Max(1, sheet.width / sheet.height);
            int tick = Mathf.FloorToInt(age * 10);
            int frame = loop ? tick % count : Mathf.Min(tick, count - 1);
            float width = 1f / count;
            image.uvRect = new Rect((frame + (faceLeft ? 1 : 0)) * width, 0, faceLeft ? -width : width, 1);
        }
    }

    public FighterArt(RawImage image, FighterSheets sheets, bool faceLeft)
    {
        this.image = image;
        this.sheets = sheets;
        this.faceLeft = faceLeft;
    }

    public void Play(string action, bool repeat = false)
    {
        var sheet = action switch
        {
            "Attack" => sheets.attack,
            "TakeHit" => sheets.takeHit,
            "Death" => sheets.death,
            _ => sheets.idle
        };
        if (!sheet) return;
        started = Time.unscaledTime;
        CurrentPose = new Pose(sheet, faceLeft, repeat || action == "Idle");
        Draw();
    }

    public void Draw() => CurrentPose.Draw(image, AnimationAge);
}


