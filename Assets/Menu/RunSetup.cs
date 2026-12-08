public enum PlayerClass { Pyromancer, Ironclad, Zephyr }
public enum WpmCategory { Rookie, Intermediate, Pro }
public enum RunDifficulty { Normal, Hard, Nightmare }

public sealed class RunSetup
{
    public static RunSetup Current { get; private set; }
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
    }

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => Current = null;
}
