using UnityEngine;

namespace Project.Items
{
    public enum ItemRarity { Common, Rare, Epic, Legendary }
    public enum ItemKind { Active, Passive, Composite }

    public abstract class ItemDefinition : ScriptableObject
    {
        public string itemId;
        public string displayName;
        [TextArea]
        public string description;
        public Sprite icon;
        public int maxLevel = 5;
        public ItemRarity rarity = ItemRarity.Common;
        public abstract ItemKind Kind { get; }
    }
}



