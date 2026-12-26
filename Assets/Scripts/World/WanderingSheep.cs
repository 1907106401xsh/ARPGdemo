using UnityEngine;
using TinySwordsARPG.Core;

namespace TinySwordsARPG.World
{
    public class WanderingSheep : MonoBehaviour
    {
        [SerializeField] private float wanderRadius = 3.2f;
        [SerializeField] private float moveSpeed = 1.15f;

        private Vector2 _home;
        private Vector2 _target;
        private float _stateTimer;
        private int _state; // 0=Idle, 1=Move, 2=Graze
        private Animator _anim;
        private SpriteRenderer _sr;

        private static readonly int AnimState = Animator.StringToHash("SheepState");

        private void Awake()
        {
            _home = transform.position;
            _anim = GetComponent<Animator>();
            _sr = GetComponent<SpriteRenderer>();
            PickNextState();
        }

        private void Update()
        {
            if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused) return;

            _stateTimer -= Time.deltaTime;
            if (_state == 1)
            {
                Vector2 cur = transform.position;
                Vector2 diff = _target - cur;
                if (diff.magnitude < 0.15f || _stateTimer <= 0f)
                {
                    PickNextState();
                }
                else
                {
                    Vector2 next = cur + diff.normalized * (moveSpeed * Time.deltaTime);
                    if (WorldLandBounds.IsPointOnDryLand(next))
                    {
                        transform.position = new Vector3(next.x, next.y, 0f);
                    }
                    if (_sr != null && Mathf.Abs(diff.x) > 0.05f) _sr.flipX = diff.x < 0f;
                }
            }
            else if (_stateTimer <= 0f)
            {
                PickNextState();
            }
        }

        private void PickNextState()
        {
            float r = Random.value;
            if (r < 0.42f)
            {
                _state = 1; // Move
                Vector2 cand = _home + Random.insideUnitCircle * wanderRadius;
                _target = WorldLandBounds.ClampToDryLand(cand);
                _stateTimer = Random.Range(2.0f, 3.8f);
            }
            else if (r < 0.78f)
            {
                _state = 2; // Graze grass
                _stateTimer = Random.Range(2.4f, 4.5f);
            }
            else
            {
                _state = 0; // Idle
                _stateTimer = Random.Range(1.5f, 3.0f);
            }

            if (_anim != null) _anim.SetInteger(AnimState, _state);
        }
    }
}
