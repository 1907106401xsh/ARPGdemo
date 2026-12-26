using System.Collections;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;

namespace TinySwordsARPG.World
{
    public enum ResourceNodeKind
    {
        TimberTree,
        GoldVein
    }

    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class ResourceNode : MonoBehaviour, IDamageable
    {
        [SerializeField] private ResourceNodeKind nodeKind = ResourceNodeKind.TimberTree;
        [SerializeField] private int maxHits = 3;
        [SerializeField] private float respawnSeconds = 40f;
        [SerializeField] private Sprite depletedSprite;
        [SerializeField] private ItemData dropItem;
        [SerializeField] private int dropItemCount = 2;
        [SerializeField] private int bonusDirectGold = 0;
        [SerializeField] private GameObject hitFxPrefab;

        public bool IsAlive => !_depleted;

        private SpriteRenderer _sr;
        private Animator _anim;
        private Sprite _fullSprite;
        private int _currentHits;
        private bool _depleted;
        private Vector3 _basePos;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            _fullSprite = _sr.sprite;
            _basePos = transform.position;
            _currentHits = maxHits;
        }

        public void Configure(ResourceNodeKind kind, int hits, Sprite stumpOrEmpty, ItemData item, int count, int directGold, GameObject fx)
        {
            nodeKind = kind;
            maxHits = hits;
            depletedSprite = stumpOrEmpty;
            dropItem = item;
            dropItemCount = count;
            bonusDirectGold = directGold;
            hitFxPrefab = fx;
            _currentHits = maxHits;
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (_depleted) return false;

            _currentHits--;
            AudioManager.Instance?.PlayHit(0.75f);
            CameraRig2D.Instance?.AddShake(0.14f);
            if (hitFxPrefab != null)
            {
                Instantiate(hitFxPrefab, transform.position + new Vector3(0f, 0.35f, 0f), Quaternion.identity);
            }

            StartCoroutine(ShakeRoutine());

            if (_currentHits <= 0)
            {
                Deplete();
            }
            else
            {
                string hitLabel = nodeKind == ResourceNodeKind.TimberTree ? L10n.Get("fx_chop") : L10n.Get("fx_mine");
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.8f, 0f), hitLabel, new Color(1f, 0.92f, 0.65f), 0.85f);
            }

            return true;
        }

        private void Deplete()
        {
            _depleted = true;
            if (_anim != null) _anim.enabled = false;
            if (depletedSprite != null)
            {
                _sr.sprite = depletedSprite;
            }
            else
            {
                _sr.color = new Color(0.55f, 0.55f, 0.55f, 0.45f);
            }

            if (dropItem != null && InventorySystem.Instance != null)
            {
                InventorySystem.Instance.AddItem(dropItem, dropItemCount);
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.9f, 0f),
                    $"+{dropItemCount} {dropItem.LocalizedName}", new Color(0.95f, 0.88f, 0.42f), 1.0f);
                if (nodeKind == ResourceNodeKind.TimberTree) QuestSystem.Instance?.ReportProgress(QuestGoalKind.CollectWood, dropItemCount);
                else if (nodeKind == ResourceNodeKind.GoldVein) QuestSystem.Instance?.ReportProgress(QuestGoalKind.CollectOre, dropItemCount);
            }

            if (bonusDirectGold > 0 && GameManager.Instance != null)
            {
                GameManager.Instance.AddGold(bonusDirectGold);
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.35f, 0f),
                    L10n.Format("fx_gold_fmt", bonusDirectGold), new Color(1f, 0.86f, 0.22f), 1.0f);
            }

            AudioManager.Instance?.PlayPickupGold(0.9f);
            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator ShakeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < 0.16f)
            {
                elapsed += Time.deltaTime;
                transform.position = _basePos + new Vector3(Mathf.Sin(elapsed * 75f) * 0.08f, 0f, 0f);
                yield return null;
            }
            transform.position = _basePos;
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnSeconds);
            _depleted = false;
            _currentHits = maxHits;
            _sr.color = Color.white;
            if (_fullSprite != null) _sr.sprite = _fullSprite;
            if (_anim != null) _anim.enabled = true;
        }
    }
}
