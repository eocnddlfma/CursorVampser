using System;
using UnityEngine;

namespace Project.Combat
{
    public sealed class AttackTelegraph : MonoBehaviour, IParryableAttack
    {
            [SerializeField] private float parryDuration = 0.20f;
    [SerializeField] private float hitAt = 0.60f;
        [SerializeField] private float range = 2.0f;
        [SerializeField] private bool allowParry = true;
        [SerializeField] private bool showRange = false;

        public event Action OnTelegraphStarted;
        public event Action<ParryWindow> OnParryWindow;
        public event Action OnHitFrame;
        public event Action<ParryResult> OnParried;

        private bool _started;
        private float _t;
        private bool _hit;

        private static readonly System.Collections.Generic.List<AttackTelegraph> s_active = new System.Collections.Generic.List<AttackTelegraph>(64);
        public static System.Collections.Generic.IReadOnlyList<AttackTelegraph> Active => s_active;

            public void Configure(float parryDur, float hitTime, float attackRange)
    {
        parryDuration = parryDur;
        hitAt = hitTime;
        range = attackRange;
    }

        public void SetAllowParry(bool value)
        {
            allowParry = value;
        }
        
        public void SetShowRange(bool value)
        {
            showRange = value;
        }

        public bool AllowParry => allowParry;
        public float AttackRange => range;

        public void Begin()
        {
            _t = 0f; _hit = false; _started = true;
            OnTelegraphStarted?.Invoke();
            var w = new ParryWindow
            {
                start = Mathf.Max(0f, hitAt - parryDuration - 0.1f),
                end = Mathf.Max(0f, hitAt - 0.1f)
            };
            OnParryWindow?.Invoke(w);
            if (!s_active.Contains(this)) s_active.Add(this);
            
            // 공격 범위 표시 (공격 직전에 표시)
            if (showRange)
            {
                StartCoroutine(ShowRangeAtAttackTime());
            }
        }

        private void Update()
        {
            if (!_started) return;
            _t += Time.deltaTime;
            if (!_hit && _t >= hitAt)
            {
                _hit = true;
                OnHitFrame?.Invoke();
                _started = false;
                s_active.Remove(this);
            }
        }

        public bool IsInFrontOf(Transform defender, float fovDeg, float maxDist)
        {
            // null 체크 추가 (파괴된 객체 방지)
            if (defender == null || transform == null) return false;
            
            var to = (defender.position - transform.position);
            to.y = 0f;
            var forward = transform.forward; forward.y = 0f;
            float angle = Vector3.Angle(forward, to);
            if (angle > fovDeg * 0.5f) return false;
            if (to.magnitude > Mathf.Min(maxDist, range + 0.2f)) return false;
            return true;
        }

        public void ResolveParry(ParryResult result)
        {
            // 이미 해결된 경우 중복 처리 방지
            if (!_started) 
            {
                Debug.LogWarning($"AttackTelegraph: 이미 해결된 패링 시도 - 결과: {result}");
                return;
            }
            
            Debug.Log($"AttackTelegraph: 패링 해결 - 결과: {result}, 구독자 수: {OnParried?.GetInvocationList().Length ?? 0}");
            
            // 결과는 외부(보스/적)가 구독해 처리. 여기서는 단순 종료만
            _started = false;
            s_active.Remove(this);
            
            // 이벤트 호출 전에 null 체크 및 구독자 수 확인
            var onParriedEvent = OnParried;
            if (onParriedEvent != null)
            {
                var invocationList = onParriedEvent.GetInvocationList();
                Debug.Log($"AttackTelegraph: 패링 이벤트 호출 - 구독자 수: {invocationList.Length}");
                
                // 이벤트 구독 해제하여 중복 호출 방지
                OnParried = null;
                
                // 이벤트 호출
                onParriedEvent.Invoke(result);
            }
        }
        
        private void OnDestroy()
        {
            // 파괴될 때 Active 리스트에서 제거
            s_active.Remove(this);
        }
        
        private System.Collections.IEnumerator ShowRangeAtAttackTime()
        {
            // 공격 직전에 범위 표시 (hitAt - 0.2초 전에 표시)
            float showTime = Mathf.Max(0f, hitAt - 0.2f);
            yield return new WaitForSeconds(showTime);
            
            CreateRangeIndicator();
        }
        
        private void CreateRangeIndicator()
        {
            // 공격 범위를 시각적으로 표시하는 원형 인디케이터 생성
            var rangeIndicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rangeIndicator.name = "AttackRangeIndicator";
            rangeIndicator.transform.SetParent(transform, false);
            rangeIndicator.transform.localPosition = Vector3.zero;
            rangeIndicator.transform.localScale = new Vector3(range * 2f, 0.1f, range * 2f);
            
            // 머티리얼 설정 (안전한 방식)
            var renderer = rangeIndicator.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                Material material = null;
                
                // 여러 셰이더 시도
                var shaders = new string[] 
                {
                    "Universal Render Pipeline/Lit",
                    "Standard",
                    "Sprites/Default",
                    "Unlit/Color",
                    "Hidden/InternalErrorShader"
                };
                
                foreach (var shaderName in shaders)
                {
                    var shader = Shader.Find(shaderName);
                    if (shader != null)
                    {
                        material = new Material(shader);
                        break;
                    }
                }
                
                // 셰이더를 찾지 못한 경우 기본 머티리얼 생성
                if (material == null)
                {
                    material = new Material(Shader.Find("Standard"));
                }
                
                // 색상 설정 (노란색으로 변경 - 카운터 가능 신호)
                material.color = new Color(1f, 1f, 0f, 0.4f); // 반투명 노란색
                
                // 투명도 설정 시도
                try
                {
                    if (material.HasProperty("_Mode"))
                    {
                        material.SetFloat("_Mode", 3f); // Transparent 모드
                    }
                    if (material.HasProperty("_SrcBlend"))
                    {
                        material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    }
                    if (material.HasProperty("_DstBlend"))
                    {
                        material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    }
                    if (material.HasProperty("_ZWrite"))
                    {
                        material.SetInt("_ZWrite", 0);
                    }
                }
                catch
                {
                    Debug.LogWarning("AttackTelegraph: 머티리얼 투명도 설정 실패, 기본 설정 사용");
                }
                
                renderer.material = material;
            }
            
            // 콜라이더 제거 (시각적 표시만)
            var collider = rangeIndicator.GetComponent<Collider>();
            if (collider != null)
            {
                DestroyImmediate(collider);
            }
            
            // 1초 후 자동 제거 (공격 후 바로 사라짐)
            Destroy(rangeIndicator, 1f);
        }
    }
}



