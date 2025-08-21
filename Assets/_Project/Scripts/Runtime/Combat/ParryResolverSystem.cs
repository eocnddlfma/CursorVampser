using Project.Core;
using UnityEngine;
using System.Collections.Generic;

namespace Project.Combat
{
    // 활성 전조 목록을 조회하여 플레이어 패링 입력 시 즉시 판정 연결
    public sealed class ParryResolverSystem : MonoBehaviour, ITickable
    {
        [SerializeField] private ParryController parry;

        private TickBus _tick;
        private bool _hasProcessedThisWindow = false;

        private void Awake()
        {
            _tick = UnityEngine.Object.FindFirstObjectByType<TickBus>();
            _tick?.Register(this);
            if (parry == null) parry = UnityEngine.Object.FindFirstObjectByType<ParryController>();
        }

        private void OnDestroy()
        {
            _tick?.Unregister(this);
        }

        public void Tick(float dt)
        {
            if (parry == null) return;
            
            // 패링 창이 활성화되었을 때만 처리
            if (parry.IsInParryWindow())
            {
                // 이미 이번 패링 창에서 처리했다면 건너뛰기
                if (_hasProcessedThisWindow) return;
                
                var list = AttackTelegraph.Active;
                
                for (int i = 0; i < list.Count; i++)
                {
                    var telegraph = list[i];
                    // null 체크 추가 (파괴된 객체 방지)
                    if (telegraph == null) continue;
                    
                    if (parry.TryResolveAgainst(telegraph)) 
                    {
                        // 패링 성공 시 이번 패링 창에서 더 이상 처리하지 않음
                        _hasProcessedThisWindow = true;
                        Debug.Log($"ParryResolverSystem: 패링 성공 - 전조 #{i} 처리 완료 (이번 창에서 더 이상 처리 안함)");
                        return; // 패링 성공 후 즉시 종료
                    }
                }
            }
            else
            {
                // 패링 창이 비활성화되었을 때 처리 상태 초기화
                if (_hasProcessedThisWindow)
                {
                    _hasProcessedThisWindow = false;
                    Debug.Log("ParryResolverSystem: 패링 창 종료 - 처리 상태 초기화");
                }
            }
        }
    }
}


