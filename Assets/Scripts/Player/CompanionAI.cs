using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Player;
using TinySwordsARPG.World;

namespace TinySwordsARPG.Player
{
    public enum CompanionKind
    {
        BlueArcher = 0,
        BlueLancer = 1,
        BlueMonk = 2
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(HealthSystem))]
    public class CompanionAI : MonoBehaviour
    {
        [SerializeField] private CompanionKind kind = CompanionKind.BlueArcher;
        [SerializeField] private float moveSpeed = 4.6f;
        [SerializeField] private int attackDamage = 18;
        [SerializeField] private float attackRange = 6.2f;
        [SerializeField] private float attackCooldown = 1.45f;
        [SerializeField] private int healAmount = 26;
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private GameObject fxPrefab;
        [SerializeField] private Vector2 formationOffset = new Vector2(-1.8f, 1.0f);

        public CompanionKind Kind => kind;
        public HealthSystem Health { get; private set; }

        private Rigidbody2D _rb;
        private SpriteRenderer _sr;
        private Animator _anim;
        private float _cooldownTimer;
        private bool _isActing;
        private Image _hpFill;
        private GameObject _hpRoot;

        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
        private static readonly int AnimAttack = Animator.StringToHash("Attack");

        public void Configure(CompanionKind compKind, int maxHp, float speed, int dmg, float range, float cd, Vector2 offset, GameObject arrow, GameObject fx)
        {
            kind = compKind;
            moveSpeed = speed;
            attackDamage = dmg;
            attackRange = range;
            attackCooldown = cd;
            formationOffset = offset;
            arrowPrefab = arrow;
            fxPrefab = fx;
            if (Health == null) Health = GetComponent<HealthSystem>();
            Health.Initialize(maxHp, 0.25f);
        }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _sr = GetComponentInChildren<SpriteRenderer>();
            _anim = GetComponentInChildren<Animator>();
            Health = GetComponent<HealthSystem>();
            Health.OnHealthChanged += HandleHpChanged;
            Health.OnDied += HandleDied;
            BuildMiniBar();
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
        }

        private void FixedUpdate()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || PlayerController.Instance == null || !Health.IsAlive)
            {
                _rb.velocity = Vector2.zero;
                if (_anim != null) _anim.SetBool(AnimIsMoving, false);
                return;
            }

            if (_isActing)
            {
                _rb.velocity = Vector2.zero;
                return;
            }

            Vector2 playerPos = PlayerController.Instance.transform.position;
            float distToPlayer = Vector2.Distance(transform.position, playerPos);

            // Snap closer if separated too far (e.g. after fast travel)
            if (distToPlayer > 16f)
            {
                Vector2 warpPos = WorldLandBounds.ClampToDryLand(playerPos + formationOffset);
                transform.position = warpPos;
                _rb.velocity = Vector2.zero;
                return;
            }

            Vector2 desiredVel = Vector2.zero;

            if (kind == CompanionKind.BlueMonk)
            {
                // Follow player and heal when wounded
                Vector2 anchor = WorldLandBounds.ClampToDryLand(playerPos + formationOffset);
                Vector2 toAnchor = anchor - (Vector2)transform.position;
                if (toAnchor.magnitude > 0.7f) desiredVel = toAnchor.normalized * moveSpeed;

                if (_cooldownTimer <= 0f && PlayerController.Instance.Health.CurrentHp < PlayerController.Instance.Health.MaxHp * 0.92f)
                {
                    StartCoroutine(MonkHealRoutine());
                    desiredVel = Vector2.zero;
                }
            }
            else
            {
                EnemyBase target = FindNearestEnemy(10.5f);
                if (target != null && distToPlayer < 12f)
                {
                    Vector2 toEnemy = (Vector2)(target.transform.position - transform.position);
                    float d = toEnemy.magnitude;

                    if (kind == CompanionKind.BlueArcher && d < 3.0f)
                    {
                        desiredVel = -toEnemy.normalized * moveSpeed;
                    }
                    else if (d <= attackRange && _cooldownTimer <= 0f)
                    {
                        StartCoroutine(AttackEnemyRoutine(target));
                        desiredVel = Vector2.zero;
                    }
                    else if (d > attackRange * 0.85f)
                    {
                        desiredVel = toEnemy.normalized * moveSpeed;
                    }
                }
                else
                {
                    Vector2 anchor = WorldLandBounds.ClampToDryLand(playerPos + formationOffset);
                    Vector2 toAnchor = anchor - (Vector2)transform.position;
                    if (toAnchor.magnitude > 0.85f)
                    {
                        desiredVel = toAnchor.normalized * Mathf.Min(moveSpeed * 1.15f, toAnchor.magnitude * 2.5f);
                    }
                }
            }

            Vector2 nextPos = _rb.position + desiredVel * Time.fixedDeltaTime;
            if (!WorldLandBounds.IsPointOnDryLand(nextPos))
            {
                desiredVel = Vector2.zero;
            }
            _rb.velocity = desiredVel;

            if (_anim != null) _anim.SetBool(AnimIsMoving, desiredVel.sqrMagnitude > 0.08f);
            if (_sr != null && Mathf.Abs(desiredVel.x) > 0.08f) _sr.flipX = desiredVel.x < 0f;
        }

        private EnemyBase FindNearestEnemy(float maxDist)
        {
            EnemyBase[] all = FindObjectsOfType<EnemyBase>();
            EnemyBase best = null;
            float bestD = maxDist;
            foreach (EnemyBase e in all)
            {
                if (e == null || !e.IsAlive) continue;
                float d = Vector2.Distance(transform.position, e.transform.position);
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        private IEnumerator AttackEnemyRoutine(EnemyBase target)
        {
            _isActing = true;
            if (_anim != null) { _anim.SetBool(AnimIsMoving, false); _anim.SetTrigger(AnimAttack); }
            if (_sr != null && target != null) _sr.flipX = target.transform.position.x < transform.position.x;

            yield return new WaitForSeconds(0.18f);

            if (target != null && target.IsAlive && Health.IsAlive)
            {
                Vector2 dir = ((Vector2)(target.transform.position - transform.position)).normalized;
                if (kind == CompanionKind.BlueArcher && arrowPrefab != null)
                {
                    GameObject a = Instantiate(arrowPrefab, transform.position + (Vector3)(dir * 0.45f), Quaternion.identity);
                    Projectile2D p = a.GetComponent<Projectile2D>();
                    if (p != null) p.Launch(dir, gameObject, attackDamage, 11.5f, false, fxPrefab);
                    AudioManager.Instance?.PlayArrow(0.75f);
                }
                else
                {
                    if (Vector2.Distance(transform.position, target.transform.position) <= attackRange + 0.8f)
                    {
                        target.TakeDamage(new DamageInfo
                        {
                            Amount = attackDamage,
                            KnockbackDirection = dir,
                            KnockbackForce = 6.2f,
                            Attacker = gameObject,
                            IsCritical = false,
                            IsProjectile = false
                        });
                        if (fxPrefab != null) Instantiate(fxPrefab, target.transform.position, Quaternion.identity);
                        AudioManager.Instance?.PlaySlash(0.75f);
                    }
                }
            }

            yield return new WaitForSeconds(0.24f);
            _cooldownTimer = attackCooldown;
            _isActing = false;
        }

        private IEnumerator MonkHealRoutine()
        {
            _isActing = true;
            if (_anim != null) { _anim.SetBool(AnimIsMoving, false); _anim.SetTrigger(AnimAttack); }
            yield return new WaitForSeconds(0.25f);

            if (PlayerController.Instance != null && PlayerController.Instance.Health.IsAlive)
            {
                PlayerController.Instance.Health.Heal(healAmount);
                if (fxPrefab != null) Instantiate(fxPrefab, PlayerController.Instance.transform.position, Quaternion.identity);
                AudioManager.Instance?.PlayHeal(0.8f);
            }

            yield return new WaitForSeconds(0.30f);
            _cooldownTimer = attackCooldown;
            _isActing = false;
        }

        private void HandleHpChanged(int cur, int max)
        {
            if (_hpRoot != null && _hpFill != null)
            {
                _hpRoot.SetActive(cur < max && cur > 0);
                _hpFill.fillAmount = Mathf.Clamp01((float)cur / Mathf.Max(1, max));
            }
        }

        private void HandleDied()
        {
            // Companion retreats and recovers instead of permanently vanishing
            StartCoroutine(ReviveRoutine());
        }

        private IEnumerator ReviveRoutine()
        {
            _isActing = true;
            if (_sr != null) _sr.color = new Color(0.5f, 0.7f, 1f, 0.35f);
            yield return new WaitForSeconds(10f);
            Health.Initialize(Health.MaxHp, 0.25f);
            if (_sr != null) _sr.color = Color.white;
            _isActing = false;
        }

        private void BuildMiniBar()
        {
            _hpRoot = new GameObject("AllyBar");
            _hpRoot.transform.SetParent(transform, false);
            _hpRoot.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            _hpRoot.transform.localScale = Vector3.one * 0.01f;
            Canvas c = _hpRoot.AddComponent<Canvas>(); c.renderMode = RenderMode.WorldSpace; c.sortingOrder = 4000;
            _hpRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(84f, 12f);

            GameObject bg = new GameObject("BG"); bg.transform.SetParent(_hpRoot.transform, false);
            RectTransform bRt = bg.AddComponent<RectTransform>(); bRt.anchorMin = Vector2.zero; bRt.anchorMax = Vector2.one; bRt.offsetMin = Vector2.zero; bRt.offsetMax = Vector2.zero;
            bg.AddComponent<Image>().color = new Color(0.08f, 0.12f, 0.18f, 0.85f);

            GameObject fill = new GameObject("Fill"); fill.transform.SetParent(_hpRoot.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>(); fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one; fRt.offsetMin = new Vector2(2, 2); fRt.offsetMax = new Vector2(-2, -2);
            _hpFill = fill.AddComponent<Image>();
            Texture2D tex = new Texture2D(2, 2); tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); tex.Apply();
            _hpFill.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            _hpFill.type = Image.Type.Filled;
            _hpFill.fillMethod = Image.FillMethod.Horizontal;
            _hpFill.color = new Color(0.32f, 0.85f, 1f, 1f);
            _hpRoot.SetActive(false);
        }
    }

    public class CompanionManager : MonoBehaviour
    {
        public static CompanionManager Instance { get; private set; }

        [SerializeField] private GameObject archerPrefab;
        [SerializeField] private GameObject lancerPrefab;
        [SerializeField] private GameObject monkPrefab;

        public static readonly int[] HireCosts = { 60, 90, 80 };

        private readonly Dictionary<CompanionKind, CompanionAI> _active = new Dictionary<CompanionKind, CompanionAI>();

        public event Action OnSquadChanged;

        private void Awake()
        {
            Instance = this;
        }

        public void ConfigurePrefabs(GameObject archer, GameObject lancer, GameObject monk)
        {
            archerPrefab = archer;
            lancerPrefab = lancer;
            monkPrefab = monk;
        }

        public bool IsHired(CompanionKind kind) => _active.ContainsKey(kind) && _active[kind] != null;

        public int GetHireCost(CompanionKind kind) => HireCosts[(int)kind];

        public bool HireCompanion(CompanionKind kind, bool freeRestore = false)
        {
            if (IsHired(kind)) return false;
            int cost = GetHireCost(kind);
            if (!freeRestore)
            {
                if (GameManager.Instance == null || !GameManager.Instance.SpendGold(cost))
                {
                    return false;
                }
            }

            GameObject prefab = kind == CompanionKind.BlueArcher ? archerPrefab : (kind == CompanionKind.BlueLancer ? lancerPrefab : monkPrefab);
            if (prefab == null) return false;

            Vector3 spawnPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position + new Vector3(1.4f, 0.6f, 0f) : Vector3.zero;
            spawnPos = WorldLandBounds.ClampToDryLand(spawnPos);
            GameObject go = Instantiate(prefab, spawnPos, Quaternion.identity);
            CompanionAI ai = go.GetComponent<CompanionAI>();
            if (ai != null) _active[kind] = ai;

            if (!freeRestore)
            {
                AudioManager.Instance?.PlayLevelUp();
                FloatingDamageText.Spawn(spawnPos + new Vector3(0f, 1.0f, 0f), L10n.Get($"comp_{(int)kind}_name"), new Color(0.45f, 0.92f, 1f), 1.15f);
            }
            OnSquadChanged?.Invoke();
            return true;
        }

        public List<int> GetHiredKindIds()
        {
            List<int> list = new List<int>();
            foreach (var kv in _active)
            {
                if (kv.Value != null) list.Add((int)kv.Key);
            }
            return list;
        }

        public void WarpAllNearPlayer()
        {
            if (PlayerController.Instance == null) return;
            Vector2 p = PlayerController.Instance.transform.position;
            int idx = 0;
            foreach (var kv in _active)
            {
                if (kv.Value == null) continue;
                Vector2 offset = new Vector2((idx - 1) * 1.5f, 1.2f);
                kv.Value.transform.position = WorldLandBounds.ClampToDryLand(p + offset);
                kv.Value.Health.Heal(kv.Value.Health.MaxHp);
                idx++;
            }
        }
    }
}
