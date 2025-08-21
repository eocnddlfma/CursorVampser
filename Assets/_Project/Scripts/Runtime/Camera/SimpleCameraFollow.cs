using UnityEngine;

namespace Project.CameraSys
{
    public sealed class SimpleCameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 10f, -10f);
        [SerializeField] private float damping = 5f;
        
        [Header("FOV 설정")]
        [SerializeField] private float baseFov = 60f;
        [SerializeField] private float maxFov = 90f;
        
        [Header("오프셋 설정")]
        [SerializeField] private Vector3 baseOffset = new Vector3(0f, 10f, -10f);
        [SerializeField] private float maxOffsetDistance = 20f;
        
        [Header("클리핑 설정")]
        [SerializeField] private float baseFarClipPlane = 1000f;
        [SerializeField] private float maxFarClipPlane = 2000f;
        
        private Camera _camera;
        private float _currentFov;
        private Vector3 _currentOffset;
        private float _currentFarClipPlane;

        private void Awake()
        {
            if (target == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }
            
            _camera = GetComponent<Camera>();
            if (_camera != null)
            {
                _camera.fieldOfView = baseFov;
                _currentFov = baseFov;
                _camera.farClipPlane = baseFarClipPlane;
                _currentFarClipPlane = baseFarClipPlane;
            }
            
            _currentOffset = baseOffset;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            var desired = target.position + _currentOffset;
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-damping * Time.deltaTime));
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation((target.position - transform.position).normalized, Vector3.up), 1f - Mathf.Exp(-damping * Time.deltaTime));
        }
        
        public void SetFov(float targetFov)
        {
            if (_camera != null)
            {
                targetFov = Mathf.Clamp(targetFov, baseFov, maxFov);
                _currentFov = Mathf.Lerp(_currentFov, targetFov, Time.deltaTime * 2f);
                _camera.fieldOfView = _currentFov;
            }
        }
        
        public void SetBaseFov(float fov)
        {
            baseFov = fov;
            if (_camera != null)
            {
                _camera.fieldOfView = baseFov;
                _currentFov = baseFov;
            }
        }
        
        public void SetOffset(Vector3 targetOffset)
        {
            targetOffset = Vector3.ClampMagnitude(targetOffset, maxOffsetDistance);
            _currentOffset = Vector3.Lerp(_currentOffset, targetOffset, Time.deltaTime * 2f);
            
            // 오프셋에 따라 Far Clip Plane도 조정
            float offsetDistance = targetOffset.magnitude;
            float targetFarClip = Mathf.Lerp(baseFarClipPlane, maxFarClipPlane, offsetDistance / maxOffsetDistance);
            _currentFarClipPlane = Mathf.Lerp(_currentFarClipPlane, targetFarClip, Time.deltaTime * 2f);
            
            if (_camera != null)
            {
                _camera.farClipPlane = _currentFarClipPlane;
            }
        }
        
        public void SetBaseOffset(Vector3 offset)
        {
            baseOffset = offset;
            _currentOffset = baseOffset;
        }
        
        public void SetFarClipPlane(float farClip)
        {
            if (_camera != null)
            {
                farClip = Mathf.Clamp(farClip, baseFarClipPlane, maxFarClipPlane);
                _currentFarClipPlane = Mathf.Lerp(_currentFarClipPlane, farClip, Time.deltaTime * 2f);
                _camera.farClipPlane = _currentFarClipPlane;
            }
        }

        public void SetTarget(Transform t) => target = t;
    }
}


