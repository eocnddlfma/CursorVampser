using Project.Core;
using UnityEngine;

namespace Project.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour, ITickable
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float slopeStrength = 0.9f;
        [SerializeField] private float maxNudgeSpeed = 0.8f;
        [SerializeField] private float minSlopeDeg = 2f;
        [SerializeField] private float raycastDistance = 2f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Animation")]
        [SerializeField] private Animator animator;
        [SerializeField] private string movingParameterName = "Moving";

        private CharacterController _cc;
        private Camera _cam;
        private TickBus _tick;
        private Project.Combat.ParryController _parry;

        private Vector2 _moveInput;
        private bool _isMoving;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cam = Camera.main;
            _tick = UnityEngine.Object.FindFirstObjectByType<TickBus>();
            _tick?.Register(this);
            _parry = GetComponent<Project.Combat.ParryController>();
            
            // Animator 자동 찾기
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
                
            // 패링 성공 이벤트 구독
            if (_parry != null)
            {
                _parry.OnParryResult += OnParryResult;
            }
        }

        private void OnDestroy()
        {
            _tick?.Unregister(this);
            
            // 패링 이벤트 구독 해제
            if (_parry != null)
            {
                _parry.OnParryResult -= OnParryResult;
            }
        }

        public void SetMoveInput(Vector2 input) => _moveInput = Vector2.ClampMagnitude(input, 1f);

        public void Tick(float dt)
        {
            // 이동 벡터
            Vector3 inputDir = new Vector3(_moveInput.x, 0f, _moveInput.y);
            Vector3 worldDir = CameraRelativeOnPlane(inputDir);
            float speedMul = Project.Progression.GlobalStats.PlayerMoveSpeedMul;
            Vector3 velocity = worldDir * (moveSpeed * speedMul);

            // 경사 보정 nudge
            Vector3 nudge = ComputeSlopeNudge(transform.position, raycastDistance, groundMask, slopeStrength, maxNudgeSpeed, minSlopeDeg);
            Vector3 final = velocity + nudge;

            _cc.Move(final * dt);

            // Y값 고정 (지면에 붙어있도록)
            Vector3 currentPos = transform.position;
            if (currentPos.y != 0f)
            {
                currentPos.y = 0f;
                transform.position = currentPos;
            }

            // 바라보는 방향
            if (final.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(final), 20f * dt);
            }

            // 애니메이션 상태 업데이트
            bool wasMoving = _isMoving;
            _isMoving = final.sqrMagnitude > 0.01f;
            
            // 애니메이션 파라미터 업데이트
            if (animator != null && wasMoving != _isMoving)
            {
                animator.SetBool(movingParameterName, _isMoving);
            }

            // Debug draw parry FOV/distance
            if (_parry != null)
            {
                Project.Debugging.DebugDrawHelper.DrawWireArc(transform.position + Vector3.up * 0.1f, transform.forward,
                    _parry.DebugFovDeg, _parry.DebugMaxDistance, new Color(1f, 1f, 0f, 1f), 0f, 32);
            }
        }

        private static Vector3 CameraRelativeOnPlane(Vector3 input)
        {
            var cam = Camera.main;
            if (cam == null) return input;
            Vector3 f = cam.transform.forward; f.y = 0f; f.Normalize();
            Vector3 r = cam.transform.right;   r.y = 0f; r.Normalize();
            return (f * input.z + r * input.x);
        }

        private static Vector3 ComputeSlopeNudge(Vector3 origin, float raycastDistance, LayerMask groundMask,
            float slopeStrength, float maxNudgeSpeed, float minSlopeDeg)
        {
            if (!Physics.Raycast(origin + Vector3.up * 0.2f, Vector3.down, out var hit, raycastDistance, groundMask))
                return Vector3.zero;
            Vector3 n = hit.normal;
            float angle = Vector3.Angle(n, Vector3.up);
            if (angle < minSlopeDeg) return Vector3.zero;
            Vector3 downhill = Vector3.ProjectOnPlane(Vector3.down, n);
            if (downhill.sqrMagnitude < 1e-5f) return Vector3.zero;
            Vector3 nudge = downhill.normalized * slopeStrength;
            nudge.y = 0f;
            float speed = nudge.magnitude;
            if (speed > maxNudgeSpeed) nudge *= (maxNudgeSpeed / speed);
            return nudge;
        }
        
        /// <summary>
        /// 패링 결과 처리 - Perfect 패링 성공 시 Counter 애니메이션 트리거
        /// </summary>
        private void OnParryResult(Project.Combat.ParryResult result)
        {
            if (result == Project.Combat.ParryResult.Success && animator != null)
            {
                // 패링 성공 시 Counter 트리거 설정
                animator.SetTrigger("Counter");
                                  Debug.Log("PlayerController: 패링 성공 - Counter 애니메이션 트리거");
            }
        }
    }
}



