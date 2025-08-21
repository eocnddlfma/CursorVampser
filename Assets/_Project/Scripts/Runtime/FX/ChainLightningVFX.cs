using System.Collections.Generic;
using UnityEngine;

namespace Project.FX
{
    public sealed class ChainLightningVFX : MonoBehaviour
    {
        [SerializeField] private Gradient colorOverLife;
        [SerializeField] private float width = 0.08f;
        [SerializeField] private float duration = 0.18f;

        private float _t;
        private LineRenderer _lr;

        public static void Play(List<Vector3> points, Gradient gradient, float width = 0.08f, float duration = 0.18f)
        {
            if (points == null || points.Count < 2) return;
            var go = new GameObject("ChainLightningVFX");
            var v = go.AddComponent<ChainLightningVFX>();
            v.Init(points, gradient, width, duration);
        }

        private void Init(List<Vector3> points, Gradient gradient, float widthVal, float dur)
        {
            _lr = gameObject.AddComponent<LineRenderer>();
            _lr.positionCount = points.Count;
            _lr.useWorldSpace = true;
            _lr.widthMultiplier = widthVal;
            _lr.textureMode = LineTextureMode.Stretch;
            _lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lr.receiveShadows = false;
            var shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            _lr.sharedMaterial = mat;
            _lr.colorGradient = gradient ?? DefaultGradient();
            for (int i = 0; i < points.Count; i++) _lr.SetPosition(i, points[i]);
            width = widthVal; duration = dur;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            float a = Mathf.Clamp01(1f - _t / duration);
            var c = _lr.colorGradient.Evaluate(0f);
            c.a = a;
            _lr.startColor = c; _lr.endColor = c;
            if (_t >= duration) Destroy(gameObject);
        }

        private Gradient DefaultGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.6f, 0.8f, 1f), 0f), new GradientColorKey(new Color(0.8f, 0.9f, 1f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            return g;
        }
    }
}



