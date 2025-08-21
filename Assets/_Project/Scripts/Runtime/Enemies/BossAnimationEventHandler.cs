using UnityEngine;

namespace Project.Enemies
{
    /// <summary>
    /// 보스 애니메이션 이벤트를 처리하는 별도 컴포넌트
    /// 자식 오브젝트에 추가하여 애니메이션 이벤트를 받음
    /// </summary>
    public class BossAnimationEventHandler : MonoBehaviour
    {
        private BossController bossController;
        
        private void Awake()
        {
            // 부모에서 BossController 찾기
            bossController = GetComponentInParent<BossController>();
            if (bossController == null)
            {
                Debug.LogError("BossAnimationEventHandler: 부모에서 BossController를 찾을 수 없습니다!");
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 공격 시작 시점
        /// </summary>
        public void OnAttackStart()
        {
            if (bossController != null)
            {
                bossController.OnAttackStart();
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 공격 히트 시점
        /// </summary>
        public void OnAttackHit()
        {
            if (bossController != null)
            {
                bossController.OnAttackHit();
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 공격 종료 시점
        /// </summary>
        public void OnAttackEnd()
        {
            if (bossController != null)
            {
                bossController.OnAttackEnd();
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 준비 완료
        /// </summary>
        public void OnReady()
        {
            if (bossController != null)
            {
                bossController.OnReady();
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 카운터 가능 시작
        /// </summary>
        public void OnCounterStart()
        {
            if (bossController != null)
            {
                bossController.OnCounterStart();
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 카운터 가능 종료
        /// </summary>
        public void OnCounterEnd()
        {
            if (bossController != null)
            {
                bossController.OnCounterEnd();
            }
        }
        
        /// <summary>
        /// 애니메이션 이벤트: 테스트용
        /// </summary>
        public void TestEvent()
        {
        }
    }
}
