using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;

namespace TinySwordsARPG.World
{
    public enum PickupType
    {
        Gold,
        Meat,
        BagItem
    }

    [RequireComponent(typeof(Collider2D))]
    public class PickupItem : MonoBehaviour
    {
        [SerializeField] private PickupType pickupType = PickupType.Gold;
        [SerializeField] private int value = 5;
        [SerializeField] private ItemData bagItemData;
        [SerializeField] private float magnetRange = 2.9f;
        [SerializeField] private float magnetSpeed = 7.8f;
        [SerializeField] private float bobHeight = 0.12f;
        [SerializeField] private float bobSpeed = 3.8f;
        [SerializeField] private GameObject pickupFxPrefab;

        private Vector3 _origin;
        private float _spawnTime;
        private bool _collected;

        private void Awake()
        {
            _origin = transform.position;
            _spawnTime = Time.time + Random.value * 3f;
        }

        public void Configure(PickupType type, int amount, GameObject fxPrefab = null, ItemData item = null)
        {
            pickupType = type;
            value = amount;
            pickupFxPrefab = fxPrefab;
            bagItemData = item;
        }

        private void Update()
        {
            if (_collected) return;
            if (PlayerController.Instance == null || !PlayerController.Instance.Health.IsAlive) return;

            Transform player = PlayerController.Instance.transform;
            float dist = Vector2.Distance(transform.position, player.position);

            if (dist < magnetRange)
            {
                transform.position = Vector3.MoveTowards(transform.position, player.position, magnetSpeed * Time.deltaTime);
                _origin = transform.position;
                if (dist < 0.65f)
                {
                    Collect(PlayerController.Instance);
                }
            }
            else
            {
                float yOffset = Mathf.Sin((Time.time - _spawnTime) * bobSpeed) * bobHeight;
                transform.position = _origin + new Vector3(0f, yOffset, 0f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected) return;
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null && player.Health.IsAlive)
            {
                Collect(player);
            }
        }

        private void Collect(PlayerController player)
        {
            _collected = true;
            player.TriggerPickupPop();

            if (pickupType == PickupType.Gold)
            {
                GameManager.Instance?.AddGold(value);
                AudioManager.Instance?.PlayPickupGold();
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), L10n.Format("fx_gold_fmt", value), new Color(1f, 0.88f, 0.28f), 0.9f);
            }
            else if (pickupType == PickupType.Meat)
            {
                if (player.Health.CurrentHp < player.Health.MaxHp)
                {
                    player.Health.Heal(value);
                }
                else if (bagItemData != null && InventorySystem.Instance != null)
                {
                    InventorySystem.Instance.AddItem(bagItemData, 1);
                    FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), $"+1 {bagItemData.LocalizedName}", new Color(0.72f, 1f, 0.65f), 0.9f);
                }
                else
                {
                    player.Health.Heal(value);
                }
                AudioManager.Instance?.PlayPickupMeat();
            }
            else if (pickupType == PickupType.BagItem && bagItemData != null)
            {
                InventorySystem.Instance?.AddItem(bagItemData, value);
                AudioManager.Instance?.PlayPickupGold();
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), $"+{value} {bagItemData.LocalizedName}", new Color(0.95f, 0.92f, 0.45f), 0.95f);
            }

            if (pickupFxPrefab != null)
            {
                GameObject fx = Instantiate(pickupFxPrefab, transform.position, Quaternion.identity);
                fx.transform.localScale = Vector3.one * 0.7f;
            }

            Destroy(gameObject);
        }
    }
}
