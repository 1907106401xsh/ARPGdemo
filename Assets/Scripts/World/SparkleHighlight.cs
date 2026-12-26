using UnityEngine;

namespace TinySwordsARPG.World
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class SparkleHighlight : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 10f;
        [SerializeField] private float intervalSeconds = 2.4f;

        private SpriteRenderer _sr;
        private float _waitTimer;
        private float _frameTimer;
        private int _frameIdx = -1;

        public void Setup(Sprite[] highlightFrames, float interval = 2.4f)
        {
            frames = highlightFrames;
            intervalSeconds = interval;
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _waitTimer = Random.Range(0.2f, intervalSeconds);
            _sr.enabled = false;
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;

            if (_frameIdx < 0)
            {
                _waitTimer -= Time.deltaTime;
                if (_waitTimer <= 0f)
                {
                    _frameIdx = 0;
                    _frameTimer = 0f;
                    _sr.sprite = frames[0];
                    _sr.enabled = true;
                }
                return;
            }

            _frameTimer += Time.deltaTime;
            if (_frameTimer >= 1f / Mathf.Max(1f, fps))
            {
                _frameTimer = 0f;
                _frameIdx++;
                if (_frameIdx >= frames.Length)
                {
                    _frameIdx = -1;
                    _sr.enabled = false;
                    _waitTimer = intervalSeconds + Random.Range(-0.4f, 0.8f);
                }
                else
                {
                    _sr.sprite = frames[_frameIdx];
                }
            }
        }
    }
}
