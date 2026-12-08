using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class BattleResultView : MonoBehaviour
{
    [SerializeField] private CanvasGroup dimmer;
    [SerializeField, Min(0)] private float holdSeconds = .5f;
    [SerializeField, Min(0)] private float fadeSeconds = 1.5f;
    [SerializeField, Range(0, 1)] private float finalOpacity = .35f;
    [SerializeField] private GameObject victoryTitle, defeatTitle, playAgainLabel, retryLabel;
    [SerializeField] private Button firstButton, mainMenu;
    [SerializeField] private Text[] echoes;
    [SerializeField] private Text difficulty, wave;
    [SerializeField] private FighterView player;
    [SerializeField] private FighterView[] enemies;
    private BattleOutcome outcome;
    private float presentedAt;

    [System.Serializable]
    private sealed class FighterView
    {
        public Text name, health;
        public RawImage art;
        public Button card;

        public void Show(BattleOutcome.Fighter fighter)
        {
            name.text = fighter.Name;
            health.text = fighter.Health;
            if (card) card.interactable = !fighter.Defeated;
            art.color = fighter.Tint;
            art.rectTransform.localScale *= fighter.Scale;
            fighter.Pose.Draw(art, fighter.AnimationAge);
        }
    }

    private void Start()
    {
        firstButton.onClick.AddListener(() => SceneManager.LoadScene(GameScenes.Battle));
        mainMenu.onClick.AddListener(() => SceneManager.LoadScene(GameScenes.MainMenu));
        outcome = BattleOutcome.Take();
        presentedAt = Time.unscaledTime;
        if (outcome != null)
        {
            difficulty.text = outcome.Difficulty;
            wave.text = outcome.Wave;
            player.Show(outcome.Player);
            for (int i = 0; i < enemies.Length; i++)
            {
                bool used = i < outcome.Enemies.Length;
                enemies[i].card.gameObject.SetActive(used);
                if (used) enemies[i].Show(outcome.Enemies[i]);
            }
        }
        // Opening EndPreview directly uses the example arena authored in the scene.
        bool won = outcome?.Won ?? victoryTitle.activeSelf;
        victoryTitle.SetActive(won);
        defeatTitle.SetActive(!won);
        playAgainLabel.SetActive(won);
        retryLabel.SetActive(!won);
        dimmer.alpha = 0;
        StartCoroutine(FadeBackground());
        for (int i = 0; i < echoes.Length; i++)
            StartCoroutine(TypingBackdrop.Animate(echoes[i], i * .43f));
        EventSystem.current?.SetSelectedGameObject(firstButton.gameObject);
    }

    private void Update()
    {
        if (outcome == null) return;
        float elapsed = Time.unscaledTime - presentedAt;
        outcome.Player.Pose.Draw(player.art, outcome.Player.AnimationAge + elapsed);
        for (int i = 0; i < outcome.Enemies.Length && i < enemies.Length; i++)
        {
            var fighter = outcome.Enemies[i];
            fighter.Pose.Draw(enemies[i].art, fighter.AnimationAge + elapsed);
        }
    }

    private IEnumerator FadeBackground()
    {
        float start = Time.unscaledTime + holdSeconds;
        while (Time.unscaledTime < start) yield return null;
        while (Time.unscaledTime - start < fadeSeconds)
        {
            dimmer.alpha = Mathf.SmoothStep(0, finalOpacity, (Time.unscaledTime - start) / fadeSeconds);
            yield return null;
        }
        dimmer.alpha = finalOpacity;
    }
}
