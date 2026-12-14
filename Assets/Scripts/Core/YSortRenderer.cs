using UnityEngine;

namespace TinySwordsARPG.Core
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class YSortRenderer : MonoBehaviour
    {
        [SerializeField] private int orderOffset = 0;
        [SerializeField] private float yPivotOffset = 0f;
        [SerializeField] private bool isStatic = false;

        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            UpdateOrder();
        }

        private void LateUpdate()
        {
            if (!isStatic)
            {
                UpdateOrder();
            }
        }

        public void UpdateOrder()
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) return;
            _sr.sortingOrder = Mathf.RoundToInt(-(transform.position.y + yPivotOffset) * 100f) + orderOffset;
        }

        public void Configure(int offset, float pivotOffset = 0f, bool staticProp = false)
        {
            orderOffset = offset;
            yPivotOffset = pivotOffset;
            isStatic = staticProp;
            UpdateOrder();
        }
    }
}
