using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;
using TinySwordsARPG.UI;

namespace TinySwordsARPG.World
{
    public enum NpcRole
    {
        MerchantShop,
        SanctuaryHealer,
        SecretDuckShrine,
        BlacksmithForge,
        QuestBoard,
        BarracksRecruiter
    }

    public class WorldNpcInteractable : MonoBehaviour
    {
        public static WorldNpcInteractable ActiveNearbyNpc { get; private set; }
        public static bool IsSecretDuckClaimed { get; set; }

        [SerializeField] private NpcRole npcRole = NpcRole.MerchantShop;
        [SerializeField] private string npcName = "Merchant Barnaby";
        [SerializeField] private string promptAction = "[F] OPEN SHOP";
        [SerializeField] private float interactRadius = 2.6f;
        [SerializeField] private GameObject healFxPrefab;
        [SerializeField] private ItemData secretRewardItem;

        public NpcRole Role => npcRole;
        public string NpcName => GetLocalizedName();
        public string PromptAction => GetLocalizedPrompt();

        private GameObject _promptBadge;
        private Text _promptLabel;
        private bool _claimedSecret;
        private float _healCooldown;

        private string GetLocalizedName()
        {
            switch (npcRole)
            {
                case NpcRole.MerchantShop: return L10n.Get("npc_merchant_name", npcName);
                case NpcRole.SanctuaryHealer: return L10n.Get("npc_healer_name", npcName);
                case NpcRole.SecretDuckShrine: return L10n.Get("npc_duck_name", npcName);
                case NpcRole.BlacksmithForge: return L10n.Get("npc_smith_name", npcName);
                case NpcRole.QuestBoard: return L10n.Get("npc_quest_name", npcName);
                case NpcRole.BarracksRecruiter: return L10n.Get("npc_barracks_name", npcName);
                default: return npcName;
            }
        }

        private string GetLocalizedPrompt()
        {
            switch (npcRole)
            {
                case NpcRole.MerchantShop: return L10n.Get("npc_merchant_prompt", promptAction);
                case NpcRole.SanctuaryHealer: return L10n.Get("npc_healer_prompt", promptAction);
                case NpcRole.SecretDuckShrine: return L10n.Get("npc_duck_prompt", promptAction);
                case NpcRole.BlacksmithForge: return L10n.Get("npc_smith_prompt", promptAction);
                case NpcRole.QuestBoard: return L10n.Get("npc_quest_prompt", promptAction);
                case NpcRole.BarracksRecruiter: return L10n.Get("npc_barracks_prompt", promptAction);
                default: return promptAction;
            }
        }

        public void Configure(NpcRole role, string title, string prompt, float radius, GameObject fx = null, ItemData reward = null)
        {
            npcRole = role;
            npcName = title;
            promptAction = prompt;
            interactRadius = radius;
            healFxPrefab = fx;
            secretRewardItem = reward;
        }

        private void Start()
        {
            BuildWorldPrompt();
            L10n.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            L10n.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            if (_promptLabel != null)
            {
                _promptLabel.text = $"{NpcName}\n{PromptAction}";
            }
        }

        private void Update()
        {
            if (_healCooldown > 0f) _healCooldown -= Time.deltaTime;

            bool modalOpen = (InventoryShopUI.Instance != null && InventoryShopUI.Instance.IsAnyOpen) ||
                             (ExtraSystemsUI.Instance != null && ExtraSystemsUI.Instance.IsAnyOpen);
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || PlayerController.Instance == null || modalOpen)
            {
                if (_promptBadge != null) _promptBadge.SetActive(false);
                if (ActiveNearbyNpc == this) ActiveNearbyNpc = null;
                return;
            }

            if (npcRole == NpcRole.SecretDuckShrine && (_claimedSecret || IsSecretDuckClaimed))
            {
                if (_promptBadge != null) _promptBadge.SetActive(false);
                if (ActiveNearbyNpc == this) ActiveNearbyNpc = null;
                return;
            }

            float dist = Vector2.Distance(transform.position, PlayerController.Instance.transform.position);
            bool inRange = dist <= interactRadius;

            if (_promptBadge != null)
            {
                _promptBadge.SetActive(inRange);
            }

            if (inRange)
            {
                ActiveNearbyNpc = this;
                if (Input.GetKeyDown(KeyCode.F))
                {
                    Interact();
                }
            }
            else if (ActiveNearbyNpc == this)
            {
                ActiveNearbyNpc = null;
            }
        }

        public void Interact()
        {
            if (PlayerController.Instance == null) return;

            switch (npcRole)
            {
                case NpcRole.MerchantShop:
                    InventoryShopUI.Instance?.OpenShop();
                    break;

                case NpcRole.SanctuaryHealer:
                    if (_healCooldown > 0f) return;
                    _healCooldown = 1.5f;
                    PlayerController.Instance.Health.Heal(PlayerController.Instance.Health.MaxHp);
                    PlayerController.Instance.ResetCooldowns();
                    if (healFxPrefab != null)
                    {
                        Instantiate(healFxPrefab, PlayerController.Instance.transform.position, Quaternion.identity);
                    }
                    AudioManager.Instance?.PlayHeal(1.0f);
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.15f, 0f), L10n.Get("fx_sanctuary_heal"), new Color(0.55f, 1f, 0.72f), 1.15f);
                    break;

                case NpcRole.SecretDuckShrine:
                    if (_claimedSecret || IsSecretDuckClaimed) return;
                    _claimedSecret = true;
                    IsSecretDuckClaimed = true;
                    GameManager.Instance?.AddGold(120);
                    if (secretRewardItem != null)
                    {
                        InventorySystem.Instance?.AddItem(secretRewardItem, 1);
                    }
                    AudioManager.Instance?.PlayLevelUp();
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.0f, 0f), L10n.Get("fx_lucky_duck"), new Color(1f, 0.92f, 0.28f), 1.25f);
                    if (_promptBadge != null) _promptBadge.SetActive(false);
                    SaveSystem.Instance?.SaveGame(silent: true);
                    break;

                case NpcRole.BlacksmithForge:
                    ExtraSystemsUI.Instance?.OpenForge();
                    break;

                case NpcRole.QuestBoard:
                    ExtraSystemsUI.Instance?.OpenQuests();
                    break;

                case NpcRole.BarracksRecruiter:
                    ExtraSystemsUI.Instance?.OpenBarracks();
                    break;
            }
        }

        private void BuildWorldPrompt()
        {
            _promptBadge = new GameObject("PromptBadge");
            _promptBadge.transform.SetParent(transform, false);
            _promptBadge.transform.localPosition = new Vector3(0f, 1.35f, 0f);
            _promptBadge.transform.localScale = Vector3.one * 0.012f;

            Canvas c = _promptBadge.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = 4500;

            RectTransform rt = _promptBadge.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 64f);

            GameObject bg = new GameObject("BG");
            bg.transform.SetParent(_promptBadge.transform, false);
            RectTransform bgRt = bg.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image img = bg.AddComponent<Image>();
            img.color = new Color(0.08f, 0.12f, 0.18f, 0.85f);

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(_promptBadge.transform, false);
            RectTransform tRt = txtGo.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero;
            tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero;
            tRt.offsetMax = Vector2.zero;

            Text t = txtGo.AddComponent<Text>();
            t.font = L10n.GetCjkFont();
            t.text = $"{NpcName}\n{PromptAction}";
            t.fontSize = 20;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 0.94f, 0.65f, 1f);
            _promptLabel = t;

            _promptBadge.SetActive(false);
        }
    }
}
