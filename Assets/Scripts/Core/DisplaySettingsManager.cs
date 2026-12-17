using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinySwordsARPG.Core
{
    public enum DisplayWindowMode
    {
        ExclusiveFullscreen = 0,
        Windowed = 1,
        BorderlessWindow = 2
    }

    public class DisplaySettingsManager : MonoBehaviour
    {
        public static DisplaySettingsManager Instance { get; private set; }

        private const string PrefResW = "TinySwords_ResW";
        private const string PrefResH = "TinySwords_ResH";
        private const string PrefWinMode = "TinySwords_WinMode";
        private const string PrefFpsCap = "TinySwords_FpsCap";

        public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };

        private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();

        public int CurrentResolutionIndex { get; private set; }
        public DisplayWindowMode CurrentWindowMode { get; private set; } = DisplayWindowMode.Windowed;
        public int CurrentFpsIndex { get; private set; } = 1; // 60 FPS default

        public IReadOnlyList<Vector2Int> Resolutions => _resolutions;
        public Vector2Int CurrentResolution => _resolutions.Count > 0 ? _resolutions[CurrentResolutionIndex] : new Vector2Int(1280, 720);
        public int CurrentFpsLimit => FpsOptions[Mathf.Clamp(CurrentFpsIndex, 0, FpsOptions.Length - 1)];

        public event Action OnDisplaySettingsChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            BuildResolutionList();
            LoadSavedSettings();
            ApplySettings(save: false);
        }

        private void BuildResolutionList()
        {
            _resolutions.Clear();
            Vector2Int[] presets =
            {
                new Vector2Int(1280, 720),
                new Vector2Int(1366, 768),
                new Vector2Int(1600, 900),
                new Vector2Int(1920, 1080),
                new Vector2Int(2560, 1440),
                new Vector2Int(3840, 2160)
            };

            int maxW = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : 1920;
            int maxH = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : 1080;

            foreach (Vector2Int r in presets)
            {
                if (r.x <= maxW && r.y <= maxH)
                {
                    _resolutions.Add(r);
                }
            }

            Vector2Int nativeRes = new Vector2Int(maxW, maxH);
            if (!_resolutions.Contains(nativeRes))
            {
                _resolutions.Add(nativeRes);
            }

            if (_resolutions.Count == 0)
            {
                _resolutions.Add(new Vector2Int(1280, 720));
            }

            _resolutions.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        }

        private void LoadSavedSettings()
        {
            int savedW = PlayerPrefs.GetInt(PrefResW, 1280);
            int savedH = PlayerPrefs.GetInt(PrefResH, 720);
            CurrentResolutionIndex = 0;
            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].x == savedW && _resolutions[i].y == savedH)
                {
                    CurrentResolutionIndex = i;
                    break;
                }
            }

            int modeInt = PlayerPrefs.GetInt(PrefWinMode, (int)DisplayWindowMode.Windowed);
            CurrentWindowMode = (DisplayWindowMode)Mathf.Clamp(modeInt, 0, 2);

            int savedFps = PlayerPrefs.GetInt(PrefFpsCap, 60);
            CurrentFpsIndex = 1;
            for (int i = 0; i < FpsOptions.Length; i++)
            {
                if (FpsOptions[i] == savedFps)
                {
                    CurrentFpsIndex = i;
                    break;
                }
            }
        }

        public void StepResolution(int delta)
        {
            if (_resolutions.Count == 0) return;
            CurrentResolutionIndex = (CurrentResolutionIndex + delta + _resolutions.Count) % _resolutions.Count;
            ApplySettings(save: true);
        }

        public void StepWindowMode(int delta)
        {
            int next = ((int)CurrentWindowMode + delta + 3) % 3;
            CurrentWindowMode = (DisplayWindowMode)next;
            ApplySettings(save: true);
        }

        public void StepFpsLimit(int delta)
        {
            CurrentFpsIndex = (CurrentFpsIndex + delta + FpsOptions.Length) % FpsOptions.Length;
            ApplySettings(save: true);
        }

        public void ApplySettings(bool save = true)
        {
            Vector2Int res = CurrentResolution;
            FullScreenMode unityMode;
            switch (CurrentWindowMode)
            {
                case DisplayWindowMode.ExclusiveFullscreen:
                    unityMode = FullScreenMode.ExclusiveFullScreen;
                    break;
                case DisplayWindowMode.BorderlessWindow:
                    unityMode = FullScreenMode.FullScreenWindow;
                    break;
                default:
                    unityMode = FullScreenMode.Windowed;
                    break;
            }

            // Disable VSync so Application.targetFrameRate is respected accurately
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = CurrentFpsLimit;
            Screen.SetResolution(res.x, res.y, unityMode);

            if (save)
            {
                PlayerPrefs.SetInt(PrefResW, res.x);
                PlayerPrefs.SetInt(PrefResH, res.y);
                PlayerPrefs.SetInt(PrefWinMode, (int)CurrentWindowMode);
                PlayerPrefs.SetInt(PrefFpsCap, CurrentFpsLimit);
                PlayerPrefs.Save();
            }

            OnDisplaySettingsChanged?.Invoke();
        }

        public string GetResolutionLabel()
        {
            Vector2Int r = CurrentResolution;
            return $"{r.x} x {r.y}";
        }

        public string GetWindowModeLabel()
        {
            switch (CurrentWindowMode)
            {
                case DisplayWindowMode.ExclusiveFullscreen: return L10n.Get("disp_fullscreen");
                case DisplayWindowMode.BorderlessWindow:    return L10n.Get("disp_borderless");
                default:                                    return L10n.Get("disp_windowed");
            }
        }

        public string GetFpsLabel()
        {
            int cap = CurrentFpsLimit;
            return cap <= 0 ? L10n.Get("fps_unlimited") : $"{cap} FPS";
        }
    }
}
