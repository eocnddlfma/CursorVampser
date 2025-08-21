using System.Collections.Generic;
using UnityEngine;
using Project.Combat;

namespace Project.Items.ActiveRunners
{
	public sealed class ChainSeekerRunner : MonoBehaviour
	{
		private Transform _owner;
		private float _baseDamage;
		private float _cooldown;
		private float _searchRadius;
		private float _chainRadius;
		private int _maxChains;
		private float _cool;
		private float _falloff;

		public void Configure(Transform owner, float damage, float cooldown, float searchRadius, float chainRadius, int maxChains, float falloff)
		{
			_owner = owner; _baseDamage = damage; _cooldown = Mathf.Max(0.1f, cooldown); _searchRadius = Mathf.Max(1f, searchRadius);
			_chainRadius = Mathf.Max(1f, chainRadius); _maxChains = Mathf.Max(1, maxChains + Project.Progression.GlobalStats.ProjectileCountAdd); _falloff = Mathf.Clamp01(falloff);
			_cool = Random.Range(0f, _cooldown);
		}

		private void Update()
		{
			if (_owner == null) return;
			_cool -= Time.deltaTime; if (_cool > 0f) return; _cool = _cooldown;
			FireChain();
		}

		private void FireChain()
		{
			var start = FindNearestEnemy(_owner.position, _searchRadius, null);
			if (start == null) return;
			var points = new List<Vector3>(8);
			var hitSet = new HashSet<Transform>();
			float dmg = _baseDamage;
			Transform current = start;
			points.Add(_owner.position);
			for (int i = 0; i < _maxChains && current != null; i++)
			{
				points.Add(current.position);
				if (current.TryGetComponent<IHealth>(out var h)) h.ApplyDamage(dmg, DamageType.Ranged, current.position);
				hitSet.Add(current);
				dmg *= _falloff;
				current = FindNearestEnemy(points[^1], _chainRadius, hitSet);
			}
			
			// 향상된 체인 라이트닝 VFX
			CreateChainLightningVFX(points);
		}
		
		private void CreateChainLightningVFX(List<Vector3> points)
		{
			// 메인 체인 라이트닝
			Project.FX.ChainLightningVFX.Play(points, null, 0.08f, 0.18f);
			
			// 각 연결점에 번개 효과 추가
			for (int i = 1; i < points.Count; i++)
			{
				CreateLightningBolt(points[i-1], points[i]);
				CreateLightningImpact(points[i]);
			}
			
			// 시작점 번개 효과
			CreateLightningImpact(points[0]);
		}
		
		private void CreateLightningBolt(Vector3 start, Vector3 end)
		{
			var boltGo = new GameObject("LightningBolt");
			boltGo.transform.position = start;
			
			// 번개 빔
			var bolt = boltGo.AddComponent<LineRenderer>();
			bolt.material = new Material(Shader.Find("Sprites/Default"));
			bolt.startColor = new Color(1f, 1f, 0.8f, 1f); // 밝은 노란색
			bolt.endColor = new Color(1f, 0.8f, 0.2f, 0.8f);
			bolt.startWidth = 0.2f;
			bolt.endWidth = 0.1f;
			bolt.positionCount = 8; // 번개처럼 구불구불하게
			bolt.useWorldSpace = true;
			
			// 번개 경로 생성 (구불구불하게)
			Vector3[] positions = new Vector3[8];
			positions[0] = start;
			positions[7] = end;
			
			for (int i = 1; i < 7; i++)
			{
				float t = (float)i / 7f;
				Vector3 basePos = Vector3.Lerp(start, end, t);
				Vector3 offset = new Vector3(
					Random.Range(-0.5f, 0.5f),
					Random.Range(-0.3f, 0.3f),
					Random.Range(-0.5f, 0.5f)
				);
				positions[i] = basePos + offset;
			}
			
			bolt.SetPositions(positions);
			
			// 번개 글로우
			var glowGo = new GameObject("LightningGlow");
			glowGo.transform.SetParent(boltGo.transform, false);
			var glow = glowGo.AddComponent<LineRenderer>();
			glow.material = new Material(Shader.Find("Sprites/Default"));
			glow.startColor = new Color(1f, 1f, 0.6f, 0.4f);
			glow.endColor = new Color(1f, 0.6f, 0.2f, 0.2f);
			glow.startWidth = 0.6f;
			glow.endWidth = 0.3f;
			glow.positionCount = 8;
			glow.useWorldSpace = true;
			glow.SetPositions(positions);
			
			// 애니메이션
			StartCoroutine(LightningBoltAnimation(boltGo));
		}
		
		private void CreateLightningImpact(Vector3 position)
		{
			var impactGo = new GameObject("LightningImpact");
			impactGo.transform.position = position;
			
			// 충격파
			var shockwave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(shockwave.GetComponent<Collider>());
			shockwave.transform.SetParent(impactGo.transform, false);
			shockwave.transform.localScale = new Vector3(0.5f, 0.05f, 0.5f);
			
			var shockwaveMr = shockwave.GetComponent<MeshRenderer>();
			var shockwaveMat = new Material(Shader.Find("Sprites/Default"));
			shockwaveMat.color = new Color(1f, 1f, 0.8f, 0.6f);
			shockwaveMr.sharedMaterial = shockwaveMat;
			
			// 번개 스파크
			for (int i = 0; i < 8; i++)
			{
				var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				Destroy(spark.GetComponent<Collider>());
				spark.transform.SetParent(impactGo.transform, false);
				spark.transform.localScale = Vector3.one * Random.Range(0.05f, 0.15f);
				
				// 랜덤 방향으로 스파크
				Vector3 direction = Random.onUnitSphere;
				direction.y = Mathf.Abs(direction.y); // 위쪽으로만
				spark.transform.localPosition = direction * Random.Range(0.3f, 0.8f);
				
				var sparkMr = spark.GetComponent<MeshRenderer>();
				var sparkMat = new Material(Shader.Find("Sprites/Default"));
				sparkMat.color = new Color(1f, 1f, 0.8f, Random.Range(0.6f, 1f));
				sparkMr.sharedMaterial = sparkMat;
			}
			
			// 애니메이션
			StartCoroutine(LightningImpactAnimation(impactGo));
		}
		
		private System.Collections.IEnumerator LightningBoltAnimation(GameObject boltGo)
		{
			float duration = 0.2f;
			float elapsed = 0f;
			
			var bolt = boltGo.GetComponent<LineRenderer>();
			var glow = boltGo.transform.Find("LightningGlow")?.GetComponent<LineRenderer>();
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 투명도 변화
				if (bolt != null)
				{
					var startColor = bolt.startColor;
					var endColor = bolt.endColor;
					startColor.a = Mathf.Lerp(1f, 0f, t);
					endColor.a = Mathf.Lerp(0.8f, 0f, t);
					bolt.startColor = startColor;
					bolt.endColor = endColor;
				}
				
				if (glow != null)
				{
					var startColor = glow.startColor;
					var endColor = glow.endColor;
					startColor.a = Mathf.Lerp(0.4f, 0f, t);
					endColor.a = Mathf.Lerp(0.2f, 0f, t);
					glow.startColor = startColor;
					glow.endColor = endColor;
				}
				
				yield return null;
			}
			
			Destroy(boltGo);
		}
		
		private System.Collections.IEnumerator LightningImpactAnimation(GameObject impactGo)
		{
			float duration = 0.3f;
			float elapsed = 0f;
			
			var shockwave = impactGo.transform.GetChild(0);
			Vector3 startScale = new Vector3(0.5f, 0.05f, 0.5f);
			Vector3 endScale = new Vector3(2f, 0.05f, 2f);
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 충격파 확장
				shockwave.localScale = Vector3.Lerp(startScale, endScale, t);
				
				// 투명도 감소
				var mr = shockwave.GetComponent<MeshRenderer>();
				if (mr != null && mr.sharedMaterial != null)
				{
					var color = mr.sharedMaterial.color;
					color.a = Mathf.Lerp(0.6f, 0f, t);
					mr.sharedMaterial.color = color;
				}
				
				// 스파크들 페이드 아웃
				for (int i = 1; i < impactGo.transform.childCount; i++)
				{
					var spark = impactGo.transform.GetChild(i);
					var sparkMr = spark.GetComponent<MeshRenderer>();
					if (sparkMr != null && sparkMr.sharedMaterial != null)
					{
						var color = sparkMr.sharedMaterial.color;
						color.a = Mathf.Lerp(1f, 0f, t);
						sparkMr.sharedMaterial.color = color;
					}
				}
				
				yield return null;
			}
			
			Destroy(impactGo);
		}

		private Transform FindNearestEnemy(Vector3 origin, float radius, HashSet<Transform> exclude)
		{
			Transform best = null; float bestDist = float.MaxValue;
			var cols = Physics.OverlapSphere(origin, radius);
			for (int i = 0; i < cols.Length; i++)
			{
				var c = cols[i]; if (c == null) continue; if (c.CompareTag("Player")) continue;
				if (exclude != null && exclude.Contains(c.transform)) continue;
				float d = Vector3.SqrMagnitude(c.transform.position - origin);
				if (d < bestDist) { bestDist = d; best = c.transform; }
			}
			return best;
		}
	}
}


