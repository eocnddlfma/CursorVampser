using UnityEngine;
using Project.Combat;
using Project.FX;
using System.Collections;

namespace Project.Items.CompositeRunners
{
    public class PhantomBladeRunner : MonoBehaviour
    {
        [Header("Phantom Blade Settings")]
        [SerializeField] private float radius = 3.5f;
        [SerializeField] private float dps = 40f;
        [SerializeField] private float critChance = 0.35f;
        [SerializeField] private float critMultiplier = 2.5f;
        [SerializeField] private bool isInvisible = true;
        [SerializeField] private Color phantomColor = new Color(0.5f, 0.5f, 1f, 0.6f);
        [SerializeField] private float slashDuration = 0.3f;

        private Transform _owner;
        private float _lastFireTime;
        private float _cooldown = 0.8f;
        private bool _isActive = false;
        private GameObject _phantomBlade;

        public void Configure(Transform owner, CompositeItemDefinition.Stats stats)
        {
            _owner = owner;
            radius = Mathf.Max(2.5f, stats.radius * 1.1f);
            dps = stats.dps;
            critChance = stats.critChance;
            critMultiplier = stats.critMultiplier;
            isInvisible = stats.invisible > 0;
            _cooldown = stats.cooldown;
            _isActive = true;
            
            CreatePhantomBlade();
        }

        private void CreatePhantomBlade()
        {
            _phantomBlade = new GameObject("PhantomBlade");
            _phantomBlade.transform.SetParent(transform);
            _phantomBlade.transform.localPosition = Vector3.zero;
            
            // 투명한 검 모양 생성
            GameObject bladeVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            bladeVisual.transform.SetParent(_phantomBlade.transform);
            bladeVisual.transform.localScale = new Vector3(0.1f, 0.8f, 0.05f);
            bladeVisual.transform.localPosition = Vector3.forward * 1.5f;
            
            // 투명한 재질 적용
            Renderer renderer = bladeVisual.GetComponent<Renderer>();
            Material phantomMat = new Material(Shader.Find("Standard"));
            phantomMat.color = phantomColor;
            phantomMat.SetFloat("_Mode", 3); // Transparent mode
            phantomMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            phantomMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            phantomMat.SetInt("_ZWrite", 0);
            phantomMat.DisableKeyword("_ALPHATEST_ON");
            phantomMat.EnableKeyword("_ALPHABLEND_ON");
            phantomMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            phantomMat.renderQueue = 3000;
            renderer.material = phantomMat;
            
            // 콜라이더 제거
            Destroy(bladeVisual.GetComponent<Collider>());
            
            if (isInvisible)
            {
                _phantomBlade.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_isActive || _owner == null) return;

            if (Time.time - _lastFireTime >= _cooldown)
            {
                FirePhantomSlash();
                _lastFireTime = Time.time;
            }
            
            // 팬텀 블레이드 회전
            if (_phantomBlade != null)
            {
                _phantomBlade.transform.RotateAround(_owner.position, Vector3.up, 180f * Time.deltaTime);
            }
        }

        private void FirePhantomSlash()
        {
            StartCoroutine(PhantomSlashSequence());
        }

        private IEnumerator PhantomSlashSequence()
        {
            // 팬텀 블레이드 나타남
            if (_phantomBlade != null && isInvisible)
            {
                _phantomBlade.SetActive(true);
            }
            
            // 빠른 베기 애니메이션
            float elapsed = 0f;
            Vector3 startRotation = _phantomBlade.transform.eulerAngles;
            Vector3 endRotation = startRotation + Vector3.forward * 180f;
            
            while (elapsed < slashDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / slashDuration;
                float smoothT = Mathf.SmoothStep(0f, 1f, t);
                
                _phantomBlade.transform.eulerAngles = Vector3.Lerp(startRotation, endRotation, smoothT);
                
                // 베기 궤적 VFX
                CreateSlashTrail();
                
                yield return null;
            }
            
            // 데미지 처리
            DealPhantomDamage();
            
            // 팬텀 블레이드 사라짐
            if (_phantomBlade != null && isInvisible)
            {
                _phantomBlade.SetActive(false);
            }
        }

        private void CreateSlashTrail()
        {
            if (_phantomBlade == null) return;
            
            // 베기 궤적 VFX
            Vector3 bladePos = _phantomBlade.transform.position;
            Vector3 forward = _phantomBlade.transform.forward;
            
            GameObject trail = new GameObject("SlashTrail");
            trail.transform.position = bladePos;
            
            LineRenderer line = trail.AddComponent<LineRenderer>();
            line.material = new Material(Shader.Find("Sprites/Default"));
            line.startColor = phantomColor;
            line.endColor = phantomColor;
            line.startWidth = 0.1f;
            line.endWidth = 0.01f;
            line.positionCount = 2;
            
            Vector3 start = bladePos + forward * radius * 0.5f;
            Vector3 end = bladePos + forward * radius;
            
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            
            Destroy(trail, 0.2f);
        }

        private void DealPhantomDamage()
        {
            Vector3 center = _owner.position;
            Vector3 forward = _owner.forward;
            
            // 반원형 공격 범위
            float angleRange = 120f;
            int rayCount = 8;
            
            for (int i = 0; i < rayCount; i++)
            {
                float angle = -angleRange * 0.5f + (angleRange / (rayCount - 1)) * i;
                Vector3 direction = Quaternion.Euler(0, angle, 0) * forward;
                
                RaycastHit[] hits = Physics.RaycastAll(center, direction, radius);
                
                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider.CompareTag("Player")) continue;
                    
                    if (hit.collider.TryGetComponent<IHealth>(out var health))
                    {
                        float damage = dps * _cooldown;
                        
                        // 크리티컬 체크
                        bool isCrit = Random.value < critChance;
                        if (isCrit)
                        {
                            damage *= critMultiplier;
                            CreateCritVFX(hit.point);
                        }
                        
                        health.TakeDamage(damage);
                    }
                }
            }
        }

        private void CreateCritVFX(Vector3 position)
        {
            // 크리티컬 VFX
            RadialPulseVFX.Spawn(position, Color.red, 0.3f, 1.0f);
            
            // 크리티컬 텍스트
            GameObject critText = new GameObject("CritText");
            critText.transform.position = position + Vector3.up * 1.5f;
            
            // 여기서는 간단한 VFX만 생성
            GameObject critVFX = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            critVFX.transform.SetParent(critText.transform);
            critVFX.transform.localScale = Vector3.one * 0.5f;
            
            Renderer renderer = critVFX.GetComponent<Renderer>();
            renderer.material.color = Color.red;
            
            Destroy(critText, 0.5f);
        }

        private void OnDrawGizmosSelected()
        {
            if (_owner != null)
            {
                Gizmos.color = phantomColor;
                Gizmos.DrawWireSphere(_owner.position, radius);
                
                // 베기 범위 표시
                Vector3 forward = _owner.forward;
                float angleRange = 120f;
                int segments = 8;
                
                for (int i = 0; i < segments; i++)
                {
                    float angle1 = -angleRange * 0.5f + (angleRange / (segments - 1)) * i;
                    float angle2 = -angleRange * 0.5f + (angleRange / (segments - 1)) * (i + 1);
                    
                    Vector3 dir1 = Quaternion.Euler(0, angle1, 0) * forward;
                    Vector3 dir2 = Quaternion.Euler(0, angle2, 0) * forward;
                    
                    Gizmos.DrawLine(_owner.position, _owner.position + dir1 * radius);
                    Gizmos.DrawLine(_owner.position, _owner.position + dir2 * radius);
                }
            }
        }
    }
}
