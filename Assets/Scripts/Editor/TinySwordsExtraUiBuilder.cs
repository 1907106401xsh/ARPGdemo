using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TinySwordsARPG.UI;

namespace TinySwordsARPG.EditorTools
{
    public static class TinySwordsExtraUiBuilder
    {
        private const string ArtRoot = "Assets/Art/TinySwords";
        private const string CompiledUiRoot = "Assets/Art/UI_Compiled";

        public static void BuildAllExtraModals(Transform canvasRoot, Font font,
            Sprite woodTableSp, Sprite woodSlotSp, Sprite paperSp, Sprite specialSp,
            Sprite ribbonBlueSp, Sprite ribbonRedSp, Sprite ribbonYellowSp, Sprite ribbonPurpleSp,
            Sprite blueBtnSp, Sprite bluePressedSp, Sprite redBtnSp, Sprite redPressedSp,
            Sprite whiteSp, Sprite iconClose)
        {
            ExtraSystemsUI extra = canvasRoot.gameObject.AddComponent<ExtraSystemsUI>();

            BuildForgeModal(canvasRoot, extra, font, woodTableSp, woodSlotSp, paperSp, specialSp, ribbonRedSp, blueBtnSp, bluePressedSp, redBtnSp, redPressedSp, whiteSp, iconClose);
            BuildQuestBoardModal(canvasRoot, extra, font, woodTableSp, paperSp, specialSp, ribbonPurpleSp, blueBtnSp, bluePressedSp, redBtnSp, redPressedSp, whiteSp, iconClose);
            BuildBarracksModal(canvasRoot, extra, font, woodTableSp, paperSp, specialSp, ribbonBlueSp, blueBtnSp, bluePressedSp, redBtnSp, redPressedSp, whiteSp, iconClose);
            BuildWorldMapModal(canvasRoot, extra, font, woodTableSp, specialSp, ribbonYellowSp, blueBtnSp, bluePressedSp, redBtnSp, redPressedSp, whiteSp, iconClose);
        }

        private static void BuildForgeModal(Transform parent, ExtraSystemsUI ctrl, Font font,
            Sprite woodTableSp, Sprite woodSlotSp, Sprite paperSp, Sprite specialSp, Sprite ribbonRedSp,
            Sprite blueBtnSp, Sprite bluePressedSp, Sprite redBtnSp, Sprite redPressedSp, Sprite whiteSp, Sprite iconClose)
        {
            GameObject root = MakeScrim("ForgeModal", parent, whiteSp);
            GameObject win = MakePanel("ForgeWindow", root.transform, woodTableSp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1420f, 800f));

            GameObject hdr = MakePanel("ForgeRibbon", win.transform, ribbonRedSp, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(620f, 84f));
            MakeLocText("Title", hdr.transform, font, "forge_title", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 4), Vector2.zero, true);
            Button closeBtn = MakeIconBtn("ForgeClose", win.transform, redBtnSp, redPressedSp, iconClose, new Vector2(1366f, -48f), new Vector2(58f, 58f));

            GameObject matBar = MakePanel("MatBar", win.transform, paperSp, new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(1260f, 52f));
            Text matTxt = MakeText("MatTxt", matBar.transform, font, "", 22, new Color(0.24f, 0.16f, 0.08f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            // Top Upgrade Cards: Weapon + Shield
            GameObject wCard = MakePanel("WeaponUpgCard", win.transform, specialSp, new Vector2(0.27f, 0.67f), Vector2.zero, new Vector2(600f, 174f));
            Text wInfo = MakeText("WInfo", wCard.transform, font, "", 22, new Color(0.18f, 0.14f, 0.12f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(28f, 0f), new Vector2(-20f, 0f), false);
            Button wBtn = MakeBtn("WBtn", wCard.transform, blueBtnSp, bluePressedSp, font, "UPGRADE", new Vector2(0.76f, 0.5f), new Vector2(252f, 76f), 18);
            Text wBtnLbl = wBtn.GetComponentInChildren<Text>();

            GameObject sCard = MakePanel("ShieldUpgCard", win.transform, specialSp, new Vector2(0.73f, 0.67f), Vector2.zero, new Vector2(600f, 174f));
            Text sInfo = MakeText("SInfo", sCard.transform, font, "", 22, new Color(0.18f, 0.14f, 0.12f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.54f, 1f), new Vector2(28f, 0f), new Vector2(-20f, 0f), false);
            Button sBtn = MakeBtn("SBtn", sCard.transform, blueBtnSp, bluePressedSp, font, "UPGRADE", new Vector2(0.76f, 0.5f), new Vector2(252f, 76f), 18);
            Text sBtnLbl = sBtn.GetComponentInChildren<Text>();

            // Bottom 2x2 Craft Recipe Grid
            Button[] cBtns = new Button[4];
            Image[] cIcons = new Image[4];
            Text[] cNames = new Text[4];
            Text[] cCosts = new Text[4];
            Vector2[] cAnchors = { new Vector2(0.27f, 0.40f), new Vector2(0.73f, 0.40f), new Vector2(0.27f, 0.21f), new Vector2(0.73f, 0.21f) };

            for (int i = 0; i < 4; i++)
            {
                GameObject card = MakePanel($"Craft_{i}", win.transform, woodSlotSp, cAnchors[i], Vector2.zero, new Vector2(600f, 126f));
                Button btn = card.AddComponent<Button>();
                GameObject icoGo = MakeRect("Icon", card.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, 0f), new Vector2(82f, 82f));
                Image ico = icoGo.AddComponent<Image>(); ico.preserveAspect = true; ico.raycastTarget = false;

                Text nameTxt = MakeText("Name", card.transform, font, "", 24, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(64f, 18f), new Vector2(-140f, 38f), true);
                Text costTxt = MakeText("Cost", card.transform, font, "", 20, new Color(1f, 0.90f, 0.45f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(64f, -20f), new Vector2(-140f, 34f), true);

                cBtns[i] = btn; cIcons[i] = ico; cNames[i] = nameTxt; cCosts[i] = costTxt;
            }

            Text fb = MakeText("ForgeFeedback", win.transform, font, "", 22, new Color(1f, 0.92f, 0.45f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(900f, 36f), true);

            ctrl.BindForge(root, closeBtn, matTxt, wInfo, wBtn, wBtnLbl, sInfo, sBtn, sBtnLbl, cBtns, cIcons, cNames, cCosts, fb);
        }

        private static void BuildQuestBoardModal(Transform parent, ExtraSystemsUI ctrl, Font font,
            Sprite woodTableSp, Sprite paperSp, Sprite specialSp, Sprite ribbonPurpleSp,
            Sprite blueBtnSp, Sprite bluePressedSp, Sprite redBtnSp, Sprite redPressedSp, Sprite whiteSp, Sprite iconClose)
        {
            GameObject root = MakeScrim("QuestBoardModal", parent, whiteSp);
            GameObject win = MakePanel("QuestWindow", root.transform, woodTableSp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1460f, 860f));

            GameObject hdr = MakePanel("QuestRibbon", win.transform, ribbonPurpleSp, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(580f, 84f));
            MakeLocText("Title", hdr.transform, font, "quests_title", 30, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 4), Vector2.zero, true);
            Button closeBtn = MakeIconBtn("QuestClose", win.transform, redBtnSp, redPressedSp, iconClose, new Vector2(1406f, -48f), new Vector2(58f, 58f));

            Image[] avatars = new Image[6];
            Text[] titles = new Text[6];
            Text[] descs = new Text[6];
            Text[] rewards = new Text[6];
            Button[] actBtns = new Button[6];
            Text[] actLbls = new Text[6];

            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float ax = col == 0 ? 0.265f : 0.735f;
                float ay = 0.74f - row * 0.28f;

                GameObject card = MakePanel($"QuestCard_{i}", win.transform, paperSp, new Vector2(ax, ay), Vector2.zero, new Vector2(640f, 214f));
                GameObject avGo = MakeRect("Avatar", card.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(68f, 0f), new Vector2(96f, 96f));
                Image av = avGo.AddComponent<Image>(); av.preserveAspect = true;

                Text titleTxt = MakeText("QTitle", card.transform, font, "", 22, new Color(0.18f, 0.24f, 0.42f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(72f, -20f), new Vector2(-150f, 34f), false);
                Text descTxt = MakeText("QDesc", card.transform, font, "", 18, new Color(0.24f, 0.20f, 0.18f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(72f, -56f), new Vector2(-150f, 64f), false);
                Text rwTxt = MakeText("QRw", card.transform, font, "", 17, new Color(0.60f, 0.36f, 0.04f), TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(0.68f, 0f), new Vector2(72f, 26f), new Vector2(-100f, 32f), false);

                Button btn = MakeBtn("QActBtn", card.transform, blueBtnSp, bluePressedSp, font, "ACCEPT", new Vector2(0.82f, 0.22f), new Vector2(180f, 54f), 20);
                avatars[i] = av; titles[i] = titleTxt; descs[i] = descTxt; rewards[i] = rwTxt; actBtns[i] = btn; actLbls[i] = btn.GetComponentInChildren<Text>();
            }

            ctrl.BindQuests(root, closeBtn, avatars, titles, descs, rewards, actBtns, actLbls);
        }

        private static void BuildBarracksModal(Transform parent, ExtraSystemsUI ctrl, Font font,
            Sprite woodTableSp, Sprite paperSp, Sprite specialSp, Sprite ribbonBlueSp,
            Sprite blueBtnSp, Sprite bluePressedSp, Sprite redBtnSp, Sprite redPressedSp, Sprite whiteSp, Sprite iconClose)
        {
            GameObject root = MakeScrim("BarracksModal", parent, whiteSp);
            GameObject win = MakePanel("BarracksWindow", root.transform, woodTableSp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1380f, 760f));

            GameObject hdr = MakePanel("BarracksRibbon", win.transform, ribbonBlueSp, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(640f, 84f));
            MakeLocText("Title", hdr.transform, font, "barracks_title", 29, Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 4), Vector2.zero, true);
            Button closeBtn = MakeIconBtn("BarracksClose", win.transform, redBtnSp, redPressedSp, iconClose, new Vector2(1326f, -48f), new Vector2(58f, 58f));

            GameObject goldPill = MakePanel("BGoldPill", win.transform, paperSp, new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(360f, 50f));
            Text goldTxt = MakeText("BGoldTxt", goldPill.transform, font, "45 G", 23, new Color(0.60f, 0.36f, 0.04f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            Button[] clsBtns = new Button[3];
            Text[] clsLbls = new Text[3];
            Button[] compBtns = new Button[3];
            Text[] compLbls = new Text[3];
            float[] xs = { 0.20f, 0.50f, 0.80f };

            for (int i = 0; i < 3; i++)
            {
                clsBtns[i] = MakeBtn($"ClassBtn_{i}", win.transform, blueBtnSp, bluePressedSp, font, "", new Vector2(xs[i], 0.62f), new Vector2(380f, 210f), 21);
                clsLbls[i] = clsBtns[i].GetComponentInChildren<Text>();

                compBtns[i] = MakeBtn($"CompBtn_{i}", win.transform, specialSp, specialSp, font, "", new Vector2(xs[i], 0.25f), new Vector2(380f, 210f), 20, new Color(0.18f, 0.14f, 0.12f));
                compLbls[i] = compBtns[i].GetComponentInChildren<Text>();
            }

            ctrl.BindBarracks(root, closeBtn, goldTxt, clsBtns, clsLbls, compBtns, compLbls);
        }

        private static void BuildWorldMapModal(Transform parent, ExtraSystemsUI ctrl, Font font,
            Sprite woodTableSp, Sprite specialSp, Sprite ribbonYellowSp,
            Sprite blueBtnSp, Sprite bluePressedSp, Sprite redBtnSp, Sprite redPressedSp, Sprite whiteSp, Sprite iconClose)
        {
            GameObject root = MakeScrim("WorldMapModal", parent, whiteSp);
            GameObject win = MakePanel("WorldMapWindow", root.transform, woodTableSp, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1440f, 840f));

            GameObject hdr = MakePanel("MapRibbon", win.transform, ribbonYellowSp, new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(620f, 84f));
            MakeLocText("Title", hdr.transform, font, "map_title", 30, new Color(0.22f, 0.14f, 0.06f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 4), Vector2.zero, false);
            Button closeBtn = MakeIconBtn("MapClose", win.transform, redBtnSp, redPressedSp, iconClose, new Vector2(1386f, -48f), new Vector2(58f, 58f));

            GameObject mapArea = MakeRect("LargeMapArea", win.transform, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(1260f, 620f));
            Image ocean = mapArea.AddComponent<Image>();
            ocean.sprite = whiteSp;
            ocean.color = new Color(0.16f, 0.48f, 0.56f, 0.96f);

            // Island visual silhouettes on fullscreen map
            void AddBlob(string n, Vector2 wMin, Vector2 wMax, Color c)
            {
                Vector2 sz = new Vector2(1260f, 620f);
                float x0 = Mathf.InverseLerp(-50f, 50f, wMin.x) * sz.x - sz.x * 0.5f;
                float x1 = Mathf.InverseLerp(-50f, 50f, wMax.x) * sz.x - sz.x * 0.5f;
                float y0 = Mathf.InverseLerp(-40f, 40f, wMin.y) * sz.y - sz.y * 0.5f;
                float y1 = Mathf.InverseLerp(-40f, 40f, wMax.y) * sz.y - sz.y * 0.5f;
                GameObject b = MakeRect(n, mapArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), new Vector2(x1 - x0, y1 - y0));
                Image bi = b.AddComponent<Image>(); bi.sprite = whiteSp; bi.color = c; bi.raycastTarget = false;
            }
            AddBlob("B_E", new Vector2(14, -3), new Vector2(24, 3), new Color(0.55f, 0.72f, 0.36f));
            AddBlob("B_W", new Vector2(-24, -3), new Vector2(-14, 3), new Color(0.65f, 0.68f, 0.38f));
            AddBlob("B_N", new Vector2(-3, 8), new Vector2(3, 19), new Color(0.42f, 0.72f, 0.45f));
            AddBlob("B_S", new Vector2(-3, -19), new Vector2(3, -8), new Color(0.36f, 0.55f, 0.52f));
            AddBlob("I_Hub", new Vector2(-16, -10), new Vector2(16, 10), new Color(0.58f, 0.78f, 0.35f));
            AddBlob("I_East", new Vector2(22, -12), new Vector2(46, 12), new Color(0.38f, 0.72f, 0.38f));
            AddBlob("I_West", new Vector2(-46, -12), new Vector2(-22, 12), new Color(0.68f, 0.70f, 0.36f));
            AddBlob("I_North", new Vector2(-18, 18), new Vector2(18, 36), new Color(0.32f, 0.66f, 0.46f));
            AddBlob("I_South", new Vector2(-20, -36), new Vector2(20, -18), new Color(0.34f, 0.56f, 0.55f));

            // 5 Fast Travel Waypoint Buttons (hub, east, west, north, south)
            Vector2[] wpAnchors = { new Vector2(0.50f, 0.50f), new Vector2(0.84f, 0.50f), new Vector2(0.16f, 0.50f), new Vector2(0.50f, 0.84f), new Vector2(0.50f, 0.16f) };
            Button[] ftBtns = new Button[5];
            Text[] ftLbls = new Text[5];
            for (int i = 0; i < 5; i++)
            {
                ftBtns[i] = MakeBtn($"FT_{i}", mapArea.transform, i == 0 ? blueBtnSp : specialSp, i == 0 ? bluePressedSp : specialSp,
                    font, "", wpAnchors[i], new Vector2(260f, 76f), 19, i == 0 ? (Color?)null : new Color(0.18f, 0.14f, 0.12f));
                ftLbls[i] = ftBtns[i].GetComponentInChildren<Text>();
            }

            // Player Dot
            GameObject pDot = MakeRect("PlayerDot", mapArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f));
            Image pImg = pDot.AddComponent<Image>(); pImg.sprite = whiteSp; pImg.color = new Color(0.35f, 0.96f, 1f, 1f); pImg.raycastTarget = false;

            Text hintTxt = MakeText("MapHint", win.transform, font, "", 21, new Color(1f, 0.94f, 0.72f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1200f, 36f), true);

            ctrl.BindWorldMap(root, closeBtn, mapArea.GetComponent<RectTransform>(), pDot.GetComponent<RectTransform>(), ftBtns, ftLbls, hintTxt);
        }

        private static GameObject MakeScrim(string name, Transform parent, Sprite whiteSp)
        {
            GameObject root = MakeRect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image img = root.AddComponent<Image>();
            img.sprite = whiteSp;
            img.color = new Color(0.04f, 0.07f, 0.12f, 0.78f);
            return root;
        }

        private static GameObject MakePanel(string name, Transform parent, Sprite sp, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            GameObject go = MakeRect(name, parent, anchor, anchor, pos, size);
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            return go;
        }

        private static Button MakeBtn(string name, Transform parent, Sprite sp, Sprite pressedSp, Font font, string label, Vector2 anchor, Vector2 size, int fontSize, Color? textColor = null)
        {
            GameObject go = MakePanel(name, parent, sp, anchor, Vector2.zero, size);
            Button btn = go.AddComponent<Button>();
            if (pressedSp != null && pressedSp != sp)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState { pressedSprite = pressedSp, highlightedSprite = sp, selectedSprite = sp };
            }
            MakeText("Label", go.transform, font, label, fontSize, textColor ?? Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -12f), !textColor.HasValue);
            return btn;
        }

        private static Button MakeIconBtn(string name, Transform parent, Sprite bgSp, Sprite pressedSp, Sprite icoSp, Vector2 pos, Vector2 size)
        {
            GameObject go = MakeRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);
            Image bg = go.AddComponent<Image>(); bg.sprite = bgSp; bg.type = Image.Type.Sliced;
            Button btn = go.AddComponent<Button>();
            if (pressedSp != null && pressedSp != bgSp)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState { pressedSprite = pressedSp, highlightedSprite = bgSp };
            }
            GameObject ico = MakeRect("Icon", go.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14f, -14f));
            Image i = ico.AddComponent<Image>(); i.sprite = icoSp; i.preserveAspect = true; i.raycastTarget = false;
            return btn;
        }

        private static GameObject MakeRect(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return go;
        }

        private static Text MakeLocText(string name, Transform parent, Font font, string key, int size, Color color, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sizeDelta, bool outline)
        {
            Text t = MakeText(name, parent, font, key, size, color, align, aMin, aMax, pos, sizeDelta, outline);
            t.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return t;
        }

        private static Text MakeText(string name, Transform parent, Font font, string text, int size, Color color, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 pos, Vector2 sizeDelta, bool outline)
        {
            GameObject go = MakeRect(name, parent, aMin, aMax, pos, sizeDelta);
            Text t = go.AddComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.fontStyle = FontStyle.Bold;
            t.color = color; t.alignment = align; t.raycastTarget = false;
            if (outline)
            {
                Outline o = go.AddComponent<Outline>();
                o.effectColor = new Color(0.08f, 0.08f, 0.12f, 0.92f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }
    }
}
