using System.Collections;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;

namespace TinySwordsARPG.Enemies
{
    public class EnemyMeleeAI : EnemyBase
    {
        [SerializeField] private float lungeSpeed = 6.2f;

        protected override Vector2 ComputeDesiredVelocity()
        {
            if (PlayerTarget == null) return Vector2.zero;

            Vector2 toPlayer = (Vector2)(PlayerTarget.position - transform.position);
            float dist = toPlayer.magnitude;

            if (dist <= data.attackRange && AttackCooldownTimer <= 0f)
            {
                StartCoroutine(MeleeAttackRoutine(toPlayer.normalized));
                return Vector2.zero;
            }

            if (dist > data.attackRange * 0.78f)
            {
                return toPlayer.normalized * data.moveSpeed;
            }

            return Vector2.zero;
        }

        private IEnumerator MeleeAttackRoutine(Vector2 attackDir)
        {
            IsActing = true;
            if (animator != null) animator.SetBool(AnimIsMoving, false);
            FaceTarget(PlayerTarget);

            // Telegraph glow before strike so player can dodge or Perfect Parry!
            Health.TriggerFlash(new Color(1f, 0.78f, 0.25f, 1f), data.telegraphDuration);
            yield return new WaitForSeconds(data.telegraphDuration);

            if (!IsAlive || IsStaggered)
            {
                IsActing = false;
                yield break;
            }

            if (PlayerTarget != null)
            {
                Vector2 updated = (Vector2)(PlayerTarget.position - transform.position);
                if (updated.sqrMagnitude > 0.01f) attackDir = updated.normalized;
                FaceTarget(PlayerTarget);
            }

            if (animator != null) animator.SetTrigger(AnimAttack);
            AudioManager.Instance?.PlaySlash(data.isBoss ? 0.8f : 1.0f);

            // Brief lunge forward during strike (Lancer Boss lunges further!)
            float lungeForce = data.isBoss ? lungeSpeed * 1.45f : lungeSpeed * 0.75f;
            KnockbackVel = attackDir * lungeForce;

            yield return new WaitForSeconds(0.11f);

            if (IsAlive && !IsStaggered && PlayerTarget != null)
            {
                float hitReach = data.attackRange * (data.isBoss ? 1.25f : 1.08f);
                Vector2 hitCenter = (Vector2)transform.position + attackDir * (hitReach * 0.55f);
                float hitRadius = data.isBoss ? 1.35f : 0.95f;

                if (Vector2.Distance(hitCenter, PlayerTarget.position) <= hitRadius)
                {
                    IDamageable targetDmg = PlayerTarget.GetComponent<IDamageable>();
                    if (targetDmg != null && targetDmg.IsAlive)
                    {
                        targetDmg.TakeDamage(new DamageInfo
                        {
                            Amount = data.attackDamage,
                            KnockbackDirection = attackDir,
                            KnockbackForce = data.isBoss ? 8.5f : 5.2f,
                            Attacker = gameObject,
                            IsCritical = data.isBoss,
                            IsProjectile = false
                        });
                    }
                }
            }

            yield return new WaitForSeconds(data.isBoss ? 0.34f : 0.28f);
            AttackCooldownTimer = data.attackCooldown;
            IsActing = false;
        }
    }
}
