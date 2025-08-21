using System.Collections;
using Project.Combat;
using UnityEngine;

namespace Project.Enemies
{
    public sealed class MeleeChaser : EnemyBase
    {
        [SerializeField] private AttackTelegraph telegraph;

        protected override float GetBaseSpeed()
        {
            return 1.6f; // MeleeChaser의 기본 속도
        }

        protected override IEnumerator AttackRoutine()
        {
            isAttacking = true;
            agent.isStopped = true;

            if (telegraph != null)
            {
                telegraph.Configure(0.20f, telegraphTime + hitDelay, attackRange);
                telegraph.SetAllowParry(false); // 근접 일반 적은 패링 불가
                telegraph.Begin();
                telegraph.OnParried += OnParried;
            }

            yield return new WaitForSeconds(telegraphTime);
            yield return new WaitForSeconds(hitDelay);
            DoDamage();
            yield return new WaitForSeconds(recoveryTime);

            if (telegraph != null)
            {
                telegraph.OnParried -= OnParried;
            }

            cooldown = baseCooldown;
            isAttacking = false;
            agent.isStopped = false;
        }

        private void OnParried(ParryResult result)
        {
            if (result == ParryResult.Success)
            {
                // 스턴 + 취약(×3 피해)
                health.ApplyStun(0.8f);
                health.SetVulnerableMultiplier(3f, 0.8f);
                isAttacking = false;
            }
        }
    }
}


