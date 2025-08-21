using UnityEngine;

namespace Project.Debugging
{
    public static class DebugDrawHelper
    {
        public static void DrawWireArc(Vector3 center, Vector3 forward, float fovDeg, float radius, Color color, float duration = 0f, int segments = 32)
        {
            if (segments < 4) segments = 4;
            float half = fovDeg * 0.5f * Mathf.Deg2Rad;
            Vector3 left = Quaternion.AngleAxis(-fovDeg * 0.5f, Vector3.up) * forward;
            Vector3 right = Quaternion.AngleAxis(fovDeg * 0.5f, Vector3.up) * forward;
            Debug.DrawLine(center, center + left.normalized * radius, color, duration);
            Debug.DrawLine(center, center + right.normalized * radius, color, duration);
            for (int i = 0; i < segments; i++)
            {
                float t0 = -half + (half * 2f) * (i / (float)segments);
                float t1 = -half + (half * 2f) * ((i + 1) / (float)segments);
                Vector3 p0 = center + (Quaternion.AngleAxis(t0 * Mathf.Rad2Deg, Vector3.up) * forward).normalized * radius;
                Vector3 p1 = center + (Quaternion.AngleAxis(t1 * Mathf.Rad2Deg, Vector3.up) * forward).normalized * radius;
                Debug.DrawLine(p0, p1, color, duration);
            }
        }

        public static void DrawWireCircle(Vector3 center, float radius, Color color, float duration = 0f, int segments = 64)
        {
            if (segments < 8) segments = 8;
            float step = Mathf.PI * 2f / segments;
            Vector3 prev = center + new Vector3(Mathf.Cos(0f) * radius, 0f, Mathf.Sin(0f) * radius);
            for (int i = 1; i <= segments; i++)
            {
                float ang = step * i;
                Vector3 cur = center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius);
                Debug.DrawLine(prev, cur, color, duration);
                prev = cur;
            }
        }
    }
}


