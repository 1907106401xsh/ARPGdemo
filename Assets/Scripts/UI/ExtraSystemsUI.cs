using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;
using TinySwordsARPG.World;

namespace TinySwordsARPG.UI
{
    public class ExtraSystemsUI : MonoBehaviour
    {
        public static ExtraSystemsUI Instance { get; private set; }

        public bool IsForgeOpen => forgePanelRoot != null && forgePanelRoot.activeSelf;
        public bool IsQuestsOpen => questPanelRoot != null && questPanelRoot.activeSelf;
        public bool IsBarracksOpen => barracksPanelRoot != null && barracksPanelRoot.activeSelf;
        public bool IsMapOpen => worldMapPanelRoot != null && worldMapPanelRoot.activeSelf;
        public bool IsAnyOpen => IsForgeOpen || IsQuestsOpen || IsBarracksOpen || IsMapOpen;

        [Header("Forge Modal")]
        [SerializeField] private GameObject forgePanelRoot;
        [SerializeField] private Button forgeCloseBtn;
        [SerializeField] private Text forgeMatSummaryText;
        [SerializeField] private Text forgeWeaponInfoText;
        [SerializeField] private Button forgeWeaponBtn;
        [SerializeField] private Text forgeWeaponBtnLabel;
        [SerializeField] private Text forgeShieldInfoText;
        [SerializeField] private Button forgeShieldBtn;
        [SerializeField] private Text forgeShieldBtnLabel;
        [SerializeField] private Button[] craftButtons;
        [SerializeField] private Image[] craftIcons;
        [SerializeField] private Text[] craftNames;
        [SerializeField] private Text[] craftCosts;
        [SerializeField] private Text forgeFeedbackText;

        [Header("Quest Board Modal")]
        [SerializeField] private GameObject questPanelRoot;
        [SerializeField] private Button questCloseBtn;
        [SerializeField] private Image[] questAvatars;
        [SerializeField] private Text[] questTitles;
        [SerializeField] private Text[] questDescs;
        [SerializeField] private Text[] questRewards;
        [SerializeField] private Button[] questActionBtns;
        [SerializeField] private Text[] questActionLabels;

        [Header("Barracks & Class Hall Modal")]
        [SerializeField] private GameObject barracksPanelRoot;
        [SerializeField] private Button barracksCloseBtn;
        [SerializeField] private Text barracksGoldText;
        [SerializeField] private Button[] classButtons;
        [SerializeField] private Text[] classLabels;
        [SerializeField] private Button[] companionButtons;
        [SerializeField] private Text[] companionLabels;

        [Header("Fullscreen World Map Modal")]
        [SerializeField] private GameObject worldMapPanelRoot;
        [SerializeField] private Button worldMapCloseBtn;
        [SerializeField] private RectTransform worldMapArea;
        [SerializeField] private RectTransform worldMapPlayerDot;
        [SerializeField] private Button[] fastTravelButtons;
        [SerializeField] private Text[] fastTravelLabels;
        [SerializeField] private Text worldMapHintText;

        private static readonly string[] ZoneIds = { "hub", "east", "west", "north", "south" };
        private float _feedbackTimer;

        private void Awake()
        {
            Instance = this;
        }

        public void BindForge(GameObject root, Button closeBtn, Text matSummary,
            Text wInfo, Button wBtn, Text wBtnLbl, Text sInfo, Button sBtn, Text sBtnLbl,
            Button[] cBtns, Image[] cIcons, Text[] cNames, Text[] cCosts, Text feedback)
        {
            forgePanelRoot = root; forgeCloseBtn = closeBtn; forgeMatSummaryText = matSummary;
            forgeWeaponInfoText = wInfo; forgeWeaponBtn = wBtn; forgeWeaponBtnLabel = wBtnLbl;
            forgeShieldInfoText = sInfo; forgeShieldBtn = sBtn; forgeShieldBtnLabel = sBtnLbl;
            craftButtons = cBtns; craftIcons = cIcons; craftNames = cNames; craftCosts = cCosts;
            forgeFeedbackText = feedback;
        }

        public void BindQuests(GameObject root, Button closeBtn, Image[] avatars, Text[] titles, Text[] descs, Text[] rewards, Button[] actBtns, Text[] actLbls)
        {
            questPanelRoot = root; questCloseBtn = closeBtn; questAvatars = avatars;
            questTitles = titles; questDescs = descs; questRewards = rewards;
            questActionBtns = actBtns; questActionLabels = actLbls;
        }

        public void BindBarracks(GameObject root, Button closeBtn, Text goldTxt, Button[] clsBtns, Text[] clsLbls, Button[] compBtns, Text[] compLbls)
        {
            barracksPanelRoot = root; barracksCloseBtn = closeBtn; barracksGoldText = goldTxt;
            classButtons = clsBtns; classLabels = clsLbls; companionButtons = compBtns; companionLabels = compLbls;
        }

        public void BindWorldMap(GameObject root, Button closeBtn, RectTransform mapArea, RectTransform playerDot, Button[] ftBtns, Text[] ftLbls, Text hintTxt)
        {
            worldMapPanelRoot = root; worldMapCloseBtn = closeBtn; worldMapArea = mapArea;
            worldMapPlayerDot = playerDot; fastTravelButtons = ftBtns; fastTravelLabels = ftLbls; worldMapHintText = hintTxt;
        }

        private void Start()
        {
            if (forgeCloseBtn != null) forgeCloseBtn.onClick.AddListener(CloseAll);
            if (questCloseBtn != null) questCloseBtn.onClick.AddListener(CloseAll);
            if (barracksCloseBtn != null) barracksCloseBtn.onClick.AddListener(CloseAll);
            if (worldMapCloseBtn != null) worldMapCloseBtn.onClick.AddListener(CloseAll);

            if (forgeWeaponBtn != null) forgeWeaponBtn.onClick.AddListener(() => BlacksmithSystem.Instance?.UpgradeWeapon());
            if (forgeShieldBtn != null) forgeShieldBtn.onClick.AddListener(() => BlacksmithSystem.Instance?.UpgradeShield());

            if (craftButtons != null)
            {
                for (int i = 0; i < craftButtons.Length; i++)
                {
                    int idx = i;
                    craftButtons[i].onClick.AddListener(() => BlacksmithSystem.Instance?.Craft(idx));
                }
            }

            if (questActionBtns != null)
            {
                for (int i = 0; i < questActionBtns.Length; i++)
                {
                    int idx = i;
                    questActionBtns[i].onClick.AddListener(() => OnQuestActionClicked(idx));
                }
            }

            if (classButtons != null)
            {
                for (int i = 0; i < classButtons.Length; i++)
                {
                    int idx = i;
                    classButtons[i].onClick.AddListener(() =>
                    {
                        PlayerController.Instance?.SwitchClass((HeroClass)idx);
                        RefreshBarracks();
                    });
                }
            }

            if (companionButtons != null)
            {
                for (int i = 0; i < companionButtons.Length; i++)
                {
                    int idx = i;
                    companionButtons[i].onClick.AddListener(() =>
                    {
                        CompanionManager.Instance?.HireCompanion((CompanionKind)idx);
                        RefreshBarracks();
                    });
                }
            }

            if (fastTravelButtons != null)
            {
                for (int i = 0; i < fastTravelButtons.Length && i < ZoneIds.Length; i++)
                {
                    string zId = ZoneIds[i];
                    fastTravelButtons[i].onClick.AddListener(() => OnFastTravelClicked(zId));
                }
            }

            if (BlacksmithSystem.Instance != null)
            {
                BlacksmithSystem.Instance.OnForgeChanged += RefreshAllOpen;
                BlacksmithSystem.Instance.OnForgeMessage += ShowForgeMsg;
            }
            if (QuestSystem.Instance != null) QuestSystem.Instance.OnQuestsChanged += RefreshAllOpen;
            if (CompanionManager.Instance != null) CompanionManager.Instance.OnSquadChanged += RefreshAllOpen;
            if (InventorySystem.Instance != null) InventorySystem.Instance.OnInventoryChanged += RefreshAllOpen;
            L10n.OnLanguageChanged += HandleLangChanged;

            if (forgePanelRoot != null) forgePanelRoot.SetActive(false);
            if (questPanelRoot != null) questPanelRoot.SetActive(false);
            if (barracksPanelRoot != null) barracksPanelRoot.SetActive(false);
            if (worldMapPanelRoot != null) worldMapPanelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (BlacksmithSystem.Instance != null)
            {
                BlacksmithSystem.Instance.OnForgeChanged -= RefreshAllOpen;
                BlacksmithSystem.Instance.OnForgeMessage -= ShowForgeMsg;
            }
            if (QuestSystem.Instance != null) QuestSystem.Instance.OnQuestsChanged -= RefreshAllOpen;
            if (CompanionManager.Instance != null) CompanionManager.Instance.OnSquadChanged -= RefreshAllOpen;
            if (InventorySystem.Instance != null) InventorySystem.Instance.OnInventoryChanged -= RefreshAllOpen;
            L10n.OnLanguageChanged -= HandleLangChanged;
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.unscaledDeltaTime;
                if (_feedbackTimer <= 0f && forgeFeedbackText != null) forgeFeedbackText.text = "";
            }

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (Input.GetKeyDown(KeyCode.M))
            {
                if (IsMapOpen) CloseAll();
                else OpenWorldMap();
            }
            else if (Input.GetKeyDown(KeyCode.L))
            {
                if (IsQuestsOpen) CloseAll();
                else OpenQuests();
            }
        }

        public void OpenForge()
        {
            PrepareModalOpen();
            if (forgePanelRoot != null) forgePanelRoot.SetActive(true);
            RefreshForge();
        }

        public void OpenQuests()
        {
            PrepareModalOpen();
            if (questPanelRoot != null) questPanelRoot.SetActive(true);
            RefreshQuests();
        }

        public void OpenBarracks()
        {
            PrepareModalOpen();
            if (barracksPanelRoot != null) barracksPanelRoot.SetActive(true);
            RefreshBarracks();
        }

        public void OpenWorldMap()
        {
            PrepareModalOpen();
            if (worldMapPanelRoot != null) worldMapPanelRoot.SetActive(true);
            RefreshWorldMap();
        }

        private void PrepareModalOpen()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
            InventoryShopUI.Instance?.CloseAll();
            if (forgePanelRoot != null) forgePanelRoot.SetActive(false);
            if (questPanelRoot != null) questPanelRoot.SetActive(false);
            if (barracksPanelRoot != null) barracksPanelRoot.SetActive(false);
            if (worldMapPanelRoot != null) worldMapPanelRoot.SetActive(false);
            Time.timeScale = 0f;
            AudioManager.Instance?.SetPausedDucking(true);
            AudioManager.Instance?.PlayUIClick();
        }

        public void CloseAll()
        {
            bool wasOpen = IsAnyOpen;
            if (forgePanelRoot != null) forgePanelRoot.SetActive(false);
            if (questPanelRoot != null) questPanelRoot.SetActive(false);
            if (barracksPanelRoot != null) barracksPanelRoot.SetActive(false);
            if (worldMapPanelRoot != null) worldMapPanelRoot.SetActive(false);
            if (wasOpen && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            {
                Time.timeScale = 1f;
                AudioManager.Instance?.SetPausedDucking(false);
                AudioManager.Instance?.PlayUIClick(0.8f);
            }
        }

        private void HandleLangChanged(GameLanguage l) => RefreshAllOpen();

        private void RefreshAllOpen()
        {
            if (IsForgeOpen) RefreshForge();
            if (IsQuestsOpen) RefreshQuests();
            if (IsBarracksOpen) RefreshBarracks();
            if (IsMapOpen) RefreshWorldMap();
        }

        private void ShowForgeMsg(string msg)
        {
            _feedbackTimer = 2.6f;
            if (forgeFeedbackText != null) forgeFeedbackText.text = msg;
        }

        private void RefreshForge()
        {
            var bs = BlacksmithSystem.Instance;
            var inv = InventorySystem.Instance;
            if (bs == null || inv == null) return;

            int gold = GameManager.Instance != null ? GameManager.Instance.Gold : 0;
            int wood = inv.GetItemCount("item_oak_timber");
            int ore = inv.GetItemCount("item_gold_ore");
            int koi = inv.GetItemCount("item_golden_koi");
            if (forgeMatSummaryText != null)
            {
                forgeMatSummaryText.text = L10n.Format("forge_mats_fmt", gold, wood, ore, koi);
            }

            // Weapon upgrade card
            var wCost = bs.GetUpgradeCost(bs.WeaponUpgradeLevel);
            if (forgeWeaponInfoText != null)
            {
                string wName = inv.EquippedWeapon != null ? inv.EquippedWeapon.LocalizedName : L10n.Get("eq_weapon");
                forgeWeaponInfoText.text = $"{wName}  +{bs.WeaponUpgradeLevel}\n+{bs.BonusUpgradeAttack} ATK · +{Mathf.RoundToInt(bs.BonusUpgradeCrit * 100f)}% CRIT";
            }
            if (forgeWeaponBtn != null)
            {
                bool maxW = bs.WeaponUpgradeLevel >= BlacksmithSystem.MaxUpgradeLevel;
                forgeWeaponBtn.interactable = !maxW && bs.CanAfford(wCost.gold, wCost.wood, wCost.ore, 0);
                if (forgeWeaponBtnLabel != null)
                    forgeWeaponBtnLabel.text = maxW ? L10n.Get("forge_max_short") : L10n.Format("forge_upg_cost_fmt", wCost.gold, wCost.wood, wCost.ore);
            }

            // Shield upgrade card
            var sCost = bs.GetUpgradeCost(bs.ShieldUpgradeLevel);
            if (forgeShieldInfoText != null)
            {
                string sName = inv.EquippedShield != null ? inv.EquippedShield.LocalizedName : L10n.Get("eq_shield");
                forgeShieldInfoText.text = $"{sName}  +{bs.ShieldUpgradeLevel}\n+{bs.BonusUpgradeMaxHp} HP · +{Mathf.RoundToInt(bs.BonusUpgradeGuard * 100f)}% BLOCK";
            }
            if (forgeShieldBtn != null)
            {
                bool maxS = bs.ShieldUpgradeLevel >= BlacksmithSystem.MaxUpgradeLevel;
                forgeShieldBtn.interactable = !maxS && bs.CanAfford(sCost.gold, sCost.wood, sCost.ore, 0);
                if (forgeShieldBtnLabel != null)
                    forgeShieldBtnLabel.text = maxS ? L10n.Get("forge_max_short") : L10n.Format("forge_upg_cost_fmt", sCost.gold, sCost.wood, sCost.ore);
            }

            // Recipes
            var recipes = bs.Recipes;
            for (int i = 0; i < craftButtons.Length; i++)
            {
                bool active = recipes != null && i < recipes.Count;
                craftButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                var r = recipes[i];
                if (craftIcons[i] != null) { craftIcons[i].sprite = r.resultItem.icon; craftIcons[i].color = r.resultItem.iconTint; }
                if (craftNames[i] != null)
                {
                    craftNames[i].text = r.resultCount > 1 ? $"{r.resultItem.LocalizedName} x{r.resultCount}" : r.resultItem.LocalizedName;
                    craftNames[i].color = r.resultItem.GetRarityColor();
                }
                if (craftCosts[i] != null)
                {
                    string costStr = $"{r.goldCost}G";
                    if (r.woodCost > 0) costStr += $" · {r.woodCost} {L10n.Get("mat_wood_short")}";
                    if (r.oreCost > 0) costStr += $" · {r.oreCost} {L10n.Get("mat_ore_short")}";
                    if (r.fishCost > 0) costStr += $" · {r.fishCost} {L10n.Get("mat_koi_short")}";
                    craftCosts[i].text = costStr;
                }
                craftButtons[i].interactable = bs.CanAfford(r.goldCost, r.woodCost, r.oreCost, r.fishCost);
            }
        }

        private void RefreshQuests()
        {
            var qs = QuestSystem.Instance;
            if (qs == null) return;
            var list = qs.Quests;
            for (int i = 0; i < questActionBtns.Length; i++)
            {
                bool active = i < list.Count;
                questActionBtns[i].transform.parent.gameObject.SetActive(active);
                if (!active) continue;
                var q = list[i];
                if (questAvatars[i] != null && q.giverAvatar != null) questAvatars[i].sprite = q.giverAvatar;
                if (questTitles[i] != null) questTitles[i].text = $"{q.LocalizedTitle}  ({q.currentCount}/{q.targetCount})";
                if (questDescs[i] != null) questDescs[i].text = q.LocalizedDialogue;
                if (questRewards[i] != null)
                {
                    string rw = $"{q.rewardGold}G";
                    if (q.rewardXp > 0) rw += $" · {q.rewardXp}XP";
                    if (q.rewardItem != null) rw += $" · {q.rewardItem.LocalizedName}";
                    questRewards[i].text = L10n.Format("quest_reward_fmt", rw);
                }

                questActionBtns[i].interactable = q.state == QuestState.Available || q.state == QuestState.ReadyToClaim;
                if (questActionLabels[i] != null)
                {
                    switch (q.state)
                    {
                        case QuestState.Available:    questActionLabels[i].text = L10n.Get("q_btn_accept"); break;
                        case QuestState.Active:       questActionLabels[i].text = L10n.Get("q_btn_active"); break;
                        case QuestState.ReadyToClaim: questActionLabels[i].text = L10n.Get("q_btn_claim"); break;
                        default:                      questActionLabels[i].text = L10n.Get("q_btn_done"); break;
                    }
                }
            }
        }

        private void OnQuestActionClicked(int index)
        {
            var qs = QuestSystem.Instance;
            if (qs == null || index < 0 || index >= qs.Quests.Count) return;
            if (qs.Quests[index].state == QuestState.Available) qs.AcceptQuest(index);
            else if (qs.Quests[index].state == QuestState.ReadyToClaim) qs.ClaimReward(index);
            RefreshQuests();
        }

        private void RefreshBarracks()
        {
            int gold = GameManager.Instance != null ? GameManager.Instance.Gold : 0;
            if (barracksGoldText != null) barracksGoldText.text = L10n.Format("shop_gold_fmt", gold);

            HeroClass cur = PlayerController.Instance != null ? PlayerController.Instance.CurrentClass : HeroClass.Warrior;
            for (int i = 0; i < classButtons.Length; i++)
            {
                bool isCurrent = (int)cur == i;
                classButtons[i].interactable = !isCurrent;
                if (classLabels[i] != null)
                {
                    string name = L10n.Get($"class_{i}_name");
                    string desc = L10n.Get($"class_{i}_desc");
                    string status = isCurrent ? L10n.Get("class_active") : L10n.Get("class_switch");
                    classLabels[i].text = $"{name}\n{desc}\n[{status}]";
                }
            }

            var cm = CompanionManager.Instance;
            for (int i = 0; i < companionButtons.Length; i++)
            {
                CompanionKind kind = (CompanionKind)i;
                bool hired = cm != null && cm.IsHired(kind);
                int cost = cm != null ? cm.GetHireCost(kind) : 60;
                companionButtons[i].interactable = !hired && gold >= cost;
                if (companionLabels[i] != null)
                {
                    string name = L10n.Get($"comp_{i}_name");
                    string desc = L10n.Get($"comp_{i}_desc");
                    string status = hired ? L10n.Get("comp_hired") : L10n.Format("comp_hire_fmt", cost);
                    companionLabels[i].text = $"{name}\n{desc}\n[{status}]";
                }
            }
        }

        private void RefreshWorldMap()
        {
            if (worldMapArea != null && worldMapPlayerDot != null && PlayerController.Instance != null)
            {
                Vector3 p = PlayerController.Instance.transform.position;
                Vector2 sz = worldMapArea.rect.size;
                float nx = Mathf.InverseLerp(-50f, 50f, p.x) - 0.5f;
                float ny = Mathf.InverseLerp(-40f, 40f, p.y) - 0.5f;
                worldMapPlayerDot.anchoredPosition = new Vector2(nx * sz.x, ny * sz.y);
            }

            if (worldMapHintText != null) worldMapHintText.text = L10n.Get("map_ft_hint");

            for (int i = 0; i < fastTravelButtons.Length && i < ZoneIds.Length; i++)
            {
                string zId = ZoneIds[i];
                bool unlocked = OpenWorldDirector.Instance != null && OpenWorldDirector.Instance.CanFastTravelTo(zId);
                fastTravelButtons[i].interactable = unlocked;
                if (fastTravelLabels[i] != null)
                {
                    string zName = L10n.Get($"zone_{zId}_name");
                    string tag = unlocked ? L10n.Get("map_travel") : L10n.Get("map_locked");
                    fastTravelLabels[i].text = $"{zName}\n({tag})";
                }
            }
        }

        private void OnFastTravelClicked(string zoneId)
        {
            if (OpenWorldDirector.Instance != null && OpenWorldDirector.Instance.FastTravelToZone(zoneId))
            {
                AudioManager.Instance?.PlayHeal(0.9f);
                CloseAll();
            }
        }
    }
}
