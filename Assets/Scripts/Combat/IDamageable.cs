using UnityEngine;

namespace TinySwordsARPG.Combat
{
    public struct DamageInfo
    {
        public int Amount;
        public Vector2 KnockbackDirection;
        public float KnockbackForce;
        public GameObject Attacker;
        public bool IsCritical;
        public bool IsProjectile;
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        bool TakeDamage(DamageInfo info);
    }
}
