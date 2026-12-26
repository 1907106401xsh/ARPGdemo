using System;
using System.Collections;
using UnityEngine;

namespace TinySwordsARPG.Combat
{
    public class HealthSystem : MonoBehaviour, IDamageable
    {
        [SerializeField] private int maxHp = 100;
        [SerializeField] private float invulnerabilityDuration = 0.25f;
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color guardFlashColor = new Color(0.55f, 0.85f, 1f, 1f);

        public int MaxHp => maxHp;
        public int CurrentHp { get; private set; }
        public bool IsAlive => CurrentHp > 0;
        public bool IsInvulnerable { get; private set; }
        public bool IsGuarding { get; set; }
        public float GuardDamageReduction { get; set; } = 0.75f;
        public Func<DamageInfo, bool> ParryCheck { get; set; }

        public event Action<int, int> OnHealthChanged;
        public event Action<DamageInfo, int, bool> OnDamaged; // info, actualDamage, wasBlocked
        public event Action<DamageInfo> OnParried;
        public event Action<int> OnHealed;
        public event Action OnDied;

        private float _invulnTimer;
        private Color _originalColor = Color.white;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            if (targetRenderer == null) targetRenderer = GetComponentInChildren<SpriteRenderer>();
            if (targetRenderer != null) _originalColor = targetRenderer.color;
            CurrentHp = maxHp;
        }

        private void Update()
        {
            if (_invulnTimer > 0f)
            {
                _invulnTimer -= Time.deltaTime;
                if (_invulnTimer <= 0f)
                {
                    IsInvulnerable = false;
                }
            }
        }

        public void Initialize(int newMaxHp, float invulnDuration = 0.2f)
        {
            maxHp = Mathf.Max(1, newMaxHp);
            invulnerabilityDuration = invulnDuration;
            CurrentHp = maxHp;
            IsInvulnerable = false;
            _invulnTimer = 0f;
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void IncreaseMaxHp(int bonusHp, bool healBonus = true)
        {
            maxHp = Mathf.Max(1, maxHp + bonusHp);
            if (healBonus)
            {
                CurrentHp = Mathf.Min(maxHp, CurrentHp + bonusHp);
            }
            else
            {
                CurrentHp = Mathf.Min(maxHp, CurrentHp);
            }
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void SetCurrentHp(int hp)
        {
            CurrentHp = Mathf.Clamp(hp, 1, maxHp);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
        }

        public void GrantInvulnerability(float duration)
        {
            IsInvulnerable = true;
            _invulnTimer = Mathf.Max(_invulnTimer, duration);
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (!IsAlive || IsInvulnerable) return false;

            if (ParryCheck != null && ParryCheck(info))
            {
                TriggerFlash(new Color(1f, 0.92f, 0.45f, 1f), 0.14f);
                OnParried?.Invoke(info);
                return false;
            }

            bool blocked = IsGuarding;
            int finalDamage = info.Amount;
            if (blocked)
            {
                finalDamage = Mathf.Max(1, Mathf.RoundToInt(info.Amount * (1f - GuardDamageReduction)));
            }

            CurrentHp = Mathf.Max(0, CurrentHp - finalDamage);
            OnHealthChanged?.Invoke(CurrentHp, maxHp);
            OnDamaged?.Invoke(info, finalDamage, blocked);

            TriggerFlash(blocked ? guardFlashColor : hitFlashColor, 0.12f);

            if (invulnerabilityDuration > 0f)
            {
                GrantInvulnerability(invulnerabilityDuration);
            }

            if (CurrentHp <= 0)
            {
                OnDied?.Invoke();
            }

            return true;
        }

        public void Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return;
            int before = CurrentHp;
            CurrentHp = Mathf.Min(maxHp, CurrentHp + amount);
            int delta = CurrentHp - before;
            if (delta > 0)
            {
                OnHealthChanged?.Invoke(CurrentHp, maxHp);
                OnHealed?.Invoke(delta);
                TriggerFlash(new Color(0.55f, 1f, 0.65f, 1f), 0.14f);
            }
        }

        public void TriggerFlash(Color flashColor, float duration)
        {
            if (targetRenderer == null || !gameObject.activeInHierarchy) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(flashColor, duration));
        }

        private IEnumerator FlashRoutine(Color flashColor, float duration)
        {
            targetRenderer.color = flashColor;
            yield return new WaitForSeconds(duration);
            if (targetRenderer != null) targetRenderer.color = _originalColor;
            _flashRoutine = null;
        }
    }
}
