using UnityEngine;

namespace HomeTownStory.Combat
{
    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 HitPoint;
        public readonly Vector3 HitNormal;
        public readonly Vector3 Direction;
        public readonly bool IsHeadshot;
        public readonly bool Knockdown;
        public readonly bool IsExplosive;
        public readonly Transform Attacker;

        public DamageInfo(
            float amount,
            Vector3 hitPoint,
            Vector3 hitNormal,
            Vector3 direction,
            bool isHeadshot,
            bool knockdown,
            bool isExplosive,
            Transform attacker)
        {
            Amount = amount;
            HitPoint = hitPoint;
            HitNormal = hitNormal;
            Direction = direction;
            IsHeadshot = isHeadshot;
            Knockdown = knockdown;
            IsExplosive = isExplosive;
            Attacker = attacker;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        void ApplyDamage(in DamageInfo info);
    }
}
