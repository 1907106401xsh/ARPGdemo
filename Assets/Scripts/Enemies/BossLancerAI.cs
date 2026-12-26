using System.Collections;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;

namespace TinySwordsARPG.Enemies
{
    /// <summary>
    /// Multi-phase World Boss AI for Black Lancer Commander:
    /// Phase 1: Directional lance thrusts & charge
    /// Phase 2 (<65% HP): Shield Defence stance with counter-thrust
    /// Phase 3 (<35% HP): Enraged Obsidian Shockwave AoE slam (Explosion_02)
    /// </summary>
    public class BossLancerAI : EnemyBase
    {
        [SerializeField] private float chargeSpeed = 9.8f;
        [SerializeField] private GameObject shockwaveFxPrefab;

        private int _phase = 1;
        private int _attackCycle = 0;

        private static readonly int AnimDirIndex = Animator.StringToHash("DirIndex");
        private static readonly int AnimIsDefending = Animator.StringToHash("IsDefending");

        public void ConfigureBossFx(GameObject shockwaveFx)
        {
            shockwaveFxPrefab = shockwaveFx;
        }

        protected override void Awake()
        {
            base.Awake();
            Health.GuardDamageReduction = 0.65f;
        }

        protected override void Update()
        {
            base.Update();
            if (!IsAlive || !IsAggroed) return;

            float hpRatio = (float)Health.CurrentHp / Mathf.Max(1, Health.MaxHp);
            if (_phase == 1 && hpRatio <= 0.65f)
            {
                _phase = 2;
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.3f, 0f), L10n.Get("boss_phase2"), new Color(1f, 0.82f, 0.25f), 1.35f);
                AudioManager.Instance?.PlayWaveHorn();
                CameraRig2D.Instance?.AddShake(0.45f);
            }
            else if (_phase < 3 && hpRatio <= 0.35f)
            {
                _phase = 3;
                FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.3f, 0f), L10n.Get("boss_phase3"), new Color(1f, 0.35f, 0.30f), 1.4f);
                AudioManager.Instance?.PlayExplosion(1.1f);
                CameraRig2D.Instance?.AddShake(0.65f);
            }
        }

        protected override Vector2 ComputeDesiredVelocity()
        {
            if (PlayerTarget == null) return Vector2.zero;

            Vector2 toPlayer = (Vector2)(PlayerTarget.position - transform.position);
            float dist = toPlayer.magnitude;

            if (dist <= data.attackRange + (_phase >= 2 ? 1.4f : 0.4f) && AttackCooldownTimer <= 0f)
            {
                _attackCycle++;
                if (_phase >= 3 && _attackCycle % 3 == 0)
                {
                    StartCoroutine(ShockwaveSlamRoutine());
                }
                else if (_phase >= 2 && _attackCycle % 2 == 0)
                {
                    StartCoroutine(ShieldBraceAndCounterRoutine());
                }
                else
                {
                    StartCoroutine(DirectionalLanceChargeRoutine(toPlayer.normalized));
                }
                return Vector2.zero;
            }

            if (dist > data.attackRange * 0.72f)
            {
                return toPlayer.normalized * (data.moveSpeed * (_phase == 3 ? 1.18f : 1f));
            }

            return Vector2.zero;
        }

        private int ComputeDirectionIndex(Vector2 dir)
        {
            // Maps angle to 0:Right, 1:UpRight, 2:Up, 3:DownRight, 4:Down (with flipX for left side)
            if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.1f)
            {
                spriteRenderer.flipX = dir.x < 0f;
            }
            float absX = Mathf.Abs(dir.x);
            float angle = Mathf.Atan2(dir.y, absX) * Mathf.Rad2Deg;
            if (angle > 62f) return 2;       // Up
            if (angle > 22f) return 1;       // UpRight
            if (angle < -62f) return 4;      // Down
            if (angle < -22f) return 3;      // DownRight
            return 0;                        // Right
        }

        private IEnumerator DirectionalLanceChargeRoutine(Vector2 dir)
        {
            IsActing = true;
            if (animator != null)
            {
                animator.SetBool(AnimIsMoving, false);
                animator.SetInteger(AnimDirIndex, ComputeDirectionIndex(dir));
            }

            Health.TriggerFlash(new Color(1f, 0.78f, 0.25f, 1f), data.telegraphDuration);
            yield return new WaitForSeconds(data.telegraphDuration);

            if (!IsAlive || IsStaggered) { IsActing = false; yield break; }

            if (PlayerTarget != null)
            {
                Vector2 updated = (Vector2)(PlayerTarget.position - transform.position);
                if (updated.sqrMagnitude > 0.01f) dir = updated.normalized;
                if (animator != null) animator.SetInteger(AnimDirIndex, ComputeDirectionIndex(dir));
            }

            if (animator != null) animator.SetTrigger(AnimAttack);
            AudioManager.Instance?.PlayHeavySlash(0.95f);
            KnockbackVel = dir * chargeSpeed;

            yield return new WaitForSeconds(0.12f);

            if (IsAlive && !IsStaggered && PlayerTarget != null)
            {
                Vector2 hitCenter = (Vector2)transform.position + dir * 1.45f;
                if (Vector2.Distance(hitCenter, PlayerTarget.position) <= 1.55f)
                {
                    IDamageable dmg = PlayerTarget.GetComponent<IDamageable>();
                    if (dmg != null && dmg.IsAlive)
                    {
                        dmg.TakeDamage(new DamageInfo
                        {
                            Amount = data.attackDamage,
                            KnockbackDirection = dir,
                            KnockbackForce = 9.0f,
                            Attacker = gameObject,
                            IsCritical = true,
                            IsProjectile = false
                        });
                    }
                }
            }

            yield return new WaitForSeconds(0.32f);
            AttackCooldownTimer = data.attackCooldown * (_phase == 3 ? 0.78f : 1f);
            IsActing = false;
        }

        private IEnumerator ShieldBraceAndCounterRoutine()
        {
            IsActing = true;
            Health.IsGuarding = true;
            if (animator != null)
            {
                animator.SetBool(AnimIsMoving, false);
                animator.SetBool(AnimIsDefending, true);
            }
            FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.15f, 0f), L10n.Get("boss_guarding"), new Color(0.65f, 0.88f, 1f), 1.0f);

            yield return new WaitForSeconds(1.1f);

            Health.IsGuarding = false;
            if (animator != null) animator.SetBool(AnimIsDefending, false);

            if (IsAlive && !IsStaggered && PlayerTarget != null)
            {
                Vector2 dir = ((Vector2)(PlayerTarget.position - transform.position)).normalized;
                yield return DirectionalLanceChargeRoutine(dir);
            }
            else
            {
                AttackCooldownTimer = 0.8f;
                IsActing = false;
            }
        }

        private IEnumerator ShockwaveSlamRoutine()
        {
            IsActing = true;
            if (animator != null) animator.SetBool(AnimIsMoving, false);
            FloatingDamageText.Spawn(transform.position + new Vector3(0f, 1.25f, 0f), L10n.Get("boss_shockwave"), new Color(1f, 0.35f, 0.25f), 1.25f);
            Health.TriggerFlash(new Color(1f, 0.25f, 0.2f, 1f), 0.75f);

            yield return new WaitForSeconds(0.75f);

            if (IsAlive && !IsStaggered)
            {
                if (animator != null) animator.SetTrigger(AnimAttack);
                if (shockwaveFxPrefab != null)
                {
                    GameObject fx = Instantiate(shockwaveFxPrefab, transform.position, Quaternion.identity);
                    fx.transform.localScale = Vector3.one * 2.2f;
                }
                AudioManager.Instance?.PlayExplosion(1.15f);
                CameraRig2D.Instance?.AddShake(0.78f);

                if (PlayerTarget != null && Vector2.Distance(transform.position, PlayerTarget.position) <= 3.8f)
                {
                    Vector2 dir = ((Vector2)(PlayerTarget.position - transform.position)).normalized;
                    IDamageable dmg = PlayerTarget.GetComponent<IDamageable>();
                    if (dmg != null && dmg.IsAlive)
                    {
                        dmg.TakeDamage(new DamageInfo
                        {
                            Amount = Mathf.RoundToInt(data.attackDamage * 1.45f),
                            KnockbackDirection = dir,
                            KnockbackForce = 12f,
                            Attacker = gameObject,
                            IsCritical = true,
                            IsProjectile = false
                        });
                    }
                }
            }

            yield return new WaitForSeconds(0.45f);
            AttackCooldownTimer = data.attackCooldown;
            IsActing = false;
        }
    }
}
