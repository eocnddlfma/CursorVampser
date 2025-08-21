using UnityEngine;

namespace Project.Items
{
    [CreateAssetMenu(menuName = "Items/Catalog", fileName = "ItemsCatalog")]
    public sealed class ItemsCatalog : ScriptableObject
    {
        public ActiveItemDefinition[] activeItems;
        public PassiveItemDefinition[] passiveItems;
        public CompositeItemDefinition[] compositeItems;
        public ItemRecipe[] recipes;
    }
}



