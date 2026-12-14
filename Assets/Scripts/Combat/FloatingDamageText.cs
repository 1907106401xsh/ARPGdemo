using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Core;

namespace TinySwordsARPG.Combat
{
    public class FloatingDamageText : MonoBehaviour
    {
        private static Font _cachedFont;

        [SerializeField] private float riseHeight = 0.95f;
        [SerializeField] private float lifetime = 0.7f;

        private Text _label;
        private Vector3 _startPos;
        private float _elapsed;
        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one * 0.014f;

        public static void Spawn(Vector3 worldPos, string message, Color color, float scaleMultiplier = 1f)
        {
            GameObject root = new GameObject("FloatingText");
            root.transform.position = worldPos + new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.2f, 0.45f), 0f);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 5000;

            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(280f, 80f);
            root.transform.localScale = Vector3.one * (0.0135f * scaleMultiplier);

            GameObject textGo = new GameObject("Label");
            textGo.transform.SetParent(root.transform, false);
            RectTransform textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            Text text = textGo.AddComponent<Text>();
            text.text = message;
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 34;
            text.fontStyle = FontStyle.Bold;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.font = GetFont();

            Outline outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.08f, 0.06f, 0.1f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);

            FloatingDamageText comp = root.AddComponent<FloatingDamageText>();
            comp._label = text;
            comp._baseColor = color;
            comp._startPos = root.transform.position;
            comp._baseScale = root.transform.localScale;
        }

        public static Font GetFont()
        {
            if (_cachedFont != null) return _cachedFont;
            try
            {
                _cachedFont = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Segoe UI", "Arial" }, 28);
            }
            catch
            {
                _cachedFont = null;
            }
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            if (_cachedFont == null)
            {
                _cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return _cachedFont;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / lifetime);

            float y = Ease.OutCubic(t) * riseHeight;
            transform.position = _startPos + new Vector3(0f, y, 0f);

            float pop = t < 0.25f ? Mathf.Lerp(0.55f, 1.15f, Ease.OutBack(t / 0.25f)) : Mathf.Lerp(1.15f, 0.92f, (t - 0.25f) / 0.75f);
            transform.localScale = _baseScale * pop;

            if (_label != null)
            {
                float alpha = t < 0.6f ? 1f : 1f - ((t - 0.6f) / 0.4f);
                _label.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, alpha);
            }

            if (_elapsed >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
