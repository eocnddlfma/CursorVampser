using UnityEngine;
using Project.Combat;
using Project.Core;

namespace Project.Items.ActiveRunners
{
	public sealed class BoomerangRunner : MonoBehaviour
	{
		private Transform _owner;
		private float _damage;
		private float _cooldown;
		private float _cool;
		private float _maxDistance;
		private float _speed;
		private float _sizeMultiplier;

		public void Configure(Transform owner, float damage, float cooldown, float maxDistance, float speed, float sizeMultiplier = 1f)
		{
			_owner = owner; 
			_damage = damage; 
			_cooldown = Mathf.Max(GameConstants.MIN_COOLDOWN, cooldown); 
			_maxDistance = Mathf.Max(GameConstants.PLAYER_SAFE_RADIUS, maxDistance * 1.5f); // 범위를 1.5배로 증가
			_speed = Mathf.Max(GameConstants.MIN_PROJECTILE_SPEED, speed);
			_sizeMultiplier = Mathf.Max(GameConstants.MIN_SIZE_MULTIPLIER, sizeMultiplier);
			_cool = Random.Range(0f, _cooldown);
		}

		private void Update()
		{
			if (_owner == null) return;
			_cool -= Time.deltaTime; if (_cool > 0f) return; _cool = _cooldown;
			Fire();
		}

		private void Fire()
		{
			Vector3 start = _owner.position + _owner.forward * 0.6f;
			Vector3 dir = (_owner.forward + new Vector3(0f, 0.1f, 0f)).normalized;
			
			// 직접 생성 (풀링 제거)
			GameObject go = new GameObject("BoomerangProjectile");
			go.transform.position = start;
			go.transform.rotation = Quaternion.LookRotation(dir);
			
			var projectile = go.GetComponent<BoomerangProjectile>();
			if (projectile == null)
			{
				projectile = go.AddComponent<BoomerangProjectile>();
			}
			projectile.Init(_owner, _damage, _speed, _maxDistance, _sizeMultiplier);
		}
	}

	public sealed class BoomerangProjectile : MonoBehaviour, IPoolable
	{
		private Transform _owner;
		private float _damage;
		private float _speed;
		private float _sizeMultiplier;
		private float _rotationSpeed = GameConstants.BOOMERANG_ROTATION_SPEED; // 초당 2바퀴 회전
		private TrailRenderer _trail;
		
		// 새로운 부메랑 동작을 위한 변수들
		private Vector3 _startPosition; // 발사 시작 위치
		private Vector3 _targetPosition; // 목표 적 위치
		private Vector3 _backwardTarget; // 화면 밖 지점
		private float _targetDistance; // 목표까지의 거리
		private float _backwardDistance = GameConstants.BOOMERANG_BACKWARD_DISTANCE; // 뒤로 날아갈 거리 (화면 밖)
		private float _currentPhase = 0f; // 0: 적을 향해, 1: 뒤로
		private float _phaseProgress = 0f; // 현재 페이즈 진행도
		private float _totalLifetime = 0f; // 총 생존 시간
		private float _maxLifetime = GameConstants.BOOMERANG_MAX_LIFETIME; // 최대 생존 시간
		private float _searchRange = GameConstants.BOOMERANG_SEARCH_RANGE; // 적 탐지 범위

		private void Awake()
		{
			var col = gameObject.AddComponent<SphereCollider>(); col.isTrigger = true; col.radius = 0.25f;
			var rb = gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
			
			// 부메랑 모양 생성 (3개의 원통으로 구성)
			CreateBoomerangVisual();
			
			// 궤적 효과 추가
			CreateTrailEffect();
		}

		private void CreateBoomerangVisual()
		{
			// 메인 바디 (가로) - 크기 증가
			var mainBody = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(mainBody.GetComponent<Collider>());
			mainBody.transform.SetParent(transform, false);
			mainBody.transform.localScale = new Vector3(1.2f * _sizeMultiplier, 0.08f * _sizeMultiplier, 0.25f * _sizeMultiplier); // 크기 대폭 증가
			mainBody.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
			
			// 메인 바디 재질
			var mainMr = mainBody.GetComponent<MeshRenderer>();
			var mainMat = new Material(Shader.Find("Sprites/Default"));
			mainMat.color = new Color(0.8f, 0.6f, 0.2f, 1f); // 갈색
			mainMr.sharedMaterial = mainMat;

			// 날개 부분 (세로) - 크기 증가
			var wing1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(wing1.GetComponent<Collider>());
			wing1.transform.SetParent(transform, false);
			wing1.transform.localScale = new Vector3(0.25f * _sizeMultiplier, 0.6f * _sizeMultiplier, 0.25f * _sizeMultiplier); // 크기 대폭 증가
			wing1.transform.localPosition = new Vector3(0.5f * _sizeMultiplier, 0f, 0f); // 위치 조정
			
			var wing2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(wing2.GetComponent<Collider>());
			wing2.transform.SetParent(transform, false);
			wing2.transform.localScale = new Vector3(0.25f * _sizeMultiplier, 0.6f * _sizeMultiplier, 0.25f * _sizeMultiplier); // 크기 대폭 증가
			wing2.transform.localPosition = new Vector3(-0.5f * _sizeMultiplier, 0f, 0f); // 위치 조정
			
			// 날개 재질
			var wingMat = new Material(Shader.Find("Sprites/Default"));
			wingMat.color = new Color(0.9f, 0.7f, 0.3f, 1f); // 밝은 갈색
			
			wing1.GetComponent<MeshRenderer>().sharedMaterial = wingMat;
			wing2.GetComponent<MeshRenderer>().sharedMaterial = wingMat;
		}

		private void CreateTrailEffect()
		{
			_trail = gameObject.AddComponent<TrailRenderer>();
			_trail.time = 0.8f; // 궤적 지속시간 증가 (곡선 궤적을 위해)
			_trail.startWidth = 0.25f * _sizeMultiplier; // 궤적 두께 대폭 증가
			_trail.endWidth = 0.05f * _sizeMultiplier; // 끝 부분도 약간의 두께 유지
			
			// 더 나은 셰이더 사용 (Particles/Additive가 있으면 사용, 없으면 기본)
			Shader trailShader = Shader.Find("Particles/Additive");
			if (trailShader == null)
			{
				trailShader = Shader.Find("Sprites/Default");
			}
			_trail.material = new Material(trailShader);
			
			// 트레일 렌더러 설정 개선
			_trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			_trail.receiveShadows = false;
			_trail.generateLightingData = false;
			_trail.autodestruct = false;
			_trail.alignment = LineAlignment.View; // 카메라를 향해 정렬
			
			// 알파 블렌딩 설정 (Particles/Additive 셰이더가 아닌 경우에만)
			if (trailShader.name == "Sprites/Default")
			{
				_trail.material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
				_trail.material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
				_trail.material.SetInt("_ZWrite", 0);
				_trail.material.DisableKeyword("_ALPHATEST_ON");
				_trail.material.EnableKeyword("_ALPHABLEND_ON");
				_trail.material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
				_trail.material.renderQueue = 3000; // 투명 오브젝트 렌더 큐
			}
			
			var gradient = new Gradient();
			gradient.SetKeys(
				new[] { 
					new GradientColorKey(new Color(0.8f, 0.6f, 0.2f, 1f), 0f), 
					new GradientColorKey(new Color(0.9f, 0.7f, 0.3f, 1f), 0.3f),
					new GradientColorKey(new Color(0.7f, 0.5f, 0.1f, 0.8f), 0.7f),
					new GradientColorKey(new Color(0.8f, 0.6f, 0.2f, 0.3f), 1f) 
				},
				new[] { 
					new GradientAlphaKey(1f, 0f), 
					new GradientAlphaKey(1f, 0.3f),
					new GradientAlphaKey(0.8f, 0.7f),
					new GradientAlphaKey(0.3f, 1f) 
				}
			);
			_trail.colorGradient = gradient;
		}

		public void Init(Transform owner, float damage, float speed, float maxDist, float sizeMultiplier = 1f)
		{ 
			_owner = owner; 
			_damage = damage; 
			_speed = speed; 
			_sizeMultiplier = Mathf.Max(0.5f, sizeMultiplier);
			
			// 새로운 부메랑 동작 초기화
			_startPosition = transform.position;
			FindNearestEnemy();
			_backwardTarget = _startPosition - transform.forward * _backwardDistance;
			_currentPhase = 0f;
			_phaseProgress = 0f;
			_totalLifetime = 0f;
			
			// 시각적 크기 설정
			var visual = transform.GetChild(0);
			if (visual != null)
			{
				visual.localScale = new Vector3(0.15f * _sizeMultiplier, 0.02f * _sizeMultiplier, 0.6f * _sizeMultiplier);
			}
			
			// 콜라이더 크기도 조정
			var col = GetComponent<SphereCollider>();
			if (col != null)
			{
				col.radius = 0.5f * _sizeMultiplier; // 콜라이더 크기도 증가
			}
		}
		
		private void FindNearestEnemy()
		{
			// 레이어 마스크 사용으로 성능 최적화
			Collider[] colliders = Physics.OverlapSphere(_startPosition, _searchRange, GameConstants.ENEMY_LAYER_MASK);
			
			float nearestDistance = float.MaxValue;
			Vector3 nearestPosition = Vector3.zero;
			bool foundEnemy = false;
			
			// 제곱 거리 사용으로 sqrt 연산 최소화
			float searchRangeSqr = _searchRange * _searchRange;
			
			foreach (var collider in colliders)
			{
				Vector3 toEnemy = collider.transform.position - _startPosition;
				float distanceSqr = toEnemy.sqrMagnitude;
				
				if (distanceSqr < nearestDistance && distanceSqr <= searchRangeSqr)
				{
					nearestDistance = distanceSqr;
					nearestPosition = collider.transform.position;
					foundEnemy = true;
				}
			}
			
			// 적이 없으면 플레이어가 바라보는 방향으로 날아가기
			if (!foundEnemy)
			{
				// 플레이어의 forward 방향으로 15미터 앞
				nearestPosition = _startPosition + _owner.forward * 15f;
				nearestDistance = 15f * 15f; // 제곱 거리
			}
			
			_targetPosition = nearestPosition;
			_targetDistance = Mathf.Sqrt(nearestDistance);
			
			// 목표 방향으로 회전
			Vector3 direction = (_targetPosition - _startPosition).normalized;
			transform.rotation = Quaternion.LookRotation(direction);
		}

		private void Update()
		{
			_totalLifetime += Time.deltaTime;
			
			// 최대 생존 시간 초과 시 제거
			if (_totalLifetime >= _maxLifetime)
			{
				if (PoolManager.Instance != null)
				{
					PoolManager.Instance.Despawn(gameObject, "Boomerang");
				}
				else
				{
					Destroy(gameObject);
				}
				return;
			}
			
			// 회전 애니메이션 (지속)
			transform.Rotate(0f, _rotationSpeed * Time.deltaTime, 0f);
			
			// 부메랑 궤적 계산
			UpdateBoomerangTrajectory();
		}
		
		private void UpdateBoomerangTrajectory()
		{
			float step = _speed * Time.deltaTime;
			_phaseProgress += step;
			
			if (_currentPhase == 0f) // 적을 향해 날아가는 페이즈
			{
				float targetProgress = _phaseProgress / _targetDistance;
				if (targetProgress >= 1f)
				{
					// 적을 향해 날아가기 완료, 뒤로 날아가기 시작
					_currentPhase = 1f;
					_phaseProgress = 0f;
					transform.position = _targetPosition;
				}
				else
				{
					// 적을 향해 날아가기 (부메랑 곡선 궤적)
					Vector3 currentPos = CalculateForwardCurvedTrajectory(targetProgress);
					transform.position = currentPos;
					
					// 진행 방향에 맞게 회전 (부드러운 회전)
					Vector3 nextPos = CalculateForwardCurvedTrajectory(Mathf.Min(targetProgress + 0.1f, 1f));
					Vector3 direction = (nextPos - currentPos).normalized;
					if (direction != Vector3.zero)
					{
						transform.rotation = Quaternion.LookRotation(direction);
					}
				}
			}
			else // 뒤로 날아가는 페이즈
			{
				float backwardProgress = _phaseProgress / _backwardDistance;
				if (backwardProgress >= 1f)
				{
					// 뒤로 날아가기 완료, 제거
					if (PoolManager.Instance != null)
					{
						PoolManager.Instance.Despawn(gameObject, "Boomerang");
					}
					else
					{
						Destroy(gameObject);
					}
					return;
				}
				else
				{
					// 뒤로 날아가기 (부드러운 곡선 궤적)
					Vector3 currentPos = CalculateCurvedTrajectory(backwardProgress);
					transform.position = currentPos;
					
					// 진행 방향에 맞게 회전 (부드러운 회전)
					Vector3 nextPos = CalculateCurvedTrajectory(Mathf.Min(backwardProgress + 0.1f, 1f));
					Vector3 direction = (nextPos - currentPos).normalized;
					if (direction != Vector3.zero)
					{
						transform.rotation = Quaternion.LookRotation(direction);
					}
				}
			}
		}
		
		private Vector3 CalculateForwardCurvedTrajectory(float t)
		{
			// 앞으로 날아가는 부메랑 곡선 궤적 (3차 베지어 곡선)
			Vector3 p0 = _startPosition; // 시작점 (플레이어 위치)
			Vector3 p1 = _startPosition + Vector3.up * 1.5f + transform.right * 2f; // 제어점 1 (높이 + 측면)
			Vector3 p2 = _targetPosition + Vector3.up * 1.5f - transform.right * 2f; // 제어점 2 (높이 + 반대 측면)
			Vector3 p3 = _targetPosition; // 끝점 (목표 위치)
			
			// 3차 베지어 곡선 계산
			float u = 1f - t;
			float tt = t * t;
			float uu = u * u;
			float uuu = uu * u;
			float ttt = tt * t;
			
			Vector3 result = uuu * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + ttt * p3;
			
			return result;
		}
		
		private Vector3 CalculateCurvedTrajectory(float t)
		{
			// 베지어 곡선을 사용한 부드러운 궤적
			Vector3 p0 = _targetPosition; // 시작점 (목표 적 위치)
			Vector3 p1 = _targetPosition + Vector3.up * 2f + Vector3.right * 3f; // 제어점 1 (높이 + 측면)
			Vector3 p2 = _backwardTarget + Vector3.up * 1f - Vector3.right * 3f; // 제어점 2 (높이 + 반대 측면)
			Vector3 p3 = _backwardTarget; // 끝점 (화면 밖)
			
			// 3차 베지어 곡선 계산
			float u = 1f - t;
			float tt = t * t;
			float uu = u * u;
			float uuu = uu * u;
			float ttt = tt * t;
			
			Vector3 result = uuu * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + ttt * p3;
			
			return result;
		}

		private void OnTriggerEnter(Collider other)
		{
			if (other == null || other.CompareTag("Player")) return;
			
			// 자신의 투사체는 무시
			if (_owner != null && other.transform == _owner)
			{
				return;
			}
			
			if (other.TryGetComponent<IHealth>(out var h)) 
			{ 
				h.ApplyDamage(_damage, DamageType.Ranged, other.transform.position);
				// 충돌 VFX
				Project.FX.HitSparkVFX.Spawn(transform.position, new Color(0.8f, 0.6f, 0.2f, 1f), 0.3f, 0.15f);
			}
		}

		// IPoolable 인터페이스 구현
		public void OnPooled()
		{
			// 풀에 들어갈 때 초기화
			_totalLifetime = 0f;
			_currentPhase = 0f;
			_phaseProgress = 0f;
		}

		public void OnSpawned()
		{
			// 풀에서 나올 때 초기화
			_totalLifetime = 0f;
			_currentPhase = 0f;
			_phaseProgress = 0f;
		}

		public void OnDespawned()
		{
			// 풀에 들어갈 때 정리
			_totalLifetime = 0f;
			_currentPhase = 0f;
			_phaseProgress = 0f;
		}
	}
}




