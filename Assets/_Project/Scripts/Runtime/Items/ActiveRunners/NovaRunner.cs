using UnityEngine;
using Project.Combat;
using Project.FX;

namespace Project.Items.ActiveRunners
{
    public sealed class NovaRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _radius;
        private float _damage;
        private float _cooldown;
        private float _cool;

        public void Configure(Transform owner, float radius, float damage, float cooldown)
        {
            _owner = owner; 
            _radius = radius * Project.Progression.GlobalStats.AttackRangeMul; 
            _damage = damage; 
            _cooldown = cooldown; 
            _cool = Random.Range(0f, _cooldown);
            
            // 러너 보호 설정
            DontDestroyOnLoad(gameObject);
            gameObject.name = $"NovaRunner_Protected_{System.Guid.NewGuid().ToString().Substring(0, 8)}";
        }

        private void Update()
        {
            if (_owner == null) 
            {
                Debug.LogWarning("[NovaRunner] Owner가 null입니다!");
                return;
            }
            
            _cool -= Time.deltaTime; 
            if (_cool > 0f) return;
            
            _cool = _cooldown;
            var pos = _owner.position;
            
            // 실제 판정 범위도 AttackRangeMul 적용
            float actualRadius = _radius * Project.Progression.GlobalStats.AttackRangeMul;
            var cols = Physics.OverlapSphere(pos, actualRadius);
            
            int hitCount = 0;
            for (int i = 0; i < cols.Length; i++)
            {
                var c = cols[i]; if (c == null) continue;
                if (c.CompareTag("Player")) continue;
                if (c.TryGetComponent<IHealth>(out var h)) 
                {
                    h.ApplyDamage(_damage, DamageType.Melee, c.transform.position);
                    hitCount++;
                }
            }
            
            if (hitCount > 0)
            {
                Debug.Log($"[NovaRunner] 노바 발동 - {hitCount}개 적 타격, 데미지: {_damage}");
            }
            
            // 향상된 노바 VFX
            CreateNovaVFX(pos);
        }
        
        private void CreateNovaVFX(Vector3 position)
        {
            // 매우 간단한 노바 효과
            var novaGo = new GameObject("SimpleNova");
            novaGo.transform.position = position;
            
            // 찌그러진 구체로 자연스러운 노바
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(sphere.GetComponent<Collider>());
            sphere.transform.SetParent(novaGo.transform, false);
            sphere.transform.localScale = new Vector3(_radius * 0.8f, _radius * 0.3f, _radius * 0.8f); // 찌그러진 구체
            
            var mr = sphere.GetComponent<MeshRenderer>();
            
            // 더 안전한 머티리얼 생성
            Material mat = CreateUltraSafeMaterial();
            if (mat != null)
            {
                mat.color = new Color(0.3f, 0.7f, 1f, 0.8f); // 파란색
                mr.material = mat; // sharedMaterial 대신 material 사용
            }
            
            // 간단한 애니메이션
            StartCoroutine(SimpleNovaAnimation(novaGo));
        }
        
        private Material CreateUltraSafeMaterial()
        {
            // 최대한 안전한 머티리얼 생성
            Material mat = null;
            
            try
            {
                // 1. URP Lit 시도
                Shader urpLitShader = Shader.Find("Universal Render Pipeline/Lit");
                if (urpLitShader != null)
                {
                    mat = new Material(urpLitShader);
                    return mat;
                }
                
                // 2. Standard 시도
                Shader standardShader = Shader.Find("Standard");
                if (standardShader != null)
                {
                    mat = new Material(standardShader);
                    return mat;
                }
                
                // 3. Sprites/Default 시도
                Shader spriteShader = Shader.Find("Sprites/Default");
                if (spriteShader != null)
                {
                    mat = new Material(spriteShader);
                    return mat;
                }
                
                // 4. Unlit/Color 시도
                Shader unlitShader = Shader.Find("Unlit/Color");
                if (unlitShader != null)
                {
                    mat = new Material(unlitShader);
                    return mat;
                }
                
                // 5. 마지막 수단 - 기본 머티리얼 생성
                mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
                if (mat != null)
                {
                    return mat;
                }
                
                // 6. 완전한 폴백 - 빈 머티리얼
                Debug.LogWarning("NovaPulse: 모든 Shader 실패, 빈 머티리얼 생성");
                return new Material(Shader.Find("Standard"));
            }
            catch (System.Exception e)
            {
                Debug.LogError($"NovaPulse 머티리얼 생성 실패: {e.Message}");
                // 최후의 수단
                return new Material(Shader.Find("Standard"));
            }
        }
        
        private System.Collections.IEnumerator SimpleNovaAnimation(GameObject novaGo)
        {
            float duration = 0.3f;
            float elapsed = 0f;
            
            while (elapsed < duration && novaGo != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 찌그러진 구체로 확장 (가로세로 비율 유지)
                float scaleXZ = Mathf.Lerp(0.1f, 2.5f, t);
                float scaleY = Mathf.Lerp(0.05f, 0.8f, t);
                novaGo.transform.localScale = new Vector3(scaleXZ, scaleY, scaleXZ);
                
                // 투명도 감소 - 더 안전한 접근
                var mr = novaGo.GetComponentInChildren<MeshRenderer>();
                if (mr != null && mr.material != null)
                {
                    try
                    {
                        Color color = mr.material.color;
                        color.a = Mathf.Lerp(0.8f, 0f, t);
                        mr.material.color = color;
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogWarning($"NovaPulse 애니메이션 중 머티리얼 접근 실패: {e.Message}");
                    }
                }
                
                yield return null;
            }
            
            if (novaGo != null)
            {
                Destroy(novaGo);
            }
        }
    }
}



