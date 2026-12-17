using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Core;

namespace TinySwordsARPG.UI
{
    [RequireComponent(typeof(Text))]
    public class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string key;

        private Text _text;

        public void SetKey(string localizationKey)
        {
            key = localizationKey;
            Refresh();
        }

        private void Awake()
        {
            _text = GetComponent<Text>();
            ApplyCjkFont();
        }

        private void OnEnable()
        {
            L10n.OnLanguageChanged += HandleLangChanged;
            Refresh();
        }

        private void OnDisable()
        {
            L10n.OnLanguageChanged -= HandleLangChanged;
        }

        private void HandleLangChanged(GameLanguage lang)
        {
            Refresh();
        }

        public void Refresh()
        {
            if (_text == null) _text = GetComponent<Text>();
            if (_text == null) return;
            ApplyCjkFont();
            if (!string.IsNullOrEmpty(key))
            {
                _text.text = L10n.Get(key, _text.text);
            }
        }

        private void ApplyCjkFont()
        {
            if (_text == null) return;
            Font cjk = L10n.GetCjkFont();
            if (cjk != null) _text.font = cjk;
        }
    }

    /// <summary>
    /// Ensures every UnityEngine.UI.Text under GameCanvas uses the OS CJK dynamic font at runtime
    /// so Simplified Chinese and English both render crisply without missing glyphs.
    /// </summary>
    public class RuntimeCjkFontBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Font cjk = L10n.GetCjkFont();
            if (cjk == null) return;
            Text[] texts = GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null) texts[i].font = cjk;
            }
        }
    }
}
