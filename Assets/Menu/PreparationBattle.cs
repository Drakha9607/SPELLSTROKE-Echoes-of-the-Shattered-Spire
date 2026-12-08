using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class PreparationBattle : MonoBehaviour
{
    [SerializeField] private Button returnKey, start;
    [SerializeField] private Button[] classChoices, speedChoices, difficultyChoices;
    [SerializeField] private Text skillList;
    [SerializeField] private Text[] echoes;
    [SerializeField] private Sprite defaultKeycap, chosenKeycap;
    private PlayerClass hero;
    private WpmCategory speed;
    private RunDifficulty difficulty;

    private void Awake()
    {
        hero = RunSetup.Current?.Class ?? PlayerClass.Pyromancer;
        speed = RunSetup.Current?.Wpm ?? WpmCategory.Intermediate;
        difficulty = RunSetup.Current?.Difficulty ?? RunDifficulty.Normal;
        GameSfx.BindMenuClick(returnKey, Back);
        GameSfx.BindMenuClick(start, () =>
        {
            RunSetup.Begin(hero, speed, difficulty);
            SceneManager.LoadScene(GameScenes.Battle);
        });
        BindChoices(classChoices, (int)hero, index =>
        {
            hero = (PlayerClass)index;
            skillList.text = string.Join("  ·  ", Array.ConvertAll(BattleSkill.ForClass(hero),
                spell => spell.CooldownTurns == 0 ? spell.Name + " (Basic)" : spell.Name));
        });
        BindChoices(speedChoices, (int)speed, index => speed = (WpmCategory)index);
        BindChoices(difficultyChoices, (int)difficulty, index => difficulty = (RunDifficulty)index);
    }

    private void Start()
    {
        EventSystem.current?.SetSelectedGameObject(classChoices[(int)hero].gameObject);
        for (int i = 0; i < echoes.Length; i++)
            StartCoroutine(TypingBackdrop.Animate(echoes[i], i * .43f));
    }

    private void Update()
    {
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Back();
    }

    private void Back()
    {
        RunSetup.Begin(hero, speed, difficulty);
        SceneManager.LoadScene(GameScenes.MainMenu);
    }

    private void BindChoices(Button[] choices, int initial, Action<int> select)
    {
        var resting = Array.ConvertAll(choices, choice => choice.image.sprite == chosenKeycap ? defaultKeycap : choice.image.sprite);
        void Choose(int index)
        {
            for (int i = 0; i < choices.Length; i++)
                choices[i].image.sprite = i == index ? chosenKeycap : resting[i];
            select(index);
        }
        for (int i = 0; i < choices.Length; i++)
        {
            int index = i;
            GameSfx.BindMenuClick(choices[i], () => Choose(index));
        }
        Choose(initial);
    }
}
