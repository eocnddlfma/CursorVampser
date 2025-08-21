using System.Collections.Generic;
using UnityEngine;

namespace Project.Core
{
	public sealed class PoolManager : MonoBehaviour
	{
		private static PoolManager _instance;
		public static PoolManager Instance
		{
			get
			{
				if (_instance == null)
				{
					_instance = FindFirstObjectByType<PoolManager>();
					if (_instance == null)
					{
						var go = new GameObject("PoolManager");
						_instance = go.AddComponent<PoolManager>();
						DontDestroyOnLoad(go);
					}
				}
				return _instance;
			}
		}

		[System.Serializable]
		public class PoolItem
		{
			public string tag;
			public GameObject prefab;
			public int size;
			public bool expandable = true;
		}

		[Header("Pool Settings")]
		public List<PoolItem> poolItems = new List<PoolItem>();
		
		private Dictionary<string, Queue<GameObject>> _pools = new Dictionary<string, Queue<GameObject>>();
		private Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
		private Dictionary<string, bool> _expandable = new Dictionary<string, bool>();
		private Transform _poolParent;
		
		// Resources 캐싱을 위한 필드
		private static GameObject[] _cachedResources;
		private static bool _resourcesCached = false;

		private void Awake()
		{
			if (_instance == null)
			{
				_instance = this;
				DontDestroyOnLoad(gameObject);
				InitializePools();
			}
			else if (_instance != this)
			{
				Destroy(gameObject);
			}
		}
		
		private void OnDestroy()
		{
			if (_instance == this)
			{
				ClearAllPools();
				ClearResourcesCache();
				_instance = null;
			}
		}

		private void InitializePools()
		{
			_poolParent = new GameObject("PooledObjects").transform;
			_poolParent.SetParent(transform);

			// 기본 풀들 자동 생성
			CreateDefaultPools();

			foreach (var item in poolItems)
			{
				if (item.prefab != null)
				{
					_prefabs[item.tag] = item.prefab;
					_expandable[item.tag] = item.expandable;
					
					Queue<GameObject> pool = new Queue<GameObject>();
					
					for (int i = 0; i < item.size; i++)
					{
						GameObject obj = CreateNewObject(item.tag);
						pool.Enqueue(obj);
					}
					
					_pools[item.tag] = pool;
				}
			}
		}
		
		private void CreateDefaultPools()
		{
			// XP 오브 풀은 필요할 때만 생성 (시작 시 자동 생성 제거)
			
			// 필수 VFX 풀만 생성 (성능 최적화)
			CreatePoolForComponent<Project.FX.HitSparkVFX>("HitSparkVFX", 20);
		}
		
		private void CreateXpOrbPool()
		{
			// XP 오브 풀은 필요할 때만 생성 (시작 시 Scene 검색 제거)
			// 기존 XP 오브가 없으면 풀을 생성하지 않음 (필요할 때 생성)
		}
		
		private void CreateXpOrbPoolOnDemand()
		{
			// 필요할 때 XP 오브 풀 생성
			var prefab = CreatePrefabWithComponent<Project.Progression.XpOrb>();
			
			if (prefab != null)
			{
				_prefabs["XpOrb"] = prefab;
				_expandable["XpOrb"] = true;
				
				Queue<GameObject> pool = new Queue<GameObject>();
				
				for (int i = 0; i < 20; i++)
				{
					GameObject obj = CreateNewObject("XpOrb");
					if (obj != null)
					{
						pool.Enqueue(obj);
					}
				}
				
				_pools["XpOrb"] = pool;
			}
		}
		
		private void CreatePoolForComponent<T>(string tag, int size) where T : Component
		{
			// 컴포넌트가 있는 프리팹을 찾거나 새로 생성
			GameObject prefab = FindPrefabWithComponent<T>();
			if (prefab == null)
			{
				prefab = CreatePrefabWithComponent<T>();
			}
			
			if (prefab != null)
			{
				_prefabs[tag] = prefab;
				_expandable[tag] = true;
				
				Queue<GameObject> pool = new Queue<GameObject>();
				
				for (int i = 0; i < size; i++)
				{
					GameObject obj = CreateNewObject(tag);
					if (obj != null)
					{
						pool.Enqueue(obj);
					}
				}
				
				_pools[tag] = pool;
			}
			else
			{
				Debug.LogError($"Failed to create pool for {tag} - prefab creation failed");
			}
		}
		
		private GameObject FindPrefabWithComponent<T>() where T : Component
		{
			// 특정 프리팹 경로에서 먼저 찾기
			if (typeof(T) == typeof(Project.Progression.XpOrb))
			{
				var xpOrbPrefab = Resources.Load<GameObject>("_Project/Prefabs/XP_Orb");
				if (xpOrbPrefab != null && xpOrbPrefab.GetComponent<T>() != null)
				{
					return xpOrbPrefab;
				}
			}
			
			// Resources 캐싱된 프리팹에서 찾기
			if (!_resourcesCached)
			{
				_cachedResources = Resources.LoadAll<GameObject>("");
				_resourcesCached = true;
			}
			
			foreach (var prefab in _cachedResources)
			{
				if (prefab != null && prefab.GetComponent<T>() != null)
				{
					return prefab;
				}
			}
			return null;
		}
		
		private GameObject CreatePrefabWithComponent<T>() where T : Component
		{
			// 컴포넌트에 따라 적절한 프리팹 생성
			var go = new GameObject(typeof(T).Name);
			
			if (typeof(T) == typeof(Project.Progression.XpOrb))
			{
				// XP 오브 생성
				go.AddComponent<SphereCollider>().isTrigger = true;
				go.AddComponent<Rigidbody>().useGravity = false;
				go.AddComponent<T>();
				
				// 시각적 표현
				var visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
				visual.transform.SetParent(go.transform, false);
				visual.transform.localScale = Vector3.one * 0.3f;
				Destroy(visual.GetComponent<Collider>());
				
				var mr = visual.GetComponent<MeshRenderer>();
				var mat = new Material(Shader.Find("Standard"));
				mat.color = new Color(0.2f, 0.8f, 1f, 1f); // 파란색
				mr.sharedMaterial = mat;
			}
			else if (typeof(T) == typeof(Project.FX.HitSparkVFX))
			{
				// 히트 스파크 VFX 생성
				go.AddComponent<T>();
				
				// 더 나은 시각적 표현 - 여러 개의 작은 구체로 구성
				for (int i = 0; i < 5; i++)
				{
					var spark = GameObject.CreatePrimitive(PrimitiveType.Sphere);
					spark.transform.SetParent(go.transform, false);
					spark.transform.localScale = Vector3.one * Random.Range(0.05f, 0.15f);
					spark.transform.localPosition = Random.insideUnitSphere * 0.3f;
					Destroy(spark.GetComponent<Collider>());
					
					var mr = spark.GetComponent<MeshRenderer>();
					var mat = new Material(Shader.Find("Standard"));
					mat.color = new Color(1f, Random.Range(0.6f, 1f), Random.Range(0.2f, 0.8f), 1f);
					mat.EnableKeyword("_EMISSION");
					mat.SetColor("_EmissionColor", mat.color * 2f);
					mr.sharedMaterial = mat;
				}
			}



			
			return go;
		}

		private GameObject CreateNewObject(string tag)
		{
			if (!_prefabs.ContainsKey(tag))
			{
				Debug.LogWarning($"Pool prefab not found for tag: {tag}");
				return null;
			}

			GameObject prefab = _prefabs[tag];
			if (prefab == null)
			{
				Debug.LogWarning($"Pool prefab is null for tag: {tag}");
				return null;
			}

			GameObject obj = Instantiate(prefab);
			if (obj == null)
			{
				Debug.LogError($"Failed to instantiate prefab for tag: {tag}");
				return null;
			}
			
			obj.transform.SetParent(_poolParent);
			obj.SetActive(false);
			
			// IPoolable 인터페이스가 있다면 초기화
			var poolable = obj.GetComponent<IPoolable>();
			if (poolable != null)
			{
				poolable.OnPooled();
			}
			
			return obj;
		}

		public GameObject Spawn(string tag, Vector3 position, Quaternion rotation = default)
		{
			if (string.IsNullOrEmpty(tag))
			{
				Debug.LogWarning("Pool tag is null or empty!");
				return null;
			}
			
			if (!_pools.ContainsKey(tag))
			{
				Debug.LogWarning($"Pool with tag {tag} doesn't exist!");
				return null;
			}

			Queue<GameObject> pool = _pools[tag];
			GameObject obj = null;

			if (pool.Count == 0)
			{
				if (_expandable.ContainsKey(tag) && _expandable[tag])
				{
					obj = CreateNewObject(tag);
				}
				else
				{
					Debug.LogWarning($"Pool {tag} is empty and not expandable!");
					return null;
				}
			}
			else
			{
				obj = pool.Dequeue();
			}

			if (obj != null)
			{
				obj.transform.position = position;
				obj.transform.rotation = rotation;
				obj.SetActive(true);
				
				// IPoolable 인터페이스가 있다면 활성화
				var poolable = obj.GetComponent<IPoolable>();
				if (poolable != null)
				{
					poolable.OnSpawned();
				}
			}
			else
			{
				Debug.LogWarning($"Failed to spawn object for tag: {tag}");
			}

			return obj;
		}

		public void Despawn(GameObject obj, string tag)
		{
			if (obj == null) return;

			obj.SetActive(false);
			obj.transform.SetParent(_poolParent);
			
			// IPoolable 인터페이스가 있다면 비활성화
			var poolable = obj.GetComponent<IPoolable>();
			if (poolable != null)
			{
				poolable.OnDespawned();
			}

			if (_pools.ContainsKey(tag))
			{
				_pools[tag].Enqueue(obj);
			}
		}

		public void Despawn(GameObject obj)
		{
			// 태그를 자동으로 찾아서 디스폰
			foreach (var kvp in _pools)
			{
				if (kvp.Value.Contains(obj))
				{
					Despawn(obj, kvp.Key);
					return;
				}
			}
			
			// 찾지 못했다면 그냥 파괴
			Destroy(obj);
		}

		// 성능 최적화: 배치 디스폰
		public void DespawnAll(string tag)
		{
			if (!_pools.ContainsKey(tag)) return;
			
			var pool = _pools[tag];
			foreach (var obj in pool)
			{
				if (obj != null && obj.activeInHierarchy)
				{
					obj.SetActive(false);
					obj.transform.SetParent(_poolParent);
				}
			}
		}

		// 메모리 정리
		public void ClearPool(string tag)
		{
			if (!_pools.ContainsKey(tag)) return;
			
			var pool = _pools[tag];
			while (pool.Count > 0)
			{
				var obj = pool.Dequeue();
				if (obj != null)
				{
					Destroy(obj);
				}
			}
		}

		// 전체 풀 정리
		public void ClearAllPools()
		{
			foreach (var kvp in _pools)
			{
				ClearPool(kvp.Key);
			}
		}
		
		// Resources 캐시 정리
		public static void ClearResourcesCache()
		{
			_cachedResources = null;
			_resourcesCached = false;
		}
		
		// 메모리 최적화
		public void OptimizeMemory()
		{
			// 사용하지 않는 풀 정리
			var keysToRemove = new List<string>();
			foreach (var kvp in _pools)
			{
				if (kvp.Value.Count > 0 && GetActiveCount(kvp.Key) == 0)
				{
					keysToRemove.Add(kvp.Key);
				}
			}
			
			foreach (var key in keysToRemove)
			{
				ClearPool(key);
			}
		}

		// 풀 상태 확인 (디버깅용)
		public int GetPoolSize(string tag)
		{
			return _pools.ContainsKey(tag) ? _pools[tag].Count : 0;
		}

		// 활성 오브젝트 수 확인
		public int GetActiveCount(string tag)
		{
			if (!_pools.ContainsKey(tag)) return 0;
			
			int count = 0;
			var pool = _pools[tag];
			foreach (var obj in pool)
			{
				if (obj != null && obj.activeInHierarchy)
				{
					count++;
				}
			}
			return count;
		}
	}

	// 풀링 가능한 오브젝트를 위한 인터페이스
	public interface IPoolable
	{
		void OnPooled();    // 풀에 들어갈 때
		void OnSpawned();   // 풀에서 나올 때
		void OnDespawned(); // 풀에 들어갈 때
	}
}
