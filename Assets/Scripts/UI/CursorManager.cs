using UnityEngine;
using UnityEngine.EventSystems;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.World;

namespace TinySwordsARPG.UI
{
    public class CursorManager : MonoBehaviour
    {
        public static CursorManager Instance { get; private set; }

        [SerializeField] private Texture2D cursorDefault;
        [SerializeField] private Texture2D cursorCombat;
        [SerializeField] private Texture2D cursorInteract;
        [SerializeField] private Texture2D cursorPressed;

        private Texture2D _activeCursor;

        private void Awake()
        {
            Instance = this;
        }

        public void Configure(Texture2D def, Texture2D combat, Texture2D interact, Texture2D pressed)
        {
            cursorDefault = def;
            cursorCombat = combat;
            cursorInteract = interact;
            cursorPressed = pressed;
            ApplyCursor(cursorDefault);
        }

        private void Start()
        {
            ApplyCursor(cursorDefault);
        }

        private void Update()
        {
            if (cursorDefault == null) return;

            if (Input.GetMouseButton(0) && cursorPressed != null)
            {
                ApplyCursor(cursorPressed);
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (overUi || GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            {
                ApplyCursor(cursorDefault);
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            Vector2 worldPt = cam.ScreenToWorldPoint(Input.mousePosition);
            Collider2D hit = Physics2D.OverlapPoint(worldPt);
            if (hit != null)
            {
                if (hit.GetComponent<EnemyBase>() != null && cursorCombat != null)
                {
                    ApplyCursor(cursorCombat);
                    return;
                }
                if ((hit.GetComponent<WorldNpcInteractable>() != null || hit.GetComponent<ResourceNode>() != null || hit.GetComponent<FishingSpot>() != null) && cursorInteract != null)
                {
                    ApplyCursor(cursorInteract);
                    return;
                }
            }

            ApplyCursor(cursorDefault);
        }

        private void ApplyCursor(Texture2D tex)
        {
            if (tex == null || _activeCursor == tex) return;
            _activeCursor = tex;
            Cursor.SetCursor(tex, new Vector2(8f, 8f), CursorMode.Auto);
        }
    }
}
