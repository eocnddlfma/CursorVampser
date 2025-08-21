using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Project.EditorTools
{
    public static class UiStyler
    {
        [MenuItem("Tools/MVP/Style/Apply Button Theme (Selection)")]
        public static void ApplyButtonThemeSelection()
        {
            var objs = Selection.gameObjects;
            if (objs == null || objs.Length == 0)
            {
                Debug.Log("Select Buttons or parents containing Buttons.");
                return;
            }
            int count = 0;
            foreach (var go in objs)
            {
                var buttons = go.GetComponentsInChildren<Button>(true);
                foreach (var b in buttons)
                {
                    ApplyTheme(b);
                    count++;
                }
            }
            Debug.Log($"Applied theme to {count} Buttons.");
        }

        private static void ApplyTheme(Button btn)
        {
            var img = btn.GetComponent<Image>();
            if (img == null) img = btn.gameObject.AddComponent<Image>();

            // Base background color (dark)
            Color baseCol = new Color(0.15f, 0.16f, 0.18f, 1f);
            img.color = baseCol;
            img.type = Image.Type.Sliced; // if a 9-sliced sprite is assigned later, it will work

            // Color transitions
            var cb = btn.colors;
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            cb.normalColor = baseCol;
            cb.highlightedColor = new Color(0.22f, 0.24f, 0.28f, 1f);
            cb.pressedColor = new Color(0.10f, 0.11f, 0.12f, 1f);
            cb.disabledColor = new Color(0.15f, 0.16f, 0.18f, 0.35f);
            btn.colors = cb;
            btn.transition = Selectable.Transition.ColorTint;

            // Outline + Shadow for depth
            var outline = btn.GetComponent<Outline>();
            if (outline == null) outline = btn.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.45f);
            outline.effectDistance = new Vector2(1f, -1f);

            var shadow = btn.GetComponent<Shadow>();
            if (shadow == null) shadow = btn.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.5f);
            shadow.effectDistance = new Vector2(0f, -2f);

            // Text color (UGUI Text or TMP)
            var tmp = btn.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (tmp != null)
            {
                tmp.color = Color.white;
                if (tmp.fontSize < 28f) tmp.fontSize = 28f;
            }
            else
            {
                var txt = btn.GetComponentInChildren<Text>(true);
                if (txt != null)
                {
                    txt.color = Color.white;
                    if (txt.fontSize < 18) txt.fontSize = 18;
                }
            }

            EditorUtility.SetDirty(btn);
            if (img != null) EditorUtility.SetDirty(img);
        }
    }
}


