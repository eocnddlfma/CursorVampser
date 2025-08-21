using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
	public sealed class BombTrailRunner : MonoBehaviour
	{
		[Header("Bomb Settings")]
		[SerializeField] private GameObject _bombPrefab;
		
		private Transform _owner;
		private float _damage;
		private float _cooldown;
		private float _cool;
		private float _triggerRadius;
		private float _explosionRadius;

		public void Configure(Transform owner, float damage, float cooldown, float triggerRadius, float explosionRadius)
		{ 
			_owner = owner; 
			_damage = damage; 
			_cooldown = Mathf.Max(0.2f, cooldown); 
			_triggerRadius = Mathf.Max(0.6f, triggerRadius); 
			_explosionRadius = Mathf.Max(1f, explosionRadius); 
			_cool = Random.Range(0f, _cooldown); 
		}

		private void Update()
		{
			if (_owner == null) return;
			_cool -= Time.deltaTime; 
			if (_cool > 0f) return; 
			_cool = _cooldown;
			DropBomb(_owner.position);
		}

		private void DropBomb(Vector3 pos)
		{
			GameObject go;
			
			// 인스펙터에서 할당된 프리팹 사용
			if (_bombPrefab != null)
			{
				go = Instantiate(_bombPrefab);
				go.transform.position = pos;
				var bombTrigger = go.AddComponent<BombTrigger>();
				bombTrigger.Init(_damage, _triggerRadius, _explosionRadius);
				Debug.Log("폭탄 프리팹 사용됨!");
			}
			else
			{
				// 프리팹이 없으면 즉시 생성
				go = new GameObject("Bomb");
				go.transform.position = pos;
				var bombTrigger = go.AddComponent<BombTrigger>();
				bombTrigger.Init(_damage, _triggerRadius, _explosionRadius);
				Debug.Log("폭탄 즉시 생성됨 (프리팹 없음)");
			}
		}
	}

	public sealed class BombTrigger : MonoBehaviour
	{
		private float _damage;
		private float _triggerRadius;
		private float _explosionRadius;
		private bool _exploded;
		private float _lifetime = 3f; // 3초 후 자동 폭발
		private float _timer = 0f;

		public void Init(float damage, float triggerRadius, float explosionRadius)
		{ 
			_damage = damage; 
			_triggerRadius = triggerRadius; 
			_explosionRadius = explosionRadius; 
		}

		private void Awake()
		{
			// 콜라이더 설정
			var col = gameObject.AddComponent<SphereCollider>(); 
			col.isTrigger = true; 
			col.radius = _triggerRadius;
			
			// 리지드바디 설정
			var rb = gameObject.AddComponent<Rigidbody>(); 
			rb.isKinematic = true; 
			rb.useGravity = false;
			
			// 폭탄 시각적 표현
			CreateBombVisual();
		}
		
		private void Update()
		{
			if (_exploded) return;
			
			_timer += Time.deltaTime;
			if (_timer >= _lifetime)
			{
				Debug.Log("폭탄 시간 초과로 자동 폭발!");
				Explode();
			}
		}
		
		private void OnTriggerEnter(Collider other)
		{
			if (_exploded) return; 
			if (other == null || other.CompareTag("Player")) return;
			
			Debug.Log($"폭탄이 {other.name}와 충돌하여 폭발!");
			Explode();
		}

		private void Explode()
		{
			if (_exploded) return; // 중복 폭발 방지
			_exploded = true;
			
			try
			{
				// 데미지 적용
				var cols = Physics.OverlapSphere(transform.position, _explosionRadius);
				for (int i = 0; i < cols.Length; i++)
				{
					var c = cols[i]; 
					if (c == null) continue; 
					if (c.CompareTag("Player")) continue;
					if (c.TryGetComponent<IHealth>(out var h)) 
					{
						h.ApplyDamage(_damage, DamageType.Ranged, c.transform.position);
					}
				}
			}
			catch (System.Exception e)
			{
				Debug.LogError($"폭발 처리 중 오류: {e.Message}");
			}
			finally
			{
				// 폭탄 즉시 제거 (이펙트 없이 바로 삭제)
				if (gameObject != null)
				{
					Destroy(gameObject);
				}
			}
		}
		
		private void CreateBombVisual()
		{
			// 폭탄 메인 바디 (구체)
			var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(body.GetComponent<Collider>());
			body.transform.SetParent(transform, false);
			body.transform.localScale = Vector3.one * 0.4f;
			
			var bodyMr = body.GetComponent<MeshRenderer>();
			var bodyMat = CreateSafeMaterial();
			bodyMat.color = new Color(0.3f, 0.3f, 0.3f, 1f); // 어두운 회색
			bodyMr.sharedMaterial = bodyMat;

			// 폭탄 글로우 효과
			var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(glow.GetComponent<Collider>());
			glow.transform.SetParent(transform, false);
			glow.transform.localScale = Vector3.one * 0.5f;
			
			var glowMr = glow.GetComponent<MeshRenderer>();
			var glowMat = CreateSafeMaterial();
			glowMat.color = new Color(1f, 0.3f, 0.1f, 0.4f); // 주황색 글로우
			glowMr.sharedMaterial = glowMat;

			// 폭탄 심지 (작은 실린더)
			var fuse = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(fuse.GetComponent<Collider>());
			fuse.transform.SetParent(transform, false);
			fuse.transform.localScale = new Vector3(0.05f, 0.15f, 0.05f);
			fuse.transform.localPosition = new Vector3(0f, 0.3f, 0f);
			
			var fuseMr = fuse.GetComponent<MeshRenderer>();
			var fuseMat = CreateSafeMaterial();
			fuseMat.color = new Color(0.8f, 0.6f, 0.2f, 1f); // 갈색 심지
			fuseMr.sharedMaterial = fuseMat;

			// 폭탄 궤적
			var trail = gameObject.AddComponent<TrailRenderer>();
			trail.time = 0.3f;
			trail.startWidth = 0.15f;
			trail.endWidth = 0.02f;
			
			var trailMat = CreateSafeMaterial();
			trail.material = trailMat;
			
			var gradient = new Gradient();
			gradient.SetKeys(
				new[] { 
					new GradientColorKey(new Color(1f, 0.3f, 0.1f, 1f), 0f), 
					new GradientColorKey(new Color(1f, 0.5f, 0.2f, 0.6f), 0.5f),
					new GradientColorKey(new Color(1f, 0.3f, 0.1f, 0f), 1f) 
				},
				new[] { 
					new GradientAlphaKey(1f, 0f), 
					new GradientAlphaKey(0.8f, 0.5f),
					new GradientAlphaKey(0f, 1f) 
				}
			);
			trail.colorGradient = gradient;
		}
		
		private Material CreateSafeMaterial()
		{
			// 안전한 머티리얼 생성 (Shader 호환성 보장)
			Material mat = null;
			
			// 순서대로 시도
			if (Shader.Find("Universal Render Pipeline/Lit") != null)
			{
				mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
			}
			else if (Shader.Find("Standard") != null)
			{
				mat = new Material(Shader.Find("Standard"));
			}
			else if (Shader.Find("Sprites/Default") != null)
			{
				mat = new Material(Shader.Find("Sprites/Default"));
			}
			else
			{
				// 마지막 수단으로 기본 머티리얼 생성
				mat = new Material(Shader.Find("Hidden/InternalErrorShader"));
				if (mat == null)
				{
					mat = new Material(Shader.Find("Standard"));
				}
			}
			
			return mat;
		}
	}
}




