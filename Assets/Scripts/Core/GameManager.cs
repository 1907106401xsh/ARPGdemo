using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TinySwordsARPG.Audio;
using TinySwordsARPG.UI;

namespace TinySwordsARPG.Core
{
    public enum GameState
    {
        Title,
        Playing,
        Paused,
        Won,
        Lost
    }

    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }
        private static bool _skipTitleOnReload = false;

        [Header("Progression")]
        [SerializeField] private int startingGold = 45;
        [SerializeField] private int baseXpToLevel = 65;
        [SerializeField] private float xpGrowthFactor = 1.45f;

        public GameState State { get; private set; } = GameState.Title;
        public int Score { get; private set; }
        public int Gold { get; private set; }
        public int Kills { get; private set; }
        public int Level { get; private set; } = 1;
        public int CurrentXp { get; private set; }
        public int XpToNextLevel { get; private set; }
        public int ComboCount { get; private set; }
        public float RunElapsedTime { get; private set; }

        private float _comboTimer;
        private const float ComboDuration = 3.5f;

        public event Action<GameState> OnStateChanged;
        public event Action<int, int, int> OnStatsChanged; // score, gold, kills
        public event Action<int, int, int> OnXpChanged;    // level, currentXp, xpToNext
        public event Action<int> OnLevelUp;
        public event Action<int> OnComboChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            Time.timeScale = 1f;
            XpToNextLevel = baseXpToLevel;
            Gold = startingGold;
        }

        private void Start()
        {
            if (_skipTitleOnReload)
            {
                _skipTitleOnReload = false;
                StartRun();
            }
            else
            {
                SetState(GameState.Title);
            }
        }

        private void Update()
        {
            if (State == GameState.Playing)
            {
                bool modalOpen = InventoryShopUI.Instance != null && InventoryShopUI.Instance.IsAnyOpen;
                if (!modalOpen)
                {
                    RunElapsedTime += Time.deltaTime;
                }

                if (ComboCount > 0 && !modalOpen)
                {
                    _comboTimer -= Time.deltaTime;
                    if (_comboTimer <= 0f)
                    {
                        ComboCount = 0;
                        OnComboChanged?.Invoke(0);
                    }
                }

                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    if (modalOpen)
                    {
                        InventoryShopUI.Instance.CloseAll();
                    }
                    else
                    {
                        PauseGame();
                    }
                }
            }
            else if (State == GameState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    ResumeGame();
                }
            }
        }

        public void StartRun()
        {
            Time.timeScale = 1f;
            Score = 0;
            Gold = startingGold;
            Kills = 0;
            Level = 1;
            CurrentXp = 0;
            XpToNextLevel = baseXpToLevel;
            ComboCount = 0;
            RunElapsedTime = 0f;

            SetState(GameState.Playing);
            OnStatsChanged?.Invoke(Score, Gold, Kills);
            OnXpChanged?.Invoke(Level, CurrentXp, XpToNextLevel);
            OnComboChanged?.Invoke(0);
            AudioManager.Instance?.SetPausedDucking(false);
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
            AudioManager.Instance?.SetPausedDucking(true);
            AudioManager.Instance?.PlayUIClick();
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            AudioManager.Instance?.SetPausedDucking(false);
            AudioManager.Instance?.PlayUIClick();
        }

        public void ContinueFreeRoam()
        {
            if (State != GameState.Won) return;
            Time.timeScale = 1f;
            SetState(GameState.Playing);
            AudioManager.Instance?.PlayUIClick();
        }

        public void TriggerVictory()
        {
            if (State != GameState.Playing) return;
            InventoryShopUI.Instance?.CloseAll();
            SetState(GameState.Won);
            AudioManager.Instance?.PlayVictory();
        }

        public void TriggerDefeat()
        {
            if (State != GameState.Playing) return;
            InventoryShopUI.Instance?.CloseAll();
            SetState(GameState.Lost);
            AudioManager.Instance?.PlayDefeat();
        }

        public void RestartRun()
        {
            Time.timeScale = 1f;
            _skipTitleOnReload = true;
            AudioManager.Instance?.PlayUIClick();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle()
        {
            Time.timeScale = 1f;
            _skipTitleOnReload = false;
            AudioManager.Instance?.PlayUIClick();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void RegisterHitCombo()
        {
            if (State != GameState.Playing) return;
            ComboCount++;
            _comboTimer = ComboDuration;
            OnComboChanged?.Invoke(ComboCount);
        }

        public void AddKillReward(int scoreReward, int xpReward)
        {
            if (State != GameState.Playing) return;
            Kills++;
            int comboBonus = Mathf.Min(ComboCount, 15) * 5;
            Score += scoreReward + comboBonus;
            OnStatsChanged?.Invoke(Score, Gold, Kills);
            AddXp(xpReward);
        }

        public void AddGold(int amount, bool grantXp = true)
        {
            if (amount <= 0) return;
            Gold += amount;
            Score += amount * 10;
            OnStatsChanged?.Invoke(Score, Gold, Kills);
            if (grantXp)
            {
                AddXp(amount * 3);
            }
        }

        public bool SpendGold(int amount)
        {
            if (amount <= 0 || Gold < amount) return false;
            Gold -= amount;
            OnStatsChanged?.Invoke(Score, Gold, Kills);
            return true;
        }

        public void AddXp(int amount)
        {
            if (amount <= 0) return;
            CurrentXp += amount;
            while (CurrentXp >= XpToNextLevel)
            {
                CurrentXp -= XpToNextLevel;
                Level++;
                XpToNextLevel = Mathf.RoundToInt(baseXpToLevel * Mathf.Pow(xpGrowthFactor, Level - 1));
                OnLevelUp?.Invoke(Level);
                AudioManager.Instance?.PlayLevelUp();
            }
            OnXpChanged?.Invoke(Level, CurrentXp, XpToNextLevel);
        }

        private void SetState(GameState next)
        {
            State = next;
            OnStateChanged?.Invoke(next);
        }
    }
}
