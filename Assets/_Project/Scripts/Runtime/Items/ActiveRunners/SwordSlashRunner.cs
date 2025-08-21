using UnityEngine;
using Project.Combat;
using Project.FX;

namespace Project.Items.ActiveRunners
{
	public sealed class SwordSlashRunner : MonoBehaviour
	{
		private Transform _owner;
		private float _damage;
		private float _cooldown;
		private float _cool;
		private float _radius;
		private float _angleDeg;

		public void Configure(Transform owner, float damage, float cooldown, float radius, float angleDeg)
		{ _owner = owner; _damage = damage; _cooldown = Mathf.Max(0.15f, cooldown); _radius = Mathf.Max(0.6f, radius); _angleDeg = Mathf.Clamp(angleDeg, 20f, 180f); _cool = Random.Range(0f, _cooldown); }

		private void Update()
		{
			if (_owner == null) return;
			_cool -= Time.deltaTime; if (_cool > 0f) return; _cool = _cooldown;
			Slash();
		}

		private void Slash()
		{
			Vector3 center = _owner.position;
			Vector3 fwd = _owner.forward;
			var cols = Physics.OverlapSphere(center, _radius);
			float half = _angleDeg * 0.5f;
			for (int i = 0; i < cols.Length; i++)
			{
				var c = cols[i]; if (c == null) continue; if (c.CompareTag("Player")) continue;
				Vector3 dir = (c.transform.position - center); dir.y = 0f;
				if (dir.sqrMagnitude > _radius * _radius) continue;
				float ang = Vector3.Angle(fwd, dir);
				if (ang <= half && c.TryGetComponent<IHealth>(out var h))
				{
					h.ApplyDamage(_damage, DamageType.Melee, c.transform.position);
				}
			}
			
			// 향상된 검베기 VFX
			CreateSwordSlashVFX(center, fwd);
		}
		
		private void CreateSwordSlashVFX(Vector3 center, Vector3 forward)
		{
			// 간단하고 명확한 검베기 VFX
			CreateSimpleSlashEffect(center, forward);
		}
		
		private void CreateSimpleSlashEffect(Vector3 center, Vector3 forward)
		{
			var slashGo = new GameObject("SimpleSlash");
			slashGo.transform.position = center;
			
			// 검베기 호 형태
			var slash = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(slash.GetComponent<Collider>());
			slash.transform.SetParent(slashGo.transform, false);
			slash.transform.localScale = new Vector3(_radius * 0.8f, 0.1f, _radius * 0.8f);
			slash.transform.rotation = Quaternion.LookRotation(forward);
			
			var slashMr = slash.GetComponent<MeshRenderer>();
			var slashMat = new Material(Shader.Find("Sprites/Default"));
			slashMat.color = new Color(1f, 0.8f, 0.2f, 0.8f); // 밝은 노란색
			slashMr.sharedMaterial = slashMat;
			
			// 애니메이션
			StartCoroutine(SimpleSlashAnimation(slashGo));
		}
		
		private void CreateSlashArc(Vector3 center, Vector3 forward)
		{
			var arcGo = new GameObject("SlashArc");
			arcGo.transform.position = center;
			
			// 호 형태의 검베기 효과
			int segments = 12;
			var lineRenderer = arcGo.AddComponent<LineRenderer>();
			lineRenderer.material = new Material(Shader.Find("Sprites/Default"));
			lineRenderer.startColor = new Color(1f, 0.8f, 0.4f, 1f); // 밝은 주황색
			lineRenderer.endColor = new Color(1f, 0.6f, 0.2f, 0.3f);
			lineRenderer.startWidth = 0.15f;
			lineRenderer.endWidth = 0.05f;
			lineRenderer.positionCount = segments + 1;
			lineRenderer.useWorldSpace = true;
			
			float halfAngle = _angleDeg * 0.5f;
			for (int i = 0; i <= segments; i++)
			{
				float t = (float)i / segments;
				float angle = Mathf.Lerp(-halfAngle, halfAngle, t);
				Vector3 direction = Quaternion.Euler(0f, angle, 0f) * forward;
				Vector3 position = center + direction * _radius;
				lineRenderer.SetPosition(i, position);
			}
			
			// 애니메이션
			StartCoroutine(SlashArcAnimation(arcGo));
		}
		
		private void CreateSwordTrail(Vector3 center, Vector3 forward)
		{
			var trailGo = new GameObject("SwordTrail");
			trailGo.transform.position = center;
			
			// 검의 궤적
			var trail = trailGo.AddComponent<TrailRenderer>();
			trail.material = new Material(Shader.Find("Sprites/Default"));
			trail.startColor = new Color(1f, 0.9f, 0.6f, 1f); // 밝은 노란색
			trail.endColor = new Color(1f, 0.6f, 0.2f, 0f);
			trail.startWidth = 0.2f;
			trail.endWidth = 0f;
			trail.time = 0.2f;
			
			// 검의 시각적 표현
			var sword = GameObject.CreatePrimitive(PrimitiveType.Cube);
			Destroy(sword.GetComponent<Collider>());
			sword.transform.SetParent(trailGo.transform, false);
			sword.transform.localScale = new Vector3(0.1f, 0.1f, _radius * 0.8f);
			sword.transform.localPosition = forward * (_radius * 0.4f);
			
			var swordMr = sword.GetComponent<MeshRenderer>();
			var swordMat = new Material(Shader.Find("Sprites/Default"));
			swordMat.color = new Color(0.8f, 0.8f, 0.9f, 1f); // 은색 검
			swordMr.sharedMaterial = swordMat;
			
			// 애니메이션
			StartCoroutine(SwordTrailAnimation(trailGo, forward));
		}
		
		private void CreateSlashShockwave(Vector3 center, Vector3 forward)
		{
			var shockwaveGo = new GameObject("SlashShockwave");
			shockwaveGo.transform.position = center;
			
			// 베기 충격파
			var shockwave = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
			Destroy(shockwave.GetComponent<Collider>());
			shockwave.transform.SetParent(shockwaveGo.transform, false);
			shockwave.transform.localScale = new Vector3(_radius * 0.8f, 0.05f, _radius * 0.8f);
			shockwave.transform.rotation = Quaternion.LookRotation(forward);
			
			var shockwaveMr = shockwave.GetComponent<MeshRenderer>();
			var shockwaveMat = new Material(Shader.Find("Sprites/Default"));
			shockwaveMat.color = new Color(1f, 0.7f, 0.3f, 0.7f); // 주황색 충격파
			shockwaveMr.sharedMaterial = shockwaveMat;
			
			// 애니메이션
			StartCoroutine(ShockwaveAnimation(shockwaveGo));
		}
		
		private System.Collections.IEnumerator SimpleSlashAnimation(GameObject slashGo)
		{
			float duration = 0.3f;
			float elapsed = 0f;
			
			if (slashGo.transform.childCount == 0) yield break;
			var slash = slashGo.transform.GetChild(0);
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 회전 효과
				slashGo.transform.Rotate(0f, 180f * Time.deltaTime, 0f);
				
				// 투명도 감소
				var mr = slash.GetComponent<MeshRenderer>();
				if (mr != null && mr.sharedMaterial != null)
				{
					Color color = mr.sharedMaterial.color;
					color.a = Mathf.Lerp(0.8f, 0f, t);
					mr.sharedMaterial.color = color;
				}
				
				yield return null;
			}
			
			Destroy(slashGo);
		}
		
		private System.Collections.IEnumerator SlashArcAnimation(GameObject arcGo)
		{
			float duration = 0.2f;
			float elapsed = 0f;
			
			var lineRenderer = arcGo.GetComponent<LineRenderer>();
			if (lineRenderer == null) yield break;
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 투명도 감소
				var startColor = lineRenderer.startColor;
				var endColor = lineRenderer.endColor;
				startColor.a = Mathf.Lerp(1f, 0f, t);
				endColor.a = Mathf.Lerp(0.3f, 0f, t);
				lineRenderer.startColor = startColor;
				lineRenderer.endColor = endColor;
				
				yield return null;
			}
			
			Destroy(arcGo);
		}
		
		private System.Collections.IEnumerator SwordTrailAnimation(GameObject trailGo, Vector3 forward)
		{
			float duration = 0.3f;
			float elapsed = 0f;
			
			Vector3 startPos = trailGo.transform.position;
			Vector3 endPos = startPos + forward * (_radius * 0.6f);
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 검이 베는 동작
				trailGo.transform.position = Vector3.Lerp(startPos, endPos, t);
				
				// 회전 효과
				trailGo.transform.Rotate(0f, 180f * Time.deltaTime, 0f);
				
				yield return null;
			}
			
			Destroy(trailGo);
		}
		
		private System.Collections.IEnumerator ShockwaveAnimation(GameObject shockwaveGo)
		{
			float duration = 0.25f;
			float elapsed = 0f;
			
			if (shockwaveGo.transform.childCount == 0) yield break;
			var shockwave = shockwaveGo.transform.GetChild(0);
			
			Vector3 startScale = new Vector3(_radius * 0.8f, 0.05f, _radius * 0.8f);
			Vector3 endScale = new Vector3(_radius * 1.5f, 0.05f, _radius * 1.5f);
			
			while (elapsed < duration)
			{
				elapsed += Time.deltaTime;
				float t = elapsed / duration;
				
				// 크기 확장
				shockwave.localScale = Vector3.Lerp(startScale, endScale, t);
				
				// 투명도 감소
				var mr = shockwave.GetComponent<MeshRenderer>();
				if (mr != null && mr.sharedMaterial != null)
				{
					var color = mr.sharedMaterial.color;
					color.a = Mathf.Lerp(0.7f, 0f, t);
					mr.sharedMaterial.color = color;
				}
				
				yield return null;
			}
			
			Destroy(shockwaveGo);
		}
	}
}




