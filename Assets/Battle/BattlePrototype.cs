using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BattlePrototype : MonoBehaviour
{
    private enum Phase { SelectTarget, ChooseSpell, Invoke, Attack, Defend, Counter, WaveTransition, Finished }

    private static readonly string[] EnemyNames = { "Quake Brute", "Hex Caster", "Dusk Stalker" };

    private readonly struct Move
    {
        public readonly string Name;
        public readonly string Defense;
        public readonly bool CanParry;
        public Move(string name, string defense, bool parry = false)
        {
            Name = name;
            Defense = defense;
            CanParry = parry;
        }
    }
    private static readonly Move[][] Moves = {
        new[] { new Move("Seismic Slam", "JUMP"), new Move("Overhead Crush", "CROUCH", true), new Move("Bone Charge", "DODGE") },
        new[] { new Move("Void Bolt", "GUARD", true), new Move("Cursed Barrage", "GUARD"), new Move("Arcane Sweep", "JUMP") },
        new[] { new Move("Shadow Lunge", "DODGE"), new Move("Crescent Slash", "CROUCH", true), new Move("Dagger Volley", "GUARD") }
    };
    private sealed class Opponent
    {
        public int Kind;
        public int Health;
        public int MaxHealth;
        public int BurnTurns;
        public int BurnDamage;
        public int LastMove = -1;
        public UnityEngine.Events.UnityAction Select;
        public GameObject Highlight;
        public Button Card;
        public Text HealthLabel;
        public GameObject AreaTarget;
        public FighterArt Art;
    }
    private readonly System.Collections.Generic.List<Opponent> opponents = new();
    [System.Serializable]
    private sealed class EnemySlot
    {
        public Button card;
        public Text name, hp;
        public GameObject areaTarget;
        public RawImage art;
        public GameObject highlight;
    }

    [SerializeField] private EnemySlot[] enemySlots;
    [Tooltip("Animation sheets in class order: Pyromancer, Ironclad, Zephyr.")]
    [SerializeField] private FighterSheets[] heroes;
    [Tooltip("Animation sheets in opponent order: Quake Brute, Hex Caster, Dusk Stalker.")]
    [SerializeField] private FighterSheets[] enemies;
    [SerializeField] private RawImage heroImage;
    [SerializeField] private Text heroName, difficultyLabel;
    [SerializeField] private Button mainMenu;
    [SerializeField] private Color urgentColor = new Color(1f, .58f, .49f);
    private Color timerColor, countdownColor;
    [SerializeField] private Text waveLabel;
    private Opponent selected;
    private int wave, regularWaves, skill, shield;
    private int enemy => selected.Kind;
    private FighterArt enemyArt => selected.Art;
    private float slow;
    private bool piercesArmor;
    private readonly System.Collections.Generic.List<Opponent> castTargets = new();
    private int[] cooldown;
    private int[] lastPhrase;
    [SerializeField] private Text options;
    private BattleSkill[] spellbook;
    private Move Incoming => Moves[enemy][selected.LastMove];
    private int Tier => minimumWpm == 20 ? 0 : minimumWpm == 50 ? 2 : 1;
    private static readonly float[] SpellTime = { 1f, .85f, .72f }, TierTime = { 1.25f, 1f, .8f };
    private static readonly float[] DefendTime = { 2.6f, 2.1f, 1.7f }, ParryTime = { 1.8f, 1.4f, 1.1f };
    private static readonly int[] MaxWpm = { 50, 80, 110 }, PerfectWpm = { 45, 60, 90 };
    private static readonly int[] EnemyHealth = { 130, 100, 115 };
    private static readonly int[] EnemyAttack = { 24, 22, 26 };
    private static readonly int[] Armor = { 5, 0, 2 };
    private static readonly float[] HpScale = { 1f, 1.25f, 1.50f };
    private static readonly float[] AttackScale = { 1f, 1.20f, 1.45f };

    [SerializeField] private Text title, prompt, feedback, typingStats, playerHp;
    [SerializeField] private Image timeBar;
    [SerializeField] private Text countdown;
    private const float TypoPenaltySeconds = 1f;
    private float lastTypoTime, typingStarted;
    private FighterArt playerArt;
    private Keyboard keyboard;
    private Phase phase;
    [SerializeField] private CanvasGroup waveCurtain;
    [SerializeField] private Text transitionTitle;
    private int incomingWave;
    private const float WaveTransitionSeconds = 2.2f;
    private PlayerClass hero;
    private int playerMaxHp, playerHealth, difficulty, minimumWpm;
    private int attempts, mistakes, pendingDamage;
    private float started, duration;
    private string target = "", typed = "";

    private void Awake()
    {
        var run = RunSetup.Current;
        hero = run?.Class ?? PlayerClass.Pyromancer;
        spellbook = BattleSkill.ForClass(hero);
        cooldown = new int[spellbook.Length];
        lastPhrase = new int[spellbook.Length];
        difficulty = (int)(run?.Difficulty ?? RunDifficulty.Normal);
        playerMaxHp = run?.StartingHp ?? 180;
        minimumWpm = run?.MinimumWpm ?? 30;
        regularWaves = run?.RegularWaves ?? 5;

        difficultyLabel.text = $"{run?.Difficulty ?? RunDifficulty.Normal}  ·  {run?.Wpm ?? WpmCategory.Intermediate}";
        heroName.text = hero.ToString();
        playerArt = new FighterArt(heroImage, heroes[(int)hero], false);
        mainMenu.onClick.AddListener(ReturnToMenu);
        timerColor = timeBar.color;
        countdownColor = countdown.color;
        waveCurtain.gameObject.SetActive(false);
        Restart();
    }

    private void Restart()
    {
        System.Array.Clear(cooldown, 0, cooldown.Length);
        System.Array.Fill(lastPhrase, -1);
        wave = 0;
        shield = 0;
        slow = 0;
        playerHealth = playerMaxHp;
        pendingDamage = 0;
        playerArt.Play("Idle");

        SetLine(feedback, "");
        SpawnWave();
        AwaitTarget();
    }

    private void ClearOpponents()
    {
        selected = null;
        foreach (var opponent in opponents)
        {
            opponent.Card.onClick.RemoveListener(opponent.Select);
            opponent.Card.gameObject.SetActive(false);
        }
        opponents.Clear();
        castTargets.Clear();
    }

    private void SpawnWave()
    {
        ClearOpponents();
        wave++;
        waveLabel.text = $"Wave {wave} / {regularWaves}";
        foreach (var slotView in enemySlots) slotView.card.gameObject.SetActive(false);
        int enemyCount = Random.Range(1, enemySlots.Length + 1);
        for (int slot = 0; slot < enemyCount; slot++)
        {
            var opponent = new Opponent { Kind = Random.Range(0, EnemyNames.Length) };
            opponent.MaxHealth = Mathf.RoundToInt(EnemyHealth[opponent.Kind] * HpScale[difficulty]);
            opponent.Health = opponent.MaxHealth;
            var view = enemySlots[slot];
            opponent.Card = view.card;
            opponent.Select = () => SelectOpponent(opponent);
            view.card.onClick.AddListener(opponent.Select);
            view.card.interactable = true;
            view.card.gameObject.SetActive(true);
            view.name.text = EnemyNames[opponent.Kind];
            opponent.HealthLabel = view.hp;
            opponent.AreaTarget = view.areaTarget;
            view.areaTarget.SetActive(false);
            opponent.Highlight = view.highlight;
            view.highlight.SetActive(false);
            opponent.Art = new FighterArt(view.art, enemies[opponent.Kind], true);
            opponent.Art.Play("Idle");
            opponents.Add(opponent);
        }
        SetLine(feedback, "");
        RefreshHealth();
    }

    private void StartWaveTransition()
    {
        incomingWave = wave + 1;
        BeginPhase(Phase.WaveTransition, "", "", WaveTransitionSeconds);
        transitionTitle.text = $"Wave {wave} cleared";
        waveCurtain.alpha = 0f;
        waveCurtain.gameObject.SetActive(true);
    }

    private void UpdateWaveTransition()
    {
        float elapsed = Elapsed;
        if (wave < incomingWave && elapsed >= 1.05f)
        {
            SpawnWave();
            transitionTitle.text = $"Wave {wave} / {regularWaves}";
        }
        float fadeIn = Mathf.Clamp01(elapsed / .3f);
        float fadeOut = Mathf.Clamp01((WaveTransitionSeconds - elapsed) / .4f);
        waveCurtain.alpha = Mathf.Min(fadeIn, fadeOut);
        if (elapsed < WaveTransitionSeconds) return;
        waveCurtain.gameObject.SetActive(false);
        AwaitTarget();
    }

    private void AwaitTarget()
    {
        if (selected != null && selected.Health > 0) selected.Art.Play("Idle");
        selected = null;
        foreach (var opponent in opponents)
            opponent.Highlight.SetActive(false);
        playerArt.Play("Idle");
        BeginPhase(Phase.SelectTarget, "Select an enemy to attack", "", 0);
    }

    private void SelectOpponent(Opponent opponent)
    {
        if (phase != Phase.SelectTarget || opponent.Health == 0) return;
        selected = opponent;
        opponent.Highlight.SetActive(true);
        ChooseSpell();
    }

    private void EndTurn()
    {
        foreach (var opponent in opponents)
        {
            if (opponent.Health > 0 && opponent.BurnTurns > 0)
            {
                opponent.Health = Mathf.Max(0, opponent.Health - opponent.BurnDamage);
                opponent.BurnTurns--;
            }
            if (opponent.Health == 0 && opponent.Card.interactable)
            {
                opponent.Art.Play("Death");
                opponent.Card.interactable = false;
            }
        }
        shield = 0;
        slow = 0;
        RefreshHealth();
        if (playerHealth == 0) Finish(false);
        else if (opponents.Exists(opponent => opponent.Health > 0)) AwaitTarget();
        else if (wave < regularWaves) StartWaveTransition();
        else Finish(true);
    }

    private void ChooseSpell()
    {
        playerArt.Play("Idle");
        enemyArt.Play("Idle");
        BeginPhase(Phase.ChooseSpell, $"Type a skill name · {EnemyNames[enemy]}", "", 0);
        var names = new string[spellbook.Length];
        for (int i = 0; i < names.Length; i++)
        {
            string name = spellbook[i].Name + (spellbook[i].IsArea ? " [Area]" : "");
            names[i] = cooldown[i] > 0 ? $"{name} ({cooldown[i]} turns)" : name;
        }
        SetLine(options, string.Join("    ·    ", names));
    }

    private void BeginPhase(Phase next, string heading, string phrase, float seconds)
    {
        SetLine(options, "");
        if (next != Phase.Invoke && next != Phase.Attack)
        {
            foreach (var opponent in castTargets)
            {
                opponent.Highlight.SetActive(false);
                opponent.AreaTarget.SetActive(false);
            }
            castTargets.Clear();
        }
        phase = next;
        title.text = heading;
        target = phrase;
        typed = "";
        attempts = 0;
        mistakes = 0;
        lastTypoTime = float.NegativeInfinity;
        duration = seconds;
        started = Time.unscaledTime;
        typingStarted = -1f;
        timeBar.gameObject.SetActive(next == Phase.Invoke || next == Phase.Defend);
        countdown.gameObject.SetActive(timeBar.gameObject.activeSelf);
        DrawTyping();
    }

    private void Update()
    {
        if (keyboard != Keyboard.current)
        {
            if (keyboard != null) keyboard.onTextInput -= HandleTextInput;
            keyboard = Keyboard.current;
            if (keyboard != null) keyboard.onTextInput += HandleTextInput;
        }
        if (IsTyping)
        {
            if (keyboard?.backspaceKey.wasPressedThisFrame == true && typed.Length > 0)
            {
                typed = typed.Substring(0, typed.Length - 1);
                GameSfx.PlayTyping();
            }
            if (keyboard?.escapeKey.wasPressedThisFrame == true)
                typed = "";
            DrawTyping();
        }

        playerArt.Draw();
        foreach (var opponent in opponents) opponent.Art.Draw();
        if (phase == Phase.WaveTransition)
        {
            UpdateWaveTransition();
            return;
        }
        if (duration <= 0 || TimeLeft > 0f) return;

        switch (phase)
        {
            case Phase.Invoke:
                UpdateSpellCooldowns();
                StartDefense("The spell fizzled.");
                break;
            case Phase.Attack:
                int totalDamage = 0;
                foreach (var opponent in castTargets)
                {
                    int armor = piercesArmor ? 0 : Armor[opponent.Kind];
                    int dealt = Mathf.Min(opponent.Health, Mathf.Max(1, pendingDamage - armor));
                    opponent.Health -= dealt;
                    totalDamage += dealt;
                    if (opponent.Health == 0)
                    {
                        opponent.Art.Play("Death");
                        opponent.Card.interactable = false;
                    }
                    else opponent.Art.Play("Idle");
                }
                RefreshHealth();
                if (selected.Health == 0) EndTurn();
                else StartDefense($"Hit for {totalDamage} damage.");
                break;
            case Phase.Defend:
                StartCounter("");
                break;
            case Phase.Counter:
                playerHealth = Mathf.Max(0, playerHealth - pendingDamage);
                EndTurn();
                break;
        }
    }

    private bool IsTyping => phase == Phase.ChooseSpell || phase == Phase.Invoke || phase == Phase.Defend;
    private float Elapsed => Time.unscaledTime - started;
    private float TimeLeft => Mathf.Max(0f, duration - Elapsed - (phase == Phase.Invoke ? mistakes * TypoPenaltySeconds : 0f));
    private float Accuracy => attempts == 0 ? 1f : 1f - (float)mistakes / attempts;
    private float Wpm => typed.Length / 5f * 60f / Mathf.Max(Time.unscaledTime - typingStarted, 0.5f);

    private void HandleTextInput(char input)
    {
        if (!IsTyping || (duration > 0 && TimeLeft <= 0f) || char.IsControl(input)) return;
        if (phase != Phase.Invoke && !(char.IsLetter(input) || input == ' ')) return;
        switch (phase)
        {
            case Phase.ChooseSpell: TypeSpellName(input); break;
            case Phase.Defend: TypeDefense(input); break;
            case Phase.Invoke: TypeIncantation(input); break;
        }
    }

    private void TypeSpellName(char input)
    {
        if (typed.Length >= 32) return;
        AppendTypedCharacter(input);
        for (int i = 0; i < spellbook.Length; i++)
        {
            var spell = spellbook[i];
            if (!Matches(typed, spell.Name)) continue;
            if (cooldown[i] > 0)
            {
                SetLine(feedback, $"{spell.Name} is cooling down.");
                typed = "";
                return;
            }
            skill = i;
            StartInvocation(spell);
            return;
        }
    }

    private void StartInvocation(BattleSkill spell)
    {
        foreach (var opponent in opponents)
        {
            if (opponent.Health <= 0 || (!spell.IsArea && opponent != selected)) continue;
            castTargets.Add(opponent);
            if (!spell.IsArea) continue;
            opponent.Highlight.SetActive(true);
            opponent.AreaTarget.SetActive(true);
        }
        int index = DifferentIndex(spell.Phrases.Length, lastPhrase[skill]);
        lastPhrase[skill] = index;
        string phrase = spell.Phrases[index];
        float baseTime = spell.Seconds * SpellTime[difficulty] * TierTime[Tier];
        float secondsAtTargetSpeed = phrase.Length * 12f / minimumWpm;
        float allowance = Mathf.Max(1.5f * baseTime, secondsAtTargetSpeed * (1.3f - .1f * difficulty));
        BeginPhase(Phase.Invoke, spell.Name, phrase, Mathf.Ceil(spell.ReadingSeconds + allowance));
        SetLine(feedback, "");
    }

    private void TypeDefense(char input)
    {
        if (typed.Length >= 8) return;
        AppendTypedCharacter(input);
        if (Matches(typed, Incoming.Defense)) StartCounter(Incoming.Defense);
        else if (Incoming.CanParry && Matches(typed, "PARRY"))
            StartCounter(Elapsed <= ParryTime[difficulty] + slow ? "PARRY" : "");
    }

    private void TypeIncantation(char input)
    {
        if (typed.Length >= target.Length) return;
        if (typingStarted < 0f) typingStarted = Time.unscaledTime;
        attempts++;
        if (char.ToLowerInvariant(input) != char.ToLowerInvariant(target[typed.Length]))
        {
            mistakes++;
            lastTypoTime = Time.unscaledTime;
        }
        AppendTypedCharacter(input);
        if (Matches(typed, target)) ResolveCast();
    }

    private void AppendTypedCharacter(char input)
    {
        typed += input;
        GameSfx.PlayTyping();
    }

    private void ResolveCast()
    {
        UpdateSpellCooldowns();
        float accuracy = Accuracy;
        float wpm = Wpm;
        if (accuracy < .5f || wpm < minimumWpm)
        {
            StartDefense("Spell fizzled: insufficient speed or accuracy.");
            return;
        }

        var spell = spellbook[skill];
        float accuracyScore = Mathf.InverseLerp(.5f, 1, accuracy);
        float speedScore = Mathf.InverseLerp(minimumWpm, MaxWpm[Tier], wpm);
        float quality = Mathf.Lerp(accuracyScore, speedScore, spell.SpeedWeight);
        float damage = Mathf.Lerp(spell.MinDamage, spell.MaxDamage, quality);
        pendingDamage = Mathf.RoundToInt(ApplySpellEffect(spell.Effect, accuracy, wpm, damage));
        SetLine(feedback, $"{wpm:0} WPM  ·  {accuracy:P0} accuracy");
        playerArt.Play("Attack");
        foreach (var opponent in castTargets) opponent.Art.Play("TakeHit");
        BeginPhase(Phase.Attack, spell.Name, "", .8f);
    }

    private float ApplySpellEffect(SpellEffect effect, float accuracy, float wpm, float damage)
    {
        piercesArmor = false;
        float criticalChance = .1f;
        switch (effect)
        {
            case SpellEffect.CinderBurn when accuracy >= .8f:
                selected.BurnTurns = 2;
                selected.BurnDamage = 12;
                break;
            case SpellEffect.SolarSlow when accuracy >= .9f:
                slow = .6f;
                break;
            case SpellEffect.ApocalypseBurn when accuracy >= .9f:
                selected.BurnTurns = 1;
                selected.BurnDamage = 36;
                break;
            case SpellEffect.BulwarkShield:
                shield = accuracy >= .8f ? 40 : 25;
                break;
            case SpellEffect.QuakeSlow when accuracy >= .8f:
                slow = .5f;
                break;
            case SpellEffect.PierceArmor when accuracy >= .9f:
                piercesArmor = true;
                break;
            case SpellEffect.BastionShield:
                shield = 55;
                break;
            case SpellEffect.GaleCritical when wpm >= PerfectWpm[Tier] && accuracy >= .8f:
                criticalChance += .45f;
                break;
            case SpellEffect.ShortenCooldowns:
                for (int i = 0; i < cooldown.Length; i++)
                    if (i != skill) cooldown[i] = Mathf.Max(0, cooldown[i] - 1);
                break;
            case SpellEffect.PhantomDamage when accuracy >= .9f:
                damage *= 1.25f;
                break;
            case SpellEffect.HorizonCritical when accuracy >= .9f && wpm >= PerfectWpm[Tier] + 5:
                criticalChance = 1f;
                break;
        }
        return hero == PlayerClass.Zephyr && Random.value < criticalChance ? damage * 1.5f : damage;
    }

    private static bool Matches(string a, string b) => string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase);

    private static int DifferentIndex(int count, int previous) =>
        previous < 0 ? Random.Range(0, count) : (previous + Random.Range(1, count)) % count;

    private void UpdateSpellCooldowns()
    {
        for (int i = 0; i < cooldown.Length; i++)
            cooldown[i] = i == skill ? spellbook[skill].CooldownTurns : Mathf.Max(0, cooldown[i] - 1);
    }

    private void StartDefense(string message)
    {
        selected.LastMove = DifferentIndex(Moves[enemy].Length, selected.LastMove);
        playerArt.Play("Idle");
        enemyArt.Play("Attack", true);
        SetLine(feedback, message);
        BeginPhase(Phase.Defend, Incoming.Name, "", DefendTime[difficulty] + slow);
        SetLine(options, Incoming.CanParry ? $"Type {Incoming.Defense} or PARRY" : $"Type {Incoming.Defense}");
    }

    private void StartCounter(string defense)
    {
        int attack = Mathf.RoundToInt(EnemyAttack[enemy] * AttackScale[difficulty]);
        pendingDamage = defense == "" ? Mathf.Max(0, attack - shield) : 0;
        if (defense == "GUARD" && shield == 0) pendingDamage = Mathf.RoundToInt(.2f * attack);
        if (defense == "PARRY") selected.Health = Mathf.Max(0, selected.Health - Mathf.RoundToInt(.45f * attack));
        shield = 0;
        slow = 0;
        enemyArt.Play("Attack");
        if (pendingDamage > 0) playerArt.Play("TakeHit");
        SetLine(feedback, defense == "PARRY" ? "Parried! Damage reflected." : $"Damage taken: {pendingDamage}");
        BeginPhase(Phase.Counter, Incoming.Name, "", .8f);
    }

    private void Finish(bool won)
    {
        if (won)
        {
            playerArt.Play("Idle");
        }
        else
        {
            playerArt.Play("Death");
            if (selected != null && selected.Health > 0) enemyArt.Play("Idle");
        }
        BeginPhase(Phase.Finished, "", "", 0);
        var player = new BattleOutcome.Fighter(heroName.text, playerHp.text, !won, playerArt);
        var enemies = opponents.ConvertAll(o => new BattleOutcome.Fighter(
            EnemyNames[o.Kind], o.HealthLabel.text, o.Health == 0, o.Art));
        BattleOutcome.Set(new BattleOutcome(won, difficultyLabel.text, waveLabel.text, player, enemies.ToArray()));
        SceneManager.LoadScene(GameScenes.EndPreview);
    }

    private static void ReturnToMenu() => SceneManager.LoadScene(GameScenes.MainMenu);

    private void RefreshHealth()
    {
        playerHp.text = $"{playerHealth} / {playerMaxHp} HP";
        foreach (var opponent in opponents)
            opponent.HealthLabel.text = $"{opponent.Health} / {opponent.MaxHealth} HP";
    }

    private void DrawTyping()
    {
        var display = new System.Text.StringBuilder();
        for (int i = 0; i < target.Length; i++)
        {
            if (i >= typed.Length) display.Append(target[i]);
            else if (char.ToLowerInvariant(typed[i]) == char.ToLowerInvariant(target[i]))
                display.Append("<color=#b5dcaa>").Append(target[i]).Append("</color>");
            else
                display.Append("<color=#f3a0a0>").Append(typed[i] == ' ' ? '·' : typed[i]).Append("</color>");
        }
        SetLine(prompt, phase == Phase.ChooseSpell || phase == Phase.Defend ? typed + "▏" : display.ToString());
        SetLine(typingStats, phase == Phase.Invoke ? $"{Wpm:0} WPM  ·  {Accuracy:P0} accuracy" : "");
        if (IsTyping && duration > 0)
        {
            float left = TimeLeft;
            bool urgent = left <= Mathf.Min(5f, duration * .25f);
            countdown.text = $"{(phase == Phase.Invoke ? "Cast" : "Defense")} time   {left:0.0} / {duration:0.#} s";
            bool showPenalty = phase == Phase.Invoke && Time.unscaledTime - lastTypoTime < .85f;
            if (showPenalty) countdown.text += $"   Typo −{TypoPenaltySeconds:0.#} s";
            countdown.color = urgent || showPenalty ? urgentColor : countdownColor;
            timeBar.color = urgent ? urgentColor : timerColor;
            timeBar.fillAmount = left / duration;
        }
    }

    // Empty rows collapse so the arena receives the remaining height.
    private static void SetLine(Text label, string value)
    {
        label.text = value;
        bool visible = !string.IsNullOrEmpty(value);
        if (label.gameObject.activeSelf != visible) label.gameObject.SetActive(visible);
    }

    private void OnDestroy()
    {
        if (keyboard != null) keyboard.onTextInput -= HandleTextInput;
    }
}



