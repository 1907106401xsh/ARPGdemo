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

        [Header("Settings Controls")]
        [SerializeField] private Button langToggleButton;
        [SerializeField] private Text langValueText;
        [SerializeField] private Button displayModePrevBtn;
        [SerializeField] private Button displayModeNextBtn;
        [SerializeField] private Text displayModeValueText;
        [SerializeField] private Button resolutionPrevBtn;
        [SerializeField] private Button resolutionNextBtn;
        [SerializeField] private Text resolutionValueText;
        [SerializeField] private Button fpsPrevBtn;
        [SerializeField] private Button fpsNextBtn;
        [SerializeField] private Text fpsValueText;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Text musicValText;
        [SerializeField] private Text sfxValText;

        [Header("Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button continueSaveButton;
        [SerializeField] private Button titleSettingsButton;
        [SerializeField] private Button titleLangQuickButton;
        [SerializeField] private Text titleLangQuickLabel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseSaveButton;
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
            Button langBtn, Text langVal,
            Button dispPrev, Button dispNext, Text dispVal,
            Button resPrev, Button resNext, Text resVal,
            Button fpsPrev, Button fpsNext, Text fpsVal,
            Slider musicSld, Slider sfxSld, Text musicTxt, Text sfxTxt,
            Button startBtn, Button continueSaveBtn, Button titleSetBtn, Button titleLangBtn, Text titleLangLbl,
            Button resumeBtn, Button pauseSaveBtn, Button pauseSetBtn, Button pauseRestartBtn, Button pauseTitleBtn, Button setBackBtn,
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

            langToggleButton = langBtn;
            langValueText = langVal;
            displayModePrevBtn = dispPrev;
            displayModeNextBtn = dispNext;
            displayModeValueText = dispVal;
            resolutionPrevBtn = resPrev;
            resolutionNextBtn = resNext;
            resolutionValueText = resVal;
            fpsPrevBtn = fpsPrev;
            fpsNextBtn = fpsNext;
            fpsValueText = fpsVal;

            musicSlider = musicSld;
            sfxSlider = sfxSld;
            musicValText = musicTxt;
            sfxValText = sfxTxt;
            startButton = startBtn;
            continueSaveButton = continueSaveBtn;
            titleSettingsButton = titleSetBtn;
            titleLangQuickButton = titleLangBtn;
            titleLangQuickLabel = titleLangLbl;
            resumeButton = resumeBtn;
            pauseSaveButton = pauseSaveBtn;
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
            if (continueSaveButton != null) continueSaveButton.onClick.AddListener(OnContinueSaveClicked);
            if (titleSettingsButton != null) titleSettingsButton.onClick.AddListener(() => OpenSettings(true));
            if (titleLangQuickButton != null) titleLangQuickButton.onClick.AddListener(OnToggleLanguageClicked);
            if (resumeButton != null) resumeButton.onClick.AddListener(() => GameManager.Instance?.ResumeGame());
            if (pauseSaveButton != null) pauseSaveButton.onClick.AddListener(() => SaveSystem.Instance?.SaveGame(silent: false));
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(() => OpenSettings(false));
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartRun());
            if (pauseTitleButton != null) pauseTitleButton.onClick.AddListener(() => GameManager.Instance?.ReturnToTitle());
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);
            if (endContinueBtn != null) endContinueBtn.onClick.AddListener(() => GameManager.Instance?.ContinueFreeRoam());
            if (endRestartButton != null) endRestartButton.onClick.AddListener(() => GameManager.Instance?.RestartRun());
            if (endTitleButton != null) endTitleButton.onClick.AddListener(() => GameManager.Instance?.ReturnToTitle());

            // Settings display, FPS, language controls
            if (langToggleButton != null) langToggleButton.onClick.AddListener(OnToggleLanguageClicked);
            if (displayModePrevBtn != null) displayModePrevBtn.onClick.AddListener(() => StepDisplayMode(-1));
            if (displayModeNextBtn != null) displayModeNextBtn.onClick.AddListener(() => StepDisplayMode(1));
            if (resolutionPrevBtn != null) resolutionPrevBtn.onClick.AddListener(() => StepResolution(-1));
            if (resolutionNextBtn != null) resolutionNextBtn.onClick.AddListener(() => StepResolution(1));
            if (fpsPrevBtn != null) fpsPrevBtn.onClick.AddListener(() => StepFps(-1));
            if (fpsNextBtn != null) fpsNextBtn.onClick.AddListener(() => StepFps(1));

            if (musicSlider != null)
            {
                musicSlider.value = AudioManager.MusicVolume;
                musicSlider.onValueChanged.AddListener(v =>
                {
                    AudioManager.Instance?.SetMusicVolume(v);
                    UpdateSliderLabels();
                });
            }

            if (sfxSlider != null)
            {
                sfxSlider.value = AudioManager.SfxVolume;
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
            if (QuestSystem.Instance != null) QuestSystem.Instance.OnQuestBanner += HandleWorldMilestone;
            if (SaveSystem.Instance != null) SaveSystem.Instance.OnSaveFeedback += HandleWorldMilestone;

            if (DisplaySettingsManager.Instance != null)
            {
                DisplaySettingsManager.Instance.OnDisplaySettingsChanged += RefreshSettingsLabels;
            }
            L10n.OnLanguageChanged += HandleLanguageChanged;

            RefreshSettingsLabels();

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
            if (QuestSystem.Instance != null) QuestSystem.Instance.OnQuestBanner -= HandleWorldMilestone;
            if (SaveSystem.Instance != null) SaveSystem.Instance.OnSaveFeedback -= HandleWorldMilestone;
            if (DisplaySettingsManager.Instance != null)
            {
                DisplaySettingsManager.Instance.OnDisplaySettingsChanged -= RefreshSettingsLabels;
            }
            L10n.OnLanguageChanged -= HandleLanguageChanged;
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

        private void OnToggleLanguageClicked()
        {
            L10n.ToggleLanguage();
            AudioManager.Instance?.PlayUIClick();
            RefreshSettingsLabels();
        }

        private void StepDisplayMode(int delta)
        {
            DisplaySettingsManager.Instance?.StepWindowMode(delta);
            AudioManager.Instance?.PlayUIClick();
            RefreshSettingsLabels();
        }

        private void StepResolution(int delta)
        {
            DisplaySettingsManager.Instance?.StepResolution(delta);
            AudioManager.Instance?.PlayUIClick();
            RefreshSettingsLabels();
        }

        private void StepFps(int delta)
        {
            DisplaySettingsManager.Instance?.StepFpsLimit(delta);
            AudioManager.Instance?.PlayUIClick();
            RefreshSettingsLabels();
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RefreshSettingsLabels();
            if (endPanel != null && endPanel.activeSelf && GameManager.Instance != null)
            {
                PopulateEndScreen(GameManager.Instance.State == GameState.Won);
            }
        }

        private void RefreshSettingsLabels()
        {
            UpdateSliderLabels();
            string langText = L10n.Get("set_lang_name");
            if (langValueText != null) langValueText.text = langText;
            if (titleLangQuickLabel != null) titleLangQuickLabel.text = L10n.Current == GameLanguage.SimplifiedChinese ? "语言：简体中文 / EN" : "LANG: ENGLISH / 中文";

            if (DisplaySettingsManager.Instance != null)
            {
                if (displayModeValueText != null) displayModeValueText.text = DisplaySettingsManager.Instance.GetWindowModeLabel();
                if (resolutionValueText != null) resolutionValueText.text = DisplaySettingsManager.Instance.GetResolutionLabel();
                if (fpsValueText != null) fpsValueText.text = DisplaySettingsManager.Instance.GetFpsLabel();
            }
        }

        private void OnStartClicked()
        {
            AudioManager.Instance?.PlayUIClick();
            StartCoroutine(TransitionToPlayRoutine(loadSave: false));
        }

        private void OnContinueSaveClicked()
        {
            AudioManager.Instance?.PlayUIClick();
            StartCoroutine(TransitionToPlayRoutine(loadSave: true));
        }

        private IEnumerator TransitionToPlayRoutine(bool loadSave)
        {
            if (transitionFadeOverlay != null)
            {
                yield return FadeOverlayRoutine(0f, 0.85f, 0.18f);
            }
            if (loadSave) GameManager.Instance?.ContinueSavedRun();
            else GameManager.Instance?.StartRun();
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
            RefreshSettingsLabels();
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
            if (continueSaveButton != null) continueSaveButton.gameObject.SetActive(state == GameState.Title && SaveSystem.HasSaveFile);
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
                endBannerTitle.text = L10n.Get(won ? "end_victory" : "end_defeat");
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
                endStatsText.text = L10n.Format("end_stats_fmt", gm.Score, gm.Gold, gm.Kills, gm.Level, cleared, total, mins, secs);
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
            ShowMilestoneToast($"{zone.LocalizedName}  ·  {zone.LocalizedSubtitle}", zone.themeColor, new Color(zone.themeColor.r, zone.themeColor.g, zone.themeColor.b, 0.12f));
        }

        private void HandleWorldMilestone(string banner)
        {
            ShowMilestoneToast(banner, new Color(1f, 0.92f, 0.38f), new Color(1f, 0.88f, 0.32f, 0.28f));
        }

        private void HandleLevelUp(int newLevel)
        {
            ShowMilestoneToast(L10n.Format("banner_levelup_fmt", newLevel), new Color(1f, 0.92f, 0.38f), new Color(1f, 0.9f, 0.35f, 0.38f));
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
