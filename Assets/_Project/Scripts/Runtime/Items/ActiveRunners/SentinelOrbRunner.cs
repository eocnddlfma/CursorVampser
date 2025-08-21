using System.Collections.Generic;
using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
	public sealed class SentinelOrbRunner : MonoBehaviour
	{
		private Transform _owner;
		private float _orbitRadius;
		private float _damage;
		private float _fireCooldown;
		private int _droneCount;
		private float _orbitSpeedDeg;
		private float _maxTargetRange;
		private float _projectileSpeed;
		private readonly List<float> _angles = new List<float>(8);
		private readonly List<float> _cooldowns = new List<float>(8);
		private readonly List<Transform> _droneVisuals = new List<Transform>(8);

        public void Configure(Transform owner, float orbitRadius, float damage, float fireCooldown, int droneCount, float orbitSpeedDeg, float maxTargetRange, float projectileSpeed)
		{
            _owner = owner;
            _orbitRadius = Mathf.Max(0.5f, orbitRadius) * Project.Progression.GlobalStats.AttackDistanceMul;
            _damage = Mathf.Max(0f, damage);
            _fireCooldown = Mathf.Max(0.05f, fireCooldown);
            _droneCount = Mathf.Max(1, droneCount + Project.Progression.GlobalStats.ProjectileCountAdd);
            _orbitSpeedDeg = orbitSpeedDeg;
            _maxTargetRange = Mathf.Max(1f, maxTargetRange * Project.Progression.GlobalStats.AttackRangeMul);
            _projectileSpeed = Mathf.Max(1f, projectileSpeed * Project.Progression.GlobalStats.ProjectileSpeedMul);
			Rebuild();
		}

		private void Rebuild()
		{
			_angles.Clear();
			_cooldowns.Clear();
			// cleanup old visuals
			for (int i = 0; i < _droneVisuals.Count; i++)
			{
				if (_droneVisuals[i] != null) Destroy(_droneVisuals[i].gameObject);
			}
			_droneVisuals.Clear();
			for (int i = 0; i < _droneCount; i++)
			{
				float a = (360f / _droneCount) * i;
				_angles.Add(a);
				_cooldowns.Add(Random.Range(0f, _fireCooldown));
				// create visual drone
				CreateDroneVisual(i);
			}
		}

		private void CreateDroneVisual(int index)
		{
			var droneGo = new GameObject($"SentinelDrone_{index}");
			var vis = droneGo.transform;
			vis.name = "SentinelDrone";
			Destroy(vis.GetComponent<Collider>());
			vis.localScale = Vector3.one * 0.25f;

			// 드론 메인 바디 (구체) - 크기 증가
			var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(body.GetComponent<Collider>());
			body.transform.SetParent(vis, false);
			body.transform.localScale = Vector3.one * 0.4f; // 0.3f -> 0.4f
			
			var bodyMr = body.GetComponent<MeshRenderer>();
			var bodyMat = new Material(Shader.Find("Sprites/Default"));
			bodyMat.color = new Color(0.1f, 0.8f, 1f, 1f); // 더 밝은 파란색
			bodyMr.sharedMaterial = bodyMat;

			// 드론 날개 (4개) - 더 두껍게
			for (int i = 0; i < 4; i++)
			{
				var wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
				Destroy(wing.GetComponent<Collider>());
				wing.transform.SetParent(vis, false);
				wing.transform.localScale = new Vector3(0.12f, 0.4f, 0.08f); // 더 두껍게
				
				// 날개 위치 설정 (십자 모양)
				float angle = i * 90f;
				Vector3 wingPos = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 0.25f; // 0.2f -> 0.25f
				wing.transform.localPosition = wingPos;
				wing.transform.localRotation = Quaternion.Euler(0f, angle, 0f);
				
				var wingMr = wing.GetComponent<MeshRenderer>();
				var wingMat = new Material(Shader.Find("Sprites/Default"));
				wingMat.color = new Color(0.2f, 0.9f, 1f, 1f); // 더 밝은 파란색
				wingMr.sharedMaterial = wingMat;
			}

			// 드론 글로우 효과 - 더 크고 밝게
			var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(glow.GetComponent<Collider>());
			glow.transform.SetParent(vis, false);
			glow.transform.localScale = Vector3.one * 0.6f; // 0.4f -> 0.6f
			
			var glowMr = glow.GetComponent<MeshRenderer>();
			var glowMat = new Material(Shader.Find("Sprites/Default"));
			glowMat.color = new Color(0.1f, 0.8f, 1f, 0.5f); // 더 밝고 불투명한 글로우
			glowMr.sharedMaterial = glowMat;

			// trail for visibility - 더 두껍고 오래 지속
			var tr = vis.gameObject.AddComponent<TrailRenderer>();
			tr.time = 0.4f; // 0.25f -> 0.4f
			tr.startWidth = 0.12f; // 0.08f -> 0.12f
			tr.endWidth = 0.03f; // 0f -> 0.03f
			var tmat = new Material(Shader.Find("Sprites/Default"));
			tr.sharedMaterial = tmat;
			var g = new Gradient();
			g.SetKeys(new[] { new GradientColorKey(new Color(0.1f, 0.8f, 1f, 1f), 0f), new GradientColorKey(new Color(0.1f, 0.6f, 1f, 0.6f), 0.5f), new GradientColorKey(new Color(0.1f, 0.8f, 1f, 0f), 1f) },
					          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
			tr.colorGradient = g;
			_droneVisuals.Add(vis);
		}

		private void Update()
		{
			if (_owner == null || _droneCount <= 0) return;
			float dt = Time.deltaTime;
			for (int i = 0; i < _droneCount; i++)
			{
				_angles[i] += _orbitSpeedDeg * dt;
				_cooldowns[i] -= dt;
				// place visual
				if (i < _droneVisuals.Count && _droneVisuals[i] != null)
				{
					Quaternion rotY = Quaternion.Euler(0f, _angles[i], 0f);
					Vector3 pos = _owner.position + rotY * (Vector3.forward * _orbitRadius);
					// Y 위치를 플레이어보다 높게 설정 (플레이어 위에서 궤도 운동)
					pos.y = _owner.position.y + 0.8f; // 높이를 줄임
					_droneVisuals[i].position = pos;
					
					// 드론 자체 회전 애니메이션 (매우 느리게, 거의 고정)
					_droneVisuals[i].Rotate(0f, 5f * dt, 0f); // 30f -> 5f
				}
				
				// 각 드론별로 개별적으로 타겟 확인 (anyTargetNearOwner 제거)
				if (_cooldowns[i] <= 0f)
				{
					bool fired = FireFromIndex(i);
					_cooldowns[i] = fired ? _fireCooldown : 0.05f; // 목표 없으면 짧게 재시도
				}
			}
		}

		private bool FireFromIndex(int i)
		{
			Vector3 center = _owner.position;
			Quaternion rotY = Quaternion.Euler(0f, _angles[i], 0f);
			Vector3 slotPos = center + rotY * (Vector3.forward * _orbitRadius);
			// 발사 위치도 플레이어보다 높게 설정
			slotPos.y = _owner.position.y + 0.8f; // 높이를 줄임
			var target = FindNearestEnemyInRange(slotPos, _maxTargetRange);
			if (target == null) return false; // 사거리 내 목표 없으면 발사하지 않음
			
			// 플레이어의 Y 높이를 참고해서 목표물 위치 설정
			Vector3 targetPos = target.position;
			targetPos.y = _owner.position.y; // 목표물을 플레이어와 같은 높이로 설정
			Vector3 dir = (targetPos - slotPos).normalized;
			
			// 발사 VFX
			CreateFireVFX(slotPos, dir);
			
			var projGo = new GameObject("SentinelBullet");
			projGo.transform.SetPositionAndRotation(slotPos, Quaternion.LookRotation(dir));
			
			// 투사체 시각적 표현
			CreateProjectileVisual(projGo);
			
			var proj = projGo.AddComponent<Projectile>();
			proj.SetDamage(_damage);
			proj.SetSpeed(_projectileSpeed);
			proj.SetMaxPenetration(0); // 부딪치면 바로 소멸 (관통 없음)
			proj.SetOwner(_owner); // 소유자 설정
			return true;
		}

		private void CreateFireVFX(Vector3 position, Vector3 direction)
		{
			var fireGo = new GameObject("SentinelFireVFX");
			fireGo.transform.position = position;
			fireGo.transform.rotation = Quaternion.LookRotation(direction);

			// 발사 글로우 (크기 증가)
			var muzzleGlow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(muzzleGlow.GetComponent<Collider>());
			muzzleGlow.transform.SetParent(fireGo.transform, false);
			muzzleGlow.transform.localScale = Vector3.one * 0.25f; // 0.15f -> 0.25f
			muzzleGlow.transform.localPosition = direction * 0.3f; // 0.2f -> 0.3f
			
			var glowMr = muzzleGlow.GetComponent<MeshRenderer>();
			var glowMat = new Material(Shader.Find("Sprites/Default"));
			glowMat.color = new Color(0.1f, 0.9f, 1f, 1f); // 더 밝고 불투명한 파란색
			glowMr.sharedMaterial = glowMat;

			// 발사 애니메이션
			StartCoroutine(FireAnimation(fireGo));
		}

		private System.Collections.IEnumerator FireAnimation(GameObject fireGo)
		{
			float duration = 0.15f; // 0.1f -> 0.15f
			float elapsed = 0f;
			var glow = fireGo.transform.GetChild(0);
			Vector3 startScale = Vector3.one * 0.25f; // 0.15f -> 0.25f
			Vector3 endScale = Vector3.one * 0.8f; // 0.6f -> 0.8f

			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				glow.localScale = Vector3.Lerp(startScale, endScale, t);
				
				var mr = glow.GetComponent<MeshRenderer>();
				if (mr != null && mr.sharedMaterial != null)
				{
					var color = mr.sharedMaterial.color;
					color.a = Mathf.Lerp(1f, 0f, t); // 0.8f -> 1f
					mr.sharedMaterial.color = color;
				}

				yield return null;
			}

			Destroy(fireGo);
		}

		private void CreateProjectileVisual(GameObject projGo)
		{
			// 투사체 메인 바디 (크기 증가)
			var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(body.GetComponent<Collider>());
			body.transform.SetParent(projGo.transform, false);
			body.transform.localScale = Vector3.one * 0.15f; // 0.08f -> 0.15f
			
			var bodyMr = body.GetComponent<MeshRenderer>();
			var bodyMat = new Material(Shader.Find("Sprites/Default"));
			bodyMat.color = new Color(0.1f, 0.9f, 1f, 1f); // 더 밝은 파란색
			bodyMr.sharedMaterial = bodyMat;

			// 투사체 글로우 (크기 증가)
			var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(glow.GetComponent<Collider>());
			glow.transform.SetParent(projGo.transform, false);
			glow.transform.localScale = Vector3.one * 0.25f; // 0.12f -> 0.25f
			
			var glowMr = glow.GetComponent<MeshRenderer>();
			var glowMat = new Material(Shader.Find("Sprites/Default"));
			glowMat.color = new Color(0.1f, 0.9f, 1f, 0.7f); // 더 밝고 불투명한 글로우
			glowMr.sharedMaterial = glowMat;

			// 투사체 궤적 (더 두껍고 오래 지속)
			var trail = projGo.AddComponent<TrailRenderer>();
			trail.time = 0.4f; // 0.2f -> 0.4f
			trail.startWidth = 0.08f; // 0.04f -> 0.08f
			trail.endWidth = 0.02f; // 0f -> 0.02f
			trail.material = new Material(Shader.Find("Sprites/Default"));
			
			var gradient = new Gradient();
			gradient.SetKeys(
				new[] { 
					new GradientColorKey(new Color(0.1f, 0.9f, 1f, 1f), 0f), 
					new GradientColorKey(new Color(0.1f, 0.7f, 1f, 0.8f), 0.3f),
					new GradientColorKey(new Color(0.1f, 0.5f, 1f, 0.4f), 0.7f),
					new GradientColorKey(new Color(0.1f, 0.9f, 1f, 0f), 1f) 
				},
				new[] { 
					new GradientAlphaKey(1f, 0f), 
					new GradientAlphaKey(1f, 0.3f),
					new GradientAlphaKey(0.6f, 0.7f),
					new GradientAlphaKey(0f, 1f) 
				}
			);
			trail.colorGradient = gradient;
		}

		private Transform FindNearestEnemyInRange(Vector3 origin, float range)
		{
			Transform best = null; float bestDist = float.MaxValue; float r2 = range * range;
			var cols = Physics.OverlapSphere(origin, range);
			for (int i = 0; i < cols.Length; i++)
			{
				var c = cols[i];
				if (c == null) continue;
				if (c.CompareTag("Player")) continue;
				// 적 필터: Enemy 태그 또는 IHealth를 가진 적만 타겟팅
				bool isEnemy = c.CompareTag("Enemy");
				if (!isEnemy)
				{
					if (!c.TryGetComponent<Project.Combat.IHealth>(out _)) continue;
				}
				float d = (c.transform.position - origin).sqrMagnitude;
				if (d < bestDist && d <= r2) { bestDist = d; best = c.transform; }
			}
			return best;
		}
	}
}


