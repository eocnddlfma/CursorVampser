using UnityEngine;
using UnityEditor;
using System.Linq;
using System.Collections.Generic;
using Project.Items;

namespace Project.EditorTools
{
    public static class CatalogSetupUtility
    {
        [MenuItem("Tools/Items/Setup Items Catalog")]
        public static void SetupItemsCatalog()
        {
            // 카탈로그 찾기 또는 생성
            ItemsCatalog catalog = FindOrCreateCatalog();
            
            // 모든 아이템 SO 찾기
            var activeItems = FindAllActiveItems();
            var passiveItems = FindAllPassiveItems();
            var compositeItems = FindAllCompositeItems();
            var recipes = FindAllRecipes();
            
            // 카탈로그에 할당
            catalog.activeItems = activeItems;
            catalog.passiveItems = passiveItems;
            catalog.compositeItems = compositeItems;
            catalog.recipes = recipes;
            
            // 변경사항 저장
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            
            Debug.Log($"Items Catalog Updated:\n" +
                     $"Active Items: {activeItems.Length}\n" +
                     $"Passive Items: {passiveItems.Length}\n" +
                     $"Composite Items: {compositeItems.Length}\n" +
                     $"Recipes: {recipes.Length}");
        }
        
        [MenuItem("Tools/Items/Find All Items")]
        public static void FindAllItems()
        {
            var activeItems = FindAllActiveItems();
            var passiveItems = FindAllPassiveItems();
            var compositeItems = FindAllCompositeItems();
            var recipes = FindAllRecipes();
            
            Debug.Log($"Found Items:\n" +
                     $"Active Items ({activeItems.Length}):\n{string.Join(", ", activeItems.Select(x => x.name))}\n" +
                     $"Passive Items ({passiveItems.Length}):\n{string.Join(", ", passiveItems.Select(x => x.name))}\n" +
                     $"Composite Items ({compositeItems.Length}):\n{string.Join(", ", compositeItems.Select(x => x.name))}\n" +
                     $"Recipes ({recipes.Length}):\n{string.Join(", ", recipes.Select(x => x.name))}");
        }
        
        private static ItemsCatalog FindOrCreateCatalog()
        {
            // 기존 카탈로그 찾기
            string[] guids = AssetDatabase.FindAssets("t:ItemsCatalog");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<ItemsCatalog>(path);
            }
            
            // 새 카탈로그 생성
            ItemsCatalog catalog = ScriptableObject.CreateInstance<ItemsCatalog>();
            
            // 폴더 생성
            string folderPath = "Assets/_Project/ScriptableObjects";
            if (!AssetDatabase.IsValidFolder(folderPath))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "ScriptableObjects");
            }
            
            // 카탈로그 저장
            string catalogPath = $"{folderPath}/ItemsCatalog.asset";
            AssetDatabase.CreateAsset(catalog, catalogPath);
            AssetDatabase.SaveAssets();
            
            Debug.Log($"Created new ItemsCatalog at: {catalogPath}");
            return catalog;
        }
        
        private static ActiveItemDefinition[] FindAllActiveItems()
        {
            string[] guids = AssetDatabase.FindAssets("t:ActiveItemDefinition");
            return guids.Select(guid => AssetDatabase.LoadAssetAtPath<ActiveItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                       .Where(item => item != null && item.Kind == ItemKind.Active)
                       .ToArray();
        }
        
        private static PassiveItemDefinition[] FindAllPassiveItems()
        {
            string[] guids = AssetDatabase.FindAssets("t:PassiveItemDefinition");
            return guids.Select(guid => AssetDatabase.LoadAssetAtPath<PassiveItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                       .Where(item => item != null && item.Kind == ItemKind.Passive)
                       .ToArray();
        }
        
        private static CompositeItemDefinition[] FindAllCompositeItems()
        {
            string[] guids = AssetDatabase.FindAssets("t:CompositeItemDefinition");
            return guids.Select(guid => AssetDatabase.LoadAssetAtPath<CompositeItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                       .Where(item => item != null && item.Kind == ItemKind.Composite)
                       .ToArray();
        }
        
        private static ItemRecipe[] FindAllRecipes()
        {
            Debug.Log("=== Recipe Search Debug ===");
            
            // 방법 1: 타입 기반 검색
            string[] guids = AssetDatabase.FindAssets("t:Project.Items.ItemRecipe");
            Debug.Log($"Type-based search found {guids.Length} items");
            
            if (guids.Length == 0)
            {
                // 방법 2: 폴더 기반 검색
                guids = AssetDatabase.FindAssets("Recipe_", new string[] { "Assets/_Project/ScriptableObjects/Items/Recipes" });
                Debug.Log($"Folder-based search found {guids.Length} items");
            }
            
            var recipes = new List<ItemRecipe>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Debug.Log($"Checking path: {path}");
                
                // 먼저 ScriptableObject로 로드해서 타입 확인
                ScriptableObject so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                if (so != null)
                {
                    Debug.Log($"Loaded SO: {so.name} of type {so.GetType().FullName}");
                    
                    // ItemRecipe로 캐스팅 시도
                    ItemRecipe recipe = so as ItemRecipe;
                    if (recipe != null)
                    {
                        recipes.Add(recipe);
                        Debug.Log($"✓ Successfully loaded recipe: {recipe.name}");
                    }
                    else
                    {
                        Debug.LogWarning($"✗ Failed to cast {so.name} to ItemRecipe (actual type: {so.GetType().FullName})");
                    }
                }
                else
                {
                    Debug.LogWarning($"✗ Failed to load SO from path: {path}");
                }
            }
            
            Debug.Log($"Final recipe count: {recipes.Count}");
            Debug.Log("=== Recipe Search Complete ===");
            return recipes.ToArray();
        }
        
        [MenuItem("Tools/Items/Validate Catalog")]
        public static void ValidateCatalog()
        {
            ItemsCatalog catalog = FindOrCreateCatalog();
            
            if (catalog == null)
            {
                Debug.LogError("ItemsCatalog not found!");
                return;
            }
            
            Debug.Log("=== Items Catalog Validation ===");
            
            // 액티브 아이템 검증
            if (catalog.activeItems != null)
            {
                Debug.Log($"Active Items ({catalog.activeItems.Length}):");
                foreach (var item in catalog.activeItems)
                {
                    if (item != null)
                    {
                        Debug.Log($"  ✓ {item.name} (ID: {item.itemId})");
                    }
                    else
                    {
                        Debug.LogWarning("  ✗ Null active item found!");
                    }
                }
            }
            
            // 패시브 아이템 검증
            if (catalog.passiveItems != null)
            {
                Debug.Log($"Passive Items ({catalog.passiveItems.Length}):");
                foreach (var item in catalog.passiveItems)
                {
                    if (item != null)
                    {
                        Debug.Log($"  ✓ {item.name} (ID: {item.itemId})");
                    }
                    else
                    {
                        Debug.LogWarning("  ✗ Null passive item found!");
                    }
                }
            }
            
            // 합성 아이템 검증
            if (catalog.compositeItems != null)
            {
                Debug.Log($"Composite Items ({catalog.compositeItems.Length}):");
                foreach (var item in catalog.compositeItems)
                {
                    if (item != null)
                    {
                        Debug.Log($"  ✓ {item.name} (ID: {item.itemId}) - {item.originActiveId} + {item.originPassiveId}");
                    }
                    else
                    {
                        Debug.LogWarning("  ✗ Null composite item found!");
                    }
                }
            }
            
            // 레시피 검증
            if (catalog.recipes != null)
            {
                Debug.Log($"Recipes ({catalog.recipes.Length}):");
                foreach (var recipe in catalog.recipes)
                {
                    if (recipe != null)
                    {
                        Debug.Log($"  ✓ {recipe.name}: {recipe.requiresActiveId} + {recipe.requiresPassiveId} → {recipe.resultCompositeId}");
                    }
                    else
                    {
                        Debug.LogWarning("  ✗ Null recipe found!");
                    }
                }
            }
            
            Debug.Log("=== Validation Complete ===");
        }
        
        [MenuItem("Tools/Items/Clear Catalog")]
        public static void ClearCatalog()
        {
            ItemsCatalog catalog = FindOrCreateCatalog();
            
            catalog.activeItems = new ActiveItemDefinition[0];
            catalog.passiveItems = new PassiveItemDefinition[0];
            catalog.compositeItems = new CompositeItemDefinition[0];
            catalog.recipes = new ItemRecipe[0];
            
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            
            Debug.Log("Items Catalog cleared!");
        }
    }
}
