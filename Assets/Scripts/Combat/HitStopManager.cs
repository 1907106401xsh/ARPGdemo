using System.Collections;
using UnityEngine;
using TinySwordsARPG.Core;

namespace TinySwordsARPG.Combat
{
    public class HitStopManager : MonoBehaviour
    {
        public static HitStopManager Instance { get; private set; }

        private Coroutine _activeRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void Trigger(float durationSeconds = 0.055f, float timeScaleDuringStop = 0.05f)
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                return;

            if (_activeRoutine != null)
            {
                StopCoroutine(_activeRoutine);
            }
            _activeRoutine = StartCoroutine(HitStopRoutine(durationSeconds, timeScaleDuringStop));
        }

        private IEnumerator HitStopRoutine(float duration, float slowScale)
        {
            Time.timeScale = slowScale;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
                {
                    Time.timeScale = 0f;
                    _activeRoutine = null;
                    yield break;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Paused)
            {
                Time.timeScale = 1f;
            }
            _activeRoutine = null;
        }
    }
}
