using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.UI;
using TinySwordsARPG.World;

namespace TinySwordsARPG.Player
{
    public enum HeroClass
    {
        Warrior = 0,
        Archer = 1,
        Lancer = 2
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(HealthSystem))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Config")]
        [SerializeField] private PlayerStatsData stats;

        [Header("References")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private RuntimeAnimatorController warriorController;
        [SerializeField] private RuntimeAnimatorController archerController;
        [SerializeField] private RuntimeAnimatorController lancerController;
        [SerializeField] private GameObject playerArrowPrefab;
        [SerializeField] private GameObject dashDustFxPrefab;
        [SerializeField] private GameObject hitFxPrefab;
        [SerializeField] private GameObject spinExplosionFxPrefab;

        public HealthSystem Health { get; private set; }
        public PlayerStatsData Stats => stats;
        public HeroClass CurrentClass { get; private set; } = HeroClass.Warrior;
        public event Action<HeroClass> OnClassChanged;

        public bool IsInPerfectParryWindow => _isGuarding && (Time.time - _guardStartTime) <= stats.perfectParryWindow;
        public float DashCooldownNormalized => stats != null && stats.dashCooldown > 0f ? Mathf.Clamp01(_dashCooldownTimer / stats.dashCooldown) : 0f;
        public float SpinCooldownNormalized => stats != null && stats.spinSkillCooldown > 0f ? Mathf.Clamp01(_spinCooldownTimer / stats.spinSkillCooldown) : 0f;
        public float SpinCooldownRemaining => Mathf.Max(0f, _spinCooldownTimer);
        public float DashCooldownRemaining => Mathf.Max(0f, _dashCooldownTimer);

        public int EffectiveAttack1 => Mathf.RoundToInt((stats.attack1Damage + GetEquipAttack()) * _damageMultiplier * GetClassDamageMult());
        public float EffectiveMoveSpeed => (stats.moveSpeed + (InventorySystem.Instance != null ? InventorySystem.Instance.BonusMoveSpeed : 0f)) * (CurrentClass == HeroClass.Archer ? 1.08f : 1f);
        public float EffectiveCritChance => Mathf.Clamp01(stats.criticalChance + (InventorySystem.Instance != null ? InventorySystem.Instance.BonusCritChance : 0f) + (CurrentClass == HeroClass.Archer ? 0.10f : 0f));
        public float EffectiveGuardReduction => Mathf.Clamp(stats.guardDamageReduction + (InventorySystem.Instance != null ? InventorySystem.Instance.BonusGuardReduction : 0f) + (CurrentClass == HeroClass.Lancer ? 0.08f : 0f), 0.5f, 0.94f);

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private Vector2 _facingDir = Vector2.right;
        private Vector2 _knockbackVel;
        private Vector3 _baseScale;

        private bool _isDashing;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private Vector2 _dashDir;

        private bool _isAttacking;
        private float _attackTimer;
        private int _comboStep;
        private float _comboResetTimer;
        private bool _queuedAttack;
        private Vector2 _attackDir;

        private bool _isGuarding;
        private float _guardStartTime;

        private float _spinCooldownTimer;
        private float _damageMultiplier = 1f;
        private float _footstepDustTimer;

        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");
        private static readonly int AnimIsGuarding = Animator.StringToHash("IsGuarding");
        private static readonly int AnimAttack1 = Animator.StringToHash("Attack1");
        private static readonly int AnimAttack2 = Animator.StringToHash("Attack2");

        private void Awake()
        {
            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            Health = GetComponent<HealthSystem>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _baseScale = transform.localScale;

            if (stats == null) stats = ScriptableObject.CreateInstance<PlayerStatsData>();

            Health.Initialize(stats.maxHp, stats.invulnerabilityDuration);
            Health.GuardDamageReduction = stats.guardDamageReduction;
            Health.ParryCheck = HandleParryCheck;
            Health.OnDamaged += HandleDamaged;
            Health.OnHealed += HandleHealed;
            Health.OnDied += HandleDied;
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelUp -= HandleLevelUp;
                GameManager.Instance.OnLevelUp += HandleLevelUp;
            }
            ApplyEquipmentStats(0);
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnLevelUp -= HandleLevelUp;
            }
        }

        public void ConfigurePrefabs(PlayerStatsData statsAsset, GameObject dashDust, GameObject hitFx, GameObject spinFx,
            RuntimeAnimatorController warriorCtrl = null, RuntimeAnimatorController archerCtrl = null, RuntimeAnimatorController lancerCtrl = null, GameObject arrowPrefab = null)
        {
            if (statsAsset != null) stats = statsAsset;
            dashDustFxPrefab = dashDust;
            hitFxPrefab = hitFx;
            spinExplosionFxPrefab = spinFx;
            if (warriorCtrl != null) warriorController = warriorCtrl;
            if (archerCtrl != null) archerController = archerCtrl;
            if (lancerCtrl != null) lancerController = lancerCtrl;
            if (arrowPrefab != null) playerArrowPrefab = arrowPrefab;
        }

        public void SwitchClass(HeroClass nextClass, bool silent = false)
        {
            CurrentClass = nextClass;
            if (animator != null)
            {
                if (nextClass == HeroClass.Archer && archerController != null) animator.runtimeAnimatorController = archerController;
                else if (nextClass == HeroClass.Lancer && lancerController != null) animator.runtimeAnimatorController = lancerController;
                else if (warriorController != null) animator.runtimeAnimatorController = warriorController;
            }
            Health.GuardDamageReduction = EffectiveGuardReduction;
            OnClassChanged?.Invoke(CurrentClass);

            if (!silent)
            {
                SpawnFx(spinExplosionFxPrefab, transform.position, 0.95f, new Color(0.65f, 0.90f, 1f, 0.9f));
                AudioManager.Instance?.PlayHeal(0.9f);
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.0f, 0f), L10n.Get($"class_{(int)nextClass}_name"), new Color(0.55f, 0.92f, 1f), 1.2f);
            }
        }

        public void ApplyLevelScaling(int level)
        {
            _damageMultiplier = 1f + Mathf.Max(0, level - 1) * 0.15f;
            int equipHp = InventorySystem.Instance != null ? InventorySystem.Instance.BonusMaxHp : 0;
            int targetMaxHp = stats.maxHp + Mathf.Max(0, level - 1) * 20 + equipHp;
            int delta = targetMaxHp - Health.MaxHp;
            if (delta != 0) Health.IncreaseMaxHp(delta, healBonus: false);
        }

        public void ApplyEquipmentStats(int maxHpDelta)
        {
            if (Health == null || stats == null) return;
            if (maxHpDelta != 0) Health.IncreaseMaxHp(maxHpDelta, healBonus: maxHpDelta > 0);
            Health.GuardDamageReduction = EffectiveGuardReduction;
        }

        public void ResetCooldowns()
        {
            _dashCooldownTimer = 0f;
            _spinCooldownTimer = 0f;
        }

        private int GetEquipAttack() => InventorySystem.Instance != null ? InventorySystem.Instance.BonusAttack : 0;
        private float GetClassDamageMult() => CurrentClass == HeroClass.Lancer ? 1.18f : (CurrentClass == HeroClass.Archer ? 0.92f : 1.0f);

        private void Update()
        {
            bool modalOpen = (InventoryShopUI.Instance != null && InventoryShopUI.Instance.IsAnyOpen) ||
                             (ExtraSystemsUI.Instance != null && ExtraSystemsUI.Instance.IsAnyOpen);
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || !Health.IsAlive || modalOpen)
            {
                _moveInput = Vector2.zero;
                _isGuarding = false;
                Health.IsGuarding = false;
                UpdateAnimator();
                return;
            }

            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
            if (_spinCooldownTimer > 0f) _spinCooldownTimer -= Time.deltaTime;

            if (_comboResetTimer > 0f)
            {
                _comboResetTimer -= Time.deltaTime;
                if (_comboResetTimer <= 0f) _comboStep = 0;
            }

            // Quick Class Switch (C key)
            if (Input.GetKeyDown(KeyCode.C) && !_isAttacking && !_isDashing)
            {
                SwitchClass((HeroClass)(((int)CurrentClass + 1) % 3));
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            _moveInput = new Vector2(h, v).normalized;

            if (_moveInput.sqrMagnitude > 0.01f && !_isAttacking && !_isDashing)
            {
                _facingDir = _moveInput;
            }

            bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

            bool guardHeld = ((!pointerOverUi && Input.GetMouseButton(1)) || Input.GetKey(KeyCode.K)) && !_isDashing && !_isAttacking;
            if (guardHeld && !_isGuarding)
            {
                _guardStartTime = Time.time;
                FaceAimDirection();
                AudioManager.Instance?.PlayUIClick(0.75f);
            }
            _isGuarding = guardHeld;
            Health.IsGuarding = _isGuarding;

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift)) && !_isDashing && _dashCooldownTimer <= 0f)
            {
                StartDash();
            }

            if ((Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.E)) && !_isDashing && _spinCooldownTimer <= 0f)
            {
                PerformClassSpecialSkill();
            }

            bool attackPressed = (!pointerOverUi && Input.GetMouseButtonDown(0)) || Input.GetKeyDown(KeyCode.J);
            if (attackPressed && !_isDashing)
            {
                if (_isAttacking) _queuedAttack = true;
                else StartAttack();
            }

            if (_isDashing)
            {
                _dashTimer -= Time.deltaTime;
                if (_dashTimer <= 0f) _isDashing = false;
            }

            if (_isAttacking)
            {
                _attackTimer -= Time.deltaTime;
                if (_attackTimer <= 0f)
                {
                    _isAttacking = false;
                    if (_queuedAttack)
                    {
                        _queuedAttack = false;
                        StartAttack();
                    }
                }
            }

            if (!_isDashing && !_isAttacking && _moveInput.sqrMagnitude > 0.2f)
            {
                _footstepDustTimer -= Time.deltaTime;
                if (_footstepDustTimer <= 0f)
                {
                    _footstepDustTimer = 0.30f;
                    SpawnFx(dashDustFxPrefab, transform.position + new Vector3(0f, -0.35f, 0f), 0.55f);
                }
            }

            UpdateVisualFacing();
            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            bool modalOpen = (InventoryShopUI.Instance != null && InventoryShopUI.Instance.IsAnyOpen) ||
                             (ExtraSystemsUI.Instance != null && ExtraSystemsUI.Instance.IsAnyOpen);
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing || !Health.IsAlive || modalOpen)
            {
                _rb.velocity = Vector2.zero;
                return;
            }

            _knockbackVel = Vector2.Lerp(_knockbackVel, Vector2.zero, Time.fixedDeltaTime * 11f);
            float runSpeed = EffectiveMoveSpeed;

            Vector2 desiredVel;
            if (_isDashing)
            {
                desiredVel = _dashDir * stats.dashSpeed;
            }
            else if (_isAttacking)
            {
                float lungeFactor = Mathf.Clamp01(_attackTimer / Mathf.Max(0.01f, stats.attackDuration));
                float classLunge = CurrentClass == HeroClass.Archer ? 0.1f : (CurrentClass == HeroClass.Lancer ? 1.35f : 0.7f);
                desiredVel = _attackDir * (stats.attackLungeSpeed * lungeFactor * classLunge) + _moveInput * (runSpeed * 0.25f) + _knockbackVel;
            }
            else
            {
                float speed = _isGuarding ? stats.guardMoveSpeed : runSpeed;
                desiredVel = _moveInput * speed + _knockbackVel;
            }

            Vector2 nextPos = _rb.position + desiredVel * Time.fixedDeltaTime;
            if (!WorldLandBounds.IsPointOnDryLand(nextPos))
            {
                Vector2 tryX = new Vector2(nextPos.x, _rb.position.y);
                Vector2 tryY = new Vector2(_rb.position.x, nextPos.y);
                if (WorldLandBounds.IsPointOnDryLand(tryX)) desiredVel.y = 0f;
                else if (WorldLandBounds.IsPointOnDryLand(tryY)) desiredVel.x = 0f;
                else
                {
                    desiredVel = Vector2.zero;
                    _rb.MovePosition(WorldLandBounds.ClampToDryLand(_rb.position));
                }
            }

            _rb.velocity = desiredVel;
        }

        private void StartDash()
        {
            _isDashing = true;
            _isAttacking = false;
            _isGuarding = false;
            Health.IsGuarding = false;
            _queuedAttack = false;

            _dashTimer = stats.dashDuration;
            _dashCooldownTimer = stats.dashCooldown;
            _dashDir = _moveInput.sqrMagnitude > 0.01f ? _moveInput.normalized : _facingDir.normalized;
            _facingDir = _dashDir;

            Health.GrantInvulnerability(stats.dashDuration + 0.08f);
            SpawnFx(dashDustFxPrefab, transform.position + new Vector3(0f, -0.3f, 0f), 0.95f);
            AudioManager.Instance?.PlayDash();
            StartCoroutine(ScalePopRoutine(1.14f, 0.88f, 0.16f));
        }

        private void StartAttack()
        {
            _isGuarding = false;
            Health.IsGuarding = false;
            _isAttacking = true;
            _attackTimer = CurrentClass == HeroClass.Archer ? 0.26f : stats.attackDuration;

            FaceAimDirection();
            _attackDir = _facingDir;

            _comboStep = (_comboStep == 1) ? 2 : 1;
            _comboResetTimer = stats.comboWindow;

            if (animator != null)
            {
                animator.ResetTrigger(AnimAttack1);
                animator.ResetTrigger(AnimAttack2);
                animator.SetTrigger(_comboStep == 1 ? AnimAttack1 : AnimAttack2);
            }

            if (CurrentClass == HeroClass.Archer)
            {
                AudioManager.Instance?.PlayArrow(0.95f);
                StartCoroutine(FireArcherShotDelayed(0.08f));
            }
            else
            {
                if (_comboStep == 1) AudioManager.Instance?.PlaySlash();
                else AudioManager.Instance?.PlayHeavySlash();
                StartCoroutine(ApplyMeleeHitDelayed(_comboStep, 0.09f));
            }
        }

        private IEnumerator FireArcherShotDelayed(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Health.IsAlive) yield break;

            // Also chop/mine adjacent resource nodes if standing right next to one!
            HitAdjacentResources(1.5f);

            if (playerArrowPrefab != null)
            {
                bool isCrit = UnityEngine.Random.value < EffectiveCritChance;
                int dmg = Mathf.RoundToInt(EffectiveAttack1 * (isCrit ? 1.45f : 1.0f));
                GameObject arrow = Instantiate(playerArrowPrefab, transform.position + (Vector3)(_attackDir * 0.55f) + new Vector3(0f, 0.1f, 0f), Quaternion.identity);
                Projectile2D proj = arrow.GetComponent<Projectile2D>();
                if (proj != null) proj.Launch(_attackDir, gameObject, dmg, 13.5f, false, hitFxPrefab);
            }
        }

        private void HitAdjacentResources(float radius)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)transform.position + _attackDir * 0.8f, radius);
            foreach (Collider2D col in hits)
            {
                ResourceNode node = col.GetComponent<ResourceNode>();
                if (node != null && node.IsAlive)
                {
                    node.TakeDamage(new DamageInfo { Amount = 1, Attacker = gameObject });
                    break;
                }
            }
        }

        private IEnumerator ApplyMeleeHitDelayed(int step, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (!Health.IsAlive) yield break;

            bool isFinisher = step == 2;
            float classReach = CurrentClass == HeroClass.Lancer ? 1.45f : 1.0f;
            float reach = stats.attackRange * classReach * (isFinisher ? 1.15f : 1f);
            float radius = stats.attackRadius * (CurrentClass == HeroClass.Lancer ? 1.1f : 1f) * (isFinisher ? 1.22f : 1f);
            Vector2 hitCenter = (Vector2)transform.position + _attackDir * (reach * 0.65f);

            Collider2D[] hits = Physics2D.OverlapCircleAll(hitCenter, radius);
            int enemyHitCount = 0;

            foreach (Collider2D col in hits)
            {
                if (col.gameObject == gameObject) continue;

                ResourceNode node = col.GetComponent<ResourceNode>();
                if (node != null && node.IsAlive)
                {
                    node.TakeDamage(new DamageInfo { Amount = 1, Attacker = gameObject });
                    continue;
                }

                EnemyBase enemy = col.GetComponent<EnemyBase>();
                if (enemy == null || !enemy.IsAlive) continue;

                bool isCrit = UnityEngine.Random.value < EffectiveCritChance || isFinisher;
                int baseDmg = (isFinisher ? stats.attack2Damage : stats.attack1Damage) + GetEquipAttack();
                int finalDmg = Mathf.RoundToInt(baseDmg * _damageMultiplier * GetClassDamageMult() * (isCrit ? 1.35f : 1f));

                Vector2 dir = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = _attackDir;

                DamageInfo info = new DamageInfo
                {
                    Amount = finalDmg,
                    KnockbackDirection = dir,
                    KnockbackForce = isFinisher ? 8.5f : 5.2f,
                    Attacker = gameObject,
                    IsCritical = isCrit,
                    IsProjectile = false
                };

                if (enemy.TakeDamage(info))
                {
                    enemyHitCount++;
                    GameManager.Instance?.RegisterHitCombo();
                    SpawnFx(hitFxPrefab, enemy.transform.position + new Vector3(0f, 0.15f, 0f), isFinisher ? 0.85f : 0.65f);
                }
            }

            if (enemyHitCount > 0)
            {
                AudioManager.Instance?.PlayHit(isFinisher ? 1.0f : 0.85f);
                HitStopManager.Instance?.Trigger(isFinisher ? 0.065f : 0.042f);
                CameraRig2D.Instance?.AddShake(isFinisher ? 0.42f : 0.24f);
            }
        }

        private void PerformClassSpecialSkill()
        {
            _spinCooldownTimer = stats.spinSkillCooldown;
            _isGuarding = false;
            Health.IsGuarding = false;
            _isAttacking = true;
            _attackTimer = 0.34f;
            FaceAimDirection();
            _attackDir = _facingDir;

            if (animator != null)
            {
                animator.ResetTrigger(AnimAttack2);
                animator.SetTrigger(AnimAttack2);
            }

            if (CurrentClass == HeroClass.Archer && playerArrowPrefab != null)
            {
                // Archer Special: 5-Arrow Fan Volley!
                AudioManager.Instance?.PlayHeavySlash(1.0f);
                CameraRig2D.Instance?.AddShake(0.32f);
                int dmg = Mathf.RoundToInt((stats.spinSkillDamage * 0.72f + GetEquipAttack()) * _damageMultiplier);
                float[] angles = { -22f, -11f, 0f, 11f, 22f };
                foreach (float deg in angles)
                {
                    Vector2 dir = Quaternion.Euler(0f, 0f, deg) * _attackDir;
                    GameObject a = Instantiate(playerArrowPrefab, transform.position + (Vector3)(dir * 0.55f), Quaternion.identity);
                    Projectile2D p = a.GetComponent<Projectile2D>();
                    if (p != null) p.Launch(dir, gameObject, dmg, 14.5f, false, hitFxPrefab);
                }
                return;
            }

            // Warrior Whirlwind / Lancer Piercing Surge
            if (CurrentClass == HeroClass.Lancer)
            {
                _knockbackVel = _attackDir * 14f;
                Health.GrantInvulnerability(0.30f);
            }

            SpawnFx(spinExplosionFxPrefab, transform.position + (CurrentClass == HeroClass.Lancer ? (Vector3)(_attackDir * 1.1f) : Vector3.zero), 1.35f, new Color(0.75f, 0.94f, 1f, 0.92f));
            AudioManager.Instance?.PlayExplosion();
            CameraRig2D.Instance?.AddShake(0.55f);
            StartCoroutine(ScalePopRoutine(1.22f, 1.22f, 0.22f));

            Vector2 center = CurrentClass == HeroClass.Lancer ? (Vector2)transform.position + _attackDir * 1.2f : (Vector2)transform.position;
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, stats.spinSkillRadius);
            int hitCount = 0;
            foreach (Collider2D col in hits)
            {
                if (col.gameObject == gameObject) continue;

                ResourceNode node = col.GetComponent<ResourceNode>();
                if (node != null && node.IsAlive)
                {
                    node.TakeDamage(new DamageInfo { Amount = 1, Attacker = gameObject });
                    continue;
                }

                EnemyBase enemy = col.GetComponent<EnemyBase>();
                if (enemy == null || !enemy.IsAlive) continue;

                Vector2 dir = ((Vector2)enemy.transform.position - (Vector2)transform.position).normalized;
                if (dir.sqrMagnitude < 0.01f) dir = Vector2.right;

                int dmg = Mathf.RoundToInt((stats.spinSkillDamage + GetEquipAttack() * 1.4f) * _damageMultiplier * GetClassDamageMult());
                DamageInfo info = new DamageInfo
                {
                    Amount = dmg,
                    KnockbackDirection = dir,
                    KnockbackForce = 10.5f,
                    Attacker = gameObject,
                    IsCritical = true,
                    IsProjectile = false
                };

                if (enemy.TakeDamage(info))
                {
                    hitCount++;
                    GameManager.Instance?.RegisterHitCombo();
                }
            }

            if (hitCount > 0) HitStopManager.Instance?.Trigger(0.075f);
        }

        private bool HandleParryCheck(DamageInfo info)
        {
            if (!IsInPerfectParryWindow) return false;
            NotifyParrySuccess(transform.position);
            if (info.Attacker != null)
            {
                EnemyBase attackerEnemy = info.Attacker.GetComponent<EnemyBase>();
                if (attackerEnemy != null)
                    attackerEnemy.ApplyParryStagger(stats.parryStaggerDuration, (attackerEnemy.transform.position - transform.position).normalized);
            }
            return true;
        }

        public void NotifyParrySuccess(Vector3 pos)
        {
            AudioManager.Instance?.PlayParry();
            HitStopManager.Instance?.Trigger(0.08f, 0.03f);
            CameraRig2D.Instance?.AddShake(0.45f);
            FloatingDamageText.Spawn(pos + new Vector3(0f, 0.8f, 0f), L10n.Get("fx_parry"), new Color(1f, 0.9f, 0.32f), 1.25f);
            SpawnFx(hitFxPrefab, pos, 0.9f, new Color(1f, 0.92f, 0.45f, 1f));
            GameManager.Instance?.RegisterHitCombo();
        }

        private void HandleDamaged(DamageInfo info, int actualDamage, bool blocked)
        {
            _knockbackVel = info.KnockbackDirection * (blocked ? info.KnockbackForce * 0.35f : info.KnockbackForce);
            CameraRig2D.Instance?.AddShake(blocked ? 0.18f : 0.45f);
            AudioManager.Instance?.PlayHit(blocked ? 0.6f : 1.0f);

            string msg = blocked ? L10n.Format("fx_block_fmt", actualDamage) : $"-{actualDamage}";
            Color color = blocked ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.38f, 0.36f);
            FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.7f, 0f), msg, color, blocked ? 0.9f : 1.05f);
        }

        private void HandleHealed(int amount)
        {
            FloatingDamageText.Spawn(transform.position + new Vector3(0f, 0.75f, 0f), $"+{amount} HP", new Color(0.42f, 1f, 0.55f), 1.05f);
            StartCoroutine(ScalePopRoutine(1.16f, 1.16f, 0.16f));
        }

        private void HandleLevelUp(int newLevel)
        {
            _damageMultiplier = 1f + (newLevel - 1) * 0.15f;
            Health.IncreaseMaxHp(20, true);
            Health.Heal(40);
            SpawnFx(spinExplosionFxPrefab, transform.position, 1.2f, new Color(1f, 0.92f, 0.42f, 0.95f));
            FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.05f, 0f), L10n.Format("fx_level_fmt", newLevel), new Color(1f, 0.92f, 0.35f), 1.3f);
            StartCoroutine(ScalePopRoutine(1.24f, 1.24f, 0.25f));
        }

        private void HandleDied()
        {
            _isAttacking = false;
            _isDashing = false;
            _isGuarding = false;
            _rb.velocity = Vector2.zero;
            SpawnFx(spinExplosionFxPrefab, transform.position, 1.1f);
            GameManager.Instance?.TriggerDefeat();
        }

        public void TriggerPickupPop()
        {
            StartCoroutine(ScalePopRoutine(1.22f, 1.22f, 0.16f));
        }

        private void FaceAimDirection()
        {
            if (Input.GetMouseButton(0) || Input.GetMouseButton(1) || CurrentClass == HeroClass.Archer)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 mouseWorld = cam.ScreenToWorldPoint(Input.mousePosition);
                    Vector2 toMouse = (Vector2)(mouseWorld - transform.position);
                    if (toMouse.sqrMagnitude > 0.04f)
                    {
                        _facingDir = toMouse.normalized;
                        return;
                    }
                }
            }

            if (_moveInput.sqrMagnitude > 0.01f) _facingDir = _moveInput.normalized;
        }

        private void UpdateVisualFacing()
        {
            if (spriteRenderer != null && Mathf.Abs(_facingDir.x) > 0.05f)
            {
                spriteRenderer.flipX = _facingDir.x < 0f;
            }
        }

        private void UpdateAnimator()
        {
            if (animator == null) return;
            bool moving = _moveInput.sqrMagnitude > 0.01f && !_isAttacking && !_isDashing;
            animator.SetBool(AnimIsMoving, moving);
            animator.SetBool(AnimIsGuarding, _isGuarding);
        }

        private void SpawnFx(GameObject prefab, Vector3 pos, float scale, Color? tint = null)
        {
            if (prefab == null) return;
            GameObject go = Instantiate(prefab, pos, Quaternion.identity);
            go.transform.localScale = Vector3.one * scale;
            if (tint.HasValue)
            {
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                if (sr != null) sr.color = tint.Value;
            }
        }

        private IEnumerator ScalePopRoutine(float peakX, float peakY, float duration)
        {
            float half = duration * 0.5f;
            Vector3 peak = new Vector3(_baseScale.x * peakX, _baseScale.y * peakY, _baseScale.z);
            yield return Ease.Tween(half, t => transform.localScale = Vector3.LerpUnclamped(_baseScale, peak, t), Ease.OutBack, false);
            yield return Ease.Tween(half, t => transform.localScale = Vector3.Lerp(_baseScale, peak, 1f - t), Ease.OutCubic, false);
            transform.localScale = _baseScale;
        }
    }
}
