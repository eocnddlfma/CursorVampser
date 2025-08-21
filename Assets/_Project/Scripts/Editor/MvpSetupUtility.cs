using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Project.EditorTools
{
    public static class MvpSetupUtility
    {
        private const string Root = "Assets/_Project";

        [MenuItem("Tools/MVP/1. Create Folder Structure")] 
        public static void CreateFolderStructure()
        {
            CreateFolder(Root);
            CreateFolder($"{Root}/Art");
            CreateFolder($"{Root}/Art/Materials");
            CreateFolder($"{Root}/FX");
            CreateFolder($"{Root}/FX/Particles");
            CreateFolder($"{Root}/Audio");
            CreateFolder($"{Root}/Audio/SFX");
            CreateFolder($"{Root}/Prefabs");
            CreateFolder($"{Root}/ScriptableObjects");
            // Legacy folders retained only if needed; not required for new Item system
            CreateFolder($"{Root}/Fonts");
            CreateFolder($"{Root}/Scenes");
            AssetDatabase.Refresh();
            Debug.Log("Folder structure created.");
        }

        [MenuItem("Tools/MVP/2. Create Basic Materials")]
        public static void CreateBasicMaterials()
        {
            CreateFolderStructure();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogWarning("URP Lit shader not found. Ensure URP is installed and set.");
                shader = Shader.Find("Standard");
            }

            CreateLitMat("Player_Mat", new Color(0.18f, 0.85f, 1f), shader);
            CreateLitMat("Enemy_Melee_Mat", new Color(1f, 0.37f, 0.37f), shader);
            CreateLitMat("Projectile_Player_Mat", new Color(0f, 1f, 0.78f), shader, emission: true);
            CreateLitMat("Projectile_Enemy_Mat", new Color(1f, 0.67f, 0f), shader, emission: true);
            CreateLitMat("XP_Emissive_Mat", new Color(0.55f, 1f, 0.55f), shader, emission: true);
            Debug.Log("Basic materials created.");
        }

        [MenuItem("Tools/MVP/3. Create Core Prefabs (Player/Enemy/Projectile/XP)")]
        public static void CreateCorePrefabs()
        {
            CreateFolderStructure();

            // Projectile prefab
            var projectileGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectileGo.name = "Projectile_Player";
            Object.DestroyImmediate(projectileGo.GetComponent<SphereCollider>()); // Projectile script adds trigger
            projectileGo.AddComponent<Project.Combat.Projectile>();
            ApplyMat(projectileGo, "Projectile_Player_Mat");
            SavePrefab(projectileGo, $"{Root}/Prefabs/Projectile_Player.prefab");

            // XP orb prefab
            var xpGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            xpGo.name = "XP_Orb";
            xpGo.transform.localScale = Vector3.one * 0.4f;
            xpGo.AddComponent<Project.Progression.XpOrb>();
            ApplyMat(xpGo, "XP_Emissive_Mat");
            SavePrefab(xpGo, $"{Root}/Prefabs/XP_Orb.prefab");

            // Player prefab
            var playerGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            playerGo.name = "Player";
            playerGo.tag = "Player";
            ApplyMat(playerGo, "Player_Mat");
            var cc = playerGo.AddComponent<CharacterController>();
            cc.radius = 0.35f; cc.height = 1.8f;
            playerGo.AddComponent<Project.Combat.HealthComponent>();
            playerGo.AddComponent<Project.Player.PlayerController>();
            playerGo.AddComponent<Project.Combat.ParryController>();
            playerGo.AddComponent<Project.Combat.ParryResolverSystem>();
            playerGo.AddComponent<Project.Player.SimpleInputBridge>();
            // 아이템 시스템 기본 컴포넌트 배선
            playerGo.AddComponent<Project.Items.ItemInventory>();
            playerGo.AddComponent<Project.Items.ActiveItemsRunner>();
            playerGo.AddComponent<Project.Items.StartingItemsGiver>();
            SavePrefab(playerGo, $"{Root}/Prefabs/Player.prefab");

            // Enemy prefab (Melee)
            var enemyGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            enemyGo.name = "Enemy_Melee";
            enemyGo.tag = "Enemy";
            ApplyMat(enemyGo, "Enemy_Melee_Mat");
            var agent = enemyGo.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.speed = 3.2f;
            enemyGo.AddComponent<Project.Combat.HealthComponent>();
            var melee = enemyGo.AddComponent<Project.Enemies.MeleeChaser>();
            var telegraph = new GameObject("AttackTelegraph").AddComponent<Project.Combat.AttackTelegraph>();
            telegraph.transform.SetParent(enemyGo.transform, false);
            melee.GetType().GetField("telegraph", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)?.SetValue(melee, telegraph);
            enemyGo.AddComponent<Project.Enemies.EnemyDeathXpDrop>();
            SavePrefab(enemyGo, $"{Root}/Prefabs/Enemy_Melee.prefab");

            // Enemy prefab (Fast Runner)
            var fastGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            fastGo.name = "Enemy_FastRunner";
            fastGo.tag = "Enemy";
            ApplyMat(fastGo, "Enemy_Melee_Mat");
            var fagent = fastGo.AddComponent<UnityEngine.AI.NavMeshAgent>();
            fagent.speed = 6.0f;
            fastGo.AddComponent<Project.Combat.HealthComponent>();
            fastGo.AddComponent<Project.Enemies.FastRunner>();
            fastGo.AddComponent<Project.Enemies.EnemyDeathXpDrop>();
            SavePrefab(fastGo, $"{Root}/Prefabs/Enemy_FastRunner.prefab");

            // Enemy prefab (Ranged Shooter)
            var rangeGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rangeGo.name = "Enemy_Ranged";
            rangeGo.tag = "Enemy";
            ApplyMat(rangeGo, "Enemy_Melee_Mat");
            var ragent = rangeGo.AddComponent<UnityEngine.AI.NavMeshAgent>();
            ragent.speed = 2.8f;
            rangeGo.AddComponent<Project.Combat.HealthComponent>();
            rangeGo.AddComponent<Project.Enemies.RangedShooter>();
            rangeGo.AddComponent<Project.Enemies.EnemyDeathXpDrop>();
            SavePrefab(rangeGo, $"{Root}/Prefabs/Enemy_Ranged.prefab");

            Object.DestroyImmediate(projectileGo);
            Object.DestroyImmediate(xpGo);
            Object.DestroyImmediate(playerGo);
            Object.DestroyImmediate(enemyGo);
            Object.DestroyImmediate(fastGo);
            Object.DestroyImmediate(rangeGo);
            Debug.Log("Core prefabs created.");
        }

        

        [MenuItem("Tools/MVP/5. Build Simple HUD in Scene")]
        public static void BuildHud()
        {
            var canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            }

            var hudRoot = new GameObject("HUD_Root");
            hudRoot.transform.SetParent(canvas.transform, false);
            var sliderGO = CreateSlider(hudRoot.transform, new Vector2(300, 20), new Vector2(40, 40));

            var hud = canvas.gameObject.AddComponent<Project.UI.HUD>();
            hud.GetType().GetField("hpBar", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)?.SetValue(hud, sliderGO.GetComponent<UnityEngine.UI.Slider>());

            Debug.Log("HUD created on Canvas.");
        }

        [MenuItem("Tools/MVP/6. Create Simple Scene (Boot + Game_Arena)")]
        public static void CreateSimpleScenes()
        {
            CreateFolderStructure();

            // Boot scene
            var boot = new SceneSetup { isLoaded = true, isActive = true };
            var bootScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var bootGo = new GameObject("Bootstrapper");
            bootGo.AddComponent<Project.Core.Bootstrapper>();
            EditorSceneManager.SaveScene(bootScene, $"{Root}/Scenes/Boot.unity");

            // Game_Arena scene
            var gameScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(2, 1, 2);
            var cam = Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                cam.transform.position = new Vector3(0, 10, -10);
                cam.transform.rotation = Quaternion.Euler(45, 0, 0);
                cam.gameObject.AddComponent<Project.FX.TimeSlowTrigger>();
                cam.gameObject.AddComponent<Project.FX.CameraShake>();
                cam.gameObject.AddComponent<Project.CameraSys.SimpleCameraFollow>();
            }
            var systems = new GameObject("GameSystems");
            systems.AddComponent<Project.Core.TickBus>();
            systems.AddComponent<Project.Core.GameManager>();
            systems.AddComponent<Project.Core.Spawner>();
            systems.AddComponent<Project.Core.WaveManager>();
            systems.AddComponent<Project.FX.ParryFeedbackBinder>();
            BuildHud();
            EditorSceneManager.SaveScene(gameScene, $"{Root}/Scenes/Game_Arena.unity");

            Debug.Log("Simple scenes created: Boot & Game_Arena.");
        }

        [MenuItem("Tools/MVP/Generate Everything (1~6)")]
        public static void GenerateEverything()
        {
            CreateFolderStructure();
            CreateBasicMaterials();
            CreateCorePrefabs();
            CreateSimpleScenes();
            CreateKoreanFontGuidance();
            Debug.Log("MVP setup completed.");
        }

        [MenuItem("Tools/MVP/7. Korean Font Guidance (NotoSansKR)")]
        public static void CreateKoreanFontGuidance()
        {
            CreateFolderStructure();
            var path = $"{Root}/Fonts/README_KoreanFont.txt";
            var content =
                "한글 폰트 적용 가이드\n\n" +
                "권장: Noto Sans KR (Google Fonts)\n" +
                "1) https://fonts.google.com/specimen/Noto+Sans+KR 에서 Regular/Bold 다운로드\n" +
                "2) 받은 .ttf 파일을 Assets/_Project/Fonts/ 폴더에 드래그\n" +
                "3) (TMP 사용 시) Window → TextMeshPro → Import TMP Essential Resources 실행\n" +
                "4) 폰트를 선택한 뒤, Create → TextMeshPro → Font Asset 으로 TMP 폰트 에셋 생성\n" +
                "5) Canvas의 TextMeshProUGUI 컴포넌트의 Font Asset에 방금 생성한 폰트 에셋 할당\n" +
                "6) 업그레이드 UI 등 텍스트가 한글로 깨지지 않는지 확인\n";
            System.IO.File.WriteAllText(path, content);
            AssetDatabase.Refresh();
            Debug.Log("Korean font guidance file created at " + path);
        }

        private static void CreateFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = Path.GetDirectoryName(path).Replace("\\", "/");
                var name = Path.GetFileName(path);
                if (string.IsNullOrEmpty(parent) || parent == path) return;
                if (!AssetDatabase.IsValidFolder(parent)) CreateFolder(parent);
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static void CreateLitMat(string name, Color color, Shader shader, bool emission = false)
        {
            var path = $"{Root}/Art/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            if (emission)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * 1.5f);
            }
            EditorUtility.SetDirty(mat);
        }

        private static void ApplyMat(GameObject go, string matName)
        {
            var mr = go.GetComponentInChildren<MeshRenderer>();
            if (mr == null) return;
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Art/Materials/{matName}.mat");
            if (mat != null) mr.sharedMaterial = mat;
        }

        private static void SavePrefab(GameObject go, string path)
        {
            CreateFolder(Path.GetDirectoryName(path).Replace("\\", "/"));
            PrefabUtility.SaveAsPrefabAsset(go, path);
        }

        

        private static GameObject CreateSlider(Transform parent, Vector2 size, Vector2 anchoredPos)
        {
            var go = new GameObject("HPBar");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 0); rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = anchoredPos;
            var bg = new GameObject("Background").AddComponent<UnityEngine.UI.Image>();
            bg.transform.SetParent(go.transform, false);
            var bgRt = bg.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
            bg.color = new Color(0f, 0f, 0f, 0.5f);
            var fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(go.transform, false);
            var fillAreaRt = fillArea.AddComponent<RectTransform>();
            fillAreaRt.anchorMin = new Vector2(0, 0); fillAreaRt.anchorMax = new Vector2(1, 1); fillAreaRt.offsetMin = new Vector2(2, 2); fillAreaRt.offsetMax = new Vector2(-2, -2);
            var fill = new GameObject("Fill").AddComponent<UnityEngine.UI.Image>();
            fill.transform.SetParent(fillArea.transform, false);
            var fillRt = fill.GetComponent<RectTransform>();
            fillRt.anchorMin = new Vector2(0, 0); fillRt.anchorMax = new Vector2(1, 1); fillRt.offsetMin = Vector2.zero; fillRt.offsetMax = Vector2.zero;
            fill.color = new Color(0.2f, 0.8f, 0.2f, 1f);
            var slider = go.AddComponent<UnityEngine.UI.Slider>();
            slider.fillRect = fillRt;
            slider.targetGraphic = fill;
            slider.minValue = 0; slider.maxValue = 100; slider.value = 100; slider.interactable = false;
            return go;
        }
    }
}


