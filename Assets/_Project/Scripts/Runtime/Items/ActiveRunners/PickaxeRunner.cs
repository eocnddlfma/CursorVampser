using UnityEngine;
using Project.Combat;
using Project.Core;

namespace Project.Items.ActiveRunners
{
	public sealed class PickaxeRunner : MonoBehaviour
	{
		[Header("Pickaxe Settings")]
		[SerializeField] private GameObject _pickaxePrefab;
		
		private Transform _owner;
		private float _damage;
		private float _speed;
		private float _roamRadius;
		private float _sizeMultiplier;
		private Transform _pickaxe;
		private Rigidbody _pickaxeRb;
		private float _lastAttackTime;
		private float _attackCooldown = 0.1f; // 공격 간격
		private LayerMask _enemyLayerMask;
		private Vector3 _targetPosition;
		private float _bounceForce = 8f; // 튕김 힘
		private float _directionChangeTime = 2f; // 방향 변경 간격
		private float _lastDirectionChange;

		public void Configure(Transform owner, float damage, float speed, float roamRadius, float bounceRandomness, float sizeMultiplier = 1f)
		{
			_owner = owner; 
			_damage = damage; 
			_speed = Mathf.Max(3f, speed); 
			_roamRadius = Mathf.Max(4f, roamRadius); 
			_sizeMultiplier = Mathf.Max(0.5f, sizeMultiplier);
			_bounceForce = bounceRandomness; // 튕김 랜덤성
			_enemyLayerMask = LayerMask.GetMask("Enemy", "Boss");
			_lastDirectionChange = Time.time;
			
			SpawnPickaxe();
		}

		private void SpawnPickaxe()
		{
			GameObject go;
			
			// 프리팹이 할당되어 있으면 사용, 없으면 즉시 생성
			if (_pickaxePrefab != null)
			{
				go = Instantiate(_pickaxePrefab);
				Debug.Log("곡괭이 프리팹 사용됨!");
			}
			else
			{
				// 프리팹이 없으면 즉시 생성 (튕기면서 다니도록)
				go = new GameObject("Pickaxe");
				go.transform.position = _owner.position + new Vector3(_roamRadius, 0f, 0f);
				
				// 콜라이더 설정
				var col = go.AddComponent<SphereCollider>(); 
				col.isTrigger = true; 
				col.radius = 0.4f * _sizeMultiplier;
				
				// 리지드바디 설정 (물리 기반 튕김을 위해)
				var rb = go.AddComponent<Rigidbody>(); 
				rb.isKinematic = false; // 물리 활성화
				rb.useGravity = false; // 중력 비활성화
				rb.linearDamping = 0.5f; // 공기 저항
				rb.angularDamping = 0.5f; // 각도 저항
				rb.mass = 1f;
				_pickaxeRb = rb;
				
				// 곡괭이 시각적 모양 생성
				CreatePickaxeVisual(go);
				
				// 궤적 효과 추가
				CreateTrailEffect(go);
				
				Debug.Log("곡괭이 즉시 생성됨 (튕기면서 다님)");
			}
			
			go.transform.position = _owner.position + new Vector3(_roamRadius, 0f, 0f);
			_pickaxe = go.transform;
			
			// 초기 속도 설정
			if (_pickaxeRb != null)
			{
				Vector3 randomDirection = Random.onUnitSphere;
				randomDirection.y = 0f; // Y축 고정
				randomDirection.Normalize();
				_pickaxeRb.linearVelocity = randomDirection * _speed;
			}
			
			// 크기 조정
			go.transform.localScale = Vector3.one * _sizeMultiplier;
			
			// 곡괭이가 보이도록 활성화
			go.SetActive(true);
			
			// 초기 목표 위치 설정
			SetNewTargetPosition();
		}
		
		private void SetNewTargetPosition()
		{
			// 플레이어 주변 랜덤 위치
			Vector3 randomOffset = Random.insideUnitSphere * _roamRadius;
			randomOffset.y = 0f; // Y축 고정
			_targetPosition = _owner.position + randomOffset;
		}
		
		private void Update()
		{
			if (_owner == null || _pickaxe == null) return;
			
			// 방향 변경 체크
			if (Time.time - _lastDirectionChange > _directionChangeTime)
			{
				SetNewTargetPosition();
				_lastDirectionChange = Time.time;
			}
			
			// 물리 기반 움직임
			if (_pickaxeRb != null)
			{
				// 목표 방향으로 힘 적용
				Vector3 direction = (_targetPosition - _pickaxe.position).normalized;
				_pickaxeRb.AddForce(direction * _speed * 0.5f, ForceMode.Force);
				
				// 속도 제한
				if (_pickaxeRb.linearVelocity.magnitude > _speed * 1.5f)
				{
					_pickaxeRb.linearVelocity = _pickaxeRb.linearVelocity.normalized * _speed * 1.5f;
				}
				
				// 플레이어로부터 너무 멀어지면 튕김
				float distanceFromOwner = Vector3.Distance(_pickaxe.position, _owner.position);
				if (distanceFromOwner > _roamRadius * 1.5f)
				{
					Vector3 bounceDirection = (_owner.position - _pickaxe.position).normalized;
					_pickaxeRb.linearVelocity = bounceDirection * _bounceForce;
				}
			}
			
			// 곡괭이 회전 (자체 회전)
			_pickaxe.Rotate(0f, 720f * Time.deltaTime, 0f); // 초당 2바퀴
			
			// 적 탐지 및 공격
			DetectAndAttackEnemies();
		}
		
		private void OnTriggerEnter(Collider other)
		{
			// 벽이나 장애물과 충돌 시 튕김
			if (other.CompareTag("Wall") || other.CompareTag("Obstacle"))
			{
				if (_pickaxeRb != null)
				{
					Vector3 bounceDirection = Vector3.Reflect(_pickaxeRb.linearVelocity, other.transform.forward);
					bounceDirection.y = 0f; // Y축 고정
					_pickaxeRb.linearVelocity = bounceDirection * _bounceForce;
				}
			}
		}

		private void CreatePickaxeVisual(GameObject go)
		{
			// 손잡이 (긴 원통)
			var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(handle.GetComponent<Collider>());
			handle.transform.SetParent(go.transform, false);
			handle.transform.localScale = new Vector3(0.08f * _sizeMultiplier, 0.8f * _sizeMultiplier, 0.08f * _sizeMultiplier);
			handle.transform.localPosition = new Vector3(0f, 0.4f * _sizeMultiplier, 0f);
			
			// 손잡이 재질 (더 나은 나무 재질)
			var handleMr = handle.GetComponent<MeshRenderer>();
			var handleMat = new Material(Shader.Find("Standard"));
			if (handleMat == null) handleMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			if (handleMat == null) handleMat = new Material(Shader.Find("Sprites/Default"));
			
			handleMat.color = new Color(0.4f, 0.25f, 0.1f, 1f); // 진한 나무색
			handleMat.SetFloat("_Glossiness", 0.3f); // 광택 감소
			handleMat.SetFloat("_Metallic", 0f); // 금속성 없음
			handleMr.sharedMaterial = handleMat;

			// 곡괭이 머리 (큰 구체)
			var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(head.GetComponent<Collider>());
			head.transform.SetParent(go.transform, false);
			head.transform.localScale = new Vector3(0.3f * _sizeMultiplier, 0.3f * _sizeMultiplier, 0.3f * _sizeMultiplier);
			head.transform.localPosition = new Vector3(0f, 0.8f * _sizeMultiplier, 0f);
			
			// 머리 재질 (금속 재질)
			var headMr = head.GetComponent<MeshRenderer>();
			var headMat = new Material(Shader.Find("Standard"));
			if (headMat == null) headMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			if (headMat == null) headMat = new Material(Shader.Find("Sprites/Default"));
			
			headMat.color = new Color(0.6f, 0.6f, 0.6f, 1f); // 금속 회색
			headMat.SetFloat("_Glossiness", 0.8f); // 높은 광택
			headMat.SetFloat("_Metallic", 0.9f); // 높은 금속성
			headMr.sharedMaterial = headMat;

			// 날카로운 부분 (작은 구체들)
			for (int i = 0; i < 4; i++)
			{
				var spike = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				Destroy(spike.GetComponent<Collider>());
				spike.transform.SetParent(go.transform, false);
				spike.transform.localScale = new Vector3(0.05f * _sizeMultiplier, 0.15f * _sizeMultiplier, 0.05f * _sizeMultiplier);
				
				float angle = i * 90f * Mathf.Deg2Rad;
				spike.transform.localPosition = new Vector3(
					Mathf.Cos(angle) * 0.2f * _sizeMultiplier,
					0.8f * _sizeMultiplier,
					Mathf.Sin(angle) * 0.2f * _sizeMultiplier
				);
				
				var spikeMr = spike.GetComponent<MeshRenderer>();
				var spikeMat = new Material(Shader.Find("Standard"));
				if (spikeMat == null) spikeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
				if (spikeMat == null) spikeMat = new Material(Shader.Find("Sprites/Default"));
				
				spikeMat.color = new Color(0.8f, 0.8f, 0.8f, 1f); // 밝은 금속색
				spikeMat.SetFloat("_Glossiness", 0.9f);
				spikeMat.SetFloat("_Metallic", 1f);
				spikeMr.sharedMaterial = spikeMat;
			}
		}

		private void CreateTrailEffect(GameObject go)
		{
			var trail = go.AddComponent<TrailRenderer>();
			trail.time = 0.3f;
			trail.startWidth = 0.1f * _sizeMultiplier;
			trail.endWidth = 0f;
			
			var trailMat = new Material(Shader.Find("Sprites/Default"));
			if (trailMat == null) trailMat = new Material(Shader.Find("Standard"));
			trail.material = trailMat;
			
			var gradient = new Gradient();
			gradient.SetKeys(
				new[] { 
					new GradientColorKey(new Color(0.6f, 0.6f, 0.6f, 1f), 0f), 
					new GradientColorKey(new Color(0.4f, 0.4f, 0.4f, 0.8f), 0.5f),
					new GradientColorKey(new Color(0.2f, 0.2f, 0.2f, 0f), 1f) 
				},
				new[] { 
					new GradientAlphaKey(1f, 0f), 
					new GradientAlphaKey(0.8f, 0.5f),
					new GradientAlphaKey(0f, 1f) 
				}
			);
			trail.colorGradient = gradient;
		}

		private void DetectAndAttackEnemies()
		{
			if (Time.time - _lastAttackTime < _attackCooldown) return;
			
			// 주변 적 탐지 (더 넓은 범위)
			Collider[] enemies = Physics.OverlapSphere(_pickaxe.position, 2f * _sizeMultiplier, _enemyLayerMask);
			
			foreach (var enemy in enemies)
			{
				if (enemy == null || enemy.CompareTag("Player")) continue;
				
				// 공격 실행
				if (enemy.TryGetComponent<IHealth>(out var health))
				{
					health.ApplyDamage(_damage, DamageType.Melee, enemy.transform.position);
					_lastAttackTime = Time.time;
					
					// 공격 VFX (더 큰 효과)
					Project.FX.HitSparkVFX.Spawn(enemy.transform.position, new Color(0.7f, 0.7f, 0.7f, 1f), 0.4f, 0.4f);
					
					// 공격 시 곡괭이 크기 변화 (타격감)
					StartCoroutine(AttackPulse());
					
					// 공격 시 소리 효과 (옵션)
					// AudioManager.PlaySound("pickaxe_hit");
					
					break; // 한 번에 하나만 공격
				}
			}
		}

		private System.Collections.IEnumerator AttackPulse()
		{
			if (_pickaxe == null) yield break;
			
			Vector3 originalScale = _pickaxe.localScale;
			Vector3 pulseScale = originalScale * 1.3f;
			
			// 크기 증가
			float pulseTime = 0.1f;
			float elapsed = 0f;
			
			while (elapsed < pulseTime)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / pulseTime;
				_pickaxe.localScale = Vector3.Lerp(originalScale, pulseScale, t);
				yield return null;
			}
			
			// 크기 복원
			elapsed = 0f;
			while (elapsed < pulseTime)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / pulseTime;
				_pickaxe.localScale = Vector3.Lerp(pulseScale, originalScale, t);
				yield return null;
			}
			
			_pickaxe.localScale = originalScale;
		}

		private void OnDestroy()
		{
			if (_pickaxe != null)
			{
				// TrailRenderer 안전한 파괴
				var trail = _pickaxe.GetComponent<TrailRenderer>();
				if (trail != null)
				{
					trail.enabled = false; // 먼저 비활성화
					trail.Clear(); // 궤적 클리어
				}
				
				Destroy(_pickaxe.gameObject);
			}
		}
	}
}




