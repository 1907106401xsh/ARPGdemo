using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;
using TinySwordsARPG.World;

namespace TinySwordsARPG.Enemies
{
    [RequireComponent(typeof(Rigidbody2D), typeof(HealthSystem))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        [Header("Data & Refs")]
        [SerializeField] protected EnemyData data;
        [SerializeField] protected SpriteRenderer spriteRenderer;
        [SerializeField] protected Animator animator;
        [SerializeField] protected GameObject deathFxPrefab;
        [SerializeField] protected GameObject goldPickupPrefab;
        [SerializeField] protected GameObject meatPickupPrefab;
        [SerializeField] protected float aggroRadius = 11.5f;
        [SerializeField] protected float leashRadius = 20f;

        public EnemyData Data => data;
        public HealthSystem Health { get; private set; }
        public bool IsAlive => Health != null && Health.IsAlive;

        public event Action<EnemyBase> OnEnemyDied;

        protected Rigidbody2D Rb;
        protected Transform PlayerTarget;
        protected float AttackCooldownTimer;
        protected bool IsActing;
        protected bool IsStaggered;
        protected bool IsAggroed;
        protected Vector2 HomePosition;
        protected Vector2 KnockbackVel;

        private GameObject _miniBarRoot;
        private Image _miniBarFill;

        protected static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
        protected static readonly int AnimAttack = Animator.StringToHash("Attack");

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Rb.gravityScale = 0f;
            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            Rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            HomePosition = transform.position;

            Health = GetComponent<HealthSystem>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();

            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
            }

            Health.Initialize(data.maxHp, 0.08f);
            Health.OnDamaged += HandleDamaged;
            Health.OnHealthChanged += HandleHealthChanged;
            Health.OnDied += HandleDied;

            BuildMiniHealthBar();
        }

        protected virtual void Start()
        {
            HomePosition = transform.position;
            if (PlayerController.Instance != null)
            {
                PlayerTarget = PlayerController.Instance.transform;
            }
            AttackCooldownTimer = UnityEngine.Random.Range(0.25f, 0.65f);
        }

        public void ConfigurePrefabs(EnemyData enemyData, GameObject deathFx, GameObject goldPrefab, GameObject meatPrefab)
        {
            if (enemyData != null) data = enemyData;
            deathFxPrefab = deathFx;
            goldPickupPrefab = goldPrefab;
            meatPickupPrefab = meatPrefab;
        }

        protected virtual void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || !IsAlive)
            {
                if (animator != null) animator.SetBool(AnimIsMoving, false);
                return;
            }

            if (PlayerTarget == null && PlayerController.Instance != null)
            {
                PlayerTarget = PlayerController.Instance.transform;
            }

            if (PlayerTarget != null)
            {
                float distToPlayer = Vector2.Distance(transform.position, PlayerTarget.position);
                float distToHome = Vector2.Distance(transform.position, HomePosition);
                if (!IsAggroed && distToPlayer <= aggroRadius)
                {
                    IsAggroed = true;
                }
                else if (IsAggroed && distToPlayer > leashRadius && distToHome > 6f)
                {
                    IsAggroed = false;
                }
            }

            if (AttackCooldownTimer > 0f)
            {
                AttackCooldownTimer -= Time.deltaTime;
            }
        }

        protected virtual void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || !IsAlive)
            {
                Rb.velocity = Vector2.zero;
                return;
            }

            KnockbackVel = Vector2.Lerp(KnockbackVel, Vector2.zero, Time.fixedDeltaTime * 10f);

            if (IsStaggered || IsActing)
            {
                Rb.velocity = KnockbackVel;
                return;
            }

            Vector2 moveVel;
            if (!IsAggroed)
            {
                Vector2 toHome = HomePosition - (Vector2)transform.position;
                moveVel = toHome.magnitude > 0.7f ? toHome.normalized * (data.moveSpeed * 0.65f) : Vector2.zero;
            }
            else
            {
                moveVel = ComputeDesiredVelocity();
            }

            Vector2 sep = ComputeSeparation();
            Vector2 finalVel = moveVel + sep + KnockbackVel;
            Vector2 nextPos = Rb.position + finalVel * Time.fixedDeltaTime;
            if (!WorldLandBounds.IsPointOnDryLand(nextPos))
            {
                Vector2 tryX = new Vector2(nextPos.x, Rb.position.y);
                Vector2 tryY = new Vector2(Rb.position.x, nextPos.y);
                if (WorldLandBounds.IsPointOnDryLand(tryX)) finalVel.y = 0f;
                else if (WorldLandBounds.IsPointOnDryLand(tryY)) finalVel.x = 0f;
                else
                {
                    finalVel = Vector2.zero;
                    Rb.MovePosition(WorldLandBounds.ClampToDryLand(Rb.position));
                }
            }
            Rb.velocity = finalVel;

            if (animator != null)
            {
                animator.SetBool(AnimIsMoving, moveVel.sqrMagnitude > 0.05f);
            }

            if (spriteRenderer != null)
            {
                if (Mathf.Abs(moveVel.x) > 0.08f)
                {
                    spriteRenderer.flipX = moveVel.x < 0f;
                }
                else if (IsAggroed && PlayerTarget != null)
                {
                    float dx = PlayerTarget.position.x - transform.position.x;
                    if (Mathf.Abs(dx) > 0.1f) spriteRenderer.flipX = dx < 0f;
                }
            }
        }

        protected abstract Vector2 ComputeDesiredVelocity();

        protected Vector2 ComputeSeparation()
        {
            Collider2D[] nearby = Physics2D.OverlapCircleAll(transform.position, 0.95f);
            Vector2 push = Vector2.zero;
            int count = 0;
            foreach (Collider2D col in nearby)
            {
                if (col.gameObject == gameObject) continue;
                if (col.GetComponent<EnemyBase>() == null) continue;
                Vector2 diff = (Vector2)(transform.position - col.transform.position);
                float dist = diff.magnitude;
                if (dist > 0.001f && dist < 0.95f)
                {
                    push += diff.normalized * ((0.95f - dist) * 2.4f);
                    count++;
                }
            }
            return count > 0 ? push / count : Vector2.zero;
        }

        public bool TakeDamage(DamageInfo info)
        {
            IsAggroed = true;
            return Health.TakeDamage(info);
        }

        public void ApplyParryStagger(float duration, Vector2 pushDir)
        {
            if (!IsAlive) return;
            StopAllCoroutines();
            IsActing = false;
            StartCoroutine(StaggerRoutine(duration, pushDir * 7f));
        }

        private void HandleDamaged(DamageInfo info, int actualDamage, bool blocked)
        {
            float kbScale = 1f - Mathf.Clamp01(data.knockbackResistance);
            KnockbackVel = info.KnockbackDirection * (info.KnockbackForce * kbScale);

            string text = info.IsCritical ? $"{actualDamage}!" : actualDamage.ToString();
            Color col = info.IsCritical ? new Color(1f, 0.85f, 0.25f) : Color.white;
            FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.75f, 0f), text, col, info.IsCritical ? 1.15f : 0.95f);

            if (!data.isBoss && !IsStaggered)
            {
                StartCoroutine(StaggerRoutine(0.16f, Vector2.zero));
            }
        }

        private IEnumerator StaggerRoutine(float duration, Vector2 extraKnockback)
        {
            IsStaggered = true;
            if (extraKnockback.sqrMagnitude > 0.01f) KnockbackVel = extraKnockback;
            yield return new WaitForSeconds(duration);
            IsStaggered = false;
        }

        private void HandleHealthChanged(int current, int max)
        {
            if (_miniBarRoot != null && _miniBarFill != null)
            {
                _miniBarRoot.SetActive(current < max && current > 0);
                _miniBarFill.fillAmount = Mathf.Clamp01((float)current / Mathf.Max(1, max));
            }
        }

        private void HandleDied()
        {
            StopAllCoroutines();
            IsActing = false;
            Rb.velocity = Vector2.zero;

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            if (deathFxPrefab != null)
            {
                GameObject fx = Instantiate(deathFxPrefab, transform.position, Quaternion.identity);
                fx.transform.localScale = Vector3.one * (data.isBoss ? 1.6f : 1.0f);
            }

            AudioManager.Instance?.PlayExplosion(data.isBoss ? 1.1f : 0.75f);
            CameraRig2D.Instance?.AddShake(data.isBoss ? 0.7f : 0.28f);

            GameManager.Instance?.AddKillReward(data.scoreValue, data.xpValue);
            if (InventorySystem.Instance != null && InventorySystem.Instance.BonusGoldOnKill > 0)
            {
                GameManager.Instance?.AddGold(InventorySystem.Instance.BonusGoldOnKill, grantXp: false);
            }
            DropLoot();

            OnEnemyDied?.Invoke(this);
            Destroy(gameObject);
        }

        private void DropLoot()
        {
            if (goldPickupPrefab != null)
            {
                for (int i = 0; i < data.goldDropCount; i++)
                {
                    Vector3 offset = new Vector3(UnityEngine.Random.Range(-0.5f, 0.5f), UnityEngine.Random.Range(-0.4f, 0.4f), 0f);
                    Instantiate(goldPickupPrefab, transform.position + offset, Quaternion.identity);
                }
            }

            if (meatPickupPrefab != null && UnityEngine.Random.value <= data.meatDropChance)
            {
                Vector3 offset = new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), UnityEngine.Random.Range(-0.4f, 0.4f), 0f);
                Instantiate(meatPickupPrefab, transform.position + offset, Quaternion.identity);
            }
        }

        protected void FaceTarget(Transform t)
        {
            if (spriteRenderer == null || t == null) return;
            float dx = t.position.x - transform.position.x;
            if (Mathf.Abs(dx) > 0.05f) spriteRenderer.flipX = dx < 0f;
        }

        private void BuildMiniHealthBar()
        {
            if (data.isBoss) return;

            _miniBarRoot = new GameObject("MiniHealthBar");
            _miniBarRoot.transform.SetParent(transform, false);
            _miniBarRoot.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            _miniBarRoot.transform.localScale = Vector3.one * 0.01f;

            Canvas canvas = _miniBarRoot.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 4000;

            RectTransform rootRt = _miniBarRoot.GetComponent<RectTransform>();
            rootRt.sizeDelta = new Vector2(96f, 14f);

            GameObject bgGo = new GameObject("BG");
            bgGo.transform.SetParent(_miniBarRoot.transform, false);
            RectTransform bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            Image bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.08f, 0.12f, 0.88f);

            GameObject fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(_miniBarRoot.transform, false);
            RectTransform fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);
            _miniBarFill = fillGo.AddComponent<Image>();
            _miniBarFill.sprite = GetWhitePixelSprite();
            _miniBarFill.type = Image.Type.Filled;
            _miniBarFill.fillMethod = Image.FillMethod.Horizontal;
            _miniBarFill.color = new Color(0.92f, 0.24f, 0.24f, 1f);

            _miniBarRoot.SetActive(false);
        }

        private static Sprite _whiteSprite;
        private static Sprite GetWhitePixelSprite()
        {
            if (_whiteSprite != null) return _whiteSprite;
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            return _whiteSprite;
        }
    }
}
