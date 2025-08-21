using UnityEngine;
using Project.Combat;
using Project.FX;
using Project.Utils;

namespace Project.Items.ActiveRunners
{
    public sealed class GravityWellRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _radius;
        private float _dps;
        private float _duration;
        private float _cooldown;
        private float _cool;
        private float _slowMultiplier; // 슬로우 강도 (0.5f = 50% 감속)
        private float _slowDuration; // 슬로우 지속시간

        public void Configure(Transform owner, float radius, float dps, float duration, float cooldown, float slowMultiplier = 0.5f, float slowDuration = 2.0f)
        {
            _owner = owner; 
            _radius = radius * Project.Progression.GlobalStats.AttackRangeMul; 
            _dps = dps; 
            _duration = duration * Project.Progression.GlobalStats.EffectDurationMul; 
            _cooldown = cooldown; 
            _cool = Random.Range(0f, cooldown);
            _slowMultiplier = Mathf.Clamp01(slowMultiplier); // 0~1 사이로 제한
            _slowDuration = slowDuration;
        }

        private void Awake()
        {
            // 중력장 시각화
            CreateGravityWellVFX();
        }

        private void Update()
        {
            if (_owner == null) return;
            _cool -= Time.deltaTime; if (_cool > 0f) return; _cool = _cooldown;
            StartCoroutine(DoWell(_owner.position));
        }

        private System.Collections.IEnumerator DoWell(Vector3 center)
        {
            // 중력장 시각적 효과 생성
            var wellVisual = CreateGravityWellVisual(center);
            
            float t = 0f; 
            float dpf = _dps * Time.deltaTime;
            float pulseInterval = 0.2f; // 0.2초마다 펄스 효과
            float lastPulseTime = 0f;
            
            while (t < _duration)
            {
                t += Time.deltaTime;
                
                // 펄스 효과 (지속피해임을 시각적으로 표현)
                if (t - lastPulseTime >= pulseInterval)
                {
                    CreateDamagePulse(center);
                    lastPulseTime = t;
                }
                
                // 중력장 회전 효과
                if (wellVisual != null)
                {
                    wellVisual.transform.Rotate(0f, 90f * Time.deltaTime, 0f); // 초당 90도 회전
                }
                
                // 범위 내 적들에게 지속피해 적용 (실제 판정 범위도 AttackRangeMul 적용)
                float actualRadius = _radius * Project.Progression.GlobalStats.AttackRangeMul;
                var cols = Physics.OverlapSphere(center, actualRadius);
                for (int i = 0; i < cols.Length; i++)
                {
                    var c = cols[i]; if (c == null) continue;
                    if (c.CompareTag("Player")) continue;
                    if (c.TryGetComponent<IHealth>(out var h)) 
                    {
                        h.ApplyDamage(dpf, DamageType.Ranged, c.transform.position);
                        
                        // 슬로우 효과 적용
                        if (h is HealthComponent healthComp)
                        {
                            healthComp.ApplySlow(_slowMultiplier, _slowDuration);
                        }
                        
                        // 피해를 받는 적에게 시각적 피드백
                        CreateDamageIndicator(c.transform.position);
                    }
                }
                yield return null;
            }
            
            // 중력장 종료 효과
            if (wellVisual != null)
            {
                CreateWellEndEffect(center);
                Destroy(wellVisual, 0.5f);
            }
        }

        private GameObject CreateGravityWellVisual(Vector3 center)
        {
            var wellGo = new GameObject("GravityWellVisual");
            // 지면 높이로 조정 (Y축을 -1로 설정)
            Vector3 groundPosition = new Vector3(center.x, -1f, center.z);
            wellGo.transform.position = groundPosition;

            // 메인 중력장 원형
            var mainRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(mainRing.GetComponent<Collider>());
            mainRing.transform.SetParent(wellGo.transform, false);
            mainRing.transform.localScale = new Vector3(_radius * 2f, 0.1f, _radius * 2f);
            
            var mainMr = mainRing.GetComponent<MeshRenderer>();
            var mainMat = new Material(Shader.Find("Sprites/Default"));
            mainMat.color = new Color(0.7f, 0.6f, 1f, 0.6f); // 보라색 반투명
            mainMr.sharedMaterial = mainMat;

            // 내부 회전 링
            var innerRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(innerRing.GetComponent<Collider>());
            innerRing.transform.SetParent(wellGo.transform, false);
            innerRing.transform.localScale = new Vector3(_radius * 1.5f, 0.05f, _radius * 1.5f);
            
            var innerMr = innerRing.GetComponent<MeshRenderer>();
            var innerMat = new Material(Shader.Find("Sprites/Default"));
            innerMat.color = new Color(1f, 0.8f, 0.2f, 0.8f); // 노란색
            innerMr.sharedMaterial = innerMat;

            // 중력장 중심점
            var centerPoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(centerPoint.GetComponent<Collider>());
            centerPoint.transform.SetParent(wellGo.transform, false);
            centerPoint.transform.localScale = Vector3.one * 0.3f;
            
            var centerMr = centerPoint.GetComponent<MeshRenderer>();
            var centerMat = new Material(Shader.Find("Sprites/Default"));
            centerMat.color = new Color(1f, 0.4f, 0.8f, 1f); // 핑크색
            centerMr.sharedMaterial = centerMat;

            // 중력장 글로우 효과
            var glowRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(glowRing.GetComponent<Collider>());
            glowRing.transform.SetParent(wellGo.transform, false);
            glowRing.transform.localScale = new Vector3(_radius * 2.2f, 0.02f, _radius * 2.2f);
            
            var glowMr = glowRing.GetComponent<MeshRenderer>();
            var glowMat = new Material(Shader.Find("Sprites/Default"));
            glowMat.color = new Color(0.5f, 0.3f, 1f, 0.3f); // 연한 보라색 글로우
            glowMr.sharedMaterial = glowMat;

            return wellGo;
        }

        private void CreateDamagePulse(Vector3 center)
        {
            var pulseGo = new GameObject("DamagePulse");
            // 지면 높이로 조정 (Y축을 -1로 설정)
            Vector3 groundPosition = new Vector3(center.x, -1f, center.z);
            pulseGo.transform.position = groundPosition;

            var pulseRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(pulseRing.GetComponent<Collider>());
            pulseRing.transform.SetParent(pulseGo.transform, false);
            pulseRing.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);
            
            var pulseMr = pulseRing.GetComponent<MeshRenderer>();
            var pulseMat = new Material(Shader.Find("Sprites/Default"));
            pulseMat.color = new Color(1f, 0.2f, 0.2f, 0.8f); // 빨간색 펄스
            pulseMr.sharedMaterial = pulseMat;

            // 펄스 확장 애니메이션
            StartCoroutine(PulseAnimation(pulseGo, _radius));
        }

        private System.Collections.IEnumerator PulseAnimation(GameObject pulse, float maxRadius)
        {
            float duration = 0.3f;
            float elapsed = 0f;
            Vector3 startScale = Vector3.one * 0.5f;
            Vector3 endScale = Vector3.one * maxRadius * 2f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                // 이징 함수로 자연스러운 확장
                float easedT = 1f - Mathf.Pow(1f - t, 3f);
                pulse.transform.localScale = Vector3.Lerp(startScale, endScale, easedT);
                
                // 투명도 감소
                var mr = pulse.GetComponentInChildren<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    Color color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(0.8f, 0f, t);
                    mr.sharedMaterial.color = color;
                }
                
                yield return null;
            }

            Destroy(pulse);
        }

        private void CreateDamageIndicator(Vector3 position)
        {
            var indicatorGo = new GameObject("DamageIndicator");
            indicatorGo.transform.position = position + Vector3.up * 0.5f;
            indicatorGo.tag = "DamageIndicator"; // 태그 추가

            var indicator = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(indicator.GetComponent<Collider>());
            indicator.transform.SetParent(indicatorGo.transform, false);
            indicator.transform.localScale = Vector3.one * 0.2f;
            
            var indicatorMr = indicator.GetComponent<MeshRenderer>();
            var indicatorMat = new Material(Shader.Find("Sprites/Default"));
            indicatorMat.color = new Color(1f, 0.3f, 0.3f, 0.9f); // 빨간색
            indicatorMr.sharedMaterial = indicatorMat;

            // 자동 제거를 위한 컴포넌트 추가
            var autoDestroy = indicatorGo.AddComponent<AutoDestroy>();
            autoDestroy.destroyDelay = 1f; // 1초 후 자동 제거

            // 피해 표시 애니메이션
            StartCoroutine(DamageIndicatorAnimation(indicatorGo));
        }

        private System.Collections.IEnumerator DamageIndicatorAnimation(GameObject indicator)
        {
            if (indicator == null) yield break;
            
            float duration = 0.5f;
            float elapsed = 0f;
            Vector3 startPos = indicator.transform.position;
            Vector3 endPos = startPos + Vector3.up * 1f;

            while (elapsed < duration && indicator != null)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                indicator.transform.position = Vector3.Lerp(startPos, endPos, t);
                
                // 투명도 감소
                var mr = indicator.GetComponentInChildren<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    Color color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(0.9f, 0f, t);
                    mr.sharedMaterial.color = color;
                }
                
                yield return null;
            }

            // 코루틴이 완료되면 즉시 제거 (AutoDestroy와 중복되지만 안전장치)
            if (indicator != null)
            {
                Destroy(indicator);
            }
        }

        private void CreateWellEndEffect(Vector3 center)
        {
            var endGo = new GameObject("WellEndEffect");
            endGo.transform.position = center;

            // 폭발 효과
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f;
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                Vector3 endPos = center + direction * _radius * 0.5f;
                
                var particleGo = new GameObject("EndParticle");
                particleGo.transform.position = center;
                
                var particle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(particle.GetComponent<Collider>());
                particle.transform.SetParent(particleGo.transform, false);
                particle.transform.localScale = Vector3.one * 0.1f;
                
                var particleMr = particle.GetComponent<MeshRenderer>();
                var particleMat = new Material(Shader.Find("Sprites/Default"));
                particleMat.color = new Color(1f, 0.8f, 0.2f, 1f); // 노란색
                particleMr.sharedMaterial = particleMat;

                StartCoroutine(EndParticleAnimation(particleGo, endPos));
            }
        }

        private System.Collections.IEnumerator EndParticleAnimation(GameObject particle, Vector3 endPos)
        {
            float duration = 0.3f;
            float elapsed = 0f;
            Vector3 startPos = particle.transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                particle.transform.position = Vector3.Lerp(startPos, endPos, t);
                
                // 투명도 감소
                var mr = particle.GetComponentInChildren<MeshRenderer>();
                if (mr != null && mr.sharedMaterial != null)
                {
                    Color color = mr.sharedMaterial.color;
                    color.a = Mathf.Lerp(1f, 0f, t);
                    mr.sharedMaterial.color = color;
                }
                
                yield return null;
            }

            Destroy(particle);
        }

		private void CreateGravityWellVFX()
		{
			// 중력장 메인 시각화
			CreateMainGravityField();
			
			// 중력장 입자 효과
			CreateGravityParticles();
			
			// 중력장 글로우 효과
			CreateGravityGlow();
			
			// 중력장 궤적
			CreateGravityTrails();
		}
		
		private void CreateMainGravityField()
		{
			// 중력장 메인 바디 (큰 원통)
			var mainField = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(mainField.GetComponent<Collider>());
			mainField.transform.SetParent(transform, false);
			mainField.transform.localScale = new Vector3(_radius * 2f, 0.1f, _radius * 2f);
			mainField.transform.localPosition = Vector3.zero;
			
			var mainMr = mainField.GetComponent<MeshRenderer>();
			var mainMat = new Material(Shader.Find("Sprites/Default"));
			mainMat.color = new Color(0.2f, 0.8f, 1f, 0.3f); // 시안색 중력장
			mainMr.sharedMaterial = mainMat;
			
			// 중력장 회전 애니메이션
			StartCoroutine(GravityFieldRotation(mainField));
		}
		
		private void CreateGravityParticles()
		{
			// 중력장 주변에 입자들 생성
			int particleCount = 30;
			for (int i = 0; i < particleCount; i++)
			{
				var particle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				Destroy(particle.GetComponent<Collider>());
				particle.transform.SetParent(transform, false);
				
				// 랜덤 위치 (중력장 경계 근처)
				float angle = Random.Range(0f, 360f);
				float distance = Random.Range(_radius * 0.8f, _radius * 1.2f);
				Vector3 position = new Vector3(
					Mathf.Cos(angle * Mathf.Deg2Rad) * distance,
					Random.Range(-0.5f, 0.5f),
					Mathf.Sin(angle * Mathf.Deg2Rad) * distance
				);
				particle.transform.localPosition = position;
				particle.transform.localScale = Vector3.one * Random.Range(0.05f, 0.15f);
				
				var particleMr = particle.GetComponent<MeshRenderer>();
				var particleMat = new Material(Shader.Find("Sprites/Default"));
				particleMat.color = new Color(0.3f, 0.9f, 1f, Random.Range(0.4f, 0.8f));
				particleMr.sharedMaterial = particleMat;
				
				// 입자 회전 애니메이션
				StartCoroutine(GravityParticleAnimation(particle));
			}
		}
		
		private void CreateGravityGlow()
		{
			// 중력장 글로우 효과
			var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(glow.GetComponent<Collider>());
			glow.transform.SetParent(transform, false);
			glow.transform.localScale = Vector3.one * (_radius * 2.5f);
			glow.transform.localPosition = Vector3.zero;
			
			var glowMr = glow.GetComponent<MeshRenderer>();
			var glowMat = new Material(Shader.Find("Sprites/Default"));
			glowMat.color = new Color(0.1f, 0.6f, 1f, 0.2f); // 외부 글로우
			glowMr.sharedMaterial = glowMat;
			
			// 글로우 펄스 애니메이션
			StartCoroutine(GravityGlowPulse(glow));
		}
		
		private void CreateGravityTrails()
		{
			// 중력장 궤적 효과
			var trail = gameObject.AddComponent<TrailRenderer>();
			trail.time = 1f;
			trail.startWidth = _radius * 0.1f;
			trail.endWidth = 0f;
			trail.material = new Material(Shader.Find("Sprites/Default"));
			trail.startColor = new Color(0.2f, 0.8f, 1f, 0.6f);
			trail.endColor = new Color(0.1f, 0.4f, 1f, 0f);
		}
		
		private System.Collections.IEnumerator GravityFieldRotation(GameObject field)
		{
			while (field != null)
			{
				field.transform.Rotate(0f, 30f * Time.deltaTime, 0f); // 천천히 회전
				yield return null;
			}
		}
		
		private System.Collections.IEnumerator GravityParticleAnimation(GameObject particle)
		{
			Vector3 startPos = particle.transform.localPosition;
			float duration = Random.Range(2f, 4f);
			float elapsed = 0f;
			
			while (particle != null && elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 중력장 중심으로 끌려가는 효과
				Vector3 targetPos = Vector3.zero;
				particle.transform.localPosition = Vector3.Lerp(startPos, targetPos, t);
				
				// 크기 변화
				float scale = Mathf.Lerp(1f, 0.3f, t);
				particle.transform.localScale = Vector3.one * scale;
				
				// 투명도 변화
				var mr = particle.GetComponent<MeshRenderer>();
				if (mr != null && mr.sharedMaterial != null)
				{
					var color = mr.sharedMaterial.color;
					color.a = Mathf.Lerp(0.8f, 0f, t);
					mr.sharedMaterial.color = color;
				}
				
				yield return null;
			}
			
			if (particle != null) Destroy(particle);
		}
		
		private System.Collections.IEnumerator GravityGlowPulse(GameObject glow)
		{
			Vector3 originalScale = glow.transform.localScale;
			
			while (glow != null)
			{
				// 펄스 애니메이션
				float pulseTime = 0f;
				while (pulseTime < 2f)
				{
					pulseTime += Time.deltaTime;
					float t = Mathf.Sin(pulseTime * Mathf.PI) * 0.5f + 0.5f;
					
					glow.transform.localScale = Vector3.Lerp(originalScale * 0.8f, originalScale * 1.2f, t);
					
					var mr = glow.GetComponent<MeshRenderer>();
					if (mr != null && mr.sharedMaterial != null)
					{
						var color = mr.sharedMaterial.color;
						color.a = Mathf.Lerp(0.1f, 0.3f, t);
						mr.sharedMaterial.color = color;
					}
					
					yield return null;
				}
			}
		}
    }
}



