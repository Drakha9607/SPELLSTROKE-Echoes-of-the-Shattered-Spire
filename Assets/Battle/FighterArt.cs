using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
internal sealed class FighterSheets
{
    public Texture2D idle, attack, takeHit, death, walk;
    public Texture2D[] alternateAttacks;
}

internal sealed class FighterArt
{
    private readonly RawImage image;
    private readonly FighterSheets sheets;
    private readonly bool faceLeft;
    private float started;
    private float deathAge;
    private int deathFrame;
    private bool dying;
    public Pose CurrentPose { get; private set; }
    public float AnimationAge => dying ? deathAge : Time.unscaledTime - started;
    public bool DeathComplete => dying && deathAge >= CurrentPose.Duration;

    public readonly struct Pose
    {
        private readonly Texture2D sheet;
        private readonly bool faceLeft, loop;
        public float Duration => sheet ? Mathf.Max(1, sheet.width / sheet.height) / 10f : 0f;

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

    public void Play(string action, bool repeat = false, int variant = 0)
    {
        var sheet = action switch
        {
            "Attack" when variant > 0 && sheets.alternateAttacks != null && sheets.alternateAttacks.Length > 0 =>
                sheets.alternateAttacks[(variant - 1) % sheets.alternateAttacks.Length],
            "Attack" => sheets.attack,
            "TakeHit" => sheets.takeHit,
            "Death" => sheets.death,
            _ => sheets.idle
        };
        if (!sheet) return;
        started = Time.unscaledTime;
        dying = action == "Death";
        deathAge = 0f;
        deathFrame = Time.frameCount;
        CurrentPose = new Pose(sheet, faceLeft, repeat || action == "Idle");
        Draw();
    }

    public void Draw()
    {
        if (dying && Time.frameCount != deathFrame)
        {
            deathAge += Mathf.Min(.1f, Time.unscaledDeltaTime);
            deathFrame = Time.frameCount;
        }
        CurrentPose.Draw(image, AnimationAge);
    }
}


