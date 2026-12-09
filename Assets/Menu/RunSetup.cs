public enum PlayerClass { Pyromancer, Ironclad, Zephyr }
public enum WpmCategory { Rookie, Intermediate, Pro }
public enum RunDifficulty { Normal, Hard, Nightmare }

public sealed class RunSetup
{
    public static RunSetup Current { get; private set; }
    private static bool tutorialRequested;
    internal bool IsTutorial { get; private set; }
    internal static void BeginTutorial() => tutorialRequested = true;
    internal static RunSetup TakeForBattle()
    {
        if (!tutorialRequested) return Current;
        tutorialRequested = false;
        return new RunSetup(PlayerClass.Pyromancer, WpmCategory.Rookie, RunDifficulty.Normal) { IsTutorial = true };
    }
    public PlayerClass Class { get; }
    public WpmCategory Wpm { get; }
    public RunDifficulty Difficulty { get; }
    public int StartingHp => Class == PlayerClass.Pyromancer ? 180 : Class == PlayerClass.Ironclad ? 250 : 200;
    public int MinimumWpm => Wpm == WpmCategory.Rookie ? 20 : Wpm == WpmCategory.Intermediate ? 30 : 50;
    public int RegularWaves => 5 + (int)Difficulty;
    public int TotalWaves => RegularWaves + 1;

    private RunSetup(PlayerClass hero, WpmCategory wpm, RunDifficulty difficulty)
    {
        Class = hero;
        Wpm = wpm;
        Difficulty = difficulty;
    }

    internal static void Begin(PlayerClass hero, WpmCategory wpm, RunDifficulty difficulty)
    {
        Current = new RunSetup(hero, wpm, difficulty);
        tutorialRequested = false;
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() { Current = null; tutorialRequested = false; }
}
