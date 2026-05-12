using UnityEngine;

namespace MaiGame
{
    public readonly struct CombatHitData
    {
        public CombatHitData(
            GameObject attacker,
            Vector3 origin,
            Vector3 hitPoint,
            Vector3 direction,
            float damage,
            float knockback,
            bool isMelee)
        {
            Attacker = attacker;
            Origin = origin;
            HitPoint = hitPoint;
            Direction = direction;
            Damage = damage;
            Knockback = knockback;
            IsMelee = isMelee;
        }

        public GameObject Attacker { get; }
        public Vector3 Origin { get; }
        public Vector3 HitPoint { get; }
        public Vector3 Direction { get; }
        public float Damage { get; }
        public float Knockback { get; }
        public bool IsMelee { get; }
    }
}

