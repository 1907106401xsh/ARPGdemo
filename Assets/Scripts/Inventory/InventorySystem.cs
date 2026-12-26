using System;
using System.Collections.Generic;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Player;

namespace TinySwordsARPG.Inventory
{
    [Serializable]
    public class InventorySlot
    {
        public ItemData item;
        public int count;

        public bool IsEmpty => item == null || count <= 0;

        public void Clear()
        {
            item = null;
            count = 0;
        }
    }

    public class InventorySystem : MonoBehaviour
    {
        public static InventorySystem Instance { get; private set; }

        public const int BagCapacity = 20;

        [Header("Catalog & Defaults")]
        [SerializeField] private ItemData starterWeapon;
        [SerializeField] private ItemData starterConsumable;
        [SerializeField] private ItemData[] shopCatalog;
        [SerializeField] private ItemData[] allItemsDatabase;

        public InventorySlot[] BagSlots { get; private set; }
        public ItemData EquippedWeapon { get; private set; }
        public ItemData EquippedShield { get; private set; }
        public ItemData EquippedAccessory { get; private set; }
        public ItemData[] ShopCatalog => shopCatalog;

        // Computed equipment bonuses
        public int BonusAttack { get; private set; }
        public int BonusMaxHp { get; private set; }
        public float BonusMoveSpeed { get; private set; }
        public float BonusCritChance { get; private set; }
        public float BonusGuardReduction { get; private set; }
        public int BonusGoldOnKill { get; private set; }

        public event Action OnInventoryChanged;
        public event Action OnEquipmentChanged;
        public event Action<string> OnInventoryMessage;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BagSlots = new InventorySlot[BagCapacity];
            for (int i = 0; i < BagCapacity; i++) BagSlots[i] = new InventorySlot();
        }

        private void Start()
        {
            if (starterWeapon != null)
            {
                EquippedWeapon = starterWeapon;
            }
            if (starterConsumable != null)
            {
                AddItem(starterConsumable, 2, silent: true);
            }
            RecalculateStats();
            OnInventoryChanged?.Invoke();
            OnEquipmentChanged?.Invoke();
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                UseFirstConsumableById("item_roast_meat");
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                UseFirstConsumableById("item_monk_elixir");
            }
        }

        public void ConfigureCatalog(ItemData defaultWeapon, ItemData defaultMeat, ItemData[] catalog, ItemData[] allItems = null)
        {
            starterWeapon = defaultWeapon;
            starterConsumable = defaultMeat;
            shopCatalog = catalog;
            allItemsDatabase = allItems ?? catalog;
        }

        public ItemData FindItemById(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            if (allItemsDatabase != null)
            {
                for (int i = 0; i < allItemsDatabase.Length; i++)
                    if (allItemsDatabase[i] != null && allItemsDatabase[i].itemId == itemId) return allItemsDatabase[i];
            }
            if (shopCatalog != null)
            {
                for (int i = 0; i < shopCatalog.Length; i++)
                    if (shopCatalog[i] != null && shopCatalog[i].itemId == itemId) return shopCatalog[i];
            }
            if (starterWeapon != null && starterWeapon.itemId == itemId) return starterWeapon;
            if (starterConsumable != null && starterConsumable.itemId == itemId) return starterConsumable;
            return null;
        }

        public bool ConsumeItemById(string itemId, int amount)
        {
            if (GetItemCount(itemId) < amount) return false;
            int rem = amount;
            for (int i = 0; i < BagCapacity && rem > 0; i++)
            {
                if (!BagSlots[i].IsEmpty && BagSlots[i].item.itemId == itemId)
                {
                    int take = Mathf.Min(rem, BagSlots[i].count);
                    BagSlots[i].count -= take;
                    rem -= take;
                    if (BagSlots[i].count <= 0) BagSlots[i].Clear();
                }
            }
            OnInventoryChanged?.Invoke();
            return true;
        }

        public void ForceRecalculateEquipment()
        {
            RecalculateStats();
            OnEquipmentChanged?.Invoke();
        }

        public void RestoreFromSave(GameSaveData data)
        {
            if (data == null) return;
            for (int i = 0; i < BagCapacity; i++) BagSlots[i].Clear();
            EquippedWeapon = FindItemById(data.equippedWeaponId) ?? starterWeapon;
            EquippedShield = FindItemById(data.equippedShieldId);
            EquippedAccessory = FindItemById(data.equippedAccessoryId);
            if (data.bagSlots != null)
            {
                for (int i = 0; i < data.bagSlots.Count && i < BagCapacity; i++)
                {
                    ItemData item = FindItemById(data.bagSlots[i].itemId);
                    if (item != null && data.bagSlots[i].count > 0)
                    {
                        BagSlots[i].item = item;
                        BagSlots[i].count = data.bagSlots[i].count;
                    }
                }
            }
            RecalculateStats();
            OnInventoryChanged?.Invoke();
            OnEquipmentChanged?.Invoke();
        }

        public bool AddItem(ItemData item, int amount = 1, bool silent = false)
        {
            if (item == null || amount <= 0) return false;
            int remaining = amount;

            // Stack into existing slots first
            if (item.maxStack > 1)
            {
                for (int i = 0; i < BagCapacity && remaining > 0; i++)
                {
                    if (!BagSlots[i].IsEmpty && BagSlots[i].item == item && BagSlots[i].count < item.maxStack)
                    {
                        int add = Mathf.Min(remaining, item.maxStack - BagSlots[i].count);
                        BagSlots[i].count += add;
                        remaining -= add;
                    }
                }
            }

            // Fill empty slots
            for (int i = 0; i < BagCapacity && remaining > 0; i++)
            {
                if (BagSlots[i].IsEmpty)
                {
                    int add = Mathf.Min(remaining, Mathf.Max(1, item.maxStack));
                    BagSlots[i].item = item;
                    BagSlots[i].count = add;
                    remaining -= add;
                }
            }

            bool addedAny = remaining < amount;
            if (addedAny)
            {
                OnInventoryChanged?.Invoke();
                if (!silent)
                {
                    int added = amount - remaining;
                    OnInventoryMessage?.Invoke($"+{added} {item.LocalizedName}");
                }
            }
            else if (!silent)
            {
                OnInventoryMessage?.Invoke(L10n.Get("msg_bag_full"));
            }

            return remaining == 0;
        }

        public int GetItemCount(string itemId)
        {
            int total = 0;
            if (BagSlots == null) return 0;
            for (int i = 0; i < BagCapacity; i++)
            {
                if (!BagSlots[i].IsEmpty && BagSlots[i].item.itemId == itemId)
                {
                    total += BagSlots[i].count;
                }
            }
            return total;
        }

        public bool UseOrEquipSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= BagCapacity) return false;
            InventorySlot slot = BagSlots[slotIndex];
            if (slot.IsEmpty) return false;

            ItemData item = slot.item;
            if (item.IsEquipment)
            {
                ItemData previous = SwapEquipment(item);
                slot.Clear();
                if (previous != null)
                {
                    slot.item = previous;
                    slot.count = 1;
                }
                RecalculateStats();
                AudioManager.Instance?.PlayUIClick(1.0f);
                OnInventoryChanged?.Invoke();
                OnEquipmentChanged?.Invoke();
                OnInventoryMessage?.Invoke(L10n.Format("msg_equipped_fmt", item.LocalizedName));
                return true;
            }

            if (item.category == ItemCategory.Consumable)
            {
                if (ApplyConsumable(item))
                {
                    slot.count--;
                    if (slot.count <= 0) slot.Clear();
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            return false;
        }

        public bool UseFirstConsumableById(string itemId)
        {
            for (int i = 0; i < BagCapacity; i++)
            {
                if (!BagSlots[i].IsEmpty && BagSlots[i].item.itemId == itemId)
                {
                    return UseOrEquipSlot(i);
                }
            }
            return false;
        }

        public bool UnequipSlot(ItemCategory category)
        {
            ItemData current = GetEquipped(category);
            if (current == null) return false;

            if (!AddItem(current, 1, silent: true))
            {
                OnInventoryMessage?.Invoke(L10n.Get("msg_bag_full"));
                return false;
            }

            SetEquipped(category, null);
            RecalculateStats();
            AudioManager.Instance?.PlayUIClick();
            OnInventoryChanged?.Invoke();
            OnEquipmentChanged?.Invoke();
            return true;
        }

        public bool BuyItem(ItemData item)
        {
            if (item == null || GameManager.Instance == null) return false;
            if (GameManager.Instance.Gold < item.buyPrice)
            {
                OnInventoryMessage?.Invoke(L10n.Get("msg_no_gold"));
                AudioManager.Instance?.PlayUIClick(0.5f);
                return false;
            }

            if (!HasSpaceFor(item, 1))
            {
                OnInventoryMessage?.Invoke(L10n.Get("msg_bag_full"));
                return false;
            }

            GameManager.Instance.SpendGold(item.buyPrice);
            AddItem(item, 1, silent: true);
            AudioManager.Instance?.PlayPickupGold(1.0f);
            OnInventoryMessage?.Invoke(L10n.Format("msg_bought_fmt", item.LocalizedName));
            return true;
        }

        public bool SellSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= BagCapacity || GameManager.Instance == null) return false;
            InventorySlot slot = BagSlots[slotIndex];
            if (slot.IsEmpty) return false;

            ItemData item = slot.item;
            int earn = Mathf.Max(1, item.sellPrice);
            slot.count--;
            if (slot.count <= 0) slot.Clear();

            GameManager.Instance.AddGold(earn, grantXp: false);
            AudioManager.Instance?.PlayPickupGold(0.9f);
            OnInventoryChanged?.Invoke();
            OnInventoryMessage?.Invoke(L10n.Format("msg_sold_fmt", item.LocalizedName, earn));
            return true;
        }

        public int SellAllMaterials()
        {
            if (GameManager.Instance == null) return 0;
            int totalGold = 0;
            int totalItems = 0;
            for (int i = 0; i < BagCapacity; i++)
            {
                if (!BagSlots[i].IsEmpty && BagSlots[i].item.category == ItemCategory.Material)
                {
                    totalGold += Mathf.Max(1, BagSlots[i].item.sellPrice) * BagSlots[i].count;
                    totalItems += BagSlots[i].count;
                    BagSlots[i].Clear();
                }
            }

            if (totalGold > 0)
            {
                GameManager.Instance.AddGold(totalGold, grantXp: false);
                AudioManager.Instance?.PlayPickupGold(1.1f);
                OnInventoryChanged?.Invoke();
                OnInventoryMessage?.Invoke(L10n.Format("msg_sold_all_fmt", totalItems, totalGold));
            }
            else
            {
                OnInventoryMessage?.Invoke(L10n.Get("msg_no_mat"));
            }
            return totalGold;
        }

        public bool DropSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= BagCapacity) return false;
            if (BagSlots[slotIndex].IsEmpty) return false;
            string name = BagSlots[slotIndex].item.LocalizedName;
            BagSlots[slotIndex].Clear();
            AudioManager.Instance?.PlayUIClick(0.7f);
            OnInventoryChanged?.Invoke();
            OnInventoryMessage?.Invoke(L10n.Format("msg_dropped_fmt", name));
            return true;
        }

        public ItemData GetEquipped(ItemCategory cat)
        {
            switch (cat)
            {
                case ItemCategory.Weapon: return EquippedWeapon;
                case ItemCategory.Shield: return EquippedShield;
                case ItemCategory.Accessory: return EquippedAccessory;
                default: return null;
            }
        }

        private void SetEquipped(ItemCategory cat, ItemData item)
        {
            switch (cat)
            {
                case ItemCategory.Weapon: EquippedWeapon = item; break;
                case ItemCategory.Shield: EquippedShield = item; break;
                case ItemCategory.Accessory: EquippedAccessory = item; break;
            }
        }

        private ItemData SwapEquipment(ItemData newItem)
        {
            ItemData prev = GetEquipped(newItem.category);
            SetEquipped(newItem.category, newItem);
            return prev;
        }

        private bool HasSpaceFor(ItemData item, int amount)
        {
            int rem = amount;
            if (item.maxStack > 1)
            {
                for (int i = 0; i < BagCapacity && rem > 0; i++)
                {
                    if (!BagSlots[i].IsEmpty && BagSlots[i].item == item && BagSlots[i].count < item.maxStack)
                    {
                        rem -= (item.maxStack - BagSlots[i].count);
                    }
                }
            }
            for (int i = 0; i < BagCapacity && rem > 0; i++)
            {
                if (BagSlots[i].IsEmpty) rem -= Mathf.Max(1, item.maxStack);
            }
            return rem <= 0;
        }

        private bool ApplyConsumable(ItemData item)
        {
            PlayerController player = PlayerController.Instance;
            if (player == null || !player.Health.IsAlive) return false;

            if (item.healAmount > 0 && player.Health.CurrentHp >= player.Health.MaxHp && !item.resetSkillCooldowns)
            {
                OnInventoryMessage?.Invoke(L10n.Get("msg_hp_full"));
                return false;
            }

            if (item.healAmount > 0)
            {
                player.Health.Heal(item.healAmount);
            }
            if (item.resetSkillCooldowns)
            {
                player.ResetCooldowns();
                FloatingDamageText.Spawn(player.transform.position + new Vector3(0f, 1.0f, 0f), L10n.Get("fx_skills_ready"), new Color(0.55f, 0.92f, 1f), 1.1f);
            }

            AudioManager.Instance?.PlayPickupMeat();
            return true;
        }

        private void RecalculateStats()
        {
            int oldBonusHp = BonusMaxHp;

            BonusAttack = 0;
            BonusMaxHp = 0;
            BonusMoveSpeed = 0f;
            BonusCritChance = 0f;
            BonusGuardReduction = 0f;
            BonusGoldOnKill = 0;

            ApplyEquipItem(EquippedWeapon);
            ApplyEquipItem(EquippedShield);
            ApplyEquipItem(EquippedAccessory);

            if (BlacksmithSystem.Instance != null)
            {
                BonusAttack += BlacksmithSystem.Instance.BonusUpgradeAttack;
                BonusCritChance += BlacksmithSystem.Instance.BonusUpgradeCrit;
                BonusMaxHp += BlacksmithSystem.Instance.BonusUpgradeMaxHp;
                BonusGuardReduction += BlacksmithSystem.Instance.BonusUpgradeGuard;
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.ApplyEquipmentStats(BonusMaxHp - oldBonusHp);
            }
        }

        private void ApplyEquipItem(ItemData item)
        {
            if (item == null) return;
            BonusAttack += item.bonusAttack;
            BonusMaxHp += item.bonusMaxHp;
            BonusMoveSpeed += item.bonusMoveSpeed;
            BonusCritChance += item.bonusCritChance;
            BonusGuardReduction += item.bonusGuardReduction;
            BonusGoldOnKill += item.bonusGoldOnKill;
        }
    }
}
