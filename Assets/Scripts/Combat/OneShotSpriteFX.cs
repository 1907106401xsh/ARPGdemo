using UnityEngine;

namespace TinySwordsARPG.Combat
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class OneShotSpriteFX : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 16f;
        [SerializeField] private bool useUnscaledTime = false;

        private SpriteRenderer _sr;
        private float _timer;
        private int _index;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (frames != null && frames.Length > 0)
            {
                _sr.sprite = frames[0];
            }
        }

        public void Setup(Sprite[] spriteFrames, float framesPerSecond = 16f, Color? tint = null)
        {
            frames = spriteFrames;
            fps = Mathf.Max(1f, framesPerSecond);
            _index = 0;
            _timer = 0f;
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (tint.HasValue) _sr.color = tint.Value;
            if (frames != null && frames.Length > 0)
            {
                _sr.sprite = frames[0];
            }
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0)
            {
                Destroy(gameObject);
                return;
            }

            _timer += useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, fps);
            while (_timer >= frameDuration)
            {
                _timer -= frameDuration;
                _index++;
                if (_index >= frames.Length)
                {
                    Destroy(gameObject);
                    return;
                }
                _sr.sprite = frames[_index];
            }
        }
    }
}
