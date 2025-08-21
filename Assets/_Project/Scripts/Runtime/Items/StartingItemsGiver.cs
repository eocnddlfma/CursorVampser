using UnityEngine;

namespace Project.Items
{
	// 플레이어 시작 아이템 지급기
	[DisallowMultipleComponent]
	public sealed class StartingItemsGiver : MonoBehaviour
	{
		[SerializeField] private string[] startingActiveItemIds = new[] { "SentinelOrb" };
		[SerializeField] private ItemsCatalog catalog;
		[SerializeField] private ItemInventory inventory;
		[SerializeField] private bool giveOnce = true;

		private bool _given;

		private void Awake()
		{
			if (inventory == null) inventory = GetComponent<ItemInventory>();
			if (catalog == null)
			{
				var picker = UnityEngine.Object.FindFirstObjectByType<Project.UI.ItemPickerUI>();
				if (picker != null)
				{
					var f = typeof(Project.UI.ItemPickerUI).GetField("catalog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
					if (f != null) catalog = f.GetValue(picker) as ItemsCatalog;
				}
			}
		}

		private void Start()
		{
			if (_given && giveOnce) return;
			if (inventory == null || catalog == null || startingActiveItemIds == null) return;
			for (int i = 0; i < startingActiveItemIds.Length; i++)
			{
				var id = startingActiveItemIds[i]; if (string.IsNullOrEmpty(id)) continue;
				var act = FindActiveById(id);
				if (act != null) inventory.TryAdd(act, out _);
			}
			_given = true;
		}

		private ActiveItemDefinition FindActiveById(string itemId)
		{
			if (catalog == null || catalog.activeItems == null) return null;
			for (int i = 0; i < catalog.activeItems.Length; i++)
			{
				var a = catalog.activeItems[i];
				if (a != null && a.itemId == itemId) return a;
			}
			return null;
		}
	}
}


