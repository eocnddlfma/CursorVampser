using UnityEngine;
using TMPro;
using System.Collections.Generic;

namespace Project.UI
{
	[DefaultExecutionOrder(-1000)]
	public sealed class TmpFallbackBootstrap : MonoBehaviour
	{
		[SerializeField] private TMP_FontAsset koreanFallback;
		private static bool s_initialized;

		private void Awake()
		{
			if (s_initialized) return;
			s_initialized = true;

			if (TMP_Settings.instance == null)
			{
				Debug.LogWarning("TMP Settings asset not found. Create one via Project Settings > TextMesh Pro.");
				return;
			}

			if (koreanFallback == null)
			{
				Debug.LogWarning("Assign a TMP_FontAsset (Korean fallback) to TmpFallbackBootstrap.koreanFallback.");
				return;
			}

			var list = TMP_Settings.fallbackFontAssets;
			if (list == null)
			{
				list = new List<TMP_FontAsset>();
				TMP_Settings.fallbackFontAssets = list;
			}
			if (!list.Contains(koreanFallback))
			{
				list.Add(koreanFallback);
				// 런타임에서도 적용되도록 머티리얼/텍스트 재빌드를 유도: 임의로 텍스트 시스템 리빌드 유도
				TMPro.TMP_UpdateManager.RegisterTextElementForLayoutRebuild(null); // no-op safe call to trigger static init
			}
		}
	}
}


