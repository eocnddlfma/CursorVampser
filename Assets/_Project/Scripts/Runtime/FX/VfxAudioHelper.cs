using UnityEngine;

namespace Project.FX
{
    public static class VfxAudioHelper
    {
        public static void PlayVfx(Vector3 position, Project.Items.ActiveItemDefinition def)
        {
            if (def == null) return;
            if (def.icon != null) { /* 아이콘은 UI용, 런타임 VFX는 별도 */ }
            // ActiveItemDefinition에는 전용 VFX 프리셋이 없으므로 간단 대체
            // 필요 시 Composite/Active별 러너에서 직접 VFX 호출 권장
            var color = new Color(0.6f, 0.8f, 1f, 0.9f);
            var radius = Mathf.Max(1f, def.baseRange);
            var duration = 0.25f;
            RadialPulseVFX.Spawn(position, color, duration, radius);
        }

        public static void PlaySfx(Vector3 position, Project.Items.ActiveItemDefinition def)
        {
            // ActiveItemDefinition 기본 구조에는 SFX가 없음. 필요 시 확장.
            if (def == null) return;
            var go = new GameObject("_OneShotSFX");
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.spatialBlend = 0.2f;
            src.playOnAwake = false;
            src.clip = null;
            src.volume = 1f;
            src.pitch = 1f;
            // clip이 할당되지 않았으면 즉시 파기
            if (src.clip != null) { src.Play(); Object.Destroy(go, src.clip.length + 0.1f); }
            else { Object.Destroy(go); }
        }
    }
}


