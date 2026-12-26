using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TinySwordsARPG.UI;

namespace TinySwordsARPG.EditorTools
{
    public static class TinySwordsUiBuilder
    {
        private const string ArtRoot = "Assets/Art/TinySwords";
        private const string CompiledUiRoot = "Assets/Art/UI_Compiled";

        public static void BuildCompleteUiAndEventSystem()
        {
            Font uiFont = GetEditorSafeFont();
            Sprite paperSp = LoadSp($"{CompiledUiRoot}/UI_PaperPanel.png");
            Sprite specialSp = LoadSp($"{CompiledUiRoot}/UI_SpecialPanel.png");
            Sprite woodTableSp = LoadSp($"{CompiledUiRoot}/UI_WoodTable.png");
            Sprite woodSlotSp = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Wood Table/WoodTable_Slots.png");
            Sprite ribbonBlueSp = LoadSp($"{CompiledUiRoot}/UI_RibbonBlue.png");
            Sprite ribbonRedSp = LoadSp($"{CompiledUiRoot}/UI_RibbonRed.png");
            Sprite ribbonYellowSp = LoadSp($"{CompiledUiRoot}/UI_RibbonYellow.png");
            Sprite ribbonPurpleSp = LoadSp($"{CompiledUiRoot}/UI_RibbonPurple.png");
            Sprite blueBtnSp = LoadSp($"{CompiledUiRoot}/UI_BlueButton.png");
            Sprite bluePressedSp = LoadSp($"{CompiledUiRoot}/UI_BlueButton_Pressed.png");
            Sprite redBtnSp = LoadSp($"{CompiledUiRoot}/UI_RedButton.png");
            Sprite redPressedSp = LoadSp($"{CompiledUiRoot}/UI_RedButton_Pressed.png");
            Sprite barFrameSp = LoadSp($"{CompiledUiRoot}/UI_BarFrame.png");
            Sprite barRedSp = LoadSp($"{CompiledUiRoot}/UI_BarFill_Red.png");
            Sprite barGoldSp = LoadSp($"{CompiledUiRoot}/UI_BarFill_Gold.png");
            Sprite barBossSp = LoadSp($"{CompiledUiRoot}/UI_BarFill_Boss.png");
            Sprite whiteSp = LoadSp($"{CompiledUiRoot}/UI_SolidWhite.png");

            Sprite avatarSp = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Human Avatars/Avatars_01.png");
            Sprite iconCoin = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_03.png");
            Sprite iconMeat = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_04.png");
            Sprite iconSword = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_05.png");
            Sprite iconShield = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_06.png");
            Sprite iconClose = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_09.png");
            Sprite iconGear = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_10.png");
            Sprite iconInfo = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_11.png");
            Sprite iconMusic = LoadSp($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_12.png");

            GameObject canvasGo = new GameObject("GameCanvas");
            canvasGo.AddComponent<RuntimeCjkFontBootstrap>();
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // =================================================================
            // 1. HUD ROOT
            // =================================================================
            GameObject hudRoot = CreateRect("HUD_Root", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // --- TOP-LEFT: Hero Status Card (WoodTable frame) ---
            GameObject heroCard = CreateSlicedPanel("HeroCard", hudRoot.transform, woodTableSp,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(540f, 178f), new Vector2(0f, 1f));

            // Avatar slot
            GameObject avFrame = CreateSlicedPanel("AvatarSlot", heroCard.transform, specialSp,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(82f, 4f), new Vector2(114f, 114f), new Vector2(0.5f, 0.5f));
            GameObject avGo = CreateRect("AvatarImg", avFrame.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, -12f));
            Image avImg = avGo.AddComponent<Image>();
            avImg.sprite = avatarSp;
            avImg.preserveAspect = true;

            // Level + Gold header row
            Text levelTxt = CreateText("LevelBadge", heroCard.transform, uiFont, "LV.1", 26, FontStyle.Bold,
                new Color(1f, 0.92f, 0.45f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(204f, -38f), new Vector2(110f, 34f), true);

            GameObject coinIconGo = CreateRect("GoldIcon", heroCard.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(288f, -38f), new Vector2(32f, 32f));
            Image coinImg = coinIconGo.AddComponent<Image>();
            coinImg.sprite = iconCoin;
            coinImg.preserveAspect = true;

            Text goldTxt = CreateText("GoldText", heroCard.transform, uiFont, "45 G", 25, FontStyle.Bold,
                new Color(1f, 0.88f, 0.30f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(368f, -38f), new Vector2(120f, 34f), true);

            // Quick Quest, Bag & Pause buttons on HeroCard right edge
            Button hudQuestBtn = CreateIconButton("HudQuestBtn", heroCard.transform, specialSp, iconCoin, new Vector2(394f, -38f), new Vector2(44f, 44f));
            Button hudBagBtn = CreateIconButton("HudBagBtn", heroCard.transform, blueBtnSp, iconInfo, new Vector2(444f, -38f), new Vector2(44f, 44f));
            Button hudPauseBtn = CreateIconButton("HudPauseBtn", heroCard.transform, redBtnSp, iconGear, new Vector2(494f, -38f), new Vector2(44f, 44f));

            // Active Hero Class badge + Live Quest Tracker under HeroCard
            Text classBadgeTxt = CreateText("ClassBadge", heroCard.transform, uiFont, "Sword Warrior [C]", 16, FontStyle.Bold,
                new Color(0.65f, 0.92f, 1f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(240f, 22f), new Vector2(240f, 24f), true);

            GameObject qTrackRoot = CreateSlicedPanel("QuestTrackerCard", hudRoot.transform, paperSp,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -208f), new Vector2(340f, 108f), new Vector2(0f, 1f));
            Text qTrackTxt = CreateText("QuestTrackerText", qTrackRoot.transform, uiFont, "", 18, FontStyle.Bold,
                new Color(0.20f, 0.16f, 0.12f), TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-30f, -18f), false);

            // HP Bar
            GameObject hpFrame = CreateRect("HPBarFrame", heroCard.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -88f), new Vector2(362f, 44f));
            Image hpFrameImg = hpFrame.AddComponent<Image>();
            hpFrameImg.sprite = barFrameSp;
            hpFrameImg.type = Image.Type.Sliced;

            GameObject hpFillGo = CreateRect("HPFill", hpFrame.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            hpFillGo.GetComponent<RectTransform>().offsetMin = new Vector2(18f, 10f);
            hpFillGo.GetComponent<RectTransform>().offsetMax = new Vector2(-18f, -10f);
            Image hpFillImg = hpFillGo.AddComponent<Image>();
            hpFillImg.sprite = barRedSp;
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;

            Text hpValTxt = CreateText("HPValue", hpFrame.transform, uiFont, "130 / 130", 21, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // XP Bar
            GameObject xpBg = CreateRect("XPBarBg", heroCard.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(332f, -130f), new Vector2(356f, 20f));
            Image xpBgImg = xpBg.AddComponent<Image>();
            xpBgImg.sprite = whiteSp;
            xpBgImg.color = new Color(0.12f, 0.10f, 0.14f, 0.92f);

            GameObject xpFillGo = CreateRect("XPFill", xpBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            xpFillGo.GetComponent<RectTransform>().offsetMin = new Vector2(3f, 3f);
            xpFillGo.GetComponent<RectTransform>().offsetMax = new Vector2(-3f, -3f);
            Image xpFillImg = xpFillGo.AddComponent<Image>();
            xpFillImg.sprite = barGoldSp;
            xpFillImg.type = Image.Type.Filled;
            xpFillImg.fillMethod = Image.FillMethod.Horizontal;
            xpFillImg.fillAmount = 0f;

            // --- TOP-CENTER: Blue Ribbon Objective Banner + Boss Bar ---
            GameObject objRibbon = CreateSlicedPanel("ObjectiveRibbon", hudRoot.transform, ribbonBlueSp,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(620f, 78f), new Vector2(0.5f, 1f));
            Text objTxt = CreateText("ObjectiveText", objRibbon.transform, uiFont, "STRONGHOLDS CLEARED: 0 / 4", 24, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero, true);

            GameObject bossRoot = CreateRect("BossBarRoot", hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -142f), new Vector2(660f, 80f));
            Text bossNameTxt = CreateText("BossName", bossRoot.transform, uiFont, "BLACK LANCER COMMANDER", 24, FontStyle.Bold,
                new Color(1f, 0.88f, 0.42f), TextAnchor.UpperCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -14f), new Vector2(0f, 32f), true);
            GameObject bossFrame = CreateRect("BossFrame", bossRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(620f, 40f));
            Image bossFrameImg = bossFrame.AddComponent<Image>();
            bossFrameImg.sprite = barFrameSp;
            bossFrameImg.type = Image.Type.Sliced;
            GameObject bossFillGo = CreateRect("BossFill", bossFrame.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bossFillGo.GetComponent<RectTransform>().offsetMin = new Vector2(18f, 9f);
            bossFillGo.GetComponent<RectTransform>().offsetMax = new Vector2(-18f, -9f);
            Image bossFillImg = bossFillGo.AddComponent<Image>();
            bossFillImg.sprite = barBossSp;
            bossFillImg.type = Image.Type.Filled;
            bossFillImg.fillMethod = Image.FillMethod.Horizontal;

            // --- TOP-RIGHT: Live Open-World Minimap + Combo ---
            MinimapUI minimapComp = BuildMinimapWidget(hudRoot.transform, uiFont, woodTableSp, whiteSp);

            GameObject comboRoot = CreateRect("ComboBadge", hudRoot.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-170f, -296f), new Vector2(280f, 52f));
            Text comboTxt = CreateText("ComboText", comboRoot.transform, uiFont, "3x COMBO!", 34, FontStyle.Bold,
                new Color(1f, 0.86f, 0.25f), TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // --- BOTTOM-CENTER: Unified ARPG Action Hotbar (6 slots: 1, 2, SPACE, Q, B, M) ---
            GameObject hotbar = CreateSlicedPanel("ActionHotbar", hudRoot.transform, woodTableSp,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(720f, 114f), new Vector2(0.5f, 0f));

            Text meatCntTxt = CreateConsumableHotSlot(hotbar.transform, uiFont, woodSlotSp, iconMeat, "1", "MEAT", new Vector2(-275f, 0f));
            Text elixirCntTxt = CreateConsumableHotSlot(hotbar.transform, uiFont, woodSlotSp, iconMusic, "2", "ELIXIR", new Vector2(-165f, 0f));
            var (dashOverlay, dashStatus) = CreateHotbarSkillSlot(hotbar.transform, uiFont, blueBtnSp, whiteSp, iconShield, "SPACE", "DASH", new Vector2(-55f, 0f));
            var (spinOverlay, spinStatus) = CreateHotbarSkillSlot(hotbar.transform, uiFont, redBtnSp, whiteSp, iconSword, "Q", "CLEAVE", new Vector2(55f, 0f));
            Button hotbarBagBtn = CreateHotbarActionSlot(hotbar.transform, uiFont, specialSp, iconInfo, "B", "hud_bag", new Vector2(165f, 0f));
            Button hotbarMapBtn = CreateHotbarActionSlot(hotbar.transform, uiFont, specialSp, iconCoin, "M", "hud_map", new Vector2(275f, 0f));

            // NPC Interact Hint Pill (above hotbar)
            GameObject interactRoot = CreateSlicedPanel("InteractHint", hudRoot.transform, ribbonYellowSp,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 146f), new Vector2(460f, 62f), new Vector2(0.5f, 0f));
            Text interactTxt = CreateText("InteractText", interactRoot.transform, uiFont, "MERCHANT BARNABY · [F] OPEN SHOP", 21, FontStyle.Bold,
                new Color(0.18f, 0.12f, 0.06f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 3f), Vector2.zero, false);

            // =================================================================
            // 2. INVENTORY, SHOP, FORGE, QUESTS, BARRACKS & WORLD MAP MODALS
            // =================================================================
            InventoryShopUI invShopUi = canvasGo.AddComponent<InventoryShopUI>();
            BuildInventoryModal(canvasGo.transform, invShopUi, uiFont, woodTableSp, woodSlotSp, paperSp, specialSp, ribbonBlueSp, blueBtnSp, redBtnSp, whiteSp, avatarSp, iconCoin, iconClose);
            BuildShopModal(canvasGo.transform, invShopUi, uiFont, woodTableSp, woodSlotSp, paperSp, specialSp, ribbonYellowSp, blueBtnSp, redBtnSp, whiteSp, iconCoin, iconClose);
            TinySwordsExtraUiBuilder.BuildAllExtraModals(canvasGo.transform, uiFont, woodTableSp, woodSlotSp, paperSp, specialSp,
                ribbonBlueSp, ribbonRedSp, ribbonYellowSp, ribbonPurpleSp, blueBtnSp, bluePressedSp, redBtnSp, redPressedSp, whiteSp, iconClose);

            // =================================================================
            // 3. TITLE / PAUSE / SETTINGS / END OVERLAYS
            // =================================================================
            GameObject titlePanel = CreateRect("TitlePanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image titleScrim = titlePanel.AddComponent<Image>();
            titleScrim.sprite = whiteSp;
            titleScrim.color = new Color(0.05f, 0.10f, 0.16f, 0.44f);

            GameObject titleCard = CreateSlicedPanel("TitleBanner", titlePanel.transform, woodTableSp,
                new Vector2(0.5f, 0.69f), new Vector2(0.5f, 0.69f), Vector2.zero, new Vector2(920f, 248f), new Vector2(0.5f, 0.5f));
            CreateLocalizedText("GameTitle", titleCard.transform, uiFont, "game_title", 74, FontStyle.Bold,
                new Color(1f, 0.94f, 0.72f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(820f, 96f), true);

            GameObject subRibbon = CreateSlicedPanel("SubRibbon", titleCard.transform, ribbonBlueSp,
                new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(720f, 68f), new Vector2(0.5f, 0.5f));
            CreateLocalizedText("GameSubtitle", subRibbon.transform, uiFont, "game_subtitle", 23, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 3f), Vector2.zero, true);

            Button continueSaveBtn = CreateLocalizedButton("ContinueSaveButton", titlePanel.transform, blueBtnSp, uiFont, "btn_continue_save",
                new Vector2(0.5f, 0.45f), new Vector2(380f, 74f), 28);
            Button startBtn = CreateLocalizedButton("StartButton", titlePanel.transform, blueBtnSp, uiFont, "btn_enter_world",
                new Vector2(0.5f, 0.35f), new Vector2(380f, 76f), 28);
            Button titleSetBtn = CreateLocalizedButton("TitleSettingsButton", titlePanel.transform, specialSp, uiFont, "btn_settings",
                new Vector2(0.5f, 0.25f), new Vector2(310f, 60f), 23, new Color(0.18f, 0.16f, 0.14f));
            Button titleLangBtn = CreateStyledButton("TitleLangQuickBtn", titlePanel.transform, paperSp, uiFont, "语言：简体中文 / EN",
                new Vector2(0.5f, 0.17f), new Vector2(310f, 50f), 20, new Color(0.18f, 0.24f, 0.36f));
            Text titleLangLbl = titleLangBtn.GetComponentInChildren<Text>();
            Text promptTxt = CreateLocalizedText("TitlePrompt", titlePanel.transform, uiFont, "title_prompt", 20, FontStyle.Bold,
                new Color(0.96f, 0.95f, 0.88f, 0.90f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.09f), new Vector2(0.5f, 0.09f), Vector2.zero, new Vector2(1060f, 38f), true);

            // Pause Panel
            GameObject pausePanel = CreateRect("PausePanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image pauseScrim = pausePanel.AddComponent<Image>();
            pauseScrim.sprite = whiteSp;
            pauseScrim.color = new Color(0.05f, 0.08f, 0.13f, 0.72f);

            GameObject pauseBox = CreateSlicedPanel("PauseCard", pausePanel.transform, woodTableSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 600f), new Vector2(0.5f, 0.5f));
            GameObject pauseRib = CreateSlicedPanel("PauseRibbon", pauseBox.transform, ribbonBlueSp,
                new Vector2(0.5f, 0.90f), new Vector2(0.5f, 0.90f), Vector2.zero, new Vector2(380f, 70f), new Vector2(0.5f, 0.5f));
            CreateLocalizedText("PauseTitle", pauseRib.transform, uiFont, "paused_title", 32, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 3f), Vector2.zero, true);

            Button resumeBtn = CreateLocalizedButton("ResumeBtn", pauseBox.transform, blueBtnSp, uiFont, "btn_resume", new Vector2(0.5f, 0.72f), new Vector2(330f, 68f), 26);
            Button pauseSaveBtn = CreateLocalizedButton("PauseSaveBtn", pauseBox.transform, blueBtnSp, uiFont, "btn_save_game", new Vector2(0.5f, 0.58f), new Vector2(330f, 66f), 25);
            Button pauseSetBtn = CreateLocalizedButton("PauseSettingsBtn", pauseBox.transform, specialSp, uiFont, "btn_settings", new Vector2(0.5f, 0.44f), new Vector2(330f, 64f), 24, new Color(0.18f, 0.16f, 0.14f));
            Button pauseRestartBtn = CreateLocalizedButton("PauseRestartBtn", pauseBox.transform, specialSp, uiFont, "btn_restart_world", new Vector2(0.5f, 0.30f), new Vector2(330f, 64f), 24, new Color(0.18f, 0.16f, 0.14f));
            Button pauseTitleBtn = CreateLocalizedButton("PauseTitleBtn", pauseBox.transform, redBtnSp, uiFont, "btn_title_screen", new Vector2(0.5f, 0.16f), new Vector2(330f, 64f), 24);

            // Settings Panel (Language + Display Mode + Resolution + FPS Limit + Audio)
            GameObject settingsPanel = CreateRect("SettingsPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image setScrim = settingsPanel.AddComponent<Image>();
            setScrim.sprite = whiteSp;
            setScrim.color = new Color(0.05f, 0.08f, 0.13f, 0.76f);

            GameObject setBox = CreateSlicedPanel("SettingsCard", settingsPanel.transform, woodTableSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 740f), new Vector2(0.5f, 0.5f));
            GameObject setRib = CreateSlicedPanel("SettingsRibbon", setBox.transform, ribbonBlueSp,
                new Vector2(0.5f, 0.94f), new Vector2(0.5f, 0.94f), Vector2.zero, new Vector2(460f, 74f), new Vector2(0.5f, 0.5f));
            CreateLocalizedText("SettingsTitle", setRib.transform, uiFont, "settings_title", 32, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 3f), Vector2.zero, true);

            // Row 1: Language Toggle
            var (langBtn, langValTxt) = CreateToggleSettingRow(setBox.transform, uiFont, paperSp, blueBtnSp, "set_language", "简体中文", new Vector2(0f, 224f));
            // Row 2: Display Mode (Fullscreen / Windowed / Borderless)
            var (dispPrev, dispNext, dispValTxt) = CreateCycleSettingRow(setBox.transform, uiFont, paperSp, blueBtnSp, "set_display_mode", "WINDOWED", new Vector2(0f, 146f));
            // Row 3: Resolution
            var (resPrev, resNext, resValTxt) = CreateCycleSettingRow(setBox.transform, uiFont, paperSp, blueBtnSp, "set_resolution", "1280 x 720", new Vector2(0f, 68f));
            // Row 4: FPS Limit
            var (fpsPrev, fpsNext, fpsValTxt) = CreateCycleSettingRow(setBox.transform, uiFont, paperSp, blueBtnSp, "set_fps_limit", "60 FPS", new Vector2(0f, -10f));
            // Row 5 & 6: Audio Sliders
            var (musicSlider, musicValTxt) = CreateVolumeSlider(setBox.transform, uiFont, whiteSp, blueBtnSp, "set_music", new Vector2(0f, -100f));
            var (sfxSlider, sfxValTxt) = CreateVolumeSlider(setBox.transform, uiFont, whiteSp, redBtnSp, "set_sfx", new Vector2(0f, -182f));
            Button setBackBtn = CreateLocalizedButton("SettingsBackBtn", setBox.transform, blueBtnSp, uiFont, "btn_back", new Vector2(0.5f, 0.10f), new Vector2(280f, 70f), 26);

            // End Screen Panel
            GameObject endPanel = CreateRect("EndPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image endScrim = endPanel.AddComponent<Image>();
            endScrim.sprite = whiteSp;
            endScrim.color = new Color(0.05f, 0.08f, 0.13f, 0.78f);

            GameObject endBox = CreateSlicedPanel("EndCard", endPanel.transform, woodTableSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 560f), new Vector2(0.5f, 0.5f));
            GameObject endRib = CreateSlicedPanel("EndRibbon", endBox.transform, ribbonYellowSp,
                new Vector2(0.5f, 0.86f), new Vector2(0.5f, 0.86f), Vector2.zero, new Vector2(680f, 84f), new Vector2(0.5f, 0.5f));
            Text endTitleTxt = CreateText("EndTitle", endRib.transform, uiFont, "ARCHIPELAGO LIBERATED!", 38, FontStyle.Bold,
                new Color(1f, 0.94f, 0.45f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero, true);

            GameObject endStatsPaper = CreateSlicedPanel("EndStatsPaper", endBox.transform, paperSp,
                new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), Vector2.zero, new Vector2(680f, 230f), new Vector2(0.5f, 0.5f));
            Text endStatsTxt = CreateText("EndStats", endStatsPaper.transform, uiFont, "SCORE: 0", 26, FontStyle.Bold,
                new Color(0.18f, 0.15f, 0.14f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            Button endContinueBtn = CreateLocalizedButton("EndContinueBtn", endBox.transform, blueBtnSp, uiFont, "btn_free_roam", new Vector2(0.20f, 0.16f), new Vector2(220f, 74f), 24);
            Button endRestartBtn = CreateLocalizedButton("EndRestartBtn", endBox.transform, blueBtnSp, uiFont, "btn_new_run", new Vector2(0.50f, 0.16f), new Vector2(220f, 74f), 24);
            Button endTitleBtn = CreateLocalizedButton("EndTitleBtn", endBox.transform, redBtnSp, uiFont, "btn_title_short", new Vector2(0.80f, 0.16f), new Vector2(220f, 74f), 24);

            // Milestone Ribbon Toast + Flash + Fade
            GameObject toastRoot = CreateSlicedPanel("MilestoneToast", canvasGo.transform, ribbonRedSp,
                new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(820f, 90f), new Vector2(0.5f, 0.5f));
            Text toastTxt = CreateText("ToastText", toastRoot.transform, uiFont, "ZONE NAME", 30, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero, true);

            GameObject flashGo = CreateRect("ScreenFlashOverlay", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image flashImg = flashGo.AddComponent<Image>();
            flashImg.sprite = whiteSp;
            flashImg.color = new Color(1f, 0.9f, 0.4f, 0f);
            flashImg.raycastTarget = false;
            flashGo.SetActive(false);

            GameObject fadeGo = CreateRect("TransitionFadeOverlay", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image fadeImg = fadeGo.AddComponent<Image>();
            fadeImg.sprite = whiteSp;
            fadeImg.color = new Color(0.08f, 0.12f, 0.18f, 0f);
            fadeImg.raycastTarget = false;
            fadeGo.SetActive(false);

            // Wire GameHUD & GameShellUI
            GameHUD hud = canvasGo.AddComponent<GameHUD>();
            hud.BindReferences(hudRoot, hpFillImg, hpValTxt, xpFillImg, levelTxt, goldTxt, classBadgeTxt,
                hudBagBtn, hotbarBagBtn, hotbarMapBtn, hudQuestBtn, hudPauseBtn,
                qTrackRoot, qTrackTxt, meatCntTxt, elixirCntTxt,
                dashOverlay, dashStatus, spinOverlay, spinStatus,
                interactRoot, interactTxt, objTxt, bossRoot, bossNameTxt, bossFillImg,
                comboRoot, comboTxt);

            GameShellUI shell = canvasGo.AddComponent<GameShellUI>();
            shell.BindReferences(titlePanel, promptTxt, pausePanel, settingsPanel, endPanel,
                endTitleTxt, endStatsTxt, endContinueBtn, toastRoot, toastTxt, flashImg, fadeImg,
                langBtn, langValTxt,
                dispPrev, dispNext, dispValTxt,
                resPrev, resNext, resValTxt,
                fpsPrev, fpsNext, fpsValTxt,
                musicSlider, sfxSlider, musicValTxt, sfxValTxt,
                startBtn, continueSaveBtn, titleSetBtn, titleLangBtn, titleLangLbl,
                resumeBtn, pauseSaveBtn, pauseSetBtn, pauseRestartBtn, pauseTitleBtn, setBackBtn,
                endRestartBtn, endTitleBtn);

            // EventSystem
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static MinimapUI BuildMinimapWidget(Transform parent, Font font, Sprite woodTableSp, Sprite whiteSp)
        {
            GameObject frame = CreateSlicedPanel("MinimapFrame", parent, woodTableSp,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -20f), new Vector2(286f, 260f), new Vector2(1f, 1f));

            // Ocean background area
            GameObject mapArea = CreateRect("MapArea", frame.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -114f), new Vector2(236f, 186f));
            Image ocean = mapArea.AddComponent<Image>();
            ocean.sprite = whiteSp;
            ocean.color = new Color(0.18f, 0.50f, 0.58f, 0.96f);

            // 5 Island silhouettes + connecting bridges drawn proportionally to [-50..50, -40..40]
            void AddIslandBlob(string n, Vector2 wMin, Vector2 wMax, Color c)
            {
                Vector2 sz = new Vector2(236f, 186f);
                float x0 = Mathf.InverseLerp(-50f, 50f, wMin.x) * sz.x - sz.x * 0.5f;
                float x1 = Mathf.InverseLerp(-50f, 50f, wMax.x) * sz.x - sz.x * 0.5f;
                float y0 = Mathf.InverseLerp(-40f, 40f, wMin.y) * sz.y - sz.y * 0.5f;
                float y1 = Mathf.InverseLerp(-40f, 40f, wMax.y) * sz.y - sz.y * 0.5f;
                GameObject b = CreateRect(n, mapArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f), new Vector2(x1 - x0, y1 - y0));
                Image bi = b.AddComponent<Image>();
                bi.sprite = whiteSp;
                bi.color = c;
                bi.raycastTarget = false;
            }

            // Bridges
            AddIslandBlob("Bridge_E", new Vector2(14f, -3f), new Vector2(24f, 3f), new Color(0.55f, 0.72f, 0.36f));
            AddIslandBlob("Bridge_W", new Vector2(-24f, -3f), new Vector2(-14f, 3f), new Color(0.65f, 0.68f, 0.38f));
            AddIslandBlob("Bridge_N", new Vector2(-3f, 8f), new Vector2(3f, 19f), new Color(0.42f, 0.72f, 0.45f));
            AddIslandBlob("Bridge_S", new Vector2(-3f, -19f), new Vector2(3f, -8f), new Color(0.36f, 0.55f, 0.52f));

            // 5 Biome Islands
            AddIslandBlob("Island_Hub", new Vector2(-16f, -10f), new Vector2(16f, 10f), new Color(0.58f, 0.78f, 0.35f));
            AddIslandBlob("Island_East", new Vector2(22f, -12f), new Vector2(46f, 12f), new Color(0.38f, 0.72f, 0.38f));
            AddIslandBlob("Island_West", new Vector2(-46f, -12f), new Vector2(-22f, 12f), new Color(0.68f, 0.70f, 0.36f));
            AddIslandBlob("Island_North", new Vector2(-18f, 18f), new Vector2(18f, 36f), new Color(0.32f, 0.66f, 0.46f));
            AddIslandBlob("Island_South", new Vector2(-20f, -36f), new Vector2(20f, -18f), new Color(0.34f, 0.56f, 0.55f));

            // Merchant & Healer static pins in Center Hub
            GameObject shopPin = CreateRect("ShopPin", mapArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-16f, 8f), new Vector2(8f, 8f));
            Image spImg = shopPin.AddComponent<Image>(); spImg.sprite = whiteSp; spImg.color = new Color(1f, 0.85f, 0.18f); spImg.raycastTarget = false;

            GameObject healPin = CreateRect("HealPin", mapArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 8f), new Vector2(8f, 8f));
            Image hpImg = healPin.AddComponent<Image>(); hpImg.sprite = whiteSp; hpImg.color = new Color(0.35f, 1f, 0.55f); hpImg.raycastTarget = false;

            // Player dot
            GameObject pDot = CreateRect("PlayerDot", mapArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f));
            Image pImg = pDot.AddComponent<Image>();
            pImg.sprite = whiteSp;
            pImg.color = new Color(0.35f, 0.92f, 1f, 1f);
            pImg.raycastTarget = false;

            Text zoneTxt = CreateText("ZoneLabel", frame.transform, font, "BLUE BASTION SANCTUARY", 16, FontStyle.Bold,
                new Color(1f, 0.95f, 0.78f), TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 26f), new Vector2(-24f, 30f), true);

            MinimapUI comp = frame.AddComponent<MinimapUI>();
            comp.BindReferences(mapArea.GetComponent<RectTransform>(), pDot.GetComponent<RectTransform>(), zoneTxt, whiteSp);
            return comp;
        }

        private static void BuildInventoryModal(
            Transform parent, InventoryShopUI controller, Font font,
            Sprite woodTableSp, Sprite woodSlotSp, Sprite paperSp, Sprite specialSp, Sprite ribbonBlueSp,
            Sprite blueBtnSp, Sprite redBtnSp, Sprite whiteSp, Sprite avatarSp, Sprite iconCoin, Sprite iconClose)
        {
            GameObject root = CreateRect("InventoryModal", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image scrim = root.AddComponent<Image>();
            scrim.sprite = whiteSp;
            scrim.color = new Color(0.04f, 0.07f, 0.12f, 0.76f);

            GameObject win = CreateSlicedPanel("BagWindow", root.transform, woodTableSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1460f, 820f), new Vector2(0.5f, 0.5f));

            // Header Ribbon
            GameObject hdr = CreateSlicedPanel("BagRibbon", win.transform, ribbonBlueSp,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(560f, 86f), new Vector2(0.5f, 0.5f));
            CreateLocalizedText("BagTitle", hdr.transform, font, "bag_title", 30, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero, true);

            Button closeBtn = CreateIconButton("BagCloseBtn", win.transform, redBtnSp, iconClose, new Vector2(1408f, -48f), new Vector2(60f, 60f));

            // Gold badge
            GameObject goldPill = CreateSlicedPanel("BagGoldPill", win.transform, paperSp,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(54f, -54f), new Vector2(220f, 54f), new Vector2(0f, 0.5f));
            GameObject cImgGo = CreateRect("Coin", goldPill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(32f, 32f));
            Image cImg = cImgGo.AddComponent<Image>(); cImg.sprite = iconCoin; cImg.preserveAspect = true;
            Text bagGoldTxt = CreateText("BagGoldTxt", goldPill.transform, font, "45 G", 24, FontStyle.Bold,
                new Color(0.62f, 0.36f, 0.04f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(62f, 0f), new Vector2(-70f, 0f), false);

            // --- LEFT COLUMN: Hero & Equipped Gear ---
            GameObject leftCol = CreateSlicedPanel("HeroColumn", win.transform, paperSp,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, -18f), new Vector2(356f, 646f), new Vector2(0f, 0.5f));

            GameObject avGo = CreateRect("HeroAvatar", leftCol.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(118f, 118f));
            Image avI = avGo.AddComponent<Image>(); avI.sprite = avatarSp; avI.preserveAspect = true;

            Text statsTxt = CreateText("HeroStats", leftCol.transform, font, "HERO LV.1", 21, FontStyle.Bold,
                new Color(0.18f, 0.16f, 0.14f), TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -238f), new Vector2(290f, 172f), false);

            var (eqWBtn, eqWIcon, eqWLbl) = CreateEquipRow(leftCol.transform, font, woodSlotSp, "eq_weapon", new Vector2(0f, -108f));
            var (eqSBtn, eqSIcon, eqSLbl) = CreateEquipRow(leftCol.transform, font, woodSlotSp, "eq_shield", new Vector2(0f, -196f));
            var (eqABtn, eqAIcon, eqALbl) = CreateEquipRow(leftCol.transform, font, woodSlotSp, "eq_charm", new Vector2(0f, -284f));

            // --- CENTER COLUMN: 5x4 Backpack Grid ---
            GameObject gridHost = CreateRect("BagGridHost", win.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-38f, -8f), new Vector2(560f, 540f));
            Button[] slotBtns = new Button[20];
            Image[] slotRims = new Image[20];
            Image[] slotIcons = new Image[20];
            Text[] slotCounts = new Text[20];

            for (int i = 0; i < 20; i++)
            {
                int col = i % 5;
                int row = i / 5;
                float px = -216f + col * 108f;
                float py = 166f - row * 112f;

                GameObject rimGo = CreateRect($"BagSlot_{i}", gridHost.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(px, py), new Vector2(98f, 98f));
                Image rimImg = rimGo.AddComponent<Image>();
                rimImg.sprite = whiteSp;
                rimImg.color = new Color(0.28f, 0.22f, 0.18f, 0.8f);
                Button btn = rimGo.AddComponent<Button>();

                GameObject inner = CreateRect("Inner", rimGo.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f));
                Image innerImg = inner.AddComponent<Image>();
                innerImg.sprite = woodSlotSp;
                innerImg.raycastTarget = false;

                GameObject icoGo = CreateRect("Icon", inner.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-16f, -16f));
                Image icoImg = icoGo.AddComponent<Image>();
                icoImg.preserveAspect = true;
                icoImg.raycastTarget = false;
                icoImg.enabled = false;

                Text cntTxt = CreateText("Count", inner.transform, font, "", 20, FontStyle.Bold,
                    Color.white, TextAnchor.LowerRight, Vector2.zero, Vector2.one, new Vector2(-4f, 2f), new Vector2(-8f, -4f), true);

                slotBtns[i] = btn;
                slotRims[i] = rimImg;
                slotIcons[i] = icoImg;
                slotCounts[i] = cntTxt;
            }

            // --- RIGHT COLUMN: Item Inspector ---
            GameObject rightCol = CreateSlicedPanel("DetailColumn", win.transform, specialSp,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-48f, -18f), new Vector2(396f, 646f), new Vector2(1f, 0.5f));

            GameObject detBox = CreateRect("DetailIconBox", rightCol.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -92f), new Vector2(114f, 114f));
            Image detBoxImg = detBox.AddComponent<Image>(); detBoxImg.sprite = woodSlotSp;
            GameObject detIcoGo = CreateRect("Icon", detBox.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -18f));
            Image detIcon = detIcoGo.AddComponent<Image>(); detIcon.preserveAspect = true; detIcon.enabled = false;

            Text detName = CreateText("DetailName", rightCol.transform, font, "SELECT AN ITEM", 26, FontStyle.Bold,
                new Color(0.20f, 0.16f, 0.12f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -182f), new Vector2(340f, 44f), true);
            Text detMeta = CreateText("DetailMeta", rightCol.transform, font, "", 17, FontStyle.Bold,
                new Color(0.45f, 0.36f, 0.28f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(340f, 34f), false);
            Text detStats = CreateText("DetailStats", rightCol.transform, font, "", 20, FontStyle.Bold,
                new Color(0.14f, 0.42f, 0.22f), TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -312f), new Vector2(320f, 140f), false);
            Text detDesc = CreateText("DetailDesc", rightCol.transform, font, "", 18, FontStyle.Normal,
                new Color(0.24f, 0.20f, 0.18f), TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -448f), new Vector2(320f, 108f), false);

            Button actBtn = CreateStyledButton("BagActionBtn", rightCol.transform, blueBtnSp, font, "EQUIP / USE", new Vector2(0.5f, 0.18f), new Vector2(300f, 68f), 24);
            Text actLbl = actBtn.GetComponentInChildren<Text>();
            Button dropBtn = CreateLocalizedButton("BagDropBtn", rightCol.transform, redBtnSp, font, "btn_drop", new Vector2(0.5f, 0.07f), new Vector2(180f, 50f), 20);

            Text feedbackTxt = CreateText("BagFeedback", win.transform, font, "", 22, FontStyle.Bold,
                new Color(1f, 0.92f, 0.45f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(760f, 36f), true);

            controller.BindBagReferences(root, closeBtn, bagGoldTxt, statsTxt,
                eqWBtn, eqWIcon, eqWLbl, eqSBtn, eqSIcon, eqSLbl, eqABtn, eqAIcon, eqALbl,
                slotBtns, slotRims, slotIcons, slotCounts,
                detIcon, detName, detMeta, detStats, detDesc, actBtn, actLbl, dropBtn, feedbackTxt);
        }

        private static void BuildShopModal(
            Transform parent, InventoryShopUI controller, Font font,
            Sprite woodTableSp, Sprite woodSlotSp, Sprite paperSp, Sprite specialSp, Sprite ribbonYellowSp,
            Sprite blueBtnSp, Sprite redBtnSp, Sprite whiteSp, Sprite iconCoin, Sprite iconClose)
        {
            GameObject root = CreateRect("ShopModal", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image scrim = root.AddComponent<Image>();
            scrim.sprite = whiteSp;
            scrim.color = new Color(0.04f, 0.07f, 0.12f, 0.76f);

            GameObject win = CreateSlicedPanel("ShopWindow", root.transform, woodTableSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1460f, 820f), new Vector2(0.5f, 0.5f));

            GameObject hdr = CreateSlicedPanel("ShopRibbon", win.transform, ribbonYellowSp,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(580f, 86f), new Vector2(0.5f, 0.5f));
            CreateLocalizedText("ShopTitle", hdr.transform, font, "shop_title", 29, FontStyle.Bold,
                new Color(0.22f, 0.14f, 0.06f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0f, 4f), Vector2.zero, false);

            Button closeBtn = CreateIconButton("ShopCloseBtn", win.transform, redBtnSp, iconClose, new Vector2(1408f, -48f), new Vector2(60f, 60f));

            // Top Toolbar: Tabs + Sell Materials + Gold
            Button buyTab = CreateLocalizedButton("BuyTabBtn", win.transform, blueBtnSp, font, "shop_tab_buy", new Vector2(0.14f, 0.88f), new Vector2(210f, 58f), 22);
            Button sellTab = CreateLocalizedButton("SellTabBtn", win.transform, specialSp, font, "shop_tab_sell", new Vector2(0.30f, 0.88f), new Vector2(210f, 58f), 22, new Color(0.18f, 0.14f, 0.12f));
            Button sellAllMat = CreateLocalizedButton("SellAllMatBtn", win.transform, redBtnSp, font, "shop_sell_all", new Vector2(0.50f, 0.88f), new Vector2(290f, 58f), 20);

            GameObject goldPill = CreateSlicedPanel("ShopGoldPill", win.transform, paperSp,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -98f), new Vector2(300f, 56f), new Vector2(1f, 0.5f));
            GameObject cImgGo = CreateRect("Coin", goldPill.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(32f, 32f));
            Image cImg = cImgGo.AddComponent<Image>(); cImg.sprite = iconCoin; cImg.preserveAspect = true;
            Text shopGoldTxt = CreateText("ShopGoldTxt", goldPill.transform, font, "YOUR GOLD: 45 G", 22, FontStyle.Bold,
                new Color(0.62f, 0.36f, 0.04f), TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(58f, 0f), new Vector2(-66f, 0f), false);

            // Left Stock Grid (2 columns x 5 rows = 10 entries)
            GameObject listHost = CreateRect("ShopGridHost", win.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(495f, -38f), new Vector2(890f, 580f));
            Button[] entryBtns = new Button[10];
            Image[] entryRims = new Image[10];
            Image[] entryIcons = new Image[10];
            Text[] entryNames = new Text[10];
            Text[] entryPrices = new Text[10];

            for (int i = 0; i < 10; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float px = -222f + col * 444f;
                float py = 224f - row * 112f;

                GameObject card = CreateRect($"ShopEntry_{i}", listHost.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(px, py), new Vector2(424f, 98f));
                Image rim = card.AddComponent<Image>();
                rim.sprite = whiteSp;
                rim.color = new Color(0.26f, 0.20f, 0.16f, 0.85f);
                Button btn = card.AddComponent<Button>();

                GameObject bg = CreateRect("BG", card.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-8f, -8f));
                Image bgImg = bg.AddComponent<Image>();
                bgImg.sprite = woodSlotSp;
                bgImg.raycastTarget = false;

                GameObject icoGo = CreateRect("Icon", bg.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(48f, 0f), new Vector2(68f, 68f));
                Image ico = icoGo.AddComponent<Image>();
                ico.preserveAspect = true;
                ico.raycastTarget = false;

                Text nameTxt = CreateText("Name", bg.transform, font, "Item", 21, FontStyle.Bold,
                    Color.white, TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(54f, 14f), new Vector2(-118f, 34f), true);
                Text priceTxt = CreateText("Price", bg.transform, font, "50 G", 20, FontStyle.Bold,
                    new Color(1f, 0.88f, 0.35f), TextAnchor.MiddleLeft, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(54f, -18f), new Vector2(-118f, 30f), true);

                entryBtns[i] = btn;
                entryRims[i] = rim;
                entryIcons[i] = ico;
                entryNames[i] = nameTxt;
                entryPrices[i] = priceTxt;
            }

            // Right Detail Card
            GameObject rightCol = CreateSlicedPanel("ShopDetailCol", win.transform, specialSp,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-48f, -38f), new Vector2(416f, 580f), new Vector2(1f, 0.5f));

            GameObject detBox = CreateRect("ShopDetailIconBox", rightCol.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(114f, 114f));
            Image detBoxImg = detBox.AddComponent<Image>(); detBoxImg.sprite = woodSlotSp;
            GameObject detIcoGo = CreateRect("Icon", detBox.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-18f, -18f));
            Image detIcon = detIcoGo.AddComponent<Image>(); detIcon.preserveAspect = true; detIcon.enabled = false;

            Text detName = CreateText("ShopDetName", rightCol.transform, font, "MERCHANT BARNABY", 26, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -172f), new Vector2(360f, 44f), true);
            Text detMeta = CreateText("ShopDetMeta", rightCol.transform, font, "", 17, FontStyle.Bold,
                new Color(0.45f, 0.36f, 0.28f), TextAnchor.MiddleCenter, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(360f, 30f), false);
            Text detStats = CreateText("ShopDetStats", rightCol.transform, font, "", 20, FontStyle.Bold,
                new Color(0.14f, 0.42f, 0.22f), TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -296f), new Vector2(340f, 134f), false);
            Text detDesc = CreateText("ShopDetDesc", rightCol.transform, font, "", 18, FontStyle.Normal,
                new Color(0.24f, 0.20f, 0.18f), TextAnchor.UpperLeft, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -424f), new Vector2(340f, 100f), false);

            Button confirmBtn = CreateStyledButton("ShopConfirmBtn", rightCol.transform, blueBtnSp, font, "BUY", new Vector2(0.5f, 0.11f), new Vector2(320f, 74f), 25);
            Text confirmLbl = confirmBtn.GetComponentInChildren<Text>();

            Text feedbackTxt = CreateText("ShopFeedback", win.transform, font, "", 22, FontStyle.Bold,
                new Color(1f, 0.92f, 0.45f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(780f, 36f), true);

            controller.BindShopReferences(root, closeBtn, shopGoldTxt, buyTab, sellTab, sellAllMat,
                entryBtns, entryRims, entryIcons, entryNames, entryPrices,
                detIcon, detName, detMeta, detStats, detDesc, confirmBtn, confirmLbl, feedbackTxt);
        }

        private static (Button btn, Image icon, Text lbl) CreateEquipRow(Transform parent, Font font, Sprite slotSp, string tagKey, Vector2 pos)
        {
            GameObject row = CreateRect($"Equip_{tagKey}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(304f, 76f));
            Image bg = row.AddComponent<Image>();
            bg.sprite = slotSp;
            Button btn = row.AddComponent<Button>();

            GameObject icoGo = CreateRect("Icon", row.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(54f, 54f));
            Image ico = icoGo.AddComponent<Image>(); ico.preserveAspect = true; ico.raycastTarget = false; ico.enabled = false;

            CreateLocalizedText("Tag", row.transform, font, tagKey, 14, FontStyle.Bold,
                new Color(0.85f, 0.82f, 0.72f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(76f, -10f), new Vector2(-84f, 22f), false);
            Text lbl = CreateText("ItemName", row.transform, font, "", 19, FontStyle.Bold,
                Color.white, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(76f, 12f), new Vector2(-84f, 32f), true);
            return (btn, ico, lbl);
        }

        private static Text CreateConsumableHotSlot(Transform parent, Font font, Sprite slotSp, Sprite iconSp, string key, string label, Vector2 pos)
        {
            GameObject card = CreateRect($"HotSlot_{label}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(92f, 84f));
            Image bg = card.AddComponent<Image>(); bg.sprite = slotSp;

            GameObject icoGo = CreateRect("Icon", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(46f, 46f));
            Image ico = icoGo.AddComponent<Image>(); ico.sprite = iconSp; ico.preserveAspect = true; ico.raycastTarget = false;

            CreateText("Key", card.transform, font, key, 17, FontStyle.Bold,
                new Color(1f, 0.92f, 0.45f), TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(6f, -4f), new Vector2(-10f, -6f), true);
            return CreateText("Count", card.transform, font, "x0", 18, FontStyle.Bold,
                Color.white, TextAnchor.LowerRight, Vector2.zero, Vector2.one, new Vector2(-6f, 4f), new Vector2(-10f, -6f), true);
        }

        private static (Image cd, Text status) CreateHotbarSkillSlot(Transform parent, Font font, Sprite btnSp, Sprite whiteSp, Sprite iconSp, string key, string label, Vector2 pos)
        {
            GameObject card = CreateSlicedPanel($"Skill_{label}", parent, btnSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(94f, 84f), new Vector2(0.5f, 0.5f));

            GameObject icoGo = CreateRect("Icon", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(42f, 42f));
            Image ico = icoGo.AddComponent<Image>(); ico.sprite = iconSp; ico.preserveAspect = true; ico.raycastTarget = false;

            CreateText("Key", card.transform, font, key, 15, FontStyle.Bold,
                new Color(1f, 0.93f, 0.52f), TextAnchor.UpperCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -6f), new Vector2(0f, 22f), true);

            GameObject cdGo = CreateRect("CooldownMask", card.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f, -12f));
            Image cdImg = cdGo.AddComponent<Image>();
            cdImg.sprite = whiteSp;
            cdImg.color = new Color(0.06f, 0.08f, 0.14f, 0.72f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Vertical;
            cdImg.fillOrigin = 0;
            cdImg.fillAmount = 0f;

            Text status = CreateText("Status", card.transform, font, "READY", 14, FontStyle.Bold,
                new Color(0.85f, 1f, 0.85f), TextAnchor.LowerCenter, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(0f, 22f), true);
            return (cdImg, status);
        }

        private static Button CreateHotbarActionSlot(Transform parent, Font font, Sprite panelSp, Sprite iconSp, string key, string labelKey, Vector2 pos)
        {
            GameObject card = CreateSlicedPanel($"Action_{labelKey}", parent, panelSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(94f, 84f), new Vector2(0.5f, 0.5f));
            Button btn = card.AddComponent<Button>();

            GameObject icoGo = CreateRect("Icon", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), new Vector2(40f, 40f));
            Image ico = icoGo.AddComponent<Image>(); ico.sprite = iconSp; ico.preserveAspect = true; ico.raycastTarget = false;

            CreateText("Key", card.transform, font, key, 15, FontStyle.Bold,
                new Color(0.22f, 0.18f, 0.12f), TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(10f, -6f), new Vector2(-14f, -10f), false);
            CreateLocalizedText("Lbl", card.transform, font, labelKey, 15, FontStyle.Bold,
                new Color(0.20f, 0.16f, 0.12f), TextAnchor.LowerCenter, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 8f), new Vector2(0f, 22f), false);
            return btn;
        }

        private static Button CreateIconButton(string name, Transform parent, Sprite bgSp, Sprite iconSp, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = CreateSlicedPanel(name, parent, bgSp, new Vector2(0f, 1f), new Vector2(0f, 1f), anchoredPos, size, new Vector2(0.5f, 0.5f));
            Button btn = go.AddComponent<Button>();
            GameObject ico = CreateRect("Icon", go.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-14f, -14f));
            Image img = ico.AddComponent<Image>();
            img.sprite = iconSp;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return btn;
        }

        private static (Button btn, Text valTxt) CreateToggleSettingRow(Transform parent, Font font, Sprite paperSp, Sprite btnSp, string labelKey, string initialVal, Vector2 centerPos)
        {
            GameObject row = CreateRect($"Row_{labelKey}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, new Vector2(740f, 62f));
            CreateLocalizedText("Label", row.transform, font, labelKey, 23, FontStyle.Bold,
                new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero, true);

            GameObject btnGo = CreateSlicedPanel("ToggleBtn", row.transform, btnSp, new Vector2(0.73f, 0.5f), new Vector2(0.73f, 0.5f), Vector2.zero, new Vector2(360f, 56f), new Vector2(0.5f, 0.5f));
            Button btn = btnGo.AddComponent<Button>();
            Text valTxt = CreateText("Value", btnGo.transform, font, initialVal, 23, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
            return (btn, valTxt);
        }

        private static (Button prevBtn, Button nextBtn, Text valTxt) CreateCycleSettingRow(Transform parent, Font font, Sprite paperSp, Sprite btnSp, string labelKey, string initialVal, Vector2 centerPos)
        {
            GameObject row = CreateRect($"Row_{labelKey}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, new Vector2(740f, 62f));
            CreateLocalizedText("Label", row.transform, font, labelKey, 23, FontStyle.Bold,
                new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleLeft, new Vector2(0f, 0f), new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero, true);

            Button prev = CreateStyledButton("PrevBtn", row.transform, btnSp, font, "<", new Vector2(0.52f, 0.5f), new Vector2(58f, 54f), 26);
            GameObject valBox = CreateSlicedPanel("ValBox", row.transform, paperSp, new Vector2(0.73f, 0.5f), new Vector2(0.73f, 0.5f), Vector2.zero, new Vector2(236f, 52f), new Vector2(0.5f, 0.5f));
            Text valTxt = CreateText("Value", valBox.transform, font, initialVal, 22, FontStyle.Bold,
                new Color(0.18f, 0.16f, 0.14f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);
            Button next = CreateStyledButton("NextBtn", row.transform, btnSp, font, ">", new Vector2(0.94f, 0.5f), new Vector2(58f, 54f), 26);
            return (prev, next, valTxt);
        }

        private static (Slider slider, Text valueTxt) CreateVolumeSlider(Transform parent, Font font, Sprite whiteSp, Sprite fillSp, string labelKey, Vector2 centerPos)
        {
            GameObject row = CreateRect($"Row_{labelKey}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, new Vector2(740f, 64f));
            CreateLocalizedText("Label", row.transform, font, labelKey, 23, FontStyle.Bold,
                new Color(1f, 0.95f, 0.85f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0.75f, 1f), Vector2.zero, new Vector2(0f, 32f), true);
            Text valTxt = CreateText("Value", row.transform, font, "80%", 23, FontStyle.Bold,
                new Color(1f, 0.88f, 0.40f), TextAnchor.UpperRight, new Vector2(0.75f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 32f), true);

            GameObject sliderGo = CreateRect("Slider", row.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), new Vector2(0f, 26f));
            Slider s = sliderGo.AddComponent<Slider>();
            s.minValue = 0f; s.maxValue = 1f; s.value = 0.75f;

            GameObject bg = CreateRect("Background", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image bgImg = bg.AddComponent<Image>(); bgImg.sprite = whiteSp; bgImg.color = new Color(0.14f, 0.12f, 0.16f, 0.9f);

            GameObject fillArea = CreateRect("FillArea", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject fill = CreateRect("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image fillImg = fill.AddComponent<Image>(); fillImg.sprite = fillSp; fillImg.type = Image.Type.Sliced;

            GameObject handleArea = CreateRect("HandleSlideArea", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject handle = CreateRect("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 36f));
            Image handleImg = handle.AddComponent<Image>(); handleImg.sprite = whiteSp; handleImg.color = new Color(1f, 0.94f, 0.78f, 1f);

            s.fillRect = fill.GetComponent<RectTransform>();
            s.handleRect = handle.GetComponent<RectTransform>();
            s.targetGraphic = handleImg;
            return (s, valTxt);
        }

        private static GameObject CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;
            return go;
        }

        private static GameObject CreateSlicedPanel(string name, Transform parent, Sprite sp, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, Vector2 pivot)
        {
            GameObject go = CreateRect(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta);
            go.GetComponent<RectTransform>().pivot = pivot;
            Image img = go.AddComponent<Image>();
            img.sprite = sp;
            img.type = Image.Type.Sliced;
            return go;
        }

        private static Button CreateStyledButton(string name, Transform parent, Sprite sp, Font font, string label, Vector2 anchor, Vector2 size, int fontSize, Color? textColor = null)
        {
            GameObject go = CreateSlicedPanel(name, parent, sp, anchor, anchor, Vector2.zero, size, new Vector2(0.5f, 0.5f));
            Button btn = go.AddComponent<Button>();
            Sprite pressedSp = null;
            if (sp != null && sp.name == "UI_BlueButton") pressedSp = LoadSp($"{CompiledUiRoot}/UI_BlueButton_Pressed.png");
            else if (sp != null && sp.name == "UI_RedButton") pressedSp = LoadSp($"{CompiledUiRoot}/UI_RedButton_Pressed.png");

            if (pressedSp != null)
            {
                btn.transition = Selectable.Transition.SpriteSwap;
                btn.spriteState = new SpriteState { pressedSprite = pressedSp, highlightedSprite = sp, selectedSprite = sp };
            }
            else
            {
                ColorBlock cb = btn.colors;
                cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
                cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
                btn.colors = cb;
            }

            CreateText("Label", go.transform, font, label, fontSize, FontStyle.Bold,
                textColor ?? Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, !textColor.HasValue);
            return btn;
        }

        private static Button CreateLocalizedButton(string name, Transform parent, Sprite sp, Font font, string labelKey, Vector2 anchor, Vector2 size, int fontSize, Color? textColor = null)
        {
            Button btn = CreateStyledButton(name, parent, sp, font, labelKey, anchor, size, fontSize, textColor);
            Text t = btn.GetComponentInChildren<Text>();
            if (t != null) t.gameObject.AddComponent<LocalizedText>().SetKey(labelKey);
            return btn;
        }

        private static Text CreateLocalizedText(string name, Transform parent, Font font, string key, int size, FontStyle style, Color color, TextAnchor align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, bool addOutline)
        {
            Text txt = CreateText(name, parent, font, key, size, style, color, align, anchorMin, anchorMax, anchoredPos, sizeDelta, addOutline);
            txt.gameObject.AddComponent<LocalizedText>().SetKey(key);
            return txt;
        }

        private static Text CreateText(string name, Transform parent, Font font, string content, int size, FontStyle style, Color color, TextAnchor align,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, bool addOutline)
        {
            GameObject go = CreateRect(name, parent, anchorMin, anchorMax, anchoredPos, sizeDelta);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = size;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = align;
            txt.raycastTarget = false;
            if (addOutline)
            {
                Outline o = go.AddComponent<Outline>();
                o.effectColor = new Color(0.08f, 0.08f, 0.12f, 0.92f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        private static Sprite LoadSp(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static Font GetEditorSafeFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }
    }
}
