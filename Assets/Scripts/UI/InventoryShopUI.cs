using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;

namespace TinySwordsARPG.UI
{
    public class InventoryShopUI : MonoBehaviour
    {
        public static InventoryShopUI Instance { get; private set; }

        public bool IsBagOpen => bagPanelRoot != null && bagPanelRoot.activeSelf;
        public bool IsShopOpen => shopPanelRoot != null && shopPanelRoot.activeSelf;
        public bool IsAnyOpen => IsBagOpen || IsShopOpen;

        [Header("Bag Panel")]
        [SerializeField] private GameObject bagPanelRoot;
        [SerializeField] private Button bagCloseButton;
        [SerializeField] private Text bagGoldText;
        [SerializeField] private Text heroStatsText;
        [SerializeField] private Button equipWeaponBtn;
        [SerializeField] private Image equipWeaponIcon;
        [SerializeField] private Text equipWeaponLabel;
        [SerializeField] private Button equipShieldBtn;
        [SerializeField] private Image equipShieldIcon;
        [SerializeField] private Text equipShieldLabel;
        [SerializeField] private Button equipAccessoryBtn;
        [SerializeField] private Image equipAccessoryIcon;
        [SerializeField] private Text equipAccessoryLabel;
        [SerializeField] private Button[] bagSlotButtons;
        [SerializeField] private Image[] bagSlotRims;
        [SerializeField] private Image[] bagSlotIcons;
        [SerializeField] private Text[] bagSlotCounts;
        [SerializeField] private Image bagDetailIcon;
        [SerializeField] private Text bagDetailName;
        [SerializeField] private Text bagDetailMeta;
        [SerializeField] private Text bagDetailStats;
        [SerializeField] private Text bagDetailDesc;
        [SerializeField] private Button bagActionBtn;
        [SerializeField] private Text bagActionBtnLabel;
        [SerializeField] private Button bagDropBtn;
        [SerializeField] private Text bagFeedbackText;

        [Header("Shop Panel")]
        [SerializeField] private GameObject shopPanelRoot;
        [SerializeField] private Button shopCloseButton;
        [SerializeField] private Text shopGoldText;
        [SerializeField] private Button shopBuyTabBtn;
        [SerializeField] private Button shopSellTabBtn;
        [SerializeField] private Button shopSellAllMatBtn;
        [SerializeField] private Button[] shopEntryButtons;
        [SerializeField] private Image[] shopEntryRims;
        [SerializeField] private Image[] shopEntryIcons;
        [SerializeField] private Text[] shopEntryNames;
        [SerializeField] private Text[] shopEntryPrices;
        [SerializeField] private Image shopDetailIcon;
        [SerializeField] private Text shopDetailName;
        [SerializeField] private Text shopDetailMeta;
        [SerializeField] private Text shopDetailStats;
        [SerializeField] private Text shopDetailDesc;
        [SerializeField] private Button shopConfirmBtn;
        [SerializeField] private Text shopConfirmBtnLabel;
        [SerializeField] private Text shopFeedbackText;

        private int _selectedBagSlot = -1;
        private bool _shopInSellMode = false;
        private int _selectedShopIndex = -1;
        private readonly List<int> _sellableBagIndices = new List<int>();
        private float _feedbackTimer;

        private void Awake()
        {
            Instance = this;
        }

        public void BindBagReferences(
            GameObject root, Button closeBtn, Text goldTxt, Text statsTxt,
            Button eqWBtn, Image eqWIcon, Text eqWLbl,
            Button eqSBtn, Image eqSIcon, Text eqSLbl,
            Button eqABtn, Image eqAIcon, Text eqALbl,
            Button[] slotBtns, Image[] slotRims, Image[] slotIcons, Text[] slotCounts,
            Image detIcon, Text detName, Text detMeta, Text detStats, Text detDesc,
            Button actBtn, Text actLbl, Button dropBtn, Text feedbackTxt)
        {
            bagPanelRoot = root;
            bagCloseButton = closeBtn;
            bagGoldText = goldTxt;
            heroStatsText = statsTxt;
            equipWeaponBtn = eqWBtn; equipWeaponIcon = eqWIcon; equipWeaponLabel = eqWLbl;
            equipShieldBtn = eqSBtn; equipShieldIcon = eqSIcon; equipShieldLabel = eqSLbl;
            equipAccessoryBtn = eqABtn; equipAccessoryIcon = eqAIcon; equipAccessoryLabel = eqALbl;
            bagSlotButtons = slotBtns;
            bagSlotRims = slotRims;
            bagSlotIcons = slotIcons;
            bagSlotCounts = slotCounts;
            bagDetailIcon = detIcon;
            bagDetailName = detName;
            bagDetailMeta = detMeta;
            bagDetailStats = detStats;
            bagDetailDesc = detDesc;
            bagActionBtn = actBtn;
            bagActionBtnLabel = actLbl;
            bagDropBtn = dropBtn;
            bagFeedbackText = feedbackTxt;
        }

        public void BindShopReferences(
            GameObject root, Button closeBtn, Text goldTxt,
            Button buyTab, Button sellTab, Button sellAllBtn,
            Button[] entryBtns, Image[] entryRims, Image[] entryIcons, Text[] entryNames, Text[] entryPrices,
            Image detIcon, Text detName, Text detMeta, Text detStats, Text detDesc,
            Button confirmBtn, Text confirmLbl, Text feedbackTxt)
        {
            shopPanelRoot = root;
            shopCloseButton = closeBtn;
            shopGoldText = goldTxt;
            shopBuyTabBtn = buyTab;
            shopSellTabBtn = sellTab;
            shopSellAllMatBtn = sellAllBtn;
            shopEntryButtons = entryBtns;
            shopEntryRims = entryRims;
            shopEntryIcons = entryIcons;
            shopEntryNames = entryNames;
            shopEntryPrices = entryPrices;
            shopDetailIcon = detIcon;
            shopDetailName = detName;
            shopDetailMeta = detMeta;
            shopDetailStats = detStats;
            shopDetailDesc = detDesc;
            shopConfirmBtn = confirmBtn;
            shopConfirmBtnLabel = confirmLbl;
            shopFeedbackText = feedbackTxt;
        }

        private void Start()
        {
            if (bagCloseButton != null) bagCloseButton.onClick.AddListener(CloseAll);
            if (shopCloseButton != null) shopCloseButton.onClick.AddListener(CloseAll);

            if (equipWeaponBtn != null) equipWeaponBtn.onClick.AddListener(() => InventorySystem.Instance?.UnequipSlot(ItemCategory.Weapon));
            if (equipShieldBtn != null) equipShieldBtn.onClick.AddListener(() => InventorySystem.Instance?.UnequipSlot(ItemCategory.Shield));
            if (equipAccessoryBtn != null) equipAccessoryBtn.onClick.AddListener(() => InventorySystem.Instance?.UnequipSlot(ItemCategory.Accessory));

            if (bagSlotButtons != null)
            {
                for (int i = 0; i < bagSlotButtons.Length; i++)
                {
                    int captured = i;
                    bagSlotButtons[i].onClick.AddListener(() => SelectBagSlot(captured));
                }
            }

            if (bagActionBtn != null) bagActionBtn.onClick.AddListener(OnBagActionClicked);
            if (bagDropBtn != null) bagDropBtn.onClick.AddListener(OnBagDropClicked);

            if (shopBuyTabBtn != null) shopBuyTabBtn.onClick.AddListener(() => SetShopMode(false));
            if (shopSellTabBtn != null) shopSellTabBtn.onClick.AddListener(() => SetShopMode(true));
            if (shopSellAllMatBtn != null) shopSellAllMatBtn.onClick.AddListener(() => InventorySystem.Instance?.SellAllMaterials());
            if (shopConfirmBtn != null) shopConfirmBtn.onClick.AddListener(OnShopConfirmClicked);

            if (shopEntryButtons != null)
            {
                for (int i = 0; i < shopEntryButtons.Length; i++)
                {
                    int captured = i;
                    shopEntryButtons[i].onClick.AddListener(() => SelectShopEntry(captured));
                }
            }

            if (InventorySystem.Instance != null)
            {
                InventorySystem.Instance.OnInventoryChanged += RefreshAll;
                InventorySystem.Instance.OnEquipmentChanged += RefreshAll;
                InventorySystem.Instance.OnInventoryMessage += ShowFeedback;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStatsChanged += HandleStatsChanged;
            }

            if (bagPanelRoot != null) bagPanelRoot.SetActive(false);
            if (shopPanelRoot != null) shopPanelRoot.SetActive(false);
        }

        private void OnDestroy()
        {
            if (InventorySystem.Instance != null)
            {
                InventorySystem.Instance.OnInventoryChanged -= RefreshAll;
                InventorySystem.Instance.OnEquipmentChanged -= RefreshAll;
                InventorySystem.Instance.OnInventoryMessage -= ShowFeedback;
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStatsChanged -= HandleStatsChanged;
            }
        }

        private void Update()
        {
            if (_feedbackTimer > 0f)
            {
                _feedbackTimer -= Time.unscaledDeltaTime;
                if (_feedbackTimer <= 0f)
                {
                    if (bagFeedbackText != null) bagFeedbackText.text = "";
                    if (shopFeedbackText != null) shopFeedbackText.text = "";
                }
            }

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (Input.GetKeyDown(KeyCode.B) || Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab))
            {
                if (IsBagOpen) CloseAll();
                else OpenBag();
            }
        }

        public void OpenBag()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
            if (shopPanelRoot != null) shopPanelRoot.SetActive(false);
            if (bagPanelRoot != null) bagPanelRoot.SetActive(true);
            Time.timeScale = 0f;
            AudioManager.Instance?.SetPausedDucking(true);
            AudioManager.Instance?.PlayUIClick();
            RefreshBag();
        }

        public void OpenShop()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
            if (bagPanelRoot != null) bagPanelRoot.SetActive(false);
            if (shopPanelRoot != null) shopPanelRoot.SetActive(true);
            _shopInSellMode = false;
            _selectedShopIndex = 0;
            Time.timeScale = 0f;
            AudioManager.Instance?.SetPausedDucking(true);
            AudioManager.Instance?.PlayUIClick();
            RefreshShop();
        }

        public void CloseAll()
        {
            bool wasOpen = IsAnyOpen;
            if (bagPanelRoot != null) bagPanelRoot.SetActive(false);
            if (shopPanelRoot != null) shopPanelRoot.SetActive(false);
            if (wasOpen && GameManager.Instance != null && GameManager.Instance.State == GameState.Playing)
            {
                Time.timeScale = 1f;
                AudioManager.Instance?.SetPausedDucking(false);
                AudioManager.Instance?.PlayUIClick(0.8f);
            }
        }

        private void HandleStatsChanged(int score, int gold, int kills)
        {
            if (IsAnyOpen) RefreshAll();
        }

        private void RefreshAll()
        {
            if (IsBagOpen) RefreshBag();
            if (IsShopOpen) RefreshShop();
        }

        private void ShowFeedback(string msg)
        {
            _feedbackTimer = 2.6f;
            if (bagFeedbackText != null) bagFeedbackText.text = msg;
            if (shopFeedbackText != null) shopFeedbackText.text = msg;
        }

        // ---------------- BAG RENDER ----------------
        private void RefreshBag()
        {
            var inv = InventorySystem.Instance;
            if (inv == null) return;

            int gold = GameManager.Instance != null ? GameManager.Instance.Gold : 0;
            if (bagGoldText != null) bagGoldText.text = $"{gold} G";

            // Hero stats summary
            if (heroStatsText != null && PlayerController.Instance != null)
            {
                var p = PlayerController.Instance;
                int lv = GameManager.Instance != null ? GameManager.Instance.Level : 1;
                heroStatsText.text =
                    $"HERO LV.{lv}\n" +
                    $"ATK:   {p.EffectiveAttack1} (+{inv.BonusAttack})\n" +
                    $"HP:    {p.Health.CurrentHp} / {p.Health.MaxHp}\n" +
                    $"CRIT:  {Mathf.RoundToInt(p.EffectiveCritChance * 100f)}%\n" +
                    $"SPD:   {p.EffectiveMoveSpeed:0.0}\n" +
                    $"BLOCK: {Mathf.RoundToInt(p.EffectiveGuardReduction * 100f)}%";
            }

            SetEquipSlotVisual(equipWeaponIcon, equipWeaponLabel, inv.EquippedWeapon, "WEAPON");
            SetEquipSlotVisual(equipShieldIcon, equipShieldLabel, inv.EquippedShield, "SHIELD");
            SetEquipSlotVisual(equipAccessoryIcon, equipAccessoryLabel, inv.EquippedAccessory, "CHARM");

            // Auto-select first non-empty slot if needed
            if (_selectedBagSlot < 0 || _selectedBagSlot >= inv.BagSlots.Length || inv.BagSlots[_selectedBagSlot].IsEmpty)
            {
                _selectedBagSlot = -1;
                for (int i = 0; i < inv.BagSlots.Length; i++)
                {
                    if (!inv.BagSlots[i].IsEmpty) { _selectedBagSlot = i; break; }
                }
            }

            for (int i = 0; i < bagSlotButtons.Length; i++)
            {
                InventorySlot slot = i < inv.BagSlots.Length ? inv.BagSlots[i] : null;
                bool hasItem = slot != null && !slot.IsEmpty;
                if (bagSlotIcons[i] != null)
                {
                    bagSlotIcons[i].enabled = hasItem;
                    if (hasItem)
                    {
                        bagSlotIcons[i].sprite = slot.item.icon;
                        bagSlotIcons[i].color = slot.item.iconTint;
                    }
                }
                if (bagSlotCounts[i] != null)
                {
                    bagSlotCounts[i].text = hasItem && slot.count > 1 ? $"x{slot.count}" : "";
                }
                if (bagSlotRims[i] != null)
                {
                    if (i == _selectedBagSlot)
                        bagSlotRims[i].color = new Color(1f, 0.88f, 0.28f, 1f);
                    else if (hasItem)
                        bagSlotRims[i].color = slot.item.GetRarityColor();
                    else
                        bagSlotRims[i].color = new Color(0.28f, 0.22f, 0.18f, 0.7f);
                }
            }

            RefreshBagDetail();
        }

        private void SetEquipSlotVisual(Image iconImg, Text label, ItemData item, string fallback)
        {
            if (iconImg != null)
            {
                iconImg.enabled = item != null && item.icon != null;
                if (item != null)
                {
                    iconImg.sprite = item.icon;
                    iconImg.color = item.iconTint;
                }
            }
            if (label != null)
            {
                label.text = item != null ? item.displayName : $"Empty {fallback}";
                label.color = item != null ? item.GetRarityColor() : new Color(0.65f, 0.62f, 0.58f);
            }
        }

        private void SelectBagSlot(int idx)
        {
            _selectedBagSlot = idx;
            AudioManager.Instance?.PlayUIClick(0.7f);
            RefreshBag();
        }

        private void RefreshBagDetail()
        {
            var inv = InventorySystem.Instance;
            InventorySlot slot = (_selectedBagSlot >= 0 && inv != null && _selectedBagSlot < inv.BagSlots.Length) ? inv.BagSlots[_selectedBagSlot] : null;
            bool hasItem = slot != null && !slot.IsEmpty;

            if (bagDetailIcon != null)
            {
                bagDetailIcon.enabled = hasItem;
                if (hasItem) { bagDetailIcon.sprite = slot.item.icon; bagDetailIcon.color = slot.item.iconTint; }
            }

            if (!hasItem)
            {
                if (bagDetailName != null) { bagDetailName.text = "SELECT AN ITEM"; bagDetailName.color = new Color(0.35f, 0.30f, 0.25f); }
                if (bagDetailMeta != null) bagDetailMeta.text = "Click a bag slot to inspect, equip, or consume.";
                if (bagDetailStats != null) bagDetailStats.text = "";
                if (bagDetailDesc != null) bagDetailDesc.text = "Tip: Press 1 for Roast Meat, 2 for Elixir during battle.";
                if (bagActionBtn != null) bagActionBtn.interactable = false;
                if (bagActionBtnLabel != null) bagActionBtnLabel.text = "USE / EQUIP";
                if (bagDropBtn != null) bagDropBtn.interactable = false;
                return;
            }

            ItemData item = slot.item;
            if (bagDetailName != null) { bagDetailName.text = item.displayName; bagDetailName.color = item.GetRarityColor(); }
            if (bagDetailMeta != null) bagDetailMeta.text = $"{item.rarity.ToString().ToUpper()} {item.category.ToString().ToUpper()}   ·   SELL: {item.sellPrice}G";
            if (bagDetailStats != null) bagDetailStats.text = item.GetStatsSummary();
            if (bagDetailDesc != null) bagDetailDesc.text = item.description;

            bool usable = item.IsEquipment || item.category == ItemCategory.Consumable;
            if (bagActionBtn != null) bagActionBtn.interactable = usable;
            if (bagActionBtnLabel != null)
            {
                bagActionBtnLabel.text = item.IsEquipment ? "EQUIP GEAR" : (item.category == ItemCategory.Consumable ? "USE ITEM" : "SELL AT SHOP");
            }
            if (bagDropBtn != null) bagDropBtn.interactable = true;
        }

        private void OnBagActionClicked()
        {
            if (_selectedBagSlot >= 0)
            {
                InventorySystem.Instance?.UseOrEquipSlot(_selectedBagSlot);
            }
        }

        private void OnBagDropClicked()
        {
            if (_selectedBagSlot >= 0)
            {
                InventorySystem.Instance?.DropSlot(_selectedBagSlot);
            }
        }

        // ---------------- SHOP RENDER ----------------
        private void SetShopMode(bool sellMode)
        {
            _shopInSellMode = sellMode;
            _selectedShopIndex = 0;
            AudioManager.Instance?.PlayUIClick();
            RefreshShop();
        }

        private void RefreshShop()
        {
            var inv = InventorySystem.Instance;
            if (inv == null) return;

            int gold = GameManager.Instance != null ? GameManager.Instance.Gold : 0;
            if (shopGoldText != null) shopGoldText.text = $"YOUR GOLD:  {gold} G";

            _sellableBagIndices.Clear();
            if (_shopInSellMode)
            {
                for (int i = 0; i < inv.BagSlots.Length; i++)
                {
                    if (!inv.BagSlots[i].IsEmpty) _sellableBagIndices.Add(i);
                }
            }

            int totalEntries = _shopInSellMode ? _sellableBagIndices.Count : (inv.ShopCatalog != null ? inv.ShopCatalog.Length : 0);
            if (_selectedShopIndex >= totalEntries) _selectedShopIndex = totalEntries > 0 ? 0 : -1;
            if (_selectedShopIndex < 0 && totalEntries > 0) _selectedShopIndex = 0;

            for (int i = 0; i < shopEntryButtons.Length; i++)
            {
                bool active = i < totalEntries;
                shopEntryButtons[i].gameObject.SetActive(active);
                if (!active) continue;

                ItemData item = _shopInSellMode ? inv.BagSlots[_sellableBagIndices[i]].item : inv.ShopCatalog[i];
                int qty = _shopInSellMode ? inv.BagSlots[_sellableBagIndices[i]].count : 1;
                int price = _shopInSellMode ? item.sellPrice : item.buyPrice;

                if (shopEntryIcons[i] != null)
                {
                    shopEntryIcons[i].sprite = item.icon;
                    shopEntryIcons[i].color = item.iconTint;
                }
                if (shopEntryNames[i] != null)
                {
                    shopEntryNames[i].text = qty > 1 ? $"{item.displayName} (x{qty})" : item.displayName;
                    shopEntryNames[i].color = item.GetRarityColor();
                }
                if (shopEntryPrices[i] != null)
                {
                    shopEntryPrices[i].text = _shopInSellMode ? $"+{price} G" : $"{price} G";
                    bool affordable = _shopInSellMode || gold >= price;
                    shopEntryPrices[i].color = affordable ? new Color(1f, 0.88f, 0.35f) : new Color(1f, 0.42f, 0.38f);
                }
                if (shopEntryRims[i] != null)
                {
                    shopEntryRims[i].color = i == _selectedShopIndex ? new Color(1f, 0.88f, 0.28f, 1f) : new Color(0.26f, 0.20f, 0.16f, 0.85f);
                }
            }

            RefreshShopDetail(gold);
        }

        private void SelectShopEntry(int idx)
        {
            _selectedShopIndex = idx;
            AudioManager.Instance?.PlayUIClick(0.75f);
            RefreshShop();
        }

        private void RefreshShopDetail(int gold)
        {
            var inv = InventorySystem.Instance;
            ItemData item = null;
            if (_selectedShopIndex >= 0 && inv != null)
            {
                if (_shopInSellMode && _selectedShopIndex < _sellableBagIndices.Count)
                    item = inv.BagSlots[_sellableBagIndices[_selectedShopIndex]].item;
                else if (!_shopInSellMode && inv.ShopCatalog != null && _selectedShopIndex < inv.ShopCatalog.Length)
                    item = inv.ShopCatalog[_selectedShopIndex];
            }

            if (shopDetailIcon != null)
            {
                shopDetailIcon.enabled = item != null;
                if (item != null) { shopDetailIcon.sprite = item.icon; shopDetailIcon.color = item.iconTint; }
            }

            if (item == null)
            {
                if (shopDetailName != null) { shopDetailName.text = _shopInSellMode ? "BAG IS EMPTY" : "MERCHANT BARNABY"; shopDetailName.color = new Color(0.35f, 0.30f, 0.25f); }
                if (shopDetailMeta != null) shopDetailMeta.text = "Browse weapons, shields, potions & sell loot.";
                if (shopDetailStats != null) shopDetailStats.text = "";
                if (shopDetailDesc != null) shopDetailDesc.text = "Tip: Chop trees in Emerald Timberwoods or mine Gold Stones in Sunlit Goldfields to earn Gold fast!";
                if (shopConfirmBtn != null) shopConfirmBtn.interactable = false;
                if (shopConfirmBtnLabel != null) shopConfirmBtnLabel.text = _shopInSellMode ? "SELL" : "BUY";
                return;
            }

            if (shopDetailName != null) { shopDetailName.text = item.displayName; shopDetailName.color = item.GetRarityColor(); }
            if (shopDetailMeta != null) shopDetailMeta.text = $"{item.rarity.ToString().ToUpper()} {item.category.ToString().ToUpper()}";
            if (shopDetailStats != null) shopDetailStats.text = item.GetStatsSummary();
            if (shopDetailDesc != null) shopDetailDesc.text = item.description;

            if (_shopInSellMode)
            {
                if (shopConfirmBtn != null) shopConfirmBtn.interactable = true;
                if (shopConfirmBtnLabel != null) shopConfirmBtnLabel.text = $"SELL FOR +{item.sellPrice} G";
            }
            else
            {
                bool canBuy = gold >= item.buyPrice;
                if (shopConfirmBtn != null) shopConfirmBtn.interactable = canBuy;
                if (shopConfirmBtnLabel != null) shopConfirmBtnLabel.text = canBuy ? $"BUY FOR {item.buyPrice} G" : $"NEED {item.buyPrice} G";
            }
        }

        private void OnShopConfirmClicked()
        {
            var inv = InventorySystem.Instance;
            if (inv == null || _selectedShopIndex < 0) return;

            if (_shopInSellMode)
            {
                if (_selectedShopIndex < _sellableBagIndices.Count)
                {
                    inv.SellSlot(_sellableBagIndices[_selectedShopIndex]);
                }
            }
            else if (inv.ShopCatalog != null && _selectedShopIndex < inv.ShopCatalog.Length)
            {
                inv.BuyItem(inv.ShopCatalog[_selectedShopIndex]);
            }
        }
    }
}
