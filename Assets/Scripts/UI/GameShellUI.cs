using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Core;
using TinySwordsARPG.World;

namespace TinySwordsARPG.UI
{
    public class GameShellUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private Text titlePromptText;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject endPanel;

        [Header("End Screen")]
        [SerializeField] private Text endBannerTitle;
        [SerializeField] private Text endStatsText;
        [SerializeField] private Button endContinueBtn;

        [Header("Milestone Toast & Flash")]
        [SerializeField] private GameObject bannerToastRoot;
        [SerializeField] private Text bannerToastText;
        [SerializeField] private Image screenFlashOverlay;
        [SerializeField] private Image transitionFadeOverlay;

        [Header("Settings Sliders")]
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Text musicValText;
        [SerializeField] private Text sfxValText;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button titleSettingsButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseTitleButton;
        [SerializeField] private Button settingsBackButton;
        [SerializeField] private Button endRestartButton;
        [SerializeField] private Button endTitleButton;

        private Coroutine _toastRoutine;
        private bool _settingsOpenedFromTitle;

        public void BindReferences(
            GameObject title, Text prompt, GameObject pause, GameObject settings, GameObject end,
            Text endTitle, Text endStats, Button continueBtn, GameObject toastRoot, Text toastText,
            Image flashOverlay, Image fadeOverlay,
            Slider musicSld, Slider sfxSld, Text musicTxt, Text sfxTxt,
            Button startBtn, Button titleSetBtn, Button resumeBtn, Button pauseSetBtn,
            Button pauseRestartBtn, Button pauseTitleBtn, Button setBackBtn,
            Button endRestartBtn, Button endTitleBtn)
        {
            titlePanel = title;
            titlePromptText = prompt;
            pausePanel = pause;
            settingsPanel = settings;
            endPanel = end;
            endBannerTitle = endTitle;
            endStatsText = endStats;
            endContinueBtn = continueBtn;
            bannerToastRoot = toastRoot;
            bannerToastText = toastText;
            screenFlashOverlay = flashOverlay;
            transitionFadeOverlay = fadeOverlay;
            musicSlider = musicSld;
            sfxSlider = sfxSld;
            musicValText = musicTxt;
            sfxValText = sfxTxt;
            startButton = startBtn;
            titleSettingsButton = titleSetBtn;
            resumeButton = resumeBtn;
            pauseSettingsButton = pauseSetBtn;
            pauseRestartButton = pauseRestartBtn;
            pauseTitleButton = pauseTitleBtn;
            settingsBackButton = setBackBtn;
            endRestartButton = endRestartBtn;
            endTitleButton = endTitleBtn;
        }

        private void Start()
        {
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            if (titleSettingsButton != null) titleSettingsButton.onClick.AddListener(() => OpenSettings(true));
            if (resumeButton != null) resumeButton.onClick.AddListener(() => GameManager.Instance?.ResumeGame());
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(() => OpenSettings(false));
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartRun());
            if (pauseTitleButton != null) pauseTitleButton.onClick.AddListener(() => GameManager.Instance?.ReturnToTitle());
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
            if (endContinueBtn != null) endContinueBtn.onClick.AddListener(() => GameManager.Instance?.ContinueFreeRoam());
            if (endRestartButton != null) endRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartRun());
            if (endTitleButton != null) endTitleButton.onClick.AddListener(() => GameManager.Instance?.ReturnToTitle());

            if (musicSlider != null)
            {
                musicSlider.value = AudioManager.MusicVolume;
                UpdateSliderLabels();
                musicSlider.onValueChanged.AddListener(v =>
                {
                    AudioManager.Instance?.SetMusicVolume(v);
                    UpdateSliderLabels();
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.value = AudioManager.SfxVolume;
                UpdateSliderLabels();
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    AudioManager.Instance?.SetSfxVolume(v);
                    UpdateSliderLabels();
                });
            }

            if (bannerToastRoot != null) bannerToastRoot.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnLevelUp += HandleLevelUp;
                HandleStateChanged(GameManager.Instance.State);
            }

            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnZoneChanged += HandleZoneChanged;
                OpenWorldDirector.Instance.OnMilestoneBanner += HandleWorldMilestone;
            }

            if (transitionFadeOverlay != null)
            {
                StartCoroutine(FadeOverlayRoutine(1f, 0f, 0.35f));
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnLevelUp -= HandleLevelUp;
            }
            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnZoneChanged -= HandleZoneChanged;
                OpenWorldDirector.Instance.OnMilestoneBanner -= HandleWorldMilestone;
            }
        }

        private void Update()
        {
            if (titlePanel != null && titlePanel.activeSelf)
            {
                if (titlePromptText != null)
                {
                    float alpha = 0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.8f));
                    Color c = titlePromptText.color;
                    c.a = alpha;
                    titlePromptText.color = c;
                }

                if (settingsPanel != null && !settingsPanel.activeSelf &&
                    (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
                {
                    OnStartClicked();
                }
            }
        }

        private void OnStartClicked()
        {
            AudioManager.Instance?.PlayUIClick();
            StartCoroutine(TransitionToPlayRoutine());
        }

        private IEnumerator TransitionToPlayRoutine()
        {
            if (transitionFadeOverlay != null)
            {
                yield return FadeOverlayRoutine(0f, 0.85f, 0.18f);
            }
            GameManager.Instance?.StartRun();
            if (transitionFadeOverlay != null)
            {
                yield return FadeOverlayRoutine(0.85f, 0f, 0.25f);
            }
        }

        private void OpenSettings(bool fromTitle)
        {
            _settingsOpenedFromTitle = fromTitle;
            AudioManager.Instance?.PlayUIClick();
            if (titlePanel != null && fromTitle) titlePanel.SetActive(false);
            if (pausePanel != null && !fromTitle) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(AudioManager.MusicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.SfxVolume);
            UpdateSliderLabels();
        }

        private void CloseSettings()
        {
            AudioManager.Instance?.PlayUIClick();
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (_settingsOpenedFromTitle)
            {
                if (titlePanel != null) titlePanel.SetActive(true);
            }
            else if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
            {
                if (pausePanel != null) pausePanel.SetActive(true);
            }
        }

        private void UpdateSliderLabels()
        {
            if (musicValText != null) musicValText.text = $"{Mathf.RoundToInt(AudioManager.MusicVolume * 100f)}%";
            if (sfxValText != null) sfxValText.text = $"{Mathf.RoundToInt(AudioManager.SfxVolume * 100f)}%";
        }

        private void HandleStateChanged(GameState state)
        {
            if (titlePanel != null) titlePanel.SetActive(state == GameState.Title);
            if (pausePanel != null) pausePanel.SetActive(state == GameState.Paused);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (endPanel != null) endPanel.SetActive(state == GameState.Won || state == GameState.Lost);

            if (state == GameState.Won || state == GameState.Lost)
            {
                PopulateEndScreen(state == GameState.Won);
            }
        }

        private void PopulateEndScreen(bool won)
        {
            if (endBannerTitle != null)
            {
                endBannerTitle.text = won ? "ARCHIPELAGO LIBERATED!" : "FALLEN IN BATTLE";
                endBannerTitle.color = won ? new Color(1f, 0.88f, 0.35f) : new Color(1f, 0.42f, 0.38f);
            }

            if (endContinueBtn != null)
            {
                endContinueBtn.gameObject.SetActive(won);
            }

            if (endStatsText != null && GameManager.Instance != null)
            {
                var gm = GameManager.Instance;
                int mins = Mathf.FloorToInt(gm.RunElapsedTime / 60f);
                int secs = Mathf.FloorToInt(gm.RunElapsedTime % 60f);
                int cleared = OpenWorldDirector.Instance != null ? OpenWorldDirector.Instance.ClearedObjectives : 0;
                int total = OpenWorldDirector.Instance != null ? OpenWorldDirector.Instance.TotalObjectives : 4;
                endStatsText.text =
                    $"FINAL SCORE:  {gm.Score}\n" +
                    $"GOLD TREASURY:  {gm.Gold} G\n" +
                    $"ENEMIES SLAIN:  {gm.Kills}\n" +
                    $"HERO LEVEL:  LV.{gm.Level}\n" +
                    $"STRONGHOLDS:  {cleared} / {total}   ·   TIME {mins:00}:{secs:00}";
            }

            if (endPanel != null)
            {
                StartCoroutine(PopRectRoutine(endPanel.GetComponent<RectTransform>()));
            }
            if (screenFlashOverlay != null)
            {
                Color c = won ? new Color(1f, 0.9f, 0.4f, 0.45f) : new Color(0.85f, 0.15f, 0.15f, 0.45f);
                StartCoroutine(FlashOverlayRoutine(c, 0.25f));
            }
        }

        private void HandleZoneChanged(WorldZoneInfo zone)
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || zone == null) return;
            ShowMilestoneToast($"{zone.displayName.ToUpper()}  ·  {zone.subtitle.ToUpper()}", zone.themeColor, new Color(zone.themeColor.r, zone.themeColor.g, zone.themeColor.b, 0.12f));
        }

        private void HandleWorldMilestone(string banner)
        {
            ShowMilestoneToast(banner, new Color(1f, 0.92f, 0.38f), new Color(1f, 0.88f, 0.32f, 0.28f));
        }

        private void HandleLevelUp(int newLevel)
        {
            ShowMilestoneToast($"LEVEL {newLevel} REACHED!  +20 MAX HP  ·  +15% ATK", new Color(1f, 0.92f, 0.38f), new Color(1f, 0.9f, 0.35f, 0.38f));
        }

        private void ShowMilestoneToast(string message, Color textColor, Color flashColor)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoutine = StartCoroutine(MilestoneToastRoutine(message, textColor, flashColor));
        }

        private IEnumerator MilestoneToastRoutine(string message, Color textColor, Color flashColor)
        {
            if (screenFlashOverlay != null)
            {
                StartCoroutine(FlashOverlayRoutine(flashColor, 0.14f));
            }

            if (bannerToastRoot != null && bannerToastText != null)
            {
                bannerToastRoot.SetActive(true);
                bannerToastText.text = message;
                bannerToastText.color = textColor;
                RectTransform rt = bannerToastRoot.GetComponent<RectTransform>();

                yield return Ease.Tween(0.30f, t =>
                {
                    if (rt != null) rt.localScale = Vector3.one * t;
                }, Ease.OutBack, true);

                yield return new WaitForSecondsRealtime(1.65f);

                yield return Ease.Tween(0.22f, t =>
                {
                    if (rt != null) rt.localScale = Vector3.one * (1f - t);
                }, Ease.OutCubic, true);

                bannerToastRoot.SetActive(false);
            }
            _toastRoutine = null;
        }

        private IEnumerator PopRectRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            yield return Ease.Tween(0.32f, t => rt.localScale = Vector3.one * Mathf.Lerp(0.75f, 1f, t), Ease.OutBack, true);
        }

        private IEnumerator FlashOverlayRoutine(Color startColor, float duration)
        {
            if (screenFlashOverlay == null) yield break;
            screenFlashOverlay.gameObject.SetActive(true);
            yield return Ease.Tween(duration, t =>
            {
                Color c = startColor;
                c.a = Mathf.Lerp(startColor.a, 0f, t);
                screenFlashOverlay.color = c;
            }, Ease.OutCubic, true);
            screenFlashOverlay.gameObject.SetActive(false);
        }

        private IEnumerator FadeOverlayRoutine(float fromAlpha, float toAlpha, float duration)
        {
            if (transitionFadeOverlay == null) yield break;
            transitionFadeOverlay.gameObject.SetActive(true);
            Color baseCol = new Color(0.08f, 0.12f, 0.18f, 1f);
            yield return Ease.Tween(duration, t =>
            {
                baseCol.a = Mathf.Lerp(fromAlpha, toAlpha, t);
                transitionFadeOverlay.color = baseCol;
            }, Ease.OutCubic, true);
            if (toAlpha <= 0.01f)
            {
                transitionFadeOverlay.gameObject.SetActive(false);
            }
        }
    }
}
