using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Inventory;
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
        [SerializeField] private Text goldText;
        [SerializeField] private Text classBadgeText;
        [SerializeField] private Button bagButton;
        [SerializeField] private Button hotbarBagButton;
        [SerializeField] private Button hotbarMapButton;
        [SerializeField] private Button questButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private GameObject questTrackerRoot;
        [SerializeField] private Text questTrackerText;

        [Header("Hotbar & Cooldowns")]
        [SerializeField] private Text meatCountText;
        [SerializeField] private Text elixirCountText;
        [SerializeField] private Image dashCooldownOverlay;
        [SerializeField] private Text dashStatusText;
        [SerializeField] private Image spinCooldownOverlay;
        [SerializeField] private Text spinStatusText;
        [SerializeField] private GameObject interactHintRoot;
        [SerializeField] private Text interactHintText;

        [Header("Objective & Boss")]
        [SerializeField] private Text objectiveText;
        [SerializeField] private GameObject bossBarRoot;
        [SerializeField] private Text bossNameText;
        [SerializeField] private Image bossHpFillImage;

        [Header("Combo")]
        [SerializeField] private GameObject comboRoot;
        [SerializeField] private Text comboText;

        private float _targetHpFill = 1f;
        private float _targetXpFill = 0f;
        private float _targetBossFill = 1f;
        private EnemyBase _trackedBoss;

        public void BindReferences(
            GameObject root, Image hpFill, Text hpTxt, Image xpFill, Text lvlTxt, Text gold, Text classBadge,
            Button bagBtn, Button hotbarBagBtn, Button hotbarMapBtn, Button questBtn, Button pauseBtn,
            GameObject qTrackRoot, Text qTrackTxt,
            Text meatCnt, Text elixirCnt,
            Image dashCd, Text dashTxt, Image spinCd, Text spinTxt,
            GameObject interactRoot, Text interactTxt,
            Text objTxt, GameObject bossRoot, Text bossName, Image bossFill,
            GameObject comboObj, Text comboTxt)
        {
            hudRoot = root;
            hpFillImage = hpFill;
            hpValueText = hpTxt;
            xpFillImage = xpFill;
            levelText = lvlTxt;
            goldText = gold;
            classBadgeText = classBadge;
            bagButton = bagBtn;
            hotbarBagButton = hotbarBagBtn;
            hotbarMapButton = hotbarMapBtn;
            questButton = questBtn;
            pauseButton = pauseBtn;
            questTrackerRoot = qTrackRoot;
            questTrackerText = qTrackTxt;
            meatCountText = meatCnt;
            elixirCountText = elixirCnt;
            dashCooldownOverlay = dashCd;
            dashStatusText = dashTxt;
            spinCooldownOverlay = spinCd;
            spinStatusText = spinTxt;
            interactHintRoot = interactRoot;
            interactHintText = interactTxt;
            objectiveText = objTxt;
            bossBarRoot = bossRoot;
            bossNameText = bossName;
            bossHpFillImage = bossFill;
            comboRoot = comboObj;
            comboText = comboTxt;
        }

        private void Start()
        {
            if (bagButton != null) bagButton.onClick.AddListener(() => InventoryShopUI.Instance?.OpenBag());
            if (hotbarBagButton != null) hotbarBagButton.onClick.AddListener(() => InventoryShopUI.Instance?.OpenBag());
            if (hotbarMapButton != null) hotbarMapButton.onClick.AddListener(() => ExtraSystemsUI.Instance?.OpenWorldMap());
            if (questButton != null) questButton.onClick.AddListener(() => ExtraSystemsUI.Instance?.OpenQuests());
            if (pauseButton != null) pauseButton.onClick.AddListener(() => GameManager.Instance?.PauseGame());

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
                PlayerController.Instance.OnClassChanged += HandleClassChanged;
                HandlePlayerHealthChanged(PlayerController.Instance.Health.CurrentHp, PlayerController.Instance.Health.MaxHp);
                HandleClassChanged(PlayerController.Instance.CurrentClass);
            }

            if (QuestSystem.Instance != null)
            {
                QuestSystem.Instance.OnQuestsChanged += RefreshQuestTracker;
                RefreshQuestTracker();
            }
            L10n.OnLanguageChanged += HandleHudLang;

            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnObjectiveProgressChanged += HandleObjectiveChanged;
                OpenWorldDirector.Instance.OnActiveBossChanged += HandleBossChanged;
            }

            if (InventorySystem.Instance != null)
            {
                InventorySystem.Instance.OnInventoryChanged += RefreshConsumableCounts;
                RefreshConsumableCounts();
            }

            if (bossBarRoot != null) bossBarRoot.SetActive(false);
            if (comboRoot != null) comboRoot.SetActive(false);
            if (interactHintRoot != null) interactHintRoot.SetActive(false);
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
                PlayerController.Instance.OnClassChanged -= HandleClassChanged;
            }
            if (QuestSystem.Instance != null) QuestSystem.Instance.OnQuestsChanged -= RefreshQuestTracker;
            L10n.OnLanguageChanged -= HandleHudLang;
            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnObjectiveProgressChanged -= HandleObjectiveChanged;
                OpenWorldDirector.Instance.OnActiveBossChanged -= HandleBossChanged;
            }
            if (InventorySystem.Instance != null)
            {
                InventorySystem.Instance.OnInventoryChanged -= RefreshConsumableCounts;
            }
        }

        private void Update()
        {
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
                        dashStatusText.text = norm > 0.02f ? $"{PlayerController.Instance.DashCooldownRemaining:0.0}s" : L10n.Get("hud_ready");
                    }
                }
                if (spinCooldownOverlay != null)
                {
                    float norm = PlayerController.Instance.SpinCooldownNormalized;
                    spinCooldownOverlay.fillAmount = norm;
                    if (spinStatusText != null)
                    {
                        spinStatusText.text = norm > 0.02f ? $"{PlayerController.Instance.SpinCooldownRemaining:0.0}s" : L10n.Get("hud_ready");
                    }
                }
            }

            if (interactHintRoot != null)
            {
                var npc = WorldNpcInteractable.ActiveNearbyNpc;
                var fish = FishingSpot.ActiveNearbySpot;
                bool anyModal = (InventoryShopUI.Instance != null && InventoryShopUI.Instance.IsAnyOpen) ||
                                (ExtraSystemsUI.Instance != null && ExtraSystemsUI.Instance.IsAnyOpen);
                bool show = (npc != null || fish != null) && !anyModal;
                interactHintRoot.SetActive(show);
                if (show && interactHintText != null)
                {
                    if (npc != null) interactHintText.text = $"{npc.NpcName}  ·  {npc.PromptAction}";
                    else interactHintText.text = $"{L10n.Get("fish_spot_name")}  ·  {L10n.Get("fish_prompt")}";
                }
            }
        }

        private void HandleHudLang(GameLanguage l)
        {
            if (PlayerController.Instance != null) HandleClassChanged(PlayerController.Instance.CurrentClass);
            RefreshQuestTracker();
        }

        private void HandleClassChanged(HeroClass cls)
        {
            if (classBadgeText != null) classBadgeText.text = $"{L10n.Get($"class_{(int)cls}_name")} [C]";
        }

        private void RefreshQuestTracker()
        {
            if (questTrackerRoot == null || questTrackerText == null || QuestSystem.Instance == null) return;
            var q = QuestSystem.Instance.GetPrimaryTrackedQuest();
            questTrackerRoot.SetActive(q != null);
            if (q != null)
            {
                string status = q.state == QuestState.ReadyToClaim ? L10n.Get("hud_quest_ready_tag") : q.LocalizedObjective;
                questTrackerText.text = $"{L10n.Get("hud_quest_tracker_hdr")}\n{q.LocalizedTitle}\n{status}";
            }
        }

        private void RefreshConsumableCounts()
        {
            if (InventorySystem.Instance == null) return;
            if (meatCountText != null) meatCountText.text = $"x{InventorySystem.Instance.GetItemCount("item_roast_meat")}";
            if (elixirCountText != null) elixirCountText.text = $"x{InventorySystem.Instance.GetItemCount("item_monk_elixir")}";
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
            if (goldText != null) goldText.text = $"{gold} G";
        }

        private void HandleComboChanged(int combo)
        {
            if (comboRoot != null) comboRoot.SetActive(combo >= 2);
            if (comboText != null && combo >= 2)
            {
                comboText.text = L10n.Format("hud_combo_fmt", combo);
            }
        }

        private void HandleObjectiveChanged(int cleared, int total, string label)
        {
            if (objectiveText != null) objectiveText.text = label;
        }

        private void HandleBossChanged(EnemyBase boss)
        {
            if (_trackedBoss != null && _trackedBoss.Health != null)
            {
                _trackedBoss.Health.OnHealthChanged -= HandleBossHealthChanged;
            }
            _trackedBoss = boss;
            if (bossBarRoot != null) bossBarRoot.SetActive(boss != null);
            if (boss != null)
            {
                if (bossNameText != null)
                {
                    bossNameText.text = GetLocalizedBossName(boss.Data);
                }
                _targetBossFill = (float)boss.Health.CurrentHp / Mathf.Max(1, boss.Health.MaxHp);
                if (bossHpFillImage != null) bossHpFillImage.fillAmount = _targetBossFill;
                boss.Health.OnHealthChanged += HandleBossHealthChanged;
            }
        }

        private void HandleBossHealthChanged(int cur, int max)
        {
            _targetBossFill = Mathf.Clamp01((float)cur / Mathf.Max(1, max));
        }

        private string GetLocalizedBossName(EnemyData data)
        {
            if (data == null) return L10n.Get("boss_black");
            if (data.displayName.Contains("Timber")) return L10n.Get("boss_yellow", data.displayName);
            if (data.displayName.Contains("Crimson")) return L10n.Get("boss_red", data.displayName);
            if (data.displayName.Contains("Violet")) return L10n.Get("boss_purple", data.displayName);
            if (data.displayName.Contains("Black")) return L10n.Get("boss_black", data.displayName);
            return data.displayName;
        }
    }
}
