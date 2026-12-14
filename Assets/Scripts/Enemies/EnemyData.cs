using UnityEngine;

namespace TinySwordsARPG.Enemies
{
    public enum EnemyRole
    {
        MeleeWarrior,
        RangedArcher,
        EliteLancerBoss,
        SupportMonk
    }

    [CreateAssetMenu(fileName = "EnemyData", menuName = "TinySwords ARPG/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        public string displayName = "Red Raider";
        public EnemyRole role = EnemyRole.MeleeWarrior;
        public bool isBoss = false;

        [Header("Vitals & Speed")]
        public int maxHp = 65;
        public float moveSpeed = 2.65f;
        public float knockbackResistance = 0.15f;

        [Header("Combat")]
        public int attackDamage = 14;
        public float attackRange = 1.45f;
        public float preferredRange = 1.2f;
        public float attackCooldown = 1.35f;
        public float telegraphDuration = 0.42f;
        public float projectileSpeed = 8.8f;
        public int healAmount = 24;
        public float healRadius = 4.2f;

        [Header("Rewards")]
        public int scoreValue = 100;
        public int xpValue = 28;
        public int goldDropCount = 2;
        [Range(0f, 1f)] public float meatDropChance = 0.25f;
    }
}
