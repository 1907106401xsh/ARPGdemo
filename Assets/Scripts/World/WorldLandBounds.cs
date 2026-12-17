using UnityEngine;

namespace TinySwordsARPG.World
{
    /// <summary>
    /// Enforces exact dry-land walkable areas across the 5 islands and 4 bridges
    /// so characters can never step onto water or dangle over shoreline edges.
    /// </summary>
    public class WorldLandBounds : MonoBehaviour
    {
        public static WorldLandBounds Instance { get; private set; }

        // Inset ~0.8 units from outer grass tile edges so character feet & shadows never overlap water
        private static readonly Rect[] WalkableRegions =
        {
            // 5 Biome Islands
            new Rect(-15.2f, -9.1f, 30.4f, 18.2f),   // Center: Blue Bastion Sanctuary
            new Rect( 22.8f, -11.1f, 23.4f, 22.2f),  // East:   Emerald Timberwoods
            new Rect(-45.2f, -11.1f, 23.4f, 22.2f),  // West:   Sunlit Goldfields
            new Rect(-17.2f,  18.8f, 34.4f, 17.3f),  // North:  Violet Sanctuary
            new Rect(-19.2f, -35.1f, 38.4f, 17.3f),  // South:  Obsidian Citadel

            // 4 Connecting Bridges (overlap cleanly into adjacent islands)
            new Rect( 14.5f, -2.1f,  9.0f,  5.2f),   // East Bridge
            new Rect(-22.5f, -2.1f,  8.0f,  5.2f),   // West Bridge
            new Rect( -2.1f,  8.5f,  5.2f, 11.0f),   // North Bridge
            new Rect( -2.1f, -18.5f, 5.2f, 10.0f)    // South Bridge
        };

        private void Awake()
        {
            Instance = this;
        }

        public static bool IsPointOnDryLand(Vector2 point)
        {
            for (int i = 0; i < WalkableRegions.Length; i++)
            {
                if (WalkableRegions[i].Contains(point)) return true;
            }
            return false;
        }

        public static Vector2 ClampToDryLand(Vector2 desired)
        {
            if (IsPointOnDryLand(desired)) return desired;

            Vector2 bestPoint = desired;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < WalkableRegions.Length; i++)
            {
                Rect r = WalkableRegions[i];
                Vector2 clamped = new Vector2(
                    Mathf.Clamp(desired.x, r.xMin, r.xMax),
                    Mathf.Clamp(desired.y, r.yMin, r.yMax));
                float dSq = (desired - clamped).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestPoint = clamped;
                }
            }

            return bestPoint;
        }
    }
}
