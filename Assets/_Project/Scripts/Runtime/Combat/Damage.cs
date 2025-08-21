using System;
using UnityEngine;

namespace Project.Combat
{
    public enum DamageType { Melee, Ranged, Boss }

    public interface IHealth
    {
        float Current { get; }
        float Max { get; }
        bool IsInvulnerable { get; }
        void ApplyDamage(float amount, DamageType type, Vector3 hitPoint);
        void TakeDamage(float amount); // 간단한 데미지 적용을 위한 메서드
        void ApplyStun(float duration);
        void SetVulnerableMultiplier(float multiplier, float duration);
        bool IsDead { get; }
    }

    public enum ParryResult { Success, Fail }

    [Serializable]
    public struct ParryWindow
    {
        public float start;
        public float end;
    }

    public interface IParryableAttack
    {
        event Action OnTelegraphStarted;
        event Action<ParryWindow> OnParryWindow;
        event Action OnHitFrame;
        bool IsInFrontOf(Transform defender, float fovDeg, float maxDist);
        void ResolveParry(ParryResult result);
    }
}



