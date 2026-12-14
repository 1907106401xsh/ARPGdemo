using UnityEngine;

namespace TinySwordsARPG.Player
{
    [CreateAssetMenu(fileName = "PlayerStats", menuName = "TinySwords ARPG/Player Stats")]
    public class PlayerStatsData : ScriptableObject
    {
        [Header("Vitals")]
        public int maxHp = 120;
        public float invulnerabilityDuration = 0.35f;

        [Header("Movement")]
        public float moveSpeed = 5.4f;
        public float guardMoveSpeed = 2.1f;
        public float dashSpeed = 13.5f;
        public float dashDuration = 0.20f;
        public float dashCooldown = 0.85f;

        [Header("Sword Combo")]
        public int attack1Damage = 22;
        public int attack2Damage = 34;
        public float attackRange = 1.65f;
        public float attackRadius = 1.25f;
        public float attackDuration = 0.28f;
        public float comboWindow = 0.52f;
        public float attackLungeSpeed = 4.2f;
        public float criticalChance = 0.18f;

        [Header("Whirlwind Skill (Q / E)")]
        public int spinSkillDamage = 48;
        public float spinSkillRadius = 2.45f;
        public float spinSkillCooldown = 4.5f;

        [Header("Guard & Perfect Parry (RMB / K)")]
        public float guardDamageReduction = 0.75f;
        public float perfectParryWindow = 0.24f;
        public float parryStaggerDuration = 1.2f;
    }
}
