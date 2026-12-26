using System.Collections;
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
    public class FishingSpot : MonoBehaviour
    {
        public static FishingSpot ActiveNearbySpot { get; private set; }

        [SerializeField] private float interactRadius = 2.8f;
        [SerializeField] private Vector3 splashOffset = new Vector3(0.8f, -0.5f, 0f);
        [SerializeField] private GameObject waterSplashFxPrefab;
        [SerializeField] private ItemData silverFishItem;
        [SerializeField] private ItemData goldenKoiItem;

        private GameObject _promptBadge;
        private Text _promptLabel;
        private bool _isFishing;
        private bool _biteWindowActive;
        private bool _reelingPressed;

        public void Configure(Vector3 splashLocalOffset, GameObject splashFx, ItemData silverFish, ItemData goldenKoi)
        {
            splashOffset = splashLocalOffset;
            waterSplashFxPrefab = splashFx;
            silverFishItem = silverFish;
            goldenKoiItem = goldenKoi;
        }

        private void Start()
        {
            BuildPrompt();
            L10n.OnLanguageChanged += HandleLang;
        }

        private void OnDestroy()
        {
            L10n.OnLanguageChanged -= HandleLang;
        }

        private void HandleLang(GameLanguage l)
        {
            if (_promptLabel != null && !_isFishing)
                _promptLabel.text = $"{L10n.Get("fish_spot_name")}\n{L10n.Get("fish_prompt")}";
        }

        private void Update()
        {
            bool modalOpen = (InventoryShopUI.Instance != null && InventoryShopUI.Instance.IsAnyOpen) ||
                             (ExtraSystemsUI.Instance != null && ExtraSystemsUI.Instance.IsAnyOpen);
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || PlayerController.Instance == null || modalOpen)
            {
                if (_promptBadge != null) _promptBadge.SetActive(false);
                if (ActiveNearbySpot == this) ActiveNearbySpot = null;
                return;
            }

            float dist = Vector2.Distance(transform.position, PlayerController.Instance.transform.position);
            bool inRange = dist <= interactRadius;

            if (_isFishing)
            {
                if (_biteWindowActive && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)))
                {
                    _reelingPressed = true;
                }
                if (!inRange)
                {
                    StopAllCoroutines();
                    _isFishing = false;
                    _biteWindowActive = false;
                }
                return;
            }

            if (_promptBadge != null) _promptBadge.SetActive(inRange);
            if (inRange)
            {
                ActiveNearbySpot = this;
                if (Input.GetKeyDown(KeyCode.F))
                {
                    StartCoroutine(FishingRoutine());
                }
            }
            else if (ActiveNearbySpot == this)
            {
                ActiveNearbySpot = null;
            }
        }

        private IEnumerator FishingRoutine()
        {
            _isFishing = true;
            _biteWindowActive = false;
            _reelingPressed = false;

            Vector3 splashPos = transform.position + splashOffset;
            if (_promptBadge != null) _promptBadge.SetActive(true);
            if (_promptLabel != null) _promptLabel.text = L10n.Get("fish_waiting");

            if (waterSplashFxPrefab != null) Instantiate(waterSplashFxPrefab, splashPos, Quaternion.identity);
            AudioManager.Instance?.PlayDash(0.7f);

            yield return new WaitForSeconds(Random.Range(1.4f, 2.7f));

            // BITE!
            _biteWindowActive = true;
            if (waterSplashFxPrefab != null) Instantiate(waterSplashFxPrefab, splashPos, Quaternion.identity);
            AudioManager.Instance?.PlayPickupGold(1.1f);
            if (_promptLabel != null) _promptLabel.text = L10n.Get("fish_bite_now");
            FloatingDamageText.Spawn(splashPos + new Vector3(0f, 0.8f, 0f), "!", new Color(1f, 0.92f, 0.22f), 1.45f);

            float timer = 1.25f;
            while (timer > 0f && !_reelingPressed)
            {
                timer -= Time.deltaTime;
                yield return null;
            }

            _biteWindowActive = false;

            if (_reelingPressed)
            {
                if (waterSplashFxPrefab != null) Instantiate(waterSplashFxPrefab, splashPos, Quaternion.identity);
                AudioManager.Instance?.PlayPickupMeat(1.0f);
                QuestSystem.Instance?.ReportProgress(QuestGoalKind.CatchFish, 1);

                float roll = Random.value;
                if (roll < 0.25f)
                {
                    GameManager.Instance?.AddGold(35);
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.1f, 0f), L10n.Get("fish_treasure"), new Color(1f, 0.88f, 0.25f), 1.2f);
                }
                else if (roll < 0.62f && goldenKoiItem != null)
                {
                    InventorySystem.Instance?.AddItem(goldenKoiItem, 1);
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.1f, 0f), $"+1 {goldenKoiItem.LocalizedName}", new Color(1f, 0.85f, 0.30f), 1.15f);
                }
                else if (silverFishItem != null)
                {
                    InventorySystem.Instance?.AddItem(silverFishItem, 1);
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.1f, 0f), $"+1 {silverFishItem.LocalizedName}", new Color(0.55f, 0.92f, 1f), 1.1f);
                }
            }
            else
            {
                FloatingDamageText.Spawn(splashPos + new Vector3(0f, 0.7f, 0f), L10n.Get("fish_escaped"), new Color(0.8f, 0.8f, 0.85f), 0.95f);
            }

            yield return new WaitForSeconds(0.45f);
            if (_promptLabel != null) _promptLabel.text = $"{L10n.Get("fish_spot_name")}\n{L10n.Get("fish_prompt")}";
            _isFishing = false;
        }

        private void BuildPrompt()
        {
            _promptBadge = new GameObject("FishPrompt");
            _promptBadge.transform.SetParent(transform, false);
            _promptBadge.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            _promptBadge.transform.localScale = Vector3.one * 0.012f;

            Canvas c = _promptBadge.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.sortingOrder = 4500;
            _promptBadge.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 64f);

            GameObject bg = new GameObject("BG"); bg.transform.SetParent(_promptBadge.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>(); bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one; bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.06f, 0.16f, 0.24f, 0.86f);

            GameObject txtGo = new GameObject("Text"); txtGo.transform.SetParent(_promptBadge.transform, false);
            RectTransform tRt = txtGo.AddComponent<RectTransform>(); tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one; tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            _promptLabel = txtGo.AddComponent<Text>();
            _promptLabel.font = L10n.GetCjkFont();
            _promptLabel.text = $"{L10n.Get("fish_spot_name")}\n{L10n.Get("fish_prompt")}";
            _promptLabel.fontSize = 20;
            _promptLabel.fontStyle = FontStyle.Bold;
            _promptLabel.alignment = TextAnchor.MiddleCenter;
            _promptLabel.color = new Color(0.78f, 0.96f, 1f);
            _promptBadge.SetActive(false);
        }
    }
}
