using UnityEngine;
using UnityEditor;

namespace Project.Editor
{
    public class PickaxePrefabCreator
    {
        [MenuItem("Tools/Create Pickaxe Prefab")]
        public static void CreatePickaxePrefab()
        {
            // 메인 곡괭이 오브젝트 생성
            GameObject pickaxe = new GameObject("Pickaxe");
            
            // 콜라이더와 리지드바디 추가
            var collider = pickaxe.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.radius = 0.5f;
            
            var rb = pickaxe.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            
            // 손잡이 (긴 원통)
            var handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(handle.GetComponent<Collider>());
            handle.transform.SetParent(pickaxe.transform, false);
            handle.transform.localScale = new Vector3(0.08f, 0.8f, 0.08f);
            handle.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            
            // 손잡이 재질 (URP 호환)
            var handleMr = handle.GetComponent<MeshRenderer>();
            var handleMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            handleMat.color = new Color(0.4f, 0.25f, 0.1f, 1f); // 진한 나무색
            handleMat.SetFloat("_Glossiness", 0.3f);
            handleMat.SetFloat("_Metallic", 0f);
            handleMr.sharedMaterial = handleMat;
            
            // 곡괭이 머리 (큰 구체)
            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(head.GetComponent<Collider>());
            head.transform.SetParent(pickaxe.transform, false);
            head.transform.localScale = new Vector3(0.3f, 0.3f, 0.3f);
            head.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            
            // 머리 재질 (URP 호환)
            var headMr = head.GetComponent<MeshRenderer>();
            var headMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            headMat.color = new Color(0.6f, 0.6f, 0.6f, 1f); // 금속 회색
            headMat.SetFloat("_Glossiness", 0.8f);
            headMat.SetFloat("_Metallic", 0.9f);
            headMr.sharedMaterial = headMat;
            
            // 날카로운 부분 (작은 구체들)
            for (int i = 0; i < 3; i++)
            {
                var spike = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(spike.GetComponent<Collider>());
                spike.transform.SetParent(pickaxe.transform, false);
                spike.transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
                spike.transform.localPosition = new Vector3(
                    Mathf.Sin(i * 120f * Mathf.Deg2Rad) * 0.15f,
                    0.9f,
                    Mathf.Cos(i * 120f * Mathf.Deg2Rad) * 0.15f
                );
                
                var spikeMr = spike.GetComponent<MeshRenderer>();
                var spikeMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                spikeMat.color = new Color(0.8f, 0.8f, 0.8f, 1f); // 밝은 금속색
                spikeMat.SetFloat("_Glossiness", 0.9f);
                spikeMat.SetFloat("_Metallic", 1f);
                spikeMr.sharedMaterial = spikeMat;
            }
            
            // 궤적 효과 추가
            var trail = pickaxe.AddComponent<TrailRenderer>();
            trail.time = 0.4f;
            trail.startWidth = 0.1f;
            trail.endWidth = 0f;
            
            // URP 호환 궤적 재질
            var trailMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            trailMat.SetFloat("_Metallic", 0.5f);
            trailMat.SetFloat("_Glossiness", 0.7f);
            trail.material = trailMat;
            
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { 
                    new GradientColorKey(new Color(0.8f, 0.8f, 0.8f, 1f), 0f),
                    new GradientColorKey(new Color(0.6f, 0.6f, 0.6f, 0.8f), 0.3f),
                    new GradientColorKey(new Color(0.4f, 0.4f, 0.4f, 0.4f), 0.7f),
                    new GradientColorKey(new Color(0.2f, 0.2f, 0.2f, 0f), 1f) 
                },
                new[] { 
                    new GradientAlphaKey(1f, 0f), 
                    new GradientAlphaKey(0.9f, 0.3f),
                    new GradientAlphaKey(0.6f, 0.7f),
                    new GradientAlphaKey(0f, 1f) 
                }
            );
            trail.colorGradient = gradient;
            
            // 프리팹으로 저장
            string prefabPath = "Assets/_Project/Prefabs/Pickaxe.prefab";
            
            // 디렉토리가 없으면 생성
            string directory = System.IO.Path.GetDirectoryName(prefabPath);
            if (!System.IO.Directory.Exists(directory))
            {
                System.IO.Directory.CreateDirectory(directory);
            }
            
            // 프리팹 생성
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(pickaxe, prefabPath);
            
            // 씬에서 임시 오브젝트 제거
            Object.DestroyImmediate(pickaxe);
            
            // 생성된 프리팹 선택
            Selection.activeObject = prefab;
            
            Debug.Log($"Pickaxe prefab created at: {prefabPath}");
        }
    }
}
