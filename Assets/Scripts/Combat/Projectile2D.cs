using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Player;

namespace TinySwordsARPG.Combat
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class Projectile2D : MonoBehaviour
    {
        [SerializeField] private float speed = 9.5f;
        [SerializeField] private float maxLifetime = 3.5f;
        [SerializeField] private int damage = 14;
        [SerializeField] private float knockbackForce = 4.5f;
        [SerializeField] private GameObject hitFxPrefab;

        private Rigidbody2D _rb;
        private Vector2 _direction;
        private GameObject _owner;
        private bool _isEnemyProjectile = true;
        private float _lifeTimer;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public void Launch(Vector2 direction, GameObject owner, int dmg, float projectileSpeed, bool isEnemy, GameObject impactFx = null)
        {
            _direction = direction.normalized;
            _owner = owner;
            damage = dmg;
            speed = projectileSpeed;
            _isEnemyProjectile = isEnemy;
            if (impactFx != null) hitFxPrefab = impactFx;
            _lifeTimer = maxLifetime;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
            if (_rb != null) _rb.velocity = _direction * speed;
        }

        private void Update()
        {
            _lifeTimer -= Time.deltaTime;
            if (_lifeTimer <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject == _owner) return;
            if (other.isTrigger && other.GetComponent<HealthSystem>() == null) return;

            bool isPlayerTarget = other.GetComponent<PlayerController>() != null;
            bool isCompanionTarget = other.GetComponent<CompanionAI>() != null;
            bool isFriendlyTarget = isPlayerTarget || isCompanionTarget;

            if (_isEnemyProjectile && !isFriendlyTarget)
            {
                if (other.GetComponent<HealthSystem>() != null) return; // Don't hit fellow enemies
                SpawnHitAndDestroy();
                return;
            }

            if (!_isEnemyProjectile && isFriendlyTarget) return; // Player/Companion/deflected arrows skip player & allies

            HealthSystem health = other.GetComponent<HealthSystem>();
            if (health != null && health.IsAlive)
            {
                if (_isEnemyProjectile && isPlayerTarget)
                {
                    PlayerController player = other.GetComponent<PlayerController>();
                    if (player != null && player.IsInPerfectParryWindow)
                    {
                        // Deflect the arrow back at double damage!
                        _isEnemyProjectile = false;
                        _owner = player.gameObject;
                        damage = Mathf.RoundToInt(damage * 2.2f);
                        _direction = -_direction;
                        _lifeTimer = maxLifetime;
                        float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
                        transform.rotation = Quaternion.Euler(0f, 0f, angle);
                        _rb.velocity = _direction * (speed * 1.45f);

                        player.NotifyParrySuccess(transform.position);
                        return;
                    }
                }

                DamageInfo info = new DamageInfo
                {
                    Amount = damage,
                    KnockbackDirection = _direction,
                    KnockbackForce = knockbackForce,
                    Attacker = _owner,
                    IsCritical = !_isEnemyProjectile,
                    IsProjectile = true
                };
                health.TakeDamage(info);
                SpawnHitAndDestroy();
            }
            else if (!other.isTrigger)
            {
                SpawnHitAndDestroy();
            }
        }

        private void SpawnHitAndDestroy()
        {
            if (hitFxPrefab != null)
            {
                Instantiate(hitFxPrefab, transform.position, Quaternion.identity);
            }
            AudioManager.Instance?.PlayHit(0.55f);
            Destroy(gameObject);
        }
    }
}
