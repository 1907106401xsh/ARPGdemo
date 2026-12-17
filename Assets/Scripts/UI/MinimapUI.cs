using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Player;
using TinySwordsARPG.World;

namespace TinySwordsARPG.UI
{
    public class MinimapUI : MonoBehaviour
    {
        [SerializeField] private RectTransform mapArea;
        [SerializeField] private RectTransform playerMarker;
        [SerializeField] private Text zoneLabel;
        [SerializeField] private Sprite dotSprite;
        [SerializeField] private Vector2 worldMin = new Vector2(-50f, -40f);
        [SerializeField] private Vector2 worldMax = new Vector2(50f, 40f);

        private readonly List<Image> _enemyPool = new List<Image>();
        private readonly List<Image> _bossPool = new List<Image>();
        private float _refreshTimer;

        public void BindReferences(RectTransform area, RectTransform playerDot, Text zoneTxt, Sprite dot)
        {
            mapArea = area;
            playerMarker = playerDot;
            zoneLabel = zoneTxt;
            dotSprite = dot;
        }

        private void Start()
        {
            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnZoneChanged += HandleZoneChanged;
                if (OpenWorldDirector.Instance.CurrentZone != null)
                {
                    HandleZoneChanged(OpenWorldDirector.Instance.CurrentZone);
                }
            }
        }

        private void OnDestroy()
        {
            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnZoneChanged -= HandleZoneChanged;
            }
        }

        private void HandleZoneChanged(WorldZoneInfo zone)
        {
            if (zoneLabel != null && zone != null)
            {
                zoneLabel.text = zone.displayName.ToUpper();
            }
        }

        private void Update()
        {
            if (mapArea == null || !mapArea.gameObject.activeInHierarchy) return;

            if (PlayerController.Instance != null && playerMarker != null)
            {
                playerMarker.anchoredPosition = WorldToMapPos(PlayerController.Instance.transform.position);
            }

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.22f;
                RefreshEnemyDots();
            }
        }

        private void RefreshEnemyDots()
        {
            EnemyBase[] enemies = FindObjectsOfType<EnemyBase>();
            int regIdx = 0;
            int bossIdx = 0;

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyBase e = enemies[i];
                if (e == null || !e.IsAlive) continue;

                bool isBoss = e.Data != null && e.Data.isBoss;
                if (isBoss)
                {
                    Image dot = GetOrCreateDot(_bossPool, bossIdx++, new Vector2(12f, 12f), new Color(1f, 0.85f, 0.22f, 1f));
                    dot.rectTransform.anchoredPosition = WorldToMapPos(e.transform.position);
                    dot.gameObject.SetActive(true);
                }
                else
                {
                    Image dot = GetOrCreateDot(_enemyPool, regIdx++, new Vector2(7f, 7f), new Color(0.95f, 0.25f, 0.25f, 0.95f));
                    dot.rectTransform.anchoredPosition = WorldToMapPos(e.transform.position);
                    dot.gameObject.SetActive(true);
                }
            }

            for (int i = regIdx; i < _enemyPool.Count; i++) _enemyPool[i].gameObject.SetActive(false);
            for (int i = bossIdx; i < _bossPool.Count; i++) _bossPool[i].gameObject.SetActive(false);
        }

        private Image GetOrCreateDot(List<Image> pool, int index, Vector2 size, Color color)
        {
            while (pool.Count <= index)
            {
                GameObject go = new GameObject("MapDot");
                go.transform.SetParent(mapArea, false);
                RectTransform rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = size;
                Image img = go.AddComponent<Image>();
                img.sprite = dotSprite;
                img.color = color;
                img.raycastTarget = false;
                if (playerMarker != null) go.transform.SetSiblingIndex(playerMarker.GetSiblingIndex());
                pool.Add(img);
            }
            return pool[index];
        }

        private Vector2 WorldToMapPos(Vector3 worldPos)
        {
            float nx = Mathf.InverseLerp(worldMin.x, worldMax.x, worldPos.x) - 0.5f;
            float ny = Mathf.InverseLerp(worldMin.y, worldMax.y, worldPos.y) - 0.5f;
            Vector2 sz = mapArea.rect.size;
            return new Vector2(nx * sz.x, ny * sz.y);
        }
    }
}
