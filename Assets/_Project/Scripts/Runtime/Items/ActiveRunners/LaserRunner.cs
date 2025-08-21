using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
    public sealed class LaserRunner : MonoBehaviour
    {
        private Transform _owner;
        private float _damage;
        private float _cooldown;
        private float _range;
        private float _cool;
        private float _visualDuration;

        public void Configure(Transform owner, float damage, float cooldown, float range, float visualDuration = 0.3f)
        {
            _owner = owner;
            _damage = damage;
            _cooldown = Mathf.Max(0.1f, cooldown);
            _range = range * Project.Progression.GlobalStats.AttackDistanceMul;
            _visualDuration = visualDuration * Project.Progression.GlobalStats.EffectDurationMul;
            _cool = Random.Range(0f, _cooldown);
        }

        private void Update()
        {
            if (_owner == null) return;
            _cool -= Time.deltaTime;
            if (_cool > 0f) return;
            _cool = _cooldown;
            FireLaser();
        }

        private void FireLaser()
        {
            // 레이저가 플레이어에서 나가도록 시작점을 플레이어 위치로 설정
            Vector3 start = _owner.position + _owner.forward * 0.5f; // 플레이어 앞쪽에서 시작
            
            // 시작점과 끝점의 Y값을 동일하게 설정 (수평 발사)
            float horizontalY = start.y;
            
            // 가장 가까운 적을 찾아서 레이저 방향 결정
            Transform nearestEnemy = FindNearestEnemy();
            Vector3 end;
            
            if (nearestEnemy != null)
            {
                // 적이 있으면 적을 향해 발사 (플레이어에서 적으로)
                end = nearestEnemy.position;
                // Y축을 시작점과 동일하게 맞춰서 수평으로 발사
                end.y = horizontalY;
            }
            else
            {
                // 적이 없으면 플레이어가 바라보는 방향으로 발사
                Vector3 direction = _owner.forward;
                direction.y = 0f; // 수평 방향으로만
                direction.Normalize();
                end = start + direction * _range;
                // 끝점도 시작점과 동일한 Y값으로 설정
                end.y = horizontalY;
            }
            
            // 레이저 빔 생성 (플레이어에서 시작)
            CreateLaserBeam(start, end);
            
            // 관통 데미지 적용
            ApplyPenetratingDamage(start, end);
        }

        private Transform FindNearestEnemy()
        {
            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            
            // 사거리 내의 모든 콜라이더 검사 (실제 판정 범위도 AttackDistanceMul 적용)
            float actualRange = _range * Project.Progression.GlobalStats.AttackDistanceMul;
            var colliders = Physics.OverlapSphere(_owner.position, actualRange);
            
            foreach (var col in colliders)
            {
                if (col == null || col.CompareTag("Player")) continue;
                
                // 적인지 확인
                if (col.TryGetComponent<Project.Combat.IHealth>(out _))
                {
                    float distance = Vector3.Distance(_owner.position, col.transform.position);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearest = col.transform;
                    }
                }
            }
            
            return nearest;
        }

        private void CreateLaserBeam(Vector3 start, Vector3 end)
        {
            var laserGo = new GameObject("LaserBeam");
            laserGo.transform.position = start;
            
            // 레이저 방향 설정
            Vector3 direction = (end - start).normalized;
            if (direction != Vector3.zero)
            {
                laserGo.transform.rotation = Quaternion.LookRotation(direction);
            }
            
            // 메인 레이저 빔 (더 두껍고 밝게)
            var mainBeam = laserGo.AddComponent<LineRenderer>();
            mainBeam.material = new Material(Shader.Find("Sprites/Default"));
            mainBeam.startColor = new Color(1f, 0.2f, 0.2f, 1f); // 밝은 빨간색
            mainBeam.endColor = new Color(1f, 0.1f, 0.1f, 0.8f);
            mainBeam.startWidth = 0.3f; // 더 두껍게
            mainBeam.endWidth = 0.1f;
            mainBeam.positionCount = 2;
            mainBeam.useWorldSpace = true;
            mainBeam.SetPosition(0, start);
            mainBeam.SetPosition(1, end);
            
            // 글로우 빔 (더 밝고 넓게)
            var glowBeam = new GameObject("LaserGlow");
            glowBeam.transform.SetParent(laserGo.transform, false);
            var glowLine = glowBeam.AddComponent<LineRenderer>();
            glowLine.material = new Material(Shader.Find("Sprites/Default"));
            glowLine.startColor = new Color(1f, 0.8f, 0.8f, 0.6f); // 밝은 핑크 글로우
            glowLine.endColor = new Color(1f, 0.6f, 0.6f, 0.3f);
            glowLine.startWidth = 0.8f; // 메인 빔보다 넓게
            glowLine.endWidth = 0.3f;
            glowLine.positionCount = 2;
            glowLine.useWorldSpace = true;
            glowLine.SetPosition(0, start);
            glowLine.SetPosition(1, end);
            
            // 레이저 입자 효과
            CreateLaserParticles(laserGo, start, end);
            
            // 발사점 글로우 (더 크고 밝게)
            CreateMuzzleFlash(laserGo, start);
            
            // 레이저 궤적 (더 오래 지속)
            var trail = laserGo.AddComponent<TrailRenderer>();
            trail.time = 0.5f; // 더 오래 지속
            trail.startWidth = 0.4f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = new Color(1f, 0.3f, 0.3f, 1f);
            trail.endColor = new Color(1f, 0.1f, 0.1f, 0f);
            
            // 애니메이션
            StartCoroutine(LaserAnimation(laserGo));
        }
        
        private void CreateLaserParticles(GameObject laserGo, Vector3 start, Vector3 end)
        {
            // 레이저 경로를 따라 입자 생성
            int particleCount = 20;
            for (int i = 0; i < particleCount; i++)
            {
                float t = (float)i / (particleCount - 1);
                Vector3 position = Vector3.Lerp(start, end, t);
                
                var particle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(particle.GetComponent<Collider>());
                particle.transform.SetParent(laserGo.transform, false);
                particle.transform.position = position;
                particle.transform.localScale = Vector3.one * Random.Range(0.05f, 0.15f);
                
                var particleMr = particle.GetComponent<MeshRenderer>();
                var particleMat = new Material(Shader.Find("Sprites/Default"));
                particleMat.color = new Color(1f, 0.8f, 0.8f, Random.Range(0.3f, 0.8f)); // 랜덤 밝기
                particleMr.sharedMaterial = particleMat;
            }
        }

        private void CreateMuzzleFlash(GameObject laserGo, Vector3 position)
        {
            var muzzleGo = new GameObject("MuzzleFlash");
            muzzleGo.transform.SetParent(laserGo.transform, false);
            muzzleGo.transform.position = position;
            
            // 발사점 글로우 (더 크고 밝게)
            var flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(flash.GetComponent<Collider>());
            flash.transform.SetParent(muzzleGo.transform, false);
            flash.transform.localScale = Vector3.one * 0.4f; // 더 크게
            
            var flashMr = flash.GetComponent<MeshRenderer>();
            var flashMat = new Material(Shader.Find("Sprites/Default"));
            flashMat.color = new Color(1f, 0.9f, 0.3f, 1f); // 더 밝은 노란색 글로우
            flashMr.sharedMaterial = flashMat;
            
            // 발사점 링 효과 (플레이어에서 나가는 느낌)
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(muzzleGo.transform, false);
            ring.transform.localScale = new Vector3(0.6f, 0.02f, 0.6f); // 얇은 링
            ring.transform.rotation = Quaternion.LookRotation(_owner.forward);
            
            var ringMr = ring.GetComponent<MeshRenderer>();
            var ringMat = new Material(Shader.Find("Sprites/Default"));
            ringMat.color = new Color(1f, 0.2f, 0.2f, 0.6f); // 빨간색 링
            ringMr.sharedMaterial = ringMat;
            
            // 발사점 애니메이션
            StartCoroutine(MuzzleFlashAnimation(muzzleGo));
        }

        private System.Collections.IEnumerator MuzzleFlashAnimation(GameObject muzzleGo)
        {
            if (muzzleGo == null) yield break;
            
            float duration = 0.1f;
            float elapsed = 0f;
            var flash = muzzleGo.transform.GetChild(0);
            Vector3 startScale = Vector3.one * 0.3f;
            Vector3 endScale = Vector3.one * 0.1f;
            
            while (elapsed < duration)
            {
                // GameObject가 파괴되었는지 확인
                if (muzzleGo == null || flash == null)
                {
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                try
                {
                    flash.localScale = Vector3.Lerp(startScale, endScale, t);
                    
                    var mr = flash.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null)
                    {
                        var color = mr.sharedMaterial.color;
                        color.a = Mathf.Lerp(0.8f, 0f, t);
                        mr.sharedMaterial.color = color;
                    }
                }
                catch (System.Exception)
                {
                    // GameObject가 파괴된 경우 코루틴 종료
                    yield break;
                }
                
                yield return null;
            }
            
            // GameObject가 여전히 존재하는 경우에만 파괴
            if (muzzleGo != null)
            {
                Destroy(muzzleGo);
            }
        }

        private void CreateImpactEffect(GameObject laserGo, Vector3 position)
        {
            var impactGo = new GameObject("ImpactEffect");
            impactGo.transform.SetParent(laserGo.transform, false);
            impactGo.transform.position = position;
            
            // 충돌점 스파크
            for (int i = 0; i < 8; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.SetParent(impactGo.transform, false);
                spark.transform.localScale = Vector3.one * 0.05f;
                
                // 랜덤 방향으로 스파크 배치
                Vector3 randomDir = Random.onUnitSphere;
                spark.transform.localPosition = randomDir * 0.2f;
                
                var sparkMr = spark.GetComponent<MeshRenderer>();
                var sparkMat = new Material(Shader.Find("Sprites/Default"));
                sparkMat.color = new Color(1f, 0.6f, 0.2f, 0.8f); // 주황색 스파크
                sparkMr.sharedMaterial = sparkMat;
            }
            
            // 충돌점 애니메이션
            StartCoroutine(ImpactAnimation(impactGo));
        }

        private System.Collections.IEnumerator ImpactAnimation(GameObject impactGo)
        {
            if (impactGo == null) yield break;
            
            float duration = 0.2f;
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                // GameObject가 파괴되었는지 확인
                if (impactGo == null)
                {
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                float t = elapsed / duration;
                
                try
                {
                    // 스파크들을 바깥쪽으로 확장
                    for (int i = 0; i < impactGo.transform.childCount; i++)
                    {
                        var spark = impactGo.transform.GetChild(i);
                        if (spark == null) continue;
                        
                        Vector3 startPos = Vector3.zero;
                        Vector3 endPos = spark.localPosition.normalized * 0.5f;
                        spark.localPosition = Vector3.Lerp(startPos, endPos, t);
                        
                        var mr = spark.GetComponent<MeshRenderer>();
                        if (mr != null && mr.sharedMaterial != null)
                        {
                            var color = mr.sharedMaterial.color;
                            color.a = Mathf.Lerp(0.8f, 0f, t);
                            mr.sharedMaterial.color = color;
                        }
                    }
                }
                catch (System.Exception)
                {
                    // GameObject가 파괴된 경우 코루틴 종료
                    yield break;
                }
                
                yield return null;
            }
            
            // GameObject가 여전히 존재하는 경우에만 파괴
            if (impactGo != null)
            {
                Destroy(impactGo);
            }
        }

        private void CreateLaserTrail(GameObject laserGo, Vector3 start, Vector3 end)
        {
            var trailGo = new GameObject("LaserTrail");
            trailGo.transform.SetParent(laserGo.transform, false);
            
            var trail = trailGo.AddComponent<TrailRenderer>();
            trail.time = 0.1f;
            trail.startWidth = 0.02f;
            trail.endWidth = 0f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { 
                    new GradientColorKey(new Color(1f, 0.2f, 0.2f, 1f), 0f), 
                    new GradientColorKey(new Color(1f, 0.4f, 0.4f, 0.5f), 0.5f),
                    new GradientColorKey(new Color(1f, 0.2f, 0.2f, 0f), 1f) 
                },
                new[] { 
                    new GradientAlphaKey(1f, 0f), 
                    new GradientAlphaKey(0.8f, 0.5f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            trail.colorGradient = gradient;
            
            // TrailRenderer가 초기화될 때까지 잠시 대기 후 궤적 포인트 설정
            StartCoroutine(SetTrailPositions(trail, start, end));
        }

        private System.Collections.IEnumerator SetTrailPositions(TrailRenderer trail, Vector3 start, Vector3 end)
        {
            // TrailRenderer가 초기화될 때까지 잠시 대기
            yield return new WaitForEndOfFrame();
            
            // 안전하게 궤적 포인트 설정
            if (trail != null && trail.positionCount >= 2)
            {
                trail.SetPosition(0, start);
                trail.SetPosition(1, end);
            }
        }

        private void ApplyPenetratingDamage(Vector3 start, Vector3 end)
        {
            Vector3 direction = (end - start).normalized;
            float distance = Vector3.Distance(start, end);
            
            // 레이캐스트로 관통 데미지 적용
            RaycastHit[] hits = Physics.RaycastAll(start, direction, distance);
            
            foreach (var hit in hits)
            {
                if (hit.collider.CompareTag("Player")) continue;
                
                if (hit.collider.TryGetComponent<IHealth>(out var health))
                {
                    health.ApplyDamage(_damage, DamageType.Ranged, hit.point);
                    
                    // 충돌점 VFX
                    Project.FX.HitSparkVFX.Spawn(hit.point, new Color(1f, 0.2f, 0.2f, 1f), 0.2f, 0.1f);
                }
            }
        }

		private System.Collections.IEnumerator LaserAnimation(GameObject laserGo)
		{
			float duration = _visualDuration;
			float elapsed = 0f;
			
			// 레이저 빔이 점진적으로 나타나는 효과
			var mainBeam = laserGo.GetComponent<LineRenderer>();
			var glowBeam = laserGo.transform.Find("LaserGlow")?.GetComponent<LineRenderer>();
			
			// 초기에는 투명하게 시작
			if (mainBeam != null)
			{
				var startColor = mainBeam.startColor;
				var endColor = mainBeam.endColor;
				startColor.a = 0f;
				endColor.a = 0f;
				mainBeam.startColor = startColor;
				mainBeam.endColor = endColor;
			}
			
			if (glowBeam != null)
			{
				var startColor = glowBeam.startColor;
				var endColor = glowBeam.endColor;
				startColor.a = 0f;
				endColor.a = 0f;
				glowBeam.startColor = startColor;
				glowBeam.endColor = endColor;
			}
			
			// 점진적으로 나타나기
			while (elapsed < duration * 0.1f)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / (duration * 0.1f);
				
				if (mainBeam != null)
				{
					var startColor = mainBeam.startColor;
					var endColor = mainBeam.endColor;
					startColor.a = Mathf.Lerp(0f, 1f, t);
					endColor.a = Mathf.Lerp(0f, 0.8f, t);
					mainBeam.startColor = startColor;
					mainBeam.endColor = endColor;
				}
				
				if (glowBeam != null)
				{
					var startColor = glowBeam.startColor;
					var endColor = glowBeam.endColor;
					startColor.a = Mathf.Lerp(0f, 0.6f, t);
					endColor.a = Mathf.Lerp(0f, 0.3f, t);
					glowBeam.startColor = startColor;
					glowBeam.endColor = endColor;
				}
				
				yield return null;
			}
			
			// 유지 시간
			yield return new WaitForSeconds(duration * 0.8f);
			
			// 점진적으로 사라지기
			elapsed = 0f;
			while (elapsed < duration * 0.1f)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / (duration * 0.1f);
				
				if (mainBeam != null)
				{
					var startColor = mainBeam.startColor;
					var endColor = mainBeam.endColor;
					startColor.a = Mathf.Lerp(1f, 0f, t);
					endColor.a = Mathf.Lerp(0.8f, 0f, t);
					mainBeam.startColor = startColor;
					mainBeam.endColor = endColor;
				}
				
				if (glowBeam != null)
				{
					var startColor = glowBeam.startColor;
					var endColor = glowBeam.endColor;
					startColor.a = Mathf.Lerp(0.6f, 0f, t);
					endColor.a = Mathf.Lerp(0.3f, 0f, t);
					glowBeam.startColor = startColor;
					glowBeam.endColor = endColor;
				}
				
				yield return null;
			}
			
			Destroy(laserGo);
		}
    }
}
