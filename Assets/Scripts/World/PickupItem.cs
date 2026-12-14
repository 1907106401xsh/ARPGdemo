using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Player;

namespace TinySwordsARPG.World
{
    public enum PickupType
    {
        Gold,
        Meat
    }

    [RequireComponent(typeof(Collider2D))]
    public class PickupItem : MonoBehaviour
    {
        [SerializeField] private PickupType pickupType = PickupType.Gold;
        [SerializeField] private int value = 1;
        [SerializeField] private float magnetRange = 2.8f;
        [SerializeField] private float magnetSpeed = 7.5f;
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

        public void Configure(PickupType type, int amount, GameObject fxPrefab = null)
        {
            pickupType = type;
            value = amount;
            pickupFxPrefab = fxPrefab;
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
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.45f, 0f), $"+{value} GOLD", new Color(1f, 0.88f, 0.28f), 0.9f);
            }
            else
            {
                player.Health.Heal(value);
                AudioManager.Instance?.PlayPickupMeat();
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
