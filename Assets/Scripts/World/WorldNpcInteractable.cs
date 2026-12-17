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
        SecretDuckShrine
    }

    public class WorldNpcInteractable : MonoBehaviour
    {
        public static WorldNpcInteractable ActiveNearbyNpc { get; private set; }

        [SerializeField] private NpcRole npcRole = NpcRole.MerchantShop;
        [SerializeField] private string npcName = "Merchant Barnaby";
        [SerializeField] private string promptAction = "[F] OPEN SHOP";
        [SerializeField] private float interactRadius = 2.6f;
        [SerializeField] private GameObject healFxPrefab;
        [SerializeField] private ItemData secretRewardItem;

        public NpcRole Role => npcRole;
        public string NpcName => npcName;
        public string PromptAction => promptAction;

        private GameObject _promptBadge;
        private bool _claimedSecret;
        private float _healCooldown;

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
        }

        private void Update()
        {
            if (_healCooldown > 0f) _healCooldown -= Time.deltaTime;

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || PlayerController.Instance == null)
            {
                if (_promptBadge != null) _promptBadge.SetActive(false);
                if (ActiveNearbyNpc == this) ActiveNearbyNpc = null;
                return;
            }

            if (npcRole == NpcRole.SecretDuckShrine && _claimedSecret)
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
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.15f, 0f), "SANCTUARY BLESSING!", new Color(0.55f, 1f, 0.72f), 1.15f);
                    break;

                case NpcRole.SecretDuckShrine:
                    if (_claimedSecret) return;
                    _claimedSecret = true;
                    GameManager.Instance?.AddGold(120);
                    if (secretRewardItem != null)
                    {
                        InventorySystem.Instance?.AddItem(secretRewardItem, 1);
                    }
                    AudioManager.Instance?.PlayLevelUp();
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.0f, 0f), "LUCKY DUCK! +120 GOLD!", new Color(1f, 0.92f, 0.28f), 1.25f);
                    if (_promptBadge != null) _promptBadge.SetActive(false);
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
            t.font = FloatingDamageText.GetFont();
            t.text = $"{npcName}\n{promptAction}";
            t.fontSize = 20;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 0.94f, 0.65f, 1f);

            _promptBadge.SetActive(false);
        }
    }
}
