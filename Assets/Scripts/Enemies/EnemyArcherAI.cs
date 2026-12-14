using System.Collections;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;

namespace TinySwordsARPG.Enemies
{
    public class EnemyArcherAI : EnemyBase
    {
        [SerializeField] private GameObject arrowPrefab;
        [SerializeField] private GameObject arrowHitFxPrefab;

        public void ConfigureArrow(GameObject arrow, GameObject hitFx)
        {
            arrowPrefab = arrow;
            arrowHitFxPrefab = hitFx;
        }

        protected override Vector2 ComputeDesiredVelocity()
        {
            if (PlayerTarget == null) return Vector2.zero;

            Vector2 toPlayer = (Vector2)(PlayerTarget.position - transform.position);
            float dist = toPlayer.magnitude;

            // Kite away if player rushes too close
            if (dist < data.preferredRange * 0.55f)
            {
                return -toPlayer.normalized * (data.moveSpeed * 1.05f);
            }

            if (dist <= data.attackRange && AttackCooldownTimer <= 0f)
            {
                StartCoroutine(ShootRoutine());
                return Vector2.zero;
            }

            if (dist > data.preferredRange)
            {
                return toPlayer.normalized * data.moveSpeed;
            }

            // Light lateral strafe
            Vector2 perp = new Vector2(-toPlayer.y, toPlayer.x).normalized;
            return perp * (data.moveSpeed * 0.45f);
        }

        private IEnumerator ShootRoutine()
        {
            IsActing = true;
            if (animator != null) animator.SetBool(AnimIsMoving, false);
            FaceTarget(PlayerTarget);

            Health.TriggerFlash(new Color(1f, 0.85f, 0.35f, 1f), data.telegraphDuration);
            if (animator != null) animator.SetTrigger(AnimAttack);

            yield return new WaitForSeconds(data.telegraphDuration);

            if (IsAlive && !IsStaggered && PlayerTarget != null && arrowPrefab != null)
            {
                FaceTarget(PlayerTarget);
                Vector2 aimDir = ((Vector2)(PlayerTarget.position - transform.position)).normalized;
                Vector3 spawnPos = transform.position + (Vector3)(aimDir * 0.55f) + new Vector3(0f, 0.1f, 0f);
                GameObject arrowGo = Instantiate(arrowPrefab, spawnPos, Quaternion.identity);
                Projectile2D proj = arrowGo.GetComponent<Projectile2D>();
                if (proj != null)
                {
                    proj.Launch(aimDir, gameObject, data.attackDamage, data.projectileSpeed, true, arrowHitFxPrefab);
                }
                AudioManager.Instance?.PlayArrow();
            }

            yield return new WaitForSeconds(0.32f);
            AttackCooldownTimer = data.attackCooldown;
            IsActing = false;
        }
    }
}
