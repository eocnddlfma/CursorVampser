using System.Collections.Generic;
using UnityEngine;
using Project.Combat;

namespace Project.Items.CompositeRunners
{
	public sealed class BuzzsawOrbitRunner : MonoBehaviour
	{
		private Transform _owner;
		private float _radius;
		private float _dps;
		private float _rotSpeedDeg;
		private int _segments;
		private float _hitRadius;
		private readonly List<Transform> _saws = new List<Transform>(8);
		private readonly List<GameObject> _sawGlows = new List<GameObject>(8);
		private readonly List<GameObject> _trailEffects = new List<GameObject>(8);

		public void Configure(Transform owner, float radius, float dps, float rotSpeedDeg, int segments, float hitRadius)
		{
			_owner = owner; _radius = Mathf.Max(1f, radius); _dps = Mathf.Max(1f, dps);
			_rotSpeedDeg = rotSpeedDeg; _segments = Mathf.Max(1, segments); _hitRadius = Mathf.Max(0.1f, hitRadius);
			Rebuild();
		}

		private void OnDisable()
		{
			ClearVisuals();
		}

		private void Rebuild()
		{
			ClearVisuals();
			
			for (int i = 0; i < _segments; i++)
			{
				// 메인 톱날
				var saw = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
				Destroy(saw.GetComponent<Collider>());
				saw.localScale = new Vector3(_hitRadius * 1.5f, 0.03f, _hitRadius * 3f);
				var mr = saw.GetComponent<MeshRenderer>();
				var mat = CreateUltraSafeMaterial();
				mat.color = new Color(1f, 0.85f, 0.25f, 1f); // 골드 색상
				mr.material = mat;
				_saws.Add(saw);
				
				// 톱날 글로우 효과
				var glow = new GameObject($"SawGlow_{i}");
				var glowCylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
				Destroy(glowCylinder.GetComponent<Collider>());
				glowCylinder.transform.SetParent(glow.transform, false);
				glowCylinder.transform.localScale = new Vector3(_hitRadius * 2f, 0.05f, _hitRadius * 3.5f);
				
				var glowMr = glowCylinder.GetComponent<MeshRenderer>();
				var glowMat = CreateUltraSafeMaterial();
				glowMat.color = new Color(1f, 0.85f, 0.25f, 0.3f); // 반투명 글로우
				glowMr.material = glowMat;
				
				_sawGlows.Add(glow);
				
				// 트레일 효과
				var trail = new GameObject($"SawTrail_{i}");
				var trailCylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
				Destroy(trailCylinder.GetComponent<Collider>());
				trailCylinder.transform.SetParent(trail.transform, false);
				trailCylinder.transform.localScale = new Vector3(_hitRadius * 0.8f, 0.02f, _hitRadius * 1.5f);
				
				var trailMr = trailCylinder.GetComponent<MeshRenderer>();
				var trailMat = CreateUltraSafeMaterial();
				trailMat.color = new Color(1f, 0.6f, 0.2f, 0.6f); // 오렌지 트레일
				trailMr.material = trailMat;
				
				_trailEffects.Add(trail);
			}
		}

		private void ClearVisuals()
		{
			for (int i = 0; i < _saws.Count; i++) 
			{
				if (_saws[i] != null) Destroy(_saws[i].gameObject);
			}
			_saws.Clear();
			
			foreach (var glow in _sawGlows)
			{
				if (glow != null) Destroy(glow);
			}
			_sawGlows.Clear();
			
			foreach (var trail in _trailEffects)
			{
				if (trail != null) Destroy(trail);
			}
			_trailEffects.Clear();
		}

		private float _angle;
		private void Update()
		{
			if (_owner == null || _saws.Count == 0) return;
			_angle += _rotSpeedDeg * Time.deltaTime;
			Vector3 c = _owner.position;
			
			for (int i = 0; i < _saws.Count; i++)
			{
				float ang = _angle + (360f / _saws.Count) * i;
				Vector3 pos = c + Quaternion.Euler(0f, ang, 0f) * (Vector3.forward * _radius);
				
				// 메인 톱날 위치 및 회전
				_saws[i].position = pos; 
				_saws[i].rotation = Quaternion.Euler(90f, ang, 0f);
				
				// 글로우 효과 위치 및 회전
				if (i < _sawGlows.Count && _sawGlows[i] != null)
				{
					_sawGlows[i].transform.position = pos;
					_sawGlows[i].transform.rotation = Quaternion.Euler(90f, ang, 0f);
					
					// 글로우 펄스 효과
					var glowCore = _sawGlows[i].transform.GetChild(0);
					if (glowCore != null)
					{
						float pulse = 1f + Mathf.Sin(Time.time * 10f + i * 0.5f) * 0.2f;
						glowCore.localScale = new Vector3(_hitRadius * 2f * pulse, 0.05f, _hitRadius * 3.5f * pulse);
					}
				}
				
				// 트레일 효과 위치 및 회전
				if (i < _trailEffects.Count && _trailEffects[i] != null)
				{
					Vector3 trailPos = pos + Quaternion.Euler(0f, ang, 0f) * (Vector3.back * 0.5f);
					_trailEffects[i].transform.position = trailPos;
					_trailEffects[i].transform.rotation = Quaternion.Euler(90f, ang, 0f);
				}
				
				// 데미지 처리
				var cols = Physics.OverlapSphere(pos, _hitRadius);
				for (int k = 0; k < cols.Length; k++)
				{
					var col = cols[k]; 
					if (col == null || col.CompareTag("Player")) continue;
					if (col.TryGetComponent<IHealth>(out var h)) 
					{
						h.ApplyDamage(_dps * Time.deltaTime, DamageType.Melee, col.transform.position);
						// 히트 VFX
						CreateSawHitVFX(pos);
					}
				}
			}
		}

		private void CreateSawHitVFX(Vector3 position)
		{
			// 톱날 히트 스파크
			var hitSpark = new GameObject("SawHitSpark");
			hitSpark.transform.position = position;
			
			// 메인 스파크
			var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			Destroy(spark.GetComponent<Collider>());
			spark.transform.SetParent(hitSpark.transform, false);
			spark.transform.localScale = Vector3.one * 0.08f;
			
			var sparkMr = spark.GetComponent<MeshRenderer>();
			var sparkMat = CreateUltraSafeMaterial();
			sparkMat.color = new Color(1f, 0.8f, 0.2f, 1f); // 골드 색상
			sparkMr.material = sparkMat;
			
			// 작은 스파크들
			for (int i = 0; i < 4; i++)
			{
				var smallSpark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				Destroy(smallSpark.GetComponent<Collider>());
				smallSpark.transform.SetParent(hitSpark.transform, false);
				smallSpark.transform.localScale = Vector3.one * 0.03f;
				smallSpark.transform.localPosition = Random.insideUnitSphere * 0.2f;
				
				var smallSparkMr = smallSpark.GetComponent<MeshRenderer>();
				var smallSparkMat = CreateUltraSafeMaterial();
				smallSparkMat.color = new Color(1f, 0.6f, 0.2f, 1f); // 오렌지 색상
				smallSparkMr.material = smallSparkMat;
			}
			
			StartCoroutine(SawHitAnimation(hitSpark));
		}

		private System.Collections.IEnumerator SawHitAnimation(GameObject hitSpark)
		{
			float duration = 0.4f;
			float elapsed = 0f;
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 모든 스파크 확장 및 페이드아웃
				for (int i = 0; i < hitSpark.transform.childCount; i++)
				{
					var child = hitSpark.transform.GetChild(i);
					float scale = Mathf.Lerp(0.03f, 0.15f, t);
					child.localScale = Vector3.one * scale;
					
					var mr = child.GetComponent<MeshRenderer>();
					if (mr != null && mr.material != null)
					{
						var color = mr.material.color;
						color.a = Mathf.Lerp(1f, 0f, t);
						mr.material.color = color;
					}
				}
				
				yield return null;
			}
			
			Destroy(hitSpark);
		}

		private Material CreateUltraSafeMaterial()
		{
			Material mat = null;
			
			// 6단계 폴백 시스템
			string[] shaderNames = {
				"Universal Render Pipeline/Lit",
				"Standard",
				"Sprites/Default",
				"Unlit/Color",
				"Hidden/InternalErrorShader",
				"Standard"
			};
			
			foreach (string shaderName in shaderNames)
			{
				try
				{
					Shader shader = Shader.Find(shaderName);
					if (shader != null)
					{
						mat = new Material(shader);
						break;
					}
				}
				catch (System.Exception e)
				{
					Debug.LogWarning($"Failed to create material with shader {shaderName}: {e.Message}");
					continue;
				}
			}
			
			if (mat == null)
			{
				Debug.LogError("Failed to create any material - using fallback");
				mat = new Material(Shader.Find("Standard"));
			}
			
			return mat;
		}
	}
}




