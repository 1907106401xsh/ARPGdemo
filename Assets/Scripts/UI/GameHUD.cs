using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Player;
using TinySwordsARPG.World;

namespace TinySwordsARPG.UI
{
    public class GameHUD : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject hudRoot;

        [Header("Player Vitals")]
        [SerializeField] private Image hpFillImage;
        [SerializeField] private Text hpValueText;
        [SerializeField] private Image xpFillImage;
        [SerializeField] private Text levelText;

        [Header("Skill Cooldowns")]
        [SerializeField] private Image dashCooldownOverlay;
        [SerializeField] private Text dashStatusText;
        [SerializeField] private Image spinCooldownOverlay;
        [SerializeField] private Text spinStatusText;

        [Header("Objective & Wave")]
        [SerializeField] private Text waveGoalText;
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private Text bossNameText;
        [SerializeField] private Image bossHpFillImage;

        [Header("Score & Combo")]
        [SerializeField] private Text goldText;
        [SerializeField] private Text scoreText;
        [SerializeField] private GameObject comboRoot;
        [SerializeField] private Text comboText;

        private float _targetHpFill = 1f;
        private float _targetXpFill = 0f;
        private float _targetBossFill = 1f;
        private EnemyBase _trackedBoss;
        private int _currentWave = 1;
        private int _totalWaves = 3;
        private int _enemiesLeft = 0;

        public void BindReferences(
            GameObject root, Image hpFill, Text hpTxt, Image xpFill, Text lvlTxt,
            Image dashCd, Text dashTxt, Image spinCd, Text spinTxt,
            Text waveGoal, GameObject bossRoot, Text bossName, Image bossFill,
            Text gold, Text score, GameObject comboObj, Text comboTxt)
        {
            hudRoot = root;
            hpFillImage = hpFill;
            hpValueText = hpTxt;
            xpFillImage = xpFill;
            levelText = lvlTxt;
            dashCooldownOverlay = dashCd;
            dashStatusText = dashTxt;
            spinCooldownOverlay = spinCd;
            spinStatusText = spinTxt;
            waveGoalText = waveGoal;
            bossBarRoot = bossRoot;
            bossNameText = bossName;
            bossHpFillImage = bossFill;
            goldText = gold;
            scoreText = score;
            comboRoot = comboObj;
            comboText = comboTxt;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
                GameManager.Instance.OnStatsChanged += HandleStatsChanged;
                GameManager.Instance.OnXpChanged += HandleXpChanged;
                GameManager.Instance.OnComboChanged += HandleComboChanged;
                HandleStateChanged(GameManager.Instance.State);
                HandleStatsChanged(GameManager.Instance.Score, GameManager.Instance.Gold, GameManager.Instance.Kills);
                HandleXpChanged(GameManager.Instance.Level, GameManager.Instance.CurrentXp, GameManager.Instance.XpToNextLevel);
                HandleComboChanged(0);
            }

            if (PlayerController.Instance != null && PlayerController.Instance.Health != null)
            {
                PlayerController.Instance.Health.OnHealthChanged += HandlePlayerHealthChanged;
                HandlePlayerHealthChanged(PlayerController.Instance.Health.CurrentHp, PlayerController.Instance.Health.MaxHp);
            }

            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.OnWaveStarted += HandleWaveStarted;
                WaveSpawner.Instance.OnEnemiesRemainingChanged += HandleEnemiesRemainingChanged;
                WaveSpawner.Instance.OnBossSpawned += HandleBossSpawned;
            }

            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (comboRoot != null) comboRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
                GameManager.Instance.OnStatsChanged -= HandleStatsChanged;
                GameManager.Instance.OnXpChanged -= HandleXpChanged;
                GameManager.Instance.OnComboChanged -= HandleComboChanged;
            }
            if (PlayerController.Instance != null && PlayerController.Instance.Health != null)
            {
                PlayerController.Instance.Health.OnHealthChanged -= HandlePlayerHealthChanged;
            }
            if (WaveSpawner.Instance != null)
            {
                WaveSpawner.Instance.OnWaveStarted -= HandleWaveStarted;
                WaveSpawner.Instance.OnEnemiesRemainingChanged -= HandleEnemiesRemainingChanged;
                WaveSpawner.Instance.OnBossSpawned -= HandleBossSpawned;
            }
        }

        private void Update()
        {
            // Smooth animated bar fills (numbers animate, never snap)
            if (hpFillImage != null)
            {
                hpFillImage.fillAmount = Mathf.Lerp(hpFillImage.fillAmount, _targetHpFill, Time.unscaledDeltaTime * 9f);
            }
            if (xpFillImage != null)
            {
                xpFillImage.fillAmount = Mathf.Lerp(xpFillImage.fillAmount, _targetXpFill, Time.unscaledDeltaTime * 7f);
            }
            if (bossHpFillImage != null && bossBarRoot != null && bossBarRoot.activeSelf)
            {
                bossHpFillImage.fillAmount = Mathf.Lerp(bossHpFillImage.fillAmount, _targetBossFill, Time.unscaledDeltaTime * 8f);
            }

            if (PlayerController.Instance != null)
            {
                if (dashCooldownOverlay != null)
                {
                    float norm = PlayerController.Instance.DashCooldownNormalized;
                    dashCooldownOverlay.fillAmount = norm;
                    if (dashStatusText != null)
                    {
                        dashStatusText.text = norm > 0.02f ? $"{PlayerController.Instance.DashCooldownRemaining:0.0}s" : "READY";
                    }
                }
                if (spinCooldownOverlay != null)
                {
                    float norm = PlayerController.Instance.SpinCooldownNormalized;
                    spinCooldownOverlay.fillAmount = norm;
                    if (spinStatusText != null)
                    {
                        spinStatusText.text = norm > 0.02f ? $"{PlayerController.Instance.SpinCooldownRemaining:0.0}s" : "READY";
                    }
                }
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (hudRoot != null)
            {
                hudRoot.SetActive(state == GameState.Playing || state == GameState.Paused);
            }
        }

        private void HandlePlayerHealthChanged(int current, int max)
        {
            _targetHpFill = Mathf.Clamp01((float)current / Mathf.Max(1, max));
            if (hpValueText != null) hpValueText.text = $"{current} / {max}";
        }

        private void HandleXpChanged(int level, int xp, int xpNext)
        {
            _targetXpFill = Mathf.Clamp01((float)xp / Mathf.Max(1, xpNext));
            if (levelText != null) levelText.text = $"LV.{level}";
        }

        private void HandleStatsChanged(int score, int gold, int kills)
        {
            if (goldText != null) goldText.text = $"GOLD  {gold}";
            if (scoreText != null) scoreText.text = $"SCORE  {score}";
        }

        private void HandleComboChanged(int combo)
        {
            if (comboRoot != null) comboRoot.SetActive(combo >= 2);
            if (comboText != null && combo >= 2)
            {
                comboText.text = $"{combo}x COMBO!";
            }
        }

        private void HandleWaveStarted(int wave, int total, string title)
        {
            _currentWave = wave;
            _totalWaves = total;
            RefreshWaveGoalText();
        }

        private void HandleEnemiesRemainingChanged(int count)
        {
            _enemiesLeft = count;
            RefreshWaveGoalText();
        }

        private void RefreshWaveGoalText()
        {
            if (waveGoalText != null)
            {
                waveGoalText.text = $"WAVE {_currentWave}/{_totalWaves}   ·   DEFEAT ENEMIES: {_enemiesLeft}";
            }
        }

        private void HandleBossSpawned(EnemyBase boss)
        {
            if (_trackedBoss != null && _trackedBoss.Health != null)
            {
                _trackedBoss.Health.OnHealthChanged -= HandleBossHealthChanged;
            }
            _trackedBoss = boss;
            if (bossBarRoot != null) bossBarRoot.SetActive(boss != null);
            if (boss != null)
            {
                if (bossNameText != null) bossNameText.text = boss.Data != null ? boss.Data.displayName.ToUpper() : "COMMANDER";
                _targetBossFill = 1f;
                if (bossHpFillImage != null) bossHpFillImage.fillAmount = 1f;
                boss.Health.OnHealthChanged += HandleBossHealthChanged;
            }
        }

        private void HandleBossHealthChanged(int cur, int max)
        {
            _targetBossFill = Mathf.Clamp01((float)cur / Mathf.Max(1, max));
        }
    }
}
