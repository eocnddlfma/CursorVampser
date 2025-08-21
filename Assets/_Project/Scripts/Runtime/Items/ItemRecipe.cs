using UnityEngine;

namespace Project.Items
{
    [CreateAssetMenu(menuName = "Items/Recipe", fileName = "ItemRecipe")]
    public sealed class ItemRecipe : ScriptableObject
    {
        [Header("Recipe Requirements")]
        public string requiresActiveId;
        public string requiresPassiveId;
        public string resultCompositeId;
        
        [Header("Recipe Display")]
        public string recipeName;
        public string description;
        public Sprite icon;
        public int rarity = 1;
    }
}



