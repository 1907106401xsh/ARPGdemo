using System.Collections;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;

namespace TinySwordsARPG.Enemies
{
    public class EnemyMonkAI : EnemyBase
    {
        [SerializeField] private GameObject healEffectFxPrefab;

        public void ConfigureHealFx(GameObject healFx)
        {
            healEffectFxPrefab = healFx;
        }

        protected override Vector2 ComputeDesiredVelocity()
        {
            if (PlayerTarget == null) return Vector2.zero;

            EnemyBase injuredAlly = FindMostInjuredAlly();
            if (injuredAlly != null && AttackCooldownTimer <= 0f)
            {
                float distToAlly = Vector2.Distance(transform.position, injuredAlly.transform.position);
                if (distToAlly <= data.healRadius)
                {
                    StartCoroutine(ChannelHealRoutine(injuredAlly));
                    return Vector2.zero;
                }
                return ((Vector2)(injuredAlly.transform.position - transform.position)).normalized * data.moveSpeed;
            }

            // Keep safe distance from player
            Vector2 toPlayer = (Vector2)(PlayerTarget.position - transform.position);
            float distToPlayer = toPlayer.magnitude;
            if (distToPlayer < 4.5f)
            {
                return -toPlayer.normalized * data.moveSpeed;
            }
            if (distToPlayer > 7.5f)
            {
                return toPlayer.normalized * (data.moveSpeed * 0.7f);
            }

            return Vector2.zero;
        }

        private EnemyBase FindMostInjuredAlly()
        {
            EnemyBase[] all = FindObjectsOfType<EnemyBase>();
            EnemyBase best = null;
            float lowestRatio = 0.92f;
            foreach (EnemyBase e in all)
            {
                if (e == null || !e.IsAlive) continue;
                float ratio = (float)e.Health.CurrentHp / Mathf.Max(1, e.Health.MaxHp);
                if (ratio < lowestRatio)
                {
                    lowestRatio = ratio;
                    best = e;
                }
            }
            return best;
        }

        private IEnumerator ChannelHealRoutine(EnemyBase ally)
        {
            IsActing = true;
            if (animator != null)
            {
                animator.SetBool(AnimIsMoving, false);
                animator.SetTrigger(AnimAttack);
            }

            Health.TriggerFlash(new Color(0.55f, 1f, 0.78f, 1f), data.telegraphDuration);
            yield return new WaitForSeconds(data.telegraphDuration);

            if (IsAlive && !IsStaggered)
            {
                AudioManager.Instance?.PlayHeal();
                Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, data.healRadius + 1.2f);
                foreach (Collider2D col in hits)
                {
                    EnemyBase e = col.GetComponent<EnemyBase>();
                    if (e != null && e.IsAlive && e.Health.CurrentHp < e.Health.MaxHp)
                    {
                        e.Health.Heal(data.healAmount);
                        FloatingDamageText.Spawn(e.transform.position + new Vector3(0f, 0.85f, 0f), $"+{data.healAmount}", new Color(0.5f, 1f, 0.65f), 0.9f);
                        if (healEffectFxPrefab != null)
                        {
                            Instantiate(healEffectFxPrefab, e.transform.position, Quaternion.identity);
                        }
                    }
                }
            }

            yield return new WaitForSeconds(0.45f);
            AttackCooldownTimer = data.attackCooldown;
            IsActing = false;
        }
    }
}
