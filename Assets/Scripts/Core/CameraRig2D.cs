using UnityEngine;

namespace TinySwordsARPG.Core
{
    public class CameraRig2D : MonoBehaviour
    {
        public static CameraRig2D Instance { get; private set; }

        [Header("Follow")]
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private float lookAheadDistance = 1.1f;
        [SerializeField] private Vector2 minBounds = new Vector2(-11f, -6.5f);
        [SerializeField] private Vector2 maxBounds = new Vector2(11f, 6.5f);

        [Header("Title Backdrop Pan")]
        [SerializeField] private float titlePanRadiusX = 3.2f;
        [SerializeField] private float titlePanRadiusY = 1.2f;
        [SerializeField] private float titlePanSpeed = 0.25f;

        [Header("Screen Shake")]
        [SerializeField] private float maxShakeOffset = 0.45f;
        [SerializeField] private float traumaDecay = 2.6f;

        private Vector3 _velocity;
        private Vector3 _basePosition;
        private float _trauma;
        private float _shakeSeed;
        private Rigidbody2D _targetRb;

        private void Awake()
        {
            Instance = this;
            _basePosition = transform.position;
            _shakeSeed = Random.value * 100f;
            if (target != null) _targetRb = target.GetComponent<Rigidbody2D>();
        }

        public void SetTarget(Transform t)
        {
            target = t;
            _targetRb = t != null ? t.GetComponent<Rigidbody2D>() : null;
        }

        public void SetBounds(Vector2 min, Vector2 max)
        {
            minBounds = min;
            maxBounds = max;
        }

        public void AddShake(float traumaAmount)
        {
            _trauma = Mathf.Clamp01(_trauma + traumaAmount);
        }

        private void LateUpdate()
        {
            bool isTitle = GameManager.Instance != null && GameManager.Instance.State == GameState.Title;

            if (isTitle)
            {
                float t = Time.unscaledTime * titlePanSpeed;
                Vector3 panTarget = new Vector3(
                    Mathf.Sin(t) * titlePanRadiusX,
                    Mathf.Cos(t * 0.7f) * titlePanRadiusY,
                    transform.position.z
                );
                _basePosition = Vector3.Lerp(_basePosition, panTarget, Time.unscaledDeltaTime * 2f);
            }
            else if (target != null)
            {
                Vector3 lookAhead = Vector3.zero;
                if (_targetRb != null && _targetRb.velocity.sqrMagnitude > 0.1f)
                {
                    lookAhead = (Vector3)(_targetRb.velocity.normalized * lookAheadDistance);
                }

                Vector3 desired = new Vector3(
                    Mathf.Clamp(target.position.x + lookAhead.x, minBounds.x, maxBounds.x),
                    Mathf.Clamp(target.position.y + lookAhead.y, minBounds.y, maxBounds.y),
                    transform.position.z
                );
                _basePosition = Vector3.SmoothDamp(_basePosition, desired, ref _velocity, smoothTime);
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_trauma > 0f)
            {
                float shake = _trauma * _trauma;
                float noiseTime = Time.unscaledTime * 35f;
                shakeOffset.x = (Mathf.PerlinNoise(_shakeSeed, noiseTime) * 2f - 1f) * maxShakeOffset * shake;
                shakeOffset.y = (Mathf.PerlinNoise(_shakeSeed + 19.3f, noiseTime) * 2f - 1f) * maxShakeOffset * shake;
                _trauma = Mathf.Max(0f, _trauma - traumaDecay * Time.unscaledDeltaTime);
            }

            transform.position = _basePosition + shakeOffset;
        }
    }
}
