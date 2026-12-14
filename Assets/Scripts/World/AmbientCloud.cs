using UnityEngine;

namespace TinySwordsARPG.World
{
    public class AmbientCloud : MonoBehaviour
    {
        [SerializeField] private float speed = 0.35f;
        [SerializeField] private float minX = -22f;
        [SerializeField] private float maxX = 22f;

        public void Configure(float moveSpeed, float leftBound, float rightBound)
        {
            speed = moveSpeed;
            minX = leftBound;
            maxX = rightBound;
        }

        private void Update()
        {
            transform.position += new Vector3(speed * Time.deltaTime, 0f, 0f);
            if (transform.position.x > maxX)
            {
                Vector3 p = transform.position;
                p.x = minX;
                transform.position = p;
            }
        }
    }
}
