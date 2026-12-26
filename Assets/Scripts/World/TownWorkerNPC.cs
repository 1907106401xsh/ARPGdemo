using UnityEngine;

namespace TinySwordsARPG.World
{
    public class TownWorkerNPC : MonoBehaviour
    {
        [SerializeField] private Vector3 pointA;
        [SerializeField] private Vector3 pointB;
        [SerializeField] private float walkSpeed = 1.65f;
        [SerializeField] private float pauseSeconds = 1.8f;

        private bool _goingToB = true;
        private float _pauseTimer;
        private SpriteRenderer _sr;
        private Animator _anim;

        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        public void ConfigurePatrol(Vector3 a, Vector3 b, float speed = 1.65f)
        {
            pointA = a;
            pointB = b;
            walkSpeed = speed;
        }

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _anim = GetComponent<Animator>();
            if (pointA == Vector3.zero && pointB == Vector3.zero)
            {
                pointA = transform.position;
                pointB = transform.position + new Vector3(4f, 0f, 0f);
            }
        }

        private void Update()
        {
            if (_pauseTimer > 0f)
            {
                _pauseTimer -= Time.deltaTime;
                if (_anim != null) _anim.SetBool(AnimIsMoving, false);
                return;
            }

            Vector3 target = _goingToB ? pointB : pointA;
            Vector3 diff = target - transform.position;
            if (diff.magnitude < 0.18f)
            {
                _goingToB = !_goingToB;
                _pauseTimer = pauseSeconds;
                if (_anim != null) _anim.SetBool(AnimIsMoving, false);
                return;
            }

            transform.position += diff.normalized * (walkSpeed * Time.deltaTime);
            if (_anim != null) _anim.SetBool(AnimIsMoving, true);
            if (_sr != null && Mathf.Abs(diff.x) > 0.05f) _sr.flipX = diff.x < 0f;
        }
    }
}
