using UnityEngine;

// Only values and animation assets cross the scene boundary.
internal sealed class BattleOutcome
{
    public readonly struct Fighter
    {
        public readonly string Name, Health;
        public readonly bool Defeated;
        public readonly FighterArt.Pose Pose;
        public readonly float AnimationAge;
        public readonly Color Tint;
        public readonly float Scale;

        public Fighter(string name, string health, bool defeated, FighterArt art, Color? tint = null, float scale = 1f)
        {
            Name = name;
            Health = health;
            Defeated = defeated;
            Pose = art.CurrentPose;
            AnimationAge = art.AnimationAge;
            Tint = tint ?? Color.white;
            Scale = scale;
        }

    }

    public readonly bool Won;
    public readonly string Difficulty, Wave, Summary;
    public readonly Fighter Player;
    public readonly Fighter[] Enemies;
    private static BattleOutcome pending;

    public BattleOutcome(bool won, string difficulty, string wave, Fighter player, Fighter[] enemies, string summary)
    {
        Won = won;
        Summary = summary;
        Difficulty = difficulty;
        Wave = wave;
        Player = player;
        Enemies = enemies;
    }

    public static void Set(BattleOutcome outcome) => pending = outcome;

    public static BattleOutcome Take()
    {
        var outcome = pending;
        pending = null;
        return outcome;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => pending = null;
}
