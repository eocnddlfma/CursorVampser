using UnityEngine;

namespace Project.FX
{
    public sealed class BillboardPulseVFX : MonoBehaviour
    {
        [SerializeField] private float startScale = 0.2f;
        [SerializeField] private float endScale = 3.0f;
        [SerializeField] private float duration = 0.25f;
        [SerializeField] private Color color = new Color(0.6f, 0.8f, 1f, 0.9f);

        private float _t;
        private Material _mat;
        private Transform _cam;

        public static void Spawn(Vector3 position, float endScale, Color color, float duration)
        {
            var go = new GameObject("BillboardPulseVFX");
            go.transform.position = position + Vector3.up * 0.02f;
            var v = go.AddComponent<BillboardPulseVFX>();
            v.endScale = endScale;
            v.color = color;
            v.duration = Mathf.Max(0.05f, duration);
        }

        private void Awake()
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.transform.SetParent(transform, false);
            quad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _mat = new Material(Shader.Find("Sprites/Default"));
            var mr = quad.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _mat;
            Destroy(quad.GetComponent<Collider>());
            _cam = Camera.main != null ? Camera.main.transform : null;
        }

        private void Update()
        {
            _t += Time.deltaTime;
            float n = Mathf.Clamp01(_t / duration);
            float s = Mathf.Lerp(startScale, endScale, n);
            transform.localScale = new Vector3(s, s, 1f);
            var c = color; c.a = Mathf.Lerp(color.a, 0f, n);
            if (_mat != null) _mat.color = c;
            if (_t >= duration) Destroy(gameObject);
        }
    }
}


