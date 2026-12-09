using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BattlePrototype : MonoBehaviour
{
    private enum Phase { SelectTarget, ChooseSpell, Invoke, Attack, Defend, Counter, WaveCleared, WalkToExit, Recovery, RecoveryResult, WaveTransition, BossReveal, Finished }
    [SerializeField] private GameObject recoveryPanel;
    [SerializeField] private GameObject trainingGuide;
    [SerializeField] private Text trainingStep, trainingHint;
    private bool training;
    [SerializeField] private Text recoveryText;
    [SerializeField] private Image recoveryTimer;
    private static readonly string[] RecoveryPhrases = {
        "we rise as one to win the day", "let the light of dawn mend my wounds", "take a breath and let the ashes fall"
    };
    private static readonly int[] RecoveryBase = {22, 35, 55}, RecoveryPerfect = {40, 60, 85}, RecoveryBonus = {0, 7, 15};
    private static readonly float[] RecoveryAccuracy = {.70f, .75f, .82f};
    private int castAttempts, castMistakes, castLetters, perfectCasts, totalDamageDealt;
    private float castSeconds, runStart;

    private const int Malakor = 3, Vespera = 4;
    private static readonly string[] EnemyNames = { "Quake Brute", "Hex Caster", "Dusk Stalker", "Malakor, The Shattered Warden", "Vespera, Weaver of Curses" };
    private bool BossWave => wave == regularWaves + 1;
    private bool enraged, crackedArmor, suppressCurse, secondCommand;
    private int chainDamage;
    private BossAura curse;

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
        new[] { new Move("Shadow Lunge", "DODGE"), new Move("Crescent Slash", "CROUCH", true), new Move("Dagger Volley", "GUARD") },
        new[] { new Move("Tectonic Rupture", "JUMP"), new Move("Aegis Breaker", "CROUCH"), new Move("Shattered Charge", "DODGE"), new Move("Warden's Judgment", "PARRY"), new Move("Cataclysmic Chain", "JUMP") },
        new[] { new Move("Hex Thread Volley", "GUARD"), new Move("Phantom Scythe", "CROUCH"), new Move("Blinking Dread", "DODGE"), new Move("Soul Mirror", "PARRY"), new Move("Loom of Torment", "GUARD") }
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
        public RawImage Image;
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
    [Tooltip("Animation sheets in opponent order: Quake Brute, Hex Caster, Dusk Stalker, Malakor, Vespera.")]
    [SerializeField] private FighterSheets[] enemies;
    [SerializeField] private RawImage heroImage;
    [SerializeField] private WaveExit exitDoor;
    private bool exitKeyHeld;
    [SerializeField, Range(0f, 1f)] private float combatSfxVolume = .42f;
    private CombatEffects effects;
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
    private Move Incoming => secondCommand ? new Move(Moves[enemy][4].Name, enemy == Malakor ? "GUARD" : "DODGE") : Moves[enemy][selected.LastMove];
    private int Tier => minimumWpm == 20 ? 0 : minimumWpm == 50 ? 2 : 1;
    private static readonly float[] SpellTime = { 1f, .85f, .72f }, TierTime = { 1.25f, 1f, .8f };
    private static readonly float[] DefendTime = { 2.6f, 2.1f, 1.7f }, ParryTime = { 1.8f, 1.4f, 1.1f };
    private static readonly int[] MaxWpm = { 50, 80, 110 }, PerfectWpm = { 45, 60, 90 };
    private static readonly int[] EnemyHealth = { 130, 100, 115, 460, 410 };
    private static readonly int[] EnemyAttack = { 24, 22, 26, 34, 32 };
    private static readonly int[] Armor = { 5, 0, 2, 8, 3 };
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
        effects = new CombatEffects(this);
        var run = RunSetup.TakeForBattle();
        training = run?.IsTutorial == true;
        trainingGuide.SetActive(training);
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
        runStart = Time.unscaledTime;
        recoveryPanel.SetActive(false);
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
        GameMusic.BeginWave(BossWave);
        waveLabel.text = training ? "Training battle" : $"Wave {wave} / {regularWaves + 1}";
        foreach (var slotView in enemySlots) slotView.card.gameObject.SetActive(false);
        int enemyCount = BossWave || training ? 1 : Random.Range(1, enemySlots.Length + 1);
        for (int slot = 0; slot < enemyCount; slot++)
        {
            var opponent = new Opponent { Kind = training ? 0 : BossWave ? Random.Range(Malakor, Vespera + 1) : Random.Range(0, Malakor) };
            opponent.MaxHealth = Mathf.RoundToInt(EnemyHealth[opponent.Kind] * HpScale[difficulty]);
            opponent.Health = opponent.MaxHealth;
            var view = enemySlots[slot];
            opponent.Card = view.card;
            opponent.Image = view.art;
            if (BossWave)
            {
                bool stone = opponent.Kind == Malakor;
                view.art.rectTransform.localScale *= stone ? 1.45f : 1.4f;
                view.art.color = stone ? new Color(.68f, .65f, .68f) : new Color(.78f, .50f, .94f);
            }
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
            exitDoor.LockDoor();
            SpawnWave();
            transitionTitle.text = BossWave ? EnemyNames[opponents[0].Kind] : waveLabel.text;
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
                totalDamageDealt += Mathf.Min(opponent.Health, opponent.BurnDamage);
                opponent.Health = Mathf.Max(0, opponent.Health - opponent.BurnDamage);
                opponent.BurnTurns--;
                effects.Show(opponent.Image, "fireball-impact", .55f);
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
        else if (opponents.Exists(opponent => opponent.Health > 0)) AfterThreshold(AwaitTarget);
        else
        {
            playerArt.Play("Idle");
            BeginPhase(Phase.WaveCleared, BossWave ? "Boss defeated" : $"Wave {wave} cleared", "", 0);
            SetLine(feedback, "");
        }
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
        if (phase == Phase.Invoke && attempts > 0)
        {
            castAttempts += attempts;
            castMistakes += mistakes;
            castLetters += typed.Length;
            castSeconds += Mathf.Max(.5f, Time.unscaledTime - typingStarted);
        }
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
        if (training) UpdateTrainingGuide(next);
        if (curse) curse.gameObject.SetActive(next == Phase.Invoke && !suppressCurse);
        GameMusic.SetCasting(next == Phase.ChooseSpell || next == Phase.Invoke);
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
        if (phase == Phase.WaveCleared && opponents.TrueForAll(o => o.Art.DeathComplete))
        {
            BeginPhase(Phase.WalkToExit, "Walk to the door · WASD", "", 0);
            exitDoor.Unlock(heroImage, heroes[(int)hero]);
            exitKeyHeld = keyboard != null && keyboard.fKey.isPressed;
            return;
        }
        if (phase == Phase.WalkToExit)
        {
            bool near = exitDoor.InReach;
            SetLine(options, near ? "Press F to enter" : "");
            bool pressed = keyboard != null && keyboard.fKey.isPressed;
            bool enter = pressed && !exitKeyHeld;
            exitKeyHeld = pressed;
            if (near && enter)
            {
                exitDoor.Enter();
                if (BossWave) Finish(true);
                else if (playerHealth == playerMaxHp) AdvanceAfterDoor();
                else StartRecovery();
            }
            return;
        }
        if (phase == Phase.WaveTransition)
        {
            UpdateWaveTransition();
            return;
        }
        if (duration <= 0 || TimeLeft > 0f) return;

        switch (phase)
        {
            case Phase.Recovery: EndRecovery(false); break;
            case Phase.RecoveryResult:
                recoveryPanel.SetActive(false);
                AdvanceAfterDoor();
                break;
            case Phase.Invoke:
                UpdateSpellCooldowns();
                StartDefense("The spell fizzled.");
                break;
            case Phase.Attack:
                int totalDamage = 0;
                foreach (var opponent in castTargets)
                {
                    int armor = piercesArmor || crackedArmor ? 0 : Armor[opponent.Kind];
                    int dealt = Mathf.Min(opponent.Health, Mathf.Max(1, pendingDamage - armor));
                    opponent.Health -= dealt;
                    totalDamageDealt += dealt;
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
                else AfterThreshold(() => StartDefense($"Hit for {totalDamage} damage."));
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

    private bool IsTyping => phase == Phase.ChooseSpell || phase == Phase.Invoke || phase == Phase.Defend || phase == Phase.Recovery;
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
            case Phase.Recovery:
                if (typed.Length >= target.Length) return;
                if (typingStarted < 0f) typingStarted = Time.unscaledTime;
                attempts++;
                if (char.ToLowerInvariant(input) != target[typed.Length]) mistakes++;
                AppendTypedCharacter(input);
                if (typed.Length == target.Length) EndRecovery(true);
                break;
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
        effects.Show(heroImage, "arcane-cast", .55f);
        effects.Sound("cast", combatSfxVolume * .3f);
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
        if (Matches(typed, Incoming.Defense)) StartCounter(Incoming.Defense == "PARRY" && Elapsed > ParryTime[difficulty] + slow ? "" : Incoming.Defense);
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
        if (accuracy >= .9f && wpm >= PerfectWpm[Tier]) perfectCasts++;
        float accuracyScore = Mathf.InverseLerp(.5f, 1, accuracy);
        float speedScore = Mathf.InverseLerp(minimumWpm, MaxWpm[Tier], wpm);
        float quality = Mathf.Lerp(accuracyScore, speedScore, spell.SpeedWeight);
        float damage = Mathf.Lerp(spell.MinDamage, spell.MaxDamage, quality);
        pendingDamage = Mathf.RoundToInt(ApplySpellEffect(spell.Effect, accuracy, wpm, damage));
        SetLine(feedback, $"{wpm:0} WPM  ·  {accuracy:P0} accuracy");
        playerArt.Play("Attack");
        string visual = hero switch {
            PlayerClass.Pyromancer => "fireball-impact", PlayerClass.Ironclad => "shield-bash", _ => "wind-slash-wave"
        };
        bool fireBolt = hero == PlayerClass.Pyromancer && skill == 0;
        if (!fireBolt) effects.Sound(hero switch {
            PlayerClass.Pyromancer => "fire_impact", PlayerClass.Ironclad => "metal", _ => "wind"
        }, combatSfxVolume);
        foreach (var opponent in castTargets)
        {
            opponent.Art.Play("TakeHit");
            if (fireBolt) StartCoroutine(effects.FireBolt(heroImage, opponent.Image, combatSfxVolume));
            else effects.Show(opponent.Image, visual);
        }
        if (spell.Effect == SpellEffect.PhantomDamage && accuracy >= .9f)
            StartCoroutine(PhantomFollowup());
        BeginPhase(Phase.Attack, spell.Name, "", .8f);
    }

    private System.Collections.IEnumerator PhantomFollowup()
    {
        yield return new WaitForSecondsRealtime(.18f);
        effects.Sound("wind", combatSfxVolume * .7f);
        foreach (var opponent in castTargets) effects.Show(opponent.Image, "wind-slash-wave", .75f);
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

    private void AfterThreshold(System.Action resume)
    {
        if (BossWave && !enraged && opponents[0].Health * 2 < opponents[0].MaxHealth)
            StartCoroutine(RevealPhase(resume));
        else resume();
    }

    private System.Collections.IEnumerator RevealPhase(System.Action resume)
    {
        enraged = true;
        BeginPhase(Phase.BossReveal, "", "", 0);
        var boss = opponents[0];
        bool stone = boss.Kind == Malakor;
        BossAura.Attach(boss.Image.rectTransform, stone, false);
        if (!stone)
        {
            curse = BossAura.Attach(prompt.rectTransform, false, true);
            curse.gameObject.SetActive(false);
        }
        transitionTitle.text = EnemyNames[boss.Kind] + "\n" + (stone ? "Shattered Core" : "Loom of Torment");
        waveCurtain.gameObject.SetActive(true);
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < 1.5f)
        {
            float age = Time.unscaledTime - start;
            waveCurtain.alpha = Mathf.Clamp01(Mathf.Min(age, 1.5f - age) / .25f);
            yield return null;
        }
        waveCurtain.gameObject.SetActive(false);
        resume();
    }

    private void StartDefense(string message)
    {
        if (phase == Phase.Invoke)
        {
            effects.Show(heroImage, "dust-puff", .55f);
            effects.Sound("fizzle", combatSfxVolume * .65f);
        }
        int count = BossWave ? 4 : Moves[enemy].Length;
        bool chain = BossWave && enraged && difficulty > 0 && selected.LastMove != 4
            && Random.value < (difficulty == 1 ? .25f : .65f);
        selected.LastMove = chain ? 4 : DifferentIndex(count, selected.LastMove >= count ? -1 : selected.LastMove);
        secondCommand = false;
        chainDamage = 0;
        playerArt.Play("Idle");
        enemyArt.Play("Attack", true, selected.LastMove);
        SetLine(feedback, message);
        float window = Incoming.Defense == "PARRY" ? ParryTime[difficulty] : DefendTime[difficulty];
        BeginPhase(Phase.Defend, Incoming.Name, "", window + slow);
        SetLine(options, Incoming.CanParry ? $"Type {Incoming.Defense} or PARRY" : $"Type {Incoming.Defense}");
    }

    private void StartCounter(string defense)
    {
        float power = enemy == Malakor && enraged ? 1.15f : 1f;
        int attack = Mathf.RoundToInt(EnemyAttack[enemy] * AttackScale[difficulty] * power);
        pendingDamage = defense == "" ? Mathf.Max(0, attack - shield) : 0;
        if (defense == "GUARD" && shield == 0) pendingDamage = Mathf.RoundToInt(.2f * attack);
        crackedArmor = defense == "PARRY" && enemy == Malakor;
        suppressCurse = defense == "PARRY" && enemy == Vespera;
        if (defense == "PARRY")
        {
            int reflected = Mathf.Min(selected.Health, Mathf.RoundToInt((enemy == Vespera ? .5f : .45f) * attack));
            selected.Health -= reflected;
            totalDamageDealt += reflected;
        }
        bool blocked = defense == "GUARD" || defense == "PARRY" || (defense == "" && shield > 0);
        bool evaded = defense != "" && !blocked;
        effects.Show(heroImage, blocked ? "barrier-block" : evaded ? "air-burst" : "hit-spark");
        effects.Sound(blocked ? "shield_up" : evaded ? "wind" : "impact", combatSfxVolume);
        if (defense == "PARRY") effects.Show(selected.Image, "hit-spark");
        shield = 0;
        if (BossWave && selected.LastMove == 4 && !secondCommand)
        {
            chainDamage = pendingDamage;
            secondCommand = true;
            BeginPhase(Phase.Defend, Incoming.Name + " · 2/2", "", DefendTime[difficulty] + slow);
            SetLine(options, "Type " + Incoming.Defense);
            return;
        }
        pendingDamage += chainDamage;
        slow = 0;
        enemyArt.Play("Attack", false, selected.LastMove);
        if (pendingDamage > 0) playerArt.Play("TakeHit");
        SetLine(feedback, defense == "PARRY" ? "Parried! Damage reflected." : $"Damage taken: {pendingDamage}");
        BeginPhase(Phase.Counter, Incoming.Name, "", .8f);
    }

    private void AdvanceAfterDoor()
    {
        if (training) Finish(true);
        else StartWaveTransition();
    }

    private void UpdateTrainingGuide(Phase next)
    {
        (string step, string hint) = next switch
        {
            Phase.SelectTarget => ("TARGET", "Click the Quake Brute to choose your target."),
            Phase.ChooseSpell => ("SPELL", "Type Fire Bolt to use your basic attack. You can also try any ready spell below."),
            Phase.Invoke => ("CAST", "Copy the highlighted phrase before time runs out. Use Backspace to fix a typo."),
            Phase.Attack => ("HIT", "Watch the target's HP. Be ready to defend if it survives."),
            Phase.Defend => ("DEFEND", $"Type {Incoming.Defense} before the attack lands." + (Incoming.CanParry ? " A fast PARRY also works." : "")),
            Phase.Counter => ("RESULT", "Check the combat message. Select the enemy again to take your next turn."),
            Phase.WaveCleared or Phase.WalkToExit => ("EXIT", "Walk to the door with WASD and press F. If wounded, type the recovery phrase."),
            Phase.Recovery or Phase.RecoveryResult => ("RECOVER", "Follow the recovery prompt. Your training ends after this wave."),
            _ => ("TRAINING", "")
        };
        trainingStep.text = step;
        trainingHint.text = hint;
    }

    private void StartRecovery()
    {
        recoveryPanel.SetActive(true);
        recoveryTimer.gameObject.SetActive(true);
        BeginPhase(Phase.Recovery, "Inter-wave recovery", RecoveryPhrases[(wave - 1) % RecoveryPhrases.Length], 10f - difficulty);
    }

    private void EndRecovery(bool complete)
    {
        bool success = complete && Accuracy >= RecoveryAccuracy[difficulty] && Wpm >= RecoveryBase[Tier] + RecoveryBonus[difficulty];
        bool perfect = success && Accuracy >= .9f && Wpm >= RecoveryPerfect[Tier] + RecoveryBonus[difficulty];
        int gain = success ? Mathf.Min(playerMaxHp - playerHealth, Mathf.RoundToInt(playerMaxHp * (perfect ? .28f : .18f))) : 0;
        playerHealth += gain;
        if (perfect) slow = 0f;
        recoveryTimer.gameObject.SetActive(false);
        if (success) effects.Sound("heal", combatSfxVolume);
        RefreshHealth();
        BeginPhase(Phase.RecoveryResult, "", "", 1.4f);
        recoveryText.text = success ? $"{(perfect ? "Perfect recovery" : "Recovered")}\n+{gain} HP   ·   {playerHealth}/{playerMaxHp} HP" : "Recovery failed\nContinuing to the next wave";
    }

    private void Finish(bool won)
    {
        if (training)
        {
            playerArt.Play(won ? "Idle" : "Death");
            BeginPhase(Phase.Finished, won ? "Training complete" : "Training ended", "", 0);
            trainingStep.text = won ? "COMPLETE" : "DEFEATED";
            trainingHint.text = "Return to Main Menu to practice again or choose Play to start a run.";
            SetLine(feedback, "");
            return;
        }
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
            EnemyNames[o.Kind], o.HealthLabel.text, o.Health == 0, o.Art, o.Image.color,
            o.Kind == Malakor ? 1.45f : o.Kind == Vespera ? 1.4f : 1f));
        float avgWpm = castSeconds > 0 ? castLetters * 12f / castSeconds : 0;
        float accuracy = castAttempts > 0 ? 1f - (float)castMistakes / castAttempts : 0;
        string boss = BossWave ? EnemyNames[opponents[0].Kind] : "Not reached";
        string summary = $"{hero}   ·   {System.TimeSpan.FromSeconds(Time.unscaledTime - runStart):mm\\:ss}   ·   {avgWpm:0} WPM   ·   {accuracy:P0} accuracy\n{perfectCasts} perfect casts   ·   {totalDamageDealt} damage   ·   Boss: {boss}";
        BattleOutcome.Set(new BattleOutcome(won, difficultyLabel.text, waveLabel.text, player, enemies.ToArray(), summary));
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
        if (phase == Phase.Recovery)
        {
            recoveryTimer.fillAmount = Mathf.Clamp01(TimeLeft / duration);
            recoveryText.text = $"Recovery   ·   {TimeLeft:0.0}s\n\n{display}\n\n{RecoveryBase[Tier] + RecoveryBonus[difficulty]} WPM and {RecoveryAccuracy[difficulty]:P0} accuracy for 18% HP\n{RecoveryPerfect[Tier] + RecoveryBonus[difficulty]} WPM and 90% accuracy for 28% HP";
        }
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



