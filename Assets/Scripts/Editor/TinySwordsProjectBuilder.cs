using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.Player;
using TinySwordsARPG.UI;
using TinySwordsARPG.World;

namespace TinySwordsARPG.EditorTools
{
    public static class TinySwordsProjectBuilder
    {
        private const string ArtRoot = "Assets/Art/TinySwords";
        private const string CompiledUiRoot = "Assets/Art/UI_Compiled";
        private const int PPU = 64;

        [MenuItem("TinySwords ARPG/Rebuild Entire Demo Project")]
        public static void BuildAllFromMenu()
        {
            BuildAllInternal();
            Debug.Log("[TinySwordsBuilder] Entire Open-World ARPG Demo rebuilt successfully!");
        }

        public static void BuildAllFromBatch()
        {
            try
            {
                BuildAllInternal();
                Debug.Log("[TinySwordsBuilder] Batch build completed cleanly.");
            }
            catch (Exception ex)
            {
                Debug.LogError("[TinySwordsBuilder] FAILED: " + ex);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildWindowsPlayer()
        {
            try
            {
                string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Builds/Windows"));
                Directory.CreateDirectory(buildDir);
                string exePath = Path.Combine(buildDir, "TinySwordsARPG.exe");

                BuildPlayerOptions opts = new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/MainGame.unity" },
                    locationPathName = exePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(opts);
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Debug.LogError($"[TinySwordsBuilder] Player build failed: {report.summary.result}, errors: {report.summary.totalErrors}");
                    EditorApplication.Exit(1);
                    return;
                }
                Debug.Log($"[TinySwordsBuilder] Standalone Windows64 build succeeded at: {exePath} ({report.summary.totalSize} bytes)");
            }
            catch (Exception ex)
            {
                Debug.LogError("[TinySwordsBuilder] Player build exception: " + ex);
                EditorApplication.Exit(1);
            }
        }

        private static void BuildAllInternal()
        {
            EnsureFolders();
            ConfigureProjectSettings();
            EnsureSortingLayers();

            // 1. Compile 9-slice UI panels/ribbons/swords & synthesize WAV audio
            CompileUiSprites();
            TinySwordsAudioSynth.GenerateAllAudioAssets();

            // 2. Slice & configure all Tiny Swords sprite sheets (all 5 biomes, 5 factions, deco, UI)
            SliceAllTinySwordsAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 3. Create 5 Biome Tile Sets
            var biomes = CreateAllBiomeTiles();

            // 4. Create Animations & AnimatorControllers
            var anims = CreateAllAnimations();

            // 5. Create 18 Items + Player & Enemy ScriptableObject Configs
            var items = CreateAllItemAssets();
            var configs = CreateScriptableObjectConfigs();

            // 6. Create Prefabs
            var prefabs = CreateAllPrefabs(anims, configs, items);

            // 7. Construct 5-Biome Open-World MainGame.unity scene
            BuildOpenWorldScene(biomes, anims, items, prefabs);

            // 8. Validate bilingual localization table completeness
            int keyCount = TinySwordsARPG.Core.L10n.ValidateCompleteness(out int emptyEntries);
            Debug.Log($"[TinySwordsBuilder] L10n completeness check: {keyCount} keys verified, {emptyEntries} empty entries.");
            if (emptyEntries > 0)
            {
                throw new Exception($"Localization table has {emptyEntries} missing/empty entries!");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void EnsureFolders()
        {
            string[] dirs =
            {
                CompiledUiRoot,
                "Assets/Animations/Player",
                "Assets/Animations/Enemies",
                "Assets/Animations/NPCs",
                "Assets/Animations/FX",
                "Assets/Animations/Environment",
                "Assets/Audio/SFX",
                "Assets/Audio/BGM",
                "Assets/Prefabs/Player",
                "Assets/Prefabs/Enemies",
                "Assets/Prefabs/Combat",
                "Assets/Prefabs/Pickups",
                "Assets/Prefabs/FX",
                "Assets/Prefabs/Environment",
                "Assets/Scenes",
                "Assets/ScriptableObjects/Config",
                "Assets/ScriptableObjects/Items",
                "Assets/Tilemaps"
            };

            foreach (string d in dirs)
            {
                string full = Path.Combine(Application.dataPath, d.Substring("Assets/".Length));
                Directory.CreateDirectory(full);
            }
        }

        private static void ConfigureProjectSettings()
        {
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            Time.fixedDeltaTime = 1f / 60f;
            PlayerSettings.productName = "Tiny Swords Archipelago";
            PlayerSettings.companyName = "ARPG Demo";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        }

        private static void EnsureSortingLayers()
        {
            string[] desired = { "Water", "WaterFoam", "Ground", "GroundDeco", "Entities", "FX", "Clouds" };
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0) return;

            SerializedObject tagManager = new SerializedObject(assets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("m_SortingLayers");
            if (layersProp == null) return;

            HashSet<string> existing = new HashSet<string>();
            for (int i = 0; i < layersProp.arraySize; i++)
            {
                existing.Add(layersProp.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue);
            }

            foreach (string layerName in desired)
            {
                if (existing.Contains(layerName)) continue;
                int idx = layersProp.arraySize;
                layersProp.InsertArrayElementAtIndex(idx);
                SerializedProperty entry = layersProp.GetArrayElementAtIndex(idx);
                entry.FindPropertyRelative("name").stringValue = layerName;
                entry.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(layerName.GetHashCode());
            }

            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        // =====================================================================
        // 1. UI 9-SLICE COMPILER (WOOD TABLE, RIBBONS, SWORDS, PAPERS, BUTTONS)
        // =====================================================================
        private static void CompileUiSprites()
        {
            Stitch3x3SpacedSheet($"{ArtRoot}/UI Elements/UI Elements/Papers/RegularPaper.png", $"{CompiledUiRoot}/UI_PaperPanel.png");
            Stitch3x3SpacedSheet($"{ArtRoot}/UI Elements/UI Elements/Papers/SpecialPaper.png", $"{CompiledUiRoot}/UI_SpecialPanel.png");
            Stitch3x3SpacedSheet($"{ArtRoot}/UI Elements/UI Elements/Buttons/BigBlueButton_Regular.png", $"{CompiledUiRoot}/UI_BlueButton.png");
            Stitch3x3SpacedSheet($"{ArtRoot}/UI Elements/UI Elements/Buttons/BigBlueButton_Pressed.png", $"{CompiledUiRoot}/UI_BlueButton_Pressed.png");
            Stitch3x3SpacedSheet($"{ArtRoot}/UI Elements/UI Elements/Buttons/BigRedButton_Regular.png", $"{CompiledUiRoot}/UI_RedButton.png");
            Stitch3x3SpacedSheet($"{ArtRoot}/UI Elements/UI Elements/Buttons/BigRedButton_Pressed.png", $"{CompiledUiRoot}/UI_RedButton_Pressed.png");
            Stitch3x1SpacedBar($"{ArtRoot}/UI Elements/UI Elements/Bars/BigBar_Base.png", $"{CompiledUiRoot}/UI_BarFrame.png");

            // Stitch WoodTable (448x448 -> compact 232x252 with iron corners!)
            StitchWoodTable($"{ArtRoot}/UI Elements/UI Elements/Wood Table/WoodTable.png", $"{CompiledUiRoot}/UI_WoodTable.png");

            // Stitch Colored Ribbons from BigRibbons.png (448x640: row0=Blue, row1=Red, row2=Yellow, row3=Purple)
            StitchRibbonRow($"{ArtRoot}/UI Elements/UI Elements/Ribbons/BigRibbons.png", 0, $"{CompiledUiRoot}/UI_RibbonBlue.png");
            StitchRibbonRow($"{ArtRoot}/UI Elements/UI Elements/Ribbons/BigRibbons.png", 1, $"{CompiledUiRoot}/UI_RibbonRed.png");
            StitchRibbonRow($"{ArtRoot}/UI Elements/UI Elements/Ribbons/BigRibbons.png", 2, $"{CompiledUiRoot}/UI_RibbonYellow.png");
            StitchRibbonRow($"{ArtRoot}/UI Elements/UI Elements/Ribbons/BigRibbons.png", 3, $"{CompiledUiRoot}/UI_RibbonPurple.png");

            // Stitch Collectible Swords from Swords.png (row2=Yellow/Gold Royal Blade, row3=Purple Mystic Blade)
            StitchSwordRow($"{ArtRoot}/UI Elements/UI Elements/Swords/Swords.png", 2, $"{CompiledUiRoot}/UI_SwordGold.png");
            StitchSwordRow($"{ArtRoot}/UI Elements/UI Elements/Swords/Swords.png", 3, $"{CompiledUiRoot}/UI_SwordPurple.png");

            CreateTintedFillStrip($"{ArtRoot}/UI Elements/UI Elements/Bars/BigBar_Fill.png", $"{CompiledUiRoot}/UI_BarFill_Red.png", Color.white);
            CreateSolidBarTexture($"{CompiledUiRoot}/UI_BarFill_Gold.png", new Color(0.98f, 0.78f, 0.22f, 1f), new Color(1f, 0.92f, 0.55f, 1f), new Color(0.75f, 0.50f, 0.10f, 1f));
            CreateSolidBarTexture($"{CompiledUiRoot}/UI_BarFill_Boss.png", new Color(0.72f, 0.14f, 0.35f, 1f), new Color(0.95f, 0.32f, 0.45f, 1f), new Color(0.45f, 0.06f, 0.20f, 1f));
            CreateSolidBarTexture($"{CompiledUiRoot}/UI_SolidWhite.png", Color.white, Color.white, Color.white);

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            ConfigureSingleSprite($"{CompiledUiRoot}/UI_PaperPanel.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_SpecialPanel.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_WoodTable.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(84, 103, 84, 85));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RibbonBlue.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(98, 16, 97, 16));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RibbonRed.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(98, 16, 97, 16));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RibbonYellow.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(98, 16, 97, 16));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RibbonPurple.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(98, 16, 97, 16));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_SwordGold.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_SwordPurple.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BlueButton.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BlueButton_Pressed.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RedButton.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RedButton_Pressed.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFrame.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(44, 16, 44, 16));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFill_Red.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFill_Gold.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFill_Boss.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_SolidWhite.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
        }

        private static void StitchWoodTable(string srcPath, string dstPath)
        {
            string full = Path.GetFullPath(srcPath);
            if (!File.Exists(full)) return;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(full));

            // Probed exact spans on 448x448:
            // X: Left [44..127] (84px), Mid [192..255] (64px), Right [320..403] (84px) => 232px
            // Y (Unity bottom-up): Bottom [25..127] (103px), Mid [192..255] (64px), Top [320..404] (85px) => 252px
            int[] srcX = { 44, 192, 320 };
            int[] wX = { 84, 64, 84 };
            int[] dstX = { 0, 84, 148 };

            int[] srcY = { 25, 192, 320 };
            int[] hY = { 103, 64, 85 };
            int[] dstY = { 0, 103, 167 };

            Texture2D dst = new Texture2D(232, 252, TextureFormat.RGBA32, false);
            for (int ry = 0; ry < 3; ry++)
            {
                for (int rx = 0; rx < 3; rx++)
                {
                    Color[] block = src.GetPixels(srcX[rx], srcY[ry], wX[rx], hY[ry]);
                    dst.SetPixels(dstX[rx], dstY[ry], wX[rx], hY[ry], block);
                }
            }
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void StitchRibbonRow(string srcPath, int rowFromTop, string dstPath)
        {
            string full = Path.GetFullPath(srcPath);
            if (!File.Exists(full)) return;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(full));

            // Each row is 128px tall (top-down row 0..4); Unity yBottom = 640 - (row+1)*128 + 6 (104px tall)
            int yBottom = 640 - (rowFromTop + 1) * 128 + 5;
            int h = 104;
            Texture2D dst = new Texture2D(259, h, TextureFormat.RGBA32, false);
            dst.SetPixels(0, 0, 98, h, src.GetPixels(30, yBottom, 98, h));
            dst.SetPixels(98, 0, 64, h, src.GetPixels(192, yBottom, 64, h));
            dst.SetPixels(162, 0, 97, h, src.GetPixels(320, yBottom, 97, h));
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void StitchSwordRow(string srcPath, int rowFromTop, string dstPath)
        {
            string full = Path.GetFullPath(srcPath);
            if (!File.Exists(full)) return;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(full));

            int yBottom = 640 - (rowFromTop + 1) * 128;
            Texture2D dst = new Texture2D(261, 128, TextureFormat.RGBA32, false);
            dst.SetPixels(0, 0, 105, 128, src.GetPixels(23, yBottom, 105, 128));
            dst.SetPixels(105, 0, 64, 128, src.GetPixels(192, yBottom, 64, 128));
            dst.SetPixels(169, 0, 92, 128, src.GetPixels(320, yBottom, 92, 128));
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void Stitch3x3SpacedSheet(string srcAssetPath, string dstAssetPath)
        {
            string srcFull = Path.GetFullPath(srcAssetPath);
            if (!File.Exists(srcFull)) return;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(srcFull));

            Texture2D dst = new Texture2D(192, 192, TextureFormat.RGBA32, false);
            int[] offsets = { 0, 128, 256 };
            for (int ty = 0; ty < 3; ty++)
                for (int tx = 0; tx < 3; tx++)
                    dst.SetPixels(tx * 64, ty * 64, 64, 64, src.GetPixels(offsets[tx], offsets[ty], 64, 64));
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstAssetPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void Stitch3x1SpacedBar(string srcAssetPath, string dstAssetPath)
        {
            string srcFull = Path.GetFullPath(srcAssetPath);
            if (!File.Exists(srcFull)) return;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(srcFull));

            Texture2D dst = new Texture2D(192, 64, TextureFormat.RGBA32, false);
            int[] offsets = { 0, 128, 256 };
            for (int tx = 0; tx < 3; tx++)
                dst.SetPixels(tx * 64, 0, 64, 64, src.GetPixels(offsets[tx], 0, 64, 64));
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstAssetPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void CreateTintedFillStrip(string srcAssetPath, string dstAssetPath, Color tint)
        {
            string srcFull = Path.GetFullPath(srcAssetPath);
            if (!File.Exists(srcFull)) return;
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(srcFull));

            int minY = src.height, maxY = 0;
            for (int y = 0; y < src.height; y++)
                for (int x = 0; x < src.width; x++)
                    if (src.GetPixel(x, y).a > 0.1f) { if (y < minY) minY = y; if (y > maxY) maxY = y; }

            int h = Mathf.Max(4, maxY - minY + 1);
            Texture2D dst = new Texture2D(src.width, h, TextureFormat.RGBA32, false);
            Color[] pixels = src.GetPixels(0, minY, src.width, h);
            for (int i = 0; i < pixels.Length; i++) pixels[i] *= tint;
            dst.SetPixels(pixels);
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstAssetPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void CreateSolidBarTexture(string dstAssetPath, Color mid, Color hi, Color lo)
        {
            Texture2D dst = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                Color c = y > 10 ? hi : (y < 5 ? lo : mid);
                for (int x = 0; x < 16; x++) dst.SetPixel(x, y, c);
            }
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstAssetPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(dst);
        }

        // =====================================================================
        // 2. SPRITE SLICING (ALL 5 FACTIONS, ALL 5 BIOMES, TOOLS, ICONS, DECO)
        // =====================================================================
        private static void SliceAllTinySwordsAssets()
        {
            Vector2 unitPivot = new Vector2(0.5f, 0.36f);
            Vector2 lancerPivot = new Vector2(0.5f, 0.40f);

            // Blue Player Classes, Companions & Town NPCs
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack1.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack2.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Guard.png", 192, 192, unitPivot);

            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Archer/Archer_Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Archer/Archer_Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Archer/Archer_Shoot.png", 192, 192, unitPivot);
            ConfigureSingleSprite($"{ArtRoot}/Units/Blue Units/Archer/Arrow.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);

            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Idle.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Run.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Right_Attack.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Right_Defence.png", 320, 320, lancerPivot);

            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Monk/Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Monk/Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Monk/Heal.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Monk/Heal_Effect.png", 192, 192, new Vector2(0.5f, 0.4f));

            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Gold.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Run Gold.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Wood.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Run Wood.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Interact Hammer.png", 192, 192, unitPivot);

            // Hostile Factions: Yellow, Red, Purple, Black
            string[] factions = { "Yellow Units", "Red Units", "Purple Units", "Black Units" };
            foreach (string fac in factions)
            {
                SliceGridSheet($"{ArtRoot}/Units/{fac}/Warrior/Warrior_Idle.png", 192, 192, unitPivot);
                SliceGridSheet($"{ArtRoot}/Units/{fac}/Warrior/Warrior_Run.png", 192, 192, unitPivot);
                SliceGridSheet($"{ArtRoot}/Units/{fac}/Warrior/Warrior_Attack1.png", 192, 192, unitPivot);
                SliceGridSheet($"{ArtRoot}/Units/{fac}/Archer/Archer_Idle.png", 192, 192, unitPivot);
                SliceGridSheet($"{ArtRoot}/Units/{fac}/Archer/Archer_Run.png", 192, 192, unitPivot);
                SliceGridSheet($"{ArtRoot}/Units/{fac}/Archer/Archer_Shoot.png", 192, 192, unitPivot);
            }
            ConfigureSingleSprite($"{ArtRoot}/Units/Red Units/Archer/Arrow.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);

            // Purple Monk & Black Lancer Multi-Phase World Boss (5-Direction Attacks + Defence)
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Heal.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Heal_Effect.png", 192, 192, new Vector2(0.5f, 0.4f));
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Idle.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Run.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Right_Attack.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_UpRight_Attack.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Up_Attack.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_DownRight_Attack.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Down_Attack.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Right_Defence.png", 320, 320, lancerPivot);

            // Particle FX
            SliceGridSheet($"{ArtRoot}/Particle FX/Dust_01.png", 64, 64, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Dust_02.png", 64, 64, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Explosion_01.png", 192, 192, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Explosion_02.png", 192, 192, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Water Splash.png", 192, 192, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Fire_01.png", 64, 64, new Vector2(0.5f, 0.25f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Fire_02.png", 64, 64, new Vector2(0.5f, 0.25f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Fire_03.png", 64, 64, new Vector2(0.5f, 0.25f));

            // All 5 Terrain Biome Tilemaps + Water + Foam + Shadow
            for (int c = 1; c <= 5; c++)
            {
                SliceGridSheet($"{ArtRoot}/Terrain/Tileset/Tilemap_color{c}.png", 64, 64, new Vector2(0.5f, 0.5f));
            }
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Tileset/Water Background color.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Tileset/Shadow.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            SliceGridSheet($"{ArtRoot}/Terrain/Tileset/Water Foam.png", 192, 192, new Vector2(0.5f, 0.5f));

            // Trees, Stumps, Bushes, Sheep (Idle/Move/Grass), Water Rocks, Rubber Duck
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png", 192, 256, new Vector2(0.5f, 0.14f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png", 192, 256, new Vector2(0.5f, 0.14f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree3.png", 192, 192, new Vector2(0.5f, 0.18f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree4.png", 192, 192, new Vector2(0.5f, 0.18f));
            for (int s = 1; s <= 4; s++)
            {
                ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Wood/Trees/Stump {s}.png", PPU, new Vector2(0.5f, 0.18f), Vector4.zero);
                SliceGridSheet($"{ArtRoot}/Terrain/Decorations/Bushes/Bushe{s}.png", 128, 128, new Vector2(0.5f, 0.28f));
                ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Rocks/Rock{s}.png", PPU, new Vector2(0.5f, 0.35f), Vector4.zero);
                SliceGridSheet($"{ArtRoot}/Terrain/Decorations/Rocks in the Water/Water Rocks_0{s}.png", 64, 64, new Vector2(0.5f, 0.5f));
                ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Tools/Tool_0{s}.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            }
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", 128, 128, new Vector2(0.5f, 0.35f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Move.png", 128, 128, new Vector2(0.5f, 0.35f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Grass.png", 128, 128, new Vector2(0.5f, 0.35f));
            SliceGridSheet($"{ArtRoot}/Terrain/Decorations/Rubber Duck/Rubber duck.png", 32, 32, new Vector2(0.5f, 0.4f));

            // Buildings across all 5 faction colors (including House3)
            Vector2 bldgPivot = new Vector2(0.5f, 0.14f);
            string[] bldgColors = { "Blue Buildings", "Yellow Buildings", "Red Buildings", "Purple Buildings", "Black Buildings" };
            string[] bldgTypes = { "Castle.png", "Tower.png", "House1.png", "House2.png", "House3.png", "Barracks.png", "Archery.png", "Monastery.png" };
            foreach (string col in bldgColors)
                foreach (string bt in bldgTypes)
                    ConfigureSingleSprite($"{ArtRoot}/Buildings/{col}/{bt}", PPU, bldgPivot, Vector4.zero);

            // Pickups, Gold Stones + Highlights, Clouds (1..8), UI Icons, Avatars (1..7), Cursors (1..4)
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource.png", PPU, new Vector2(0.5f, 0.4f), Vector4.zero);
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource_Highlight.png", 128, 128, new Vector2(0.5f, 0.4f));
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Meat/Meat Resource/Meat Resource.png", PPU, new Vector2(0.5f, 0.4f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Wood/Wood Resource/Wood Resource.png", PPU, new Vector2(0.5f, 0.4f), Vector4.zero);
            for (int g = 1; g <= 6; g++)
            {
                ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone {g}.png", PPU, new Vector2(0.5f, 0.28f), Vector4.zero);
                SliceGridSheet($"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone {g}_Highlight.png", 128, 128, new Vector2(0.5f, 0.28f));
            }
            for (int cl = 1; cl <= 8; cl++)
                ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_0{cl}.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            for (int ic = 1; ic <= 12; ic++)
                ConfigureSingleSprite($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_{ic:00}.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            for (int av = 1; av <= 7; av++)
                ConfigureSingleSprite($"{ArtRoot}/UI Elements/UI Elements/Human Avatars/Avatars_{av:00}.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            for (int cur = 1; cur <= 4; cur++)
                ConfigureCursorTexture($"{ArtRoot}/UI Elements/UI Elements/Cursors/Cursor_{cur:00}.png");

            ConfigureSingleSprite($"{ArtRoot}/UI Elements/UI Elements/Wood Table/WoodTable_Slots.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
        }

        private static void ConfigureCursorTexture(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Cursor;
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 64;
            importer.SaveAndReimport();
        }

        private static void ConfigureSingleSprite(string assetPath, int ppu, Vector2 pivot, Vector4 border)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.spriteBorder = border;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);

            importer.SaveAndReimport();
        }

        private static void SliceGridSheet(string assetPath, int cellW, int cellH, Vector2 pivot)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PPU;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            Texture2D probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            probe.LoadImage(File.ReadAllBytes(Path.GetFullPath(assetPath)));
            int origW = probe.width;
            int origH = probe.height;
            UnityEngine.Object.DestroyImmediate(probe);

            int cols = origW / cellW;
            int rows = origH / cellH;
            if (cols <= 0 || rows <= 0) return;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;
            dataProvider.InitSpriteEditorDataProvider();

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            List<SpriteRect> rects = new List<SpriteRect>();
            List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

            int index = 0;
            for (int r = 0; r < rows; r++)
            {
                int yBottom = origH - (r + 1) * cellH;
                for (int c = 0; c < cols; c++)
                {
                    GUID id = GUID.Generate();
                    string spriteName = $"{baseName}_{index}";
                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        spriteID = id,
                        rect = new Rect(c * cellW, yBottom, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot
                    });
                    pairs.Add(new SpriteNameFileIdPair(spriteName, id));
                    index++;
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            ISpriteNameFileIdDataProvider nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null) nameFileIdProvider.SetNameFileIdPairs(pairs);
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static Sprite[] LoadOrderedSprites(string assetPath)
        {
            return AssetDatabase.LoadAllAssetsAtPath(assetPath)
                .OfType<Sprite>()
                .OrderBy(s =>
                {
                    int idx = s.name.LastIndexOf('_');
                    if (idx >= 0 && int.TryParse(s.name.Substring(idx + 1), out int n)) return n;
                    return 0;
                })
                .ToArray();
        }

        // =====================================================================
        // 3. 5 BIOME TILE SETS
        // =====================================================================
        private struct BiomeTileSet
        {
            public Tile TL, T, TR, L, C, R, BL, B, BR;
            public Tile CliffTopL, CliffTopC, CliffTopR, CliffWallL, CliffWallC, CliffWallR;
        }

        private struct AllBiomesBundle
        {
            public Tile Water;
            public BiomeTileSet[] Biomes; // 0..4 => color1..color5
        }

        private static AllBiomesBundle CreateAllBiomeTiles()
        {
            Sprite waterSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Tileset/Water Background color.png");
            Tile MakeTile(string name, Sprite sp)
            {
                string path = $"Assets/Tilemaps/{name}.asset";
                Tile t = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (t == null) { t = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(t, path); }
                t.sprite = sp;
                t.color = Color.white;
                t.colliderType = Tile.ColliderType.Grid;
                EditorUtility.SetDirty(t);
                return t;
            }

            BiomeTileSet[] list = new BiomeTileSet[5];
            for (int i = 0; i < 5; i++)
            {
                int colorNum = i + 1;
                Sprite[] sh = LoadOrderedSprites($"{ArtRoot}/Terrain/Tileset/Tilemap_color{colorNum}.png");
                Sprite At(int col, int row) => sh[row * 9 + col];
                string p = $"Biome{colorNum}";
                list[i] = new BiomeTileSet
                {
                    TL = MakeTile($"{p}_TL", At(0, 0)), T = MakeTile($"{p}_T", At(1, 0)), TR = MakeTile($"{p}_TR", At(2, 0)),
                    L  = MakeTile($"{p}_L",  At(0, 1)), C = MakeTile($"{p}_C", At(1, 1)), R  = MakeTile($"{p}_R",  At(2, 1)),
                    BL = MakeTile($"{p}_BL", At(0, 2)), B = MakeTile($"{p}_B", At(1, 2)), BR = MakeTile($"{p}_BR", At(2, 2)),
                    CliffTopL = MakeTile($"{p}_CTL", At(5, 3)), CliffTopC = MakeTile($"{p}_CTC", At(6, 3)), CliffTopR = MakeTile($"{p}_CTR", At(7, 3)),
                    CliffWallL = MakeTile($"{p}_CWL", At(5, 4)), CliffWallC = MakeTile($"{p}_CWC", At(6, 4)), CliffWallR = MakeTile($"{p}_CWR", At(7, 4))
                };
            }

            return new AllBiomesBundle { Water = MakeTile("Tile_Water", waterSp), Biomes = list };
        }

        // =====================================================================
        // 4. ANIMATIONS & ANIMATOR CONTROLLERS
        // =====================================================================
        private struct AnimationBundle
        {
            public AnimatorController PlayerWarrior, PlayerArcher, PlayerLancer;
            public AnimatorController BlueArcherAlly, BlueLancerAlly, BlueMonkAlly;
            public AnimatorController BlueMerchant, BlueHealer, BlueBlacksmith, BlueCaptain, BlueWarMaster;
            public AnimatorController WorkerWood, WorkerGold;
            public AnimatorController YellowWarrior, YellowArcher;
            public AnimatorController RedWarrior, RedArcher;
            public AnimatorController PurpleWarrior, PurpleArcher, PurpleMonk;
            public AnimatorController BlackWarrior, BlackLancer;
            public AnimatorController Tree1, Tree2, Tree3, Tree4;
            public AnimatorController Bush1, Bush2, Bush3, Bush4;
            public AnimatorController WaterFoam, WaterRock1, WaterRock2, WaterRock3, WaterRock4;
            public AnimatorController Fire1, Fire2, Fire3;
            public AnimatorController Sheep, RubberDuck;
        }

        private static AnimationBundle CreateAllAnimations()
        {
            AnimationBundle b = new AnimationBundle();

            // 3 Playable Blue Hero Classes (Warrior, Archer, Lancer)
            b.PlayerWarrior = CreatePlayerController("Assets/Animations/Player/AC_PlayerWarrior.controller",
                CreateSpriteClip("Assets/Animations/Player/Player_Idle.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png", 10f, true),
                CreateSpriteClip("Assets/Animations/Player/Player_Run.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Run.png", 12f, true),
                CreateSpriteClip("Assets/Animations/Player/Player_Guard.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Guard.png", 10f, true),
                CreateSpriteClip("Assets/Animations/Player/Player_Attack1.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack1.png", 14f, false),
                CreateSpriteClip("Assets/Animations/Player/Player_Attack2.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack2.png", 14f, false));

            AnimationClip blueArcherIdle = CreateSpriteClip("Assets/Animations/Player/Archer_Idle.anim", $"{ArtRoot}/Units/Blue Units/Archer/Archer_Idle.png", 10f, true);
            AnimationClip blueArcherRun = CreateSpriteClip("Assets/Animations/Player/Archer_Run.anim", $"{ArtRoot}/Units/Blue Units/Archer/Archer_Run.png", 12f, true);
            AnimationClip blueArcherShoot = CreateSpriteClip("Assets/Animations/Player/Archer_Shoot.anim", $"{ArtRoot}/Units/Blue Units/Archer/Archer_Shoot.png", 16f, false);
            b.PlayerArcher = CreatePlayerController("Assets/Animations/Player/AC_PlayerArcher.controller",
                blueArcherIdle, blueArcherRun, blueArcherIdle, blueArcherShoot, blueArcherShoot);

            AnimationClip blueLancerIdle = CreateSpriteClip("Assets/Animations/Player/Lancer_Idle.anim", $"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Idle.png", 10f, true);
            AnimationClip blueLancerRun = CreateSpriteClip("Assets/Animations/Player/Lancer_Run.anim", $"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Run.png", 12f, true);
            AnimationClip blueLancerDef = CreateSpriteClip("Assets/Animations/Player/Lancer_Guard.anim", $"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Right_Defence.png", 10f, true);
            AnimationClip blueLancerAtk = CreateSpriteClip("Assets/Animations/Player/Lancer_Attack.anim", $"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Right_Attack.png", 14f, false);
            b.PlayerLancer = CreatePlayerController("Assets/Animations/Player/AC_PlayerLancer.controller",
                blueLancerIdle, blueLancerRun, blueLancerDef, blueLancerAtk, blueLancerAtk);

            // 3 Recruitable Blue Companions
            b.BlueArcherAlly = CreateEnemyController("Assets/Animations/NPCs/AC_BlueArcherAlly.controller", blueArcherIdle, blueArcherRun, blueArcherShoot);
            b.BlueLancerAlly = CreateEnemyController("Assets/Animations/NPCs/AC_BlueLancerAlly.controller", blueLancerIdle, blueLancerRun, blueLancerAtk);
            b.BlueMonkAlly = CreateEnemyController("Assets/Animations/NPCs/AC_BlueMonkAlly.controller",
                CreateSpriteClip("Assets/Animations/NPCs/BlueMonk_Idle.anim", $"{ArtRoot}/Units/Blue Units/Monk/Idle.png", 9f, true),
                CreateSpriteClip("Assets/Animations/NPCs/BlueMonk_Run.anim", $"{ArtRoot}/Units/Blue Units/Monk/Run.png", 10f, true),
                CreateSpriteClip("Assets/Animations/NPCs/BlueMonk_Heal.anim", $"{ArtRoot}/Units/Blue Units/Monk/Heal.png", 13f, false));

            // Friendly Hub NPCs & Living Town Workers
            AnimationClip goldPawnIdle = CreateSpriteClip("Assets/Animations/NPCs/Merchant_Idle.anim", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Gold.png", 8f, true);
            AnimationClip goldPawnRun = CreateSpriteClip("Assets/Animations/NPCs/WorkerGold_Run.anim", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Run Gold.png", 10f, true);
            AnimationClip woodPawnIdle = CreateSpriteClip("Assets/Animations/NPCs/WorkerWood_Idle.anim", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Wood.png", 8f, true);
            AnimationClip woodPawnRun = CreateSpriteClip("Assets/Animations/NPCs/WorkerWood_Run.anim", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Run Wood.png", 10f, true);

            b.BlueMerchant = CreateSingleLoopController("Assets/Animations/NPCs/AC_Merchant.controller", goldPawnIdle);
            b.BlueHealer = CreateSingleLoopController("Assets/Animations/NPCs/AC_Healer.controller",
                CreateSpriteClip("Assets/Animations/NPCs/Healer_Idle.anim", $"{ArtRoot}/Units/Blue Units/Monk/Idle.png", 8f, true));
            b.BlueBlacksmith = CreateSingleLoopController("Assets/Animations/NPCs/AC_Blacksmith.controller",
                CreateSpriteClip("Assets/Animations/NPCs/Blacksmith_Hammer.anim", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Interact Hammer.png", 7f, true));
            b.BlueCaptain = CreateSingleLoopController("Assets/Animations/NPCs/AC_Captain.controller",
                CreateSpriteClip("Assets/Animations/NPCs/Captain_Idle.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png", 8f, true));
            b.BlueWarMaster = CreateSingleLoopController("Assets/Animations/NPCs/AC_WarMaster.controller", blueLancerIdle);
            b.WorkerWood = CreateWorkerController("Assets/Animations/NPCs/AC_WorkerWood.controller", woodPawnIdle, woodPawnRun);
            b.WorkerGold = CreateWorkerController("Assets/Animations/NPCs/AC_WorkerGold.controller", goldPawnIdle, goldPawnRun);

            // Faction Enemies
            AnimatorController MakeWarrior(string tag, string fac) => CreateEnemyController($"Assets/Animations/Enemies/AC_{tag}Warrior.controller",
                CreateSpriteClip($"Assets/Animations/Enemies/{tag}W_Idle.anim", $"{ArtRoot}/Units/{fac}/Warrior/Warrior_Idle.png", 9f, true),
                CreateSpriteClip($"Assets/Animations/Enemies/{tag}W_Run.anim", $"{ArtRoot}/Units/{fac}/Warrior/Warrior_Run.png", 11f, true),
                CreateSpriteClip($"Assets/Animations/Enemies/{tag}W_Atk.anim", $"{ArtRoot}/Units/{fac}/Warrior/Warrior_Attack1.png", 12f, false));

            AnimatorController MakeArcher(string tag, string fac) => CreateEnemyController($"Assets/Animations/Enemies/AC_{tag}Archer.controller",
                CreateSpriteClip($"Assets/Animations/Enemies/{tag}A_Idle.anim", $"{ArtRoot}/Units/{fac}/Archer/Archer_Idle.png", 9f, true),
                CreateSpriteClip($"Assets/Animations/Enemies/{tag}A_Run.anim", $"{ArtRoot}/Units/{fac}/Archer/Archer_Run.png", 10f, true),
                CreateSpriteClip($"Assets/Animations/Enemies/{tag}A_Shoot.anim", $"{ArtRoot}/Units/{fac}/Archer/Archer_Shoot.png", 13f, false));

            b.YellowWarrior = MakeWarrior("Yellow", "Yellow Units");
            b.YellowArcher = MakeArcher("Yellow", "Yellow Units");
            b.RedWarrior = MakeWarrior("Red", "Red Units");
            b.RedArcher = MakeArcher("Red", "Red Units");
            b.PurpleWarrior = MakeWarrior("Purple", "Purple Units");
            b.PurpleArcher = MakeArcher("Purple", "Purple Units");
            b.BlackWarrior = MakeWarrior("Black", "Black Units");

            b.PurpleMonk = CreateEnemyController("Assets/Animations/Enemies/AC_PurpleMonk.controller",
                CreateSpriteClip("Assets/Animations/Enemies/PurpleMonk_Idle.anim", $"{ArtRoot}/Units/Purple Units/Monk/Idle.png", 9f, true),
                CreateSpriteClip("Assets/Animations/Enemies/PurpleMonk_Run.anim", $"{ArtRoot}/Units/Purple Units/Monk/Run.png", 10f, true),
                CreateSpriteClip("Assets/Animations/Enemies/PurpleMonk_Heal.anim", $"{ArtRoot}/Units/Purple Units/Monk/Heal.png", 13f, false));

            // Multi-Phase Black Lancer World Boss (5-Direction Attacks + Shield Brace)
            b.BlackLancer = CreateBossLancerController("Assets/Animations/Enemies/AC_BlackLancer.controller",
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_Idle.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Idle.png", 10f, true),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_Run.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Run.png", 12f, true),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_Def.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Right_Defence.png", 10f, true),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_AtkR.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Right_Attack.png", 12f, false),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_AtkUR.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_UpRight_Attack.png", 12f, false),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_AtkU.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Up_Attack.png", 12f, false),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_AtkDR.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_DownRight_Attack.png", 12f, false),
                CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_AtkD.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Down_Attack.png", 12f, false));

            // Environment Loops & Wandering Sheep
            b.Tree1 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree1.controller", CreateSpriteClip("Assets/Animations/Environment/Tree1.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png", 7f, true));
            b.Tree2 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree2.controller", CreateSpriteClip("Assets/Animations/Environment/Tree2.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png", 7f, true));
            b.Tree3 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree3.controller", CreateSpriteClip("Assets/Animations/Environment/Tree3.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree3.png", 7f, true));
            b.Tree4 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree4.controller", CreateSpriteClip("Assets/Animations/Environment/Tree4.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree4.png", 7f, true));
            b.Bush1 = CreateSingleLoopController("Assets/Animations/Environment/AC_Bush1.controller", CreateSpriteClip("Assets/Animations/Environment/Bush1.anim", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe1.png", 7f, true));
            b.Bush2 = CreateSingleLoopController("Assets/Animations/Environment/AC_Bush2.controller", CreateSpriteClip("Assets/Animations/Environment/Bush2.anim", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe2.png", 7f, true));
            b.Bush3 = CreateSingleLoopController("Assets/Animations/Environment/AC_Bush3.controller", CreateSpriteClip("Assets/Animations/Environment/Bush3.anim", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe3.png", 7f, true));
            b.Bush4 = CreateSingleLoopController("Assets/Animations/Environment/AC_Bush4.controller", CreateSpriteClip("Assets/Animations/Environment/Bush4.anim", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe4.png", 7f, true));
            b.WaterFoam = CreateSingleLoopController("Assets/Animations/Environment/AC_WaterFoam.controller", CreateSpriteClip("Assets/Animations/Environment/WaterFoam.anim", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", 10f, true));
            b.WaterRock1 = CreateSingleLoopController("Assets/Animations/Environment/AC_WaterRock1.controller", CreateSpriteClip("Assets/Animations/Environment/WaterRock1.anim", $"{ArtRoot}/Terrain/Decorations/Rocks in the Water/Water Rocks_01.png", 8f, true));
            b.WaterRock2 = CreateSingleLoopController("Assets/Animations/Environment/AC_WaterRock2.controller", CreateSpriteClip("Assets/Animations/Environment/WaterRock2.anim", $"{ArtRoot}/Terrain/Decorations/Rocks in the Water/Water Rocks_02.png", 8f, true));
            b.WaterRock3 = CreateSingleLoopController("Assets/Animations/Environment/AC_WaterRock3.controller", CreateSpriteClip("Assets/Animations/Environment/WaterRock3.anim", $"{ArtRoot}/Terrain/Decorations/Rocks in the Water/Water Rocks_03.png", 8f, true));
            b.WaterRock4 = CreateSingleLoopController("Assets/Animations/Environment/AC_WaterRock4.controller", CreateSpriteClip("Assets/Animations/Environment/WaterRock4.anim", $"{ArtRoot}/Terrain/Decorations/Rocks in the Water/Water Rocks_04.png", 8f, true));
            b.Fire1 = CreateSingleLoopController("Assets/Animations/Environment/AC_Fire1.controller", CreateSpriteClip("Assets/Animations/Environment/Fire1.anim", $"{ArtRoot}/Particle FX/Fire_01.png", 12f, true));
            b.Fire2 = CreateSingleLoopController("Assets/Animations/Environment/AC_Fire2.controller", CreateSpriteClip("Assets/Animations/Environment/Fire2.anim", $"{ArtRoot}/Particle FX/Fire_02.png", 12f, true));
            b.Fire3 = CreateSingleLoopController("Assets/Animations/Environment/AC_Fire3.controller", CreateSpriteClip("Assets/Animations/Environment/Fire3.anim", $"{ArtRoot}/Particle FX/Fire_03.png", 12f, true));
            b.Sheep = CreateWanderingSheepController("Assets/Animations/Environment/AC_Sheep.controller",
                CreateSpriteClip("Assets/Animations/Environment/Sheep_Idle.anim", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", 6f, true),
                CreateSpriteClip("Assets/Animations/Environment/Sheep_Move.anim", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Move.png", 8f, true),
                CreateSpriteClip("Assets/Animations/Environment/Sheep_Grass.anim", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Grass.png", 7f, true));
            b.RubberDuck = CreateSingleLoopController("Assets/Animations/Environment/AC_Duck.controller", CreateSpriteClip("Assets/Animations/Environment/Duck.anim", $"{ArtRoot}/Terrain/Decorations/Rubber Duck/Rubber duck.png", 4f, true));

            return b;
        }

        private static AnimationClip CreateSpriteClip(string clipPath, string sheetPath, float fps, bool loop)
        {
            Sprite[] sprites = LoadOrderedSprites(sheetPath);
            AnimationClip clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = new EditorCurveBinding { type = typeof(SpriteRenderer), path = "", propertyName = "m_Sprite" };
            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null) AssetDatabase.DeleteAsset(clipPath);
            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static AnimatorController CreatePlayerController(string path, AnimationClip idle, AnimationClip run, AnimationClip guard, AnimationClip atk1, AnimationClip atk2)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsGuarding", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack1", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack2", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            var sGuard = sm.AddState("Guard"); sGuard.motion = guard;
            var sAtk1 = sm.AddState("Attack1"); sAtk1.motion = atk1;
            var sAtk2 = sm.AddState("Attack2"); sAtk2.motion = atk2;
            sm.defaultState = sIdle;

            var t1 = sIdle.AddTransition(sRun); t1.hasExitTime = false; t1.duration = 0f; t1.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            var t2 = sRun.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            var tG1 = sIdle.AddTransition(sGuard); tG1.hasExitTime = false; tG1.duration = 0f; tG1.AddCondition(AnimatorConditionMode.If, 0, "IsGuarding");
            var tG2 = sRun.AddTransition(sGuard); tG2.hasExitTime = false; tG2.duration = 0f; tG2.AddCondition(AnimatorConditionMode.If, 0, "IsGuarding");
            var tGOut = sGuard.AddTransition(sIdle); tGOut.hasExitTime = false; tGOut.duration = 0f; tGOut.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGuarding");
            var tA1 = sm.AddAnyStateTransition(sAtk1); tA1.hasExitTime = false; tA1.duration = 0f; tA1.canTransitionToSelf = true; tA1.AddCondition(AnimatorConditionMode.If, 0, "Attack1");
            var tA2 = sm.AddAnyStateTransition(sAtk2); tA2.hasExitTime = false; tA2.duration = 0f; tA2.canTransitionToSelf = true; tA2.AddCondition(AnimatorConditionMode.If, 0, "Attack2");
            var tA1Out = sAtk1.AddTransition(sIdle); tA1Out.hasExitTime = true; tA1Out.exitTime = 0.95f; tA1Out.duration = 0f;
            var tA2Out = sAtk2.AddTransition(sIdle); tA2Out.hasExitTime = true; tA2Out.exitTime = 0.95f; tA2Out.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController CreateEnemyController(string path, AnimationClip idle, AnimationClip run, AnimationClip attack)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            var sAtk = sm.AddState("Attack"); sAtk.motion = attack;
            sm.defaultState = sIdle;

            var t1 = sIdle.AddTransition(sRun); t1.hasExitTime = false; t1.duration = 0f; t1.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            var t2 = sRun.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            var tA = sm.AddAnyStateTransition(sAtk); tA.hasExitTime = false; tA.duration = 0f; tA.canTransitionToSelf = true; tA.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            var tAOut = sAtk.AddTransition(sIdle); tAOut.hasExitTime = true; tAOut.exitTime = 0.95f; tAOut.duration = 0f;

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController CreateSingleLoopController(string path, AnimationClip clip)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            var st = ctrl.layers[0].stateMachine.AddState("Loop");
            st.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = st;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController CreateWorkerController(string path, AnimationClip idle, AnimationClip run)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            sm.defaultState = sIdle;
            var t1 = sIdle.AddTransition(sRun); t1.hasExitTime = false; t1.duration = 0f; t1.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            var t2 = sRun.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController CreateWanderingSheepController(string path, AnimationClip idle, AnimationClip move, AnimationClip graze)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("SheepState", AnimatorControllerParameterType.Int);
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sMove = sm.AddState("Move"); sMove.motion = move;
            var sGraze = sm.AddState("Graze"); sGraze.motion = graze;
            sm.defaultState = sIdle;

            void AddAny(AnimatorState target, int val)
            {
                var tr = sm.AddAnyStateTransition(target);
                tr.hasExitTime = false; tr.duration = 0f; tr.canTransitionToSelf = false;
                tr.AddCondition(AnimatorConditionMode.Equals, val, "SheepState");
            }
            AddAny(sIdle, 0);
            AddAny(sMove, 1);
            AddAny(sGraze, 2);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static AnimatorController CreateBossLancerController(string path,
            AnimationClip idle, AnimationClip run, AnimationClip defence,
            AnimationClip atkR, AnimationClip atkUR, AnimationClip atkU, AnimationClip atkDR, AnimationClip atkD)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) != null) AssetDatabase.DeleteAsset(path);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("IsDefending", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("DirIndex", AnimatorControllerParameterType.Int);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sRun = sm.AddState("Run"); sRun.motion = run;
            var sDef = sm.AddState("Defence"); sDef.motion = defence;
            sm.defaultState = sIdle;

            var t1 = sIdle.AddTransition(sRun); t1.hasExitTime = false; t1.duration = 0f; t1.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            var t2 = sRun.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");

            var tD1 = sIdle.AddTransition(sDef); tD1.hasExitTime = false; tD1.duration = 0f; tD1.AddCondition(AnimatorConditionMode.If, 0, "IsDefending");
            var tD2 = sRun.AddTransition(sDef); tD2.hasExitTime = false; tD2.duration = 0f; tD2.AddCondition(AnimatorConditionMode.If, 0, "IsDefending");
            var tDOut = sDef.AddTransition(sIdle); tDOut.hasExitTime = false; tDOut.duration = 0f; tDOut.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDefending");

            AnimationClip[] dirs = { atkR, atkUR, atkU, atkDR, atkD };
            string[] names = { "Atk_Right", "Atk_UpRight", "Atk_Up", "Atk_DownRight", "Atk_Down" };
            for (int i = 0; i < dirs.Length; i++)
            {
                var sAtk = sm.AddState(names[i]);
                sAtk.motion = dirs[i];
                var tIn = sm.AddAnyStateTransition(sAtk);
                tIn.hasExitTime = false; tIn.duration = 0f; tIn.canTransitionToSelf = true;
                tIn.AddCondition(AnimatorConditionMode.If, 0, "Attack");
                tIn.AddCondition(AnimatorConditionMode.Equals, i, "DirIndex");

                var tOut = sAtk.AddTransition(sIdle);
                tOut.hasExitTime = true; tOut.exitTime = 0.95f; tOut.duration = 0f;
            }

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        // =====================================================================
        // 5. 18 ITEMS + CONFIGS
        // =====================================================================
        private struct ItemCatalogBundle
        {
            public ItemData IronBlade, SteelDirk, BattleAxe, WarHammer, RoyalBlade, StormSword;
            public ItemData OakBuckler, AegisShield, DragonBulwark, LuckyPickaxe, LuckyDuckCharm, AnglerRing;
            public ItemData RoastMeat, MonkElixir, SilverFish;
            public ItemData OakTimber, GoldOre, GoldenKoi;
            public ItemData[] ShopStock;
            public ItemData[] AllItems;
        }

        private static ItemCatalogBundle CreateAllItemAssets()
        {
            Sprite spSword = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_05.png");
            Sprite spShield = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_06.png");
            Sprite spMeat = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_04.png");
            Sprite spCoin = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_03.png");
            Sprite spWood = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_02.png");
            Sprite spGold = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource.png");
            Sprite spElixir = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_12.png");
            Sprite spHammer = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Tools/Tool_01.png");
            Sprite spAxe = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Tools/Tool_02.png");
            Sprite spDirk = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Tools/Tool_03.png");
            Sprite spPick = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Tools/Tool_04.png");
            Sprite spGoldSword = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_SwordGold.png");
            Sprite spPurpleSword = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_SwordPurple.png");
            Sprite spFishMeat = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Meat/Meat Resource/Meat Resource.png");
            Sprite spDuck = LoadOrderedSprites($"{ArtRoot}/Terrain/Decorations/Rubber Duck/Rubber duck.png").FirstOrDefault();

            ItemData Make(string id, Action<ItemData> cfg) => CreateOrUpdateAsset<ItemData>($"Assets/ScriptableObjects/Items/{id}.asset", d => { d.itemId = id; cfg(d); });

            var b = new ItemCatalogBundle();

            b.IronBlade = Make("item_iron_blade", d => { d.displayName = "Knight's Iron Blade"; d.category = ItemCategory.Weapon; d.rarity = ItemRarity.Common; d.icon = spSword; d.buyPrice = 20; d.sellPrice = 8; d.bonusAttack = 2; d.description = "Trusted standard-issue broadsword of the Blue Bastion."; });
            b.SteelDirk = Make("item_steel_dirk", d => { d.displayName = "Swift Steel Dirk"; d.category = ItemCategory.Weapon; d.rarity = ItemRarity.Uncommon; d.icon = spDirk; d.buyPrice = 55; d.sellPrice = 25; d.bonusAttack = 9; d.bonusCritChance = 0.12f; d.bonusMoveSpeed = 0.5f; d.description = "Light razor blade prized by scouts for quick strikes and speed."; });
            b.BattleAxe = Make("item_battle_axe", d => { d.displayName = "Timber Battle Axe"; d.category = ItemCategory.Weapon; d.rarity = ItemRarity.Rare; d.icon = spAxe; d.buyPrice = 110; d.sellPrice = 50; d.bonusAttack = 18; d.bonusCritChance = 0.10f; d.description = "Heavy steel cleaver forged to split shields and oak alike."; });
            b.WarHammer = Make("item_war_hammer", d => { d.displayName = "Bastion War Hammer"; d.category = ItemCategory.Weapon; d.rarity = ItemRarity.Epic; d.icon = spHammer; d.buyPrice = 190; d.sellPrice = 90; d.bonusAttack = 30; d.bonusMaxHp = 35; d.description = "Crushing siege mallet that bolsters both strike power and vitality."; });
            b.StormSword = Make("item_storm_sword", d => { d.displayName = "Stormforged Greatsword"; d.category = ItemCategory.Weapon; d.rarity = ItemRarity.Epic; d.icon = spPurpleSword; d.buyPrice = 240; d.sellPrice = 115; d.bonusAttack = 36; d.bonusCritChance = 0.16f; d.bonusMoveSpeed = 0.35f; d.description = "Hand-forged alloy blade crackling with storm energy."; });
            b.RoyalBlade = Make("item_royal_blade", d => { d.displayName = "Gilded Royal Blade"; d.category = ItemCategory.Weapon; d.rarity = ItemRarity.Legendary; d.icon = spGoldSword; d.buyPrice = 320; d.sellPrice = 150; d.bonusAttack = 46; d.bonusCritChance = 0.22f; d.bonusMoveSpeed = 0.6f; d.description = "Masterwork golden greatsword of the Archipelago Kings."; });

            b.OakBuckler = Make("item_oak_buckler", d => { d.displayName = "Oak Knight Buckler"; d.category = ItemCategory.Shield; d.rarity = ItemRarity.Uncommon; d.icon = spShield; d.buyPrice = 60; d.sellPrice = 28; d.bonusMaxHp = 30; d.bonusGuardReduction = 0.08f; d.description = "Reinforced oak-and-steel heater shield."; });
            b.AegisShield = Make("item_aegis_shield", d => { d.displayName = "Aegis Bastion Shield"; d.category = ItemCategory.Shield; d.rarity = ItemRarity.Epic; d.icon = spShield; d.iconTint = new Color(1f, 0.88f, 0.45f); d.buyPrice = 180; d.sellPrice = 85; d.bonusMaxHp = 85; d.bonusGuardReduction = 0.16f; d.description = "Gilded tower shield that turns away even a Lancer's charge."; });
            b.DragonBulwark = Make("item_dragon_bulwark", d => { d.displayName = "Dragonscale Bulwark"; d.category = ItemCategory.Shield; d.rarity = ItemRarity.Legendary; d.icon = spShield; d.iconTint = new Color(0.55f, 0.95f, 1f); d.buyPrice = 300; d.sellPrice = 145; d.bonusMaxHp = 120; d.bonusGuardReduction = 0.18f; d.description = "Masterwork fortress shield forged from pure ore and timber."; });

            b.LuckyPickaxe = Make("item_lucky_pickaxe", d => { d.displayName = "Prospector's Pick"; d.category = ItemCategory.Accessory; d.rarity = ItemRarity.Rare; d.icon = spPick; d.buyPrice = 120; d.sellPrice = 55; d.bonusAttack = 8; d.bonusCritChance = 0.14f; d.bonusGoldOnKill = 5; d.description = "Worn at the belt — grants +5 extra Gold on every enemy slain."; });
            b.AnglerRing = Make("item_angler_ring", d => { d.displayName = "Master Angler's Ring"; d.category = ItemCategory.Accessory; d.rarity = ItemRarity.Epic; d.icon = spCoin; d.iconTint = new Color(0.45f, 1f, 0.85f); d.buyPrice = 220; d.sellPrice = 100; d.bonusMoveSpeed = 0.7f; d.bonusCritChance = 0.18f; d.bonusGoldOnKill = 8; d.description = "Carved from golden koi scales — boosts speed, crit & loot."; });
            b.LuckyDuckCharm = Make("item_lucky_duck", d => { d.displayName = "Golden Duck Charm"; d.category = ItemCategory.Accessory; d.rarity = ItemRarity.Legendary; d.icon = spDuck; d.buyPrice = 500; d.sellPrice = 200; d.bonusMaxHp = 50; d.bonusMoveSpeed = 0.9f; d.bonusCritChance = 0.20f; d.bonusGoldOnKill = 10; d.description = "A mysterious squeaky relic found in the southeastern cove."; });

            b.RoastMeat = Make("item_roast_meat", d => { d.displayName = "Roast Meat"; d.category = ItemCategory.Consumable; d.rarity = ItemRarity.Common; d.icon = spMeat; d.buyPrice = 18; d.sellPrice = 7; d.maxStack = 15; d.healAmount = 60; d.description = "Hearty campfire steak. Press [1] anytime to heal 60 HP."; });
            b.MonkElixir = Make("item_monk_elixir", d => { d.displayName = "Sanctuary Elixir"; d.category = ItemCategory.Consumable; d.rarity = ItemRarity.Rare; d.icon = spElixir; d.iconTint = new Color(0.55f, 1f, 0.78f); d.buyPrice = 42; d.sellPrice = 18; d.maxStack = 10; d.healAmount = 130; d.resetSkillCooldowns = true; d.description = "Blessed tonic. Press [2] to heal 130 HP and reset Dash & Whirlwind."; });
            b.SilverFish = Make("item_silver_fish", d => { d.displayName = "Fresh Silver Fish"; d.category = ItemCategory.Consumable; d.rarity = ItemRarity.Common; d.icon = spFishMeat; d.iconTint = new Color(0.72f, 0.92f, 1f); d.buyPrice = 25; d.sellPrice = 16; d.maxStack = 20; d.healAmount = 45; d.description = "Caught along the island piers. Restores 45 HP or sell for Gold."; });

            b.OakTimber = Make("item_oak_timber", d => { d.displayName = "Oak Timber"; d.category = ItemCategory.Material; d.rarity = ItemRarity.Common; d.icon = spWood; d.buyPrice = 14; d.sellPrice = 12; d.maxStack = 50; d.description = "Fresh lumber chopped in Emerald Timberwoods. Sell to Barnaby or forge!"; });
            b.GoldOre = Make("item_gold_ore", d => { d.displayName = "Gold Ore Nugget"; d.category = ItemCategory.Material; d.rarity = ItemRarity.Uncommon; d.icon = spGold; d.buyPrice = 30; d.sellPrice = 24; d.maxStack = 50; d.description = "Rich gold vein chunk mined in Sunlit Goldfields. High value!"; });
            b.GoldenKoi = Make("item_golden_koi", d => { d.displayName = "Golden Koi"; d.category = ItemCategory.Material; d.rarity = ItemRarity.Rare; d.icon = spFishMeat; d.iconTint = new Color(1f, 0.86f, 0.25f); d.buyPrice = 75; d.sellPrice = 45; d.maxStack = 20; d.description = "Rare golden fish prized by Blacksmiths & Merchants alike!"; });

            b.ShopStock = new[]
            {
                b.RoastMeat, b.MonkElixir,
                b.SteelDirk, b.BattleAxe,
                b.WarHammer, b.RoyalBlade,
                b.OakBuckler, b.AegisShield,
                b.LuckyPickaxe, b.IronBlade
            };
            b.AllItems = new[]
            {
                b.IronBlade, b.SteelDirk, b.BattleAxe, b.WarHammer, b.StormSword, b.RoyalBlade,
                b.OakBuckler, b.AegisShield, b.DragonBulwark, b.LuckyPickaxe, b.AnglerRing, b.LuckyDuckCharm,
                b.RoastMeat, b.MonkElixir, b.SilverFish,
                b.OakTimber, b.GoldOre, b.GoldenKoi
            };
            return b;
        }

        private struct ConfigBundle
        {
            public PlayerStatsData PlayerStats;
            public EnemyData YellowWarrior, YellowArcher, YellowCaptain;
            public EnemyData RedWarrior, RedArcher, RedCaptain;
            public EnemyData PurpleWarrior, PurpleArcher, PurpleMonk, PurpleBoss;
            public EnemyData BlackGuard, BlackLancerBoss;
        }

        private static ConfigBundle CreateScriptableObjectConfigs()
        {
            PlayerStatsData pStats = CreateOrUpdateAsset<PlayerStatsData>("Assets/ScriptableObjects/Config/PlayerStats.asset", s =>
            {
                s.maxHp = 130; s.moveSpeed = 5.8f; s.dashSpeed = 14.5f; s.dashDuration = 0.20f; s.dashCooldown = 0.80f;
                s.attack1Damage = 24; s.attack2Damage = 38; s.spinSkillDamage = 55; s.spinSkillRadius = 2.6f; s.spinSkillCooldown = 4.0f; s.perfectParryWindow = 0.26f;
            });

            EnemyData MakeEnemy(string id, string name, EnemyRole role, bool boss, int hp, float spd, int dmg, float range, float pref, float cd, int score, int xp, int gold, float meat)
                => CreateOrUpdateAsset<EnemyData>($"Assets/ScriptableObjects/Config/{id}.asset", e =>
                {
                    e.displayName = name; e.role = role; e.isBoss = boss; e.maxHp = hp; e.moveSpeed = spd;
                    e.knockbackResistance = boss ? 0.62f : 0.15f;
                    e.attackDamage = dmg; e.attackRange = range; e.preferredRange = pref; e.attackCooldown = cd;
                    e.telegraphDuration = boss ? 0.48f : 0.42f; e.projectileSpeed = 9.0f; e.healAmount = 28; e.healRadius = 5.0f;
                    e.scoreValue = score; e.xpValue = xp; e.goldDropCount = gold; e.meatDropChance = meat;
                });

            return new ConfigBundle
            {
                PlayerStats = pStats,
                YellowWarrior = MakeEnemy("Enemy_YellowWarrior", "Timber Bandit", EnemyRole.MeleeWarrior, false, 60, 2.8f, 12, 1.5f, 1.2f, 1.4f, 90, 26, 2, 0.30f),
                YellowArcher = MakeEnemy("Enemy_YellowArcher", "Timber Poacher", EnemyRole.RangedArcher, false, 45, 2.5f, 11, 7.5f, 5.5f, 2.1f, 100, 28, 2, 0.25f),
                YellowCaptain = MakeEnemy("Enemy_YellowCaptain", "Timber Bandit Chief", EnemyRole.MeleeWarrior, true, 190, 3.0f, 18, 1.85f, 1.4f, 1.5f, 350, 85, 6, 0.90f),

                RedWarrior = MakeEnemy("Enemy_RedWarrior", "Crimson Raider", EnemyRole.MeleeWarrior, false, 80, 2.95f, 15, 1.55f, 1.2f, 1.3f, 120, 34, 3, 0.30f),
                RedArcher = MakeEnemy("Enemy_RedArcher", "Crimson Marksman", EnemyRole.RangedArcher, false, 58, 2.6f, 14, 8.0f, 5.8f, 1.95f, 130, 36, 3, 0.25f),
                RedCaptain = MakeEnemy("Enemy_RedCaptain", "Crimson Warlord", EnemyRole.MeleeWarrior, true, 240, 3.1f, 22, 1.9f, 1.4f, 1.45f, 450, 100, 8, 1.0f),

                PurpleWarrior = MakeEnemy("Enemy_PurpleWarrior", "Violet Zealot", EnemyRole.MeleeWarrior, false, 95, 3.0f, 17, 1.55f, 1.2f, 1.25f, 145, 42, 3, 0.32f),
                PurpleArcher = MakeEnemy("Enemy_PurpleArcher", "Violet Hunter", EnemyRole.RangedArcher, false, 68, 2.65f, 15, 8.2f, 6.0f, 1.9f, 155, 44, 3, 0.28f),
                PurpleMonk = MakeEnemy("Enemy_PurpleMonk", "Violet Cleric", EnemyRole.SupportMonk, false, 72, 2.5f, 10, 5.0f, 5.0f, 3.0f, 180, 48, 4, 0.45f),
                PurpleBoss = MakeEnemy("Enemy_PurpleBoss", "Violet Arch-Templar", EnemyRole.MeleeWarrior, true, 280, 3.15f, 24, 1.95f, 1.5f, 1.4f, 520, 120, 9, 1.0f),

                BlackGuard = MakeEnemy("Enemy_BlackGuard", "Obsidian Knight", EnemyRole.MeleeWarrior, false, 120, 3.05f, 20, 1.65f, 1.2f, 1.25f, 190, 55, 4, 0.35f),
                BlackLancerBoss = MakeEnemy("Enemy_BlackLancerBoss", "Black Lancer Commander", EnemyRole.EliteLancerBoss, true, 460, 3.25f, 28, 2.35f, 1.8f, 1.55f, 900, 200, 12, 1.0f)
            };
        }

        private static T CreateOrUpdateAsset<T>(string path, Action<T> setup) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
            setup(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // =====================================================================
        // 6. PREFABS
        // =====================================================================
        private struct PrefabBundle
        {
            public GameObject PlayerWarrior, PlayerArrow, EnemyArrow, PickupGold, PickupMeat;
            public GameObject CompanionArcher, CompanionLancer, CompanionMonk;
            public GameObject YellowWarrior, YellowArcher, YellowCaptain;
            public GameObject RedWarrior, RedArcher, RedCaptain;
            public GameObject PurpleWarrior, PurpleArcher, PurpleMonk, PurpleBoss;
            public GameObject BlackGuard, BlackLancerBoss;
            public GameObject FxDustDash, FxHitExplosion, FxBigExplosion, FxShockwaveExplosion, FxHealAura, FxBlueHealAura, FxWaterSplash;
        }

        private static PrefabBundle CreateAllPrefabs(AnimationBundle anims, ConfigBundle cfg, ItemCatalogBundle items)
        {
            PrefabBundle p = new PrefabBundle();

            p.FxDustDash = CreateFxPrefab("Assets/Prefabs/FX/FX_DustDash.prefab", $"{ArtRoot}/Particle FX/Dust_01.png", 16f);
            p.FxHitExplosion = CreateFxPrefab("Assets/Prefabs/FX/FX_HitExplosion.prefab", $"{ArtRoot}/Particle FX/Dust_02.png", 20f);
            p.FxBigExplosion = CreateFxPrefab("Assets/Prefabs/FX/FX_BigExplosion.prefab", $"{ArtRoot}/Particle FX/Explosion_01.png", 16f);
            p.FxShockwaveExplosion = CreateFxPrefab("Assets/Prefabs/FX/FX_ShockwaveExplosion.prefab", $"{ArtRoot}/Particle FX/Explosion_02.png", 16f);
            p.FxHealAura = CreateFxPrefab("Assets/Prefabs/FX/FX_HealAura.prefab", $"{ArtRoot}/Units/Purple Units/Monk/Heal_Effect.png", 16f);
            p.FxBlueHealAura = CreateFxPrefab("Assets/Prefabs/FX/FX_BlueHealAura.prefab", $"{ArtRoot}/Units/Blue Units/Monk/Heal_Effect.png", 16f);
            p.FxWaterSplash = CreateFxPrefab("Assets/Prefabs/FX/FX_WaterSplash.prefab", $"{ArtRoot}/Particle FX/Water Splash.png", 15f);

            p.PickupGold = CreatePickupPrefab("Assets/Prefabs/Pickups/Pickup_Gold.prefab",
                $"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource.png", PickupType.Gold, 6, 0.78f, p.FxDustDash, null,
                $"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource_Highlight.png");
            p.PickupMeat = CreatePickupPrefab("Assets/Prefabs/Pickups/Pickup_Meat.prefab",
                $"{ArtRoot}/Terrain/Resources/Meat/Meat Resource/Meat Resource.png", PickupType.Meat, 36, 0.95f, p.FxBlueHealAura, items.RoastMeat);

            // Enemy Red Arrow & Player/Ally Blue Arrow
            GameObject MakeArrowPrefab(string name, string spritePath, string savePath)
            {
                GameObject go = new GameObject(name);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                sr.sortingLayerName = "FX"; sr.sortingOrder = 50;
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.radius = 0.24f; col.isTrigger = true;
                go.AddComponent<Projectile2D>();
                return SavePrefab(go, savePath);
            }
            p.EnemyArrow = MakeArrowPrefab("EnemyArrow", $"{ArtRoot}/Units/Red Units/Archer/Arrow.png", "Assets/Prefabs/Combat/EnemyArrow.prefab");
            p.PlayerArrow = MakeArrowPrefab("PlayerArrow", $"{ArtRoot}/Units/Blue Units/Archer/Arrow.png", "Assets/Prefabs/Combat/PlayerArrow.prefab");

            // Player (supports live 3-Class Switching: Warrior / Archer / Lancer!)
            {
                GameObject go = new GameObject("PlayerWarrior");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadOrderedSprites($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png").FirstOrDefault();
                sr.sortingLayerName = "Entities";
                Animator anim = go.AddComponent<Animator>(); anim.runtimeAnimatorController = anims.PlayerWarrior;
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.radius = 0.42f; col.offset = new Vector2(0f, 0.08f);
                go.AddComponent<YSortRenderer>();
                go.AddComponent<HealthSystem>();
                go.AddComponent<PlayerController>().ConfigurePrefabs(
                    cfg.PlayerStats, p.FxDustDash, p.FxHitExplosion, p.FxBigExplosion,
                    anims.PlayerWarrior, anims.PlayerArcher, anims.PlayerLancer, p.PlayerArrow);
                p.PlayerWarrior = SavePrefab(go, "Assets/Prefabs/Player/PlayerWarrior.prefab");
            }

            // 3 Recruitable Blue Companions
            GameObject MakeCompanionPrefab(string savePath, string goName, string idleSheet, AnimatorController ctrl,
                CompanionKind kind, int maxHp, float speed, int dmg, float range, float cd, Vector2 offset, GameObject arrow, GameObject fx)
            {
                GameObject go = new GameObject(goName);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadOrderedSprites(idleSheet).FirstOrDefault();
                sr.sortingLayerName = "Entities";
                Animator anim = go.AddComponent<Animator>(); anim.runtimeAnimatorController = ctrl;
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.radius = 0.36f; col.offset = new Vector2(0f, 0.08f);
                go.AddComponent<YSortRenderer>();
                go.AddComponent<HealthSystem>();
                go.AddComponent<CompanionAI>().Configure(kind, maxHp, speed, dmg, range, cd, offset, arrow, fx);
                return SavePrefab(go, savePath);
            }

            p.CompanionArcher = MakeCompanionPrefab("Assets/Prefabs/Player/Companion_BlueArcher.prefab", "Companion_BlueArcher",
                $"{ArtRoot}/Units/Blue Units/Archer/Archer_Idle.png", anims.BlueArcherAlly,
                CompanionKind.BlueArcher, 95, 5.0f, 20, 7.0f, 1.35f, new Vector2(-1.8f, 1.1f), p.PlayerArrow, p.FxHitExplosion);
            p.CompanionLancer = MakeCompanionPrefab("Assets/Prefabs/Player/Companion_BlueLancer.prefab", "Companion_BlueLancer",
                $"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Idle.png", anims.BlueLancerAlly,
                CompanionKind.BlueLancer, 165, 5.2f, 28, 2.35f, 1.25f, new Vector2(1.9f, -0.7f), null, p.FxHitExplosion);
            p.CompanionMonk = MakeCompanionPrefab("Assets/Prefabs/Player/Companion_BlueMonk.prefab", "Companion_BlueMonk",
                $"{ArtRoot}/Units/Blue Units/Monk/Idle.png", anims.BlueMonkAlly,
                CompanionKind.BlueMonk, 110, 4.9f, 0, 5.0f, 4.2f, new Vector2(-1.6f, -1.2f), null, p.FxBlueHealAura);

            // All 4 Hostile Faction Prefabs (including Multi-Phase BossLancerAI!)
            p.YellowWarrior = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_YellowWarrior.prefab", "Enemy_YellowWarrior", $"{ArtRoot}/Units/Yellow Units/Warrior/Warrior_Idle.png", anims.YellowWarrior, cfg.YellowWarrior, 0.42f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);
            p.YellowArcher = CreateEnemyPrefab<EnemyArcherAI>("Assets/Prefabs/Enemies/Enemy_YellowArcher.prefab", "Enemy_YellowArcher", $"{ArtRoot}/Units/Yellow Units/Archer/Archer_Idle.png", anims.YellowArcher, cfg.YellowArcher, 0.38f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat, ai => ai.ConfigureArrow(p.EnemyArrow, p.FxHitExplosion));
            p.YellowCaptain = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_YellowCaptain.prefab", "Enemy_YellowCaptain", $"{ArtRoot}/Units/Yellow Units/Warrior/Warrior_Idle.png", anims.YellowWarrior, cfg.YellowCaptain, 0.50f, 1.28f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);

            p.RedWarrior = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_RedWarrior.prefab", "Enemy_RedWarrior", $"{ArtRoot}/Units/Red Units/Warrior/Warrior_Idle.png", anims.RedWarrior, cfg.RedWarrior, 0.42f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);
            p.RedArcher = CreateEnemyPrefab<EnemyArcherAI>("Assets/Prefabs/Enemies/Enemy_RedArcher.prefab", "Enemy_RedArcher", $"{ArtRoot}/Units/Red Units/Archer/Archer_Idle.png", anims.RedArcher, cfg.RedArcher, 0.38f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat, ai => ai.ConfigureArrow(p.EnemyArrow, p.FxHitExplosion));
            p.RedCaptain = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_RedCaptain.prefab", "Enemy_RedCaptain", $"{ArtRoot}/Units/Red Units/Warrior/Warrior_Idle.png", anims.RedWarrior, cfg.RedCaptain, 0.50f, 1.30f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);

            p.PurpleWarrior = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_PurpleWarrior.prefab", "Enemy_PurpleWarrior", $"{ArtRoot}/Units/Purple Units/Warrior/Warrior_Idle.png", anims.PurpleWarrior, cfg.PurpleWarrior, 0.42f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);
            p.PurpleArcher = CreateEnemyPrefab<EnemyArcherAI>("Assets/Prefabs/Enemies/Enemy_PurpleArcher.prefab", "Enemy_PurpleArcher", $"{ArtRoot}/Units/Purple Units/Archer/Archer_Idle.png", anims.PurpleArcher, cfg.PurpleArcher, 0.38f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat, ai => ai.ConfigureArrow(p.EnemyArrow, p.FxHitExplosion));
            p.PurpleMonk = CreateEnemyPrefab<EnemyMonkAI>("Assets/Prefabs/Enemies/Enemy_PurpleMonk.prefab", "Enemy_PurpleMonk", $"{ArtRoot}/Units/Purple Units/Monk/Idle.png", anims.PurpleMonk, cfg.PurpleMonk, 0.40f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat, ai => ai.ConfigureHealFx(p.FxHealAura));
            p.PurpleBoss = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_PurpleBoss.prefab", "Enemy_PurpleBoss", $"{ArtRoot}/Units/Purple Units/Warrior/Warrior_Idle.png", anims.PurpleWarrior, cfg.PurpleBoss, 0.52f, 1.32f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);

            p.BlackGuard = CreateEnemyPrefab<EnemyMeleeAI>("Assets/Prefabs/Enemies/Enemy_BlackGuard.prefab", "Enemy_BlackGuard", $"{ArtRoot}/Units/Black Units/Warrior/Warrior_Idle.png", anims.BlackWarrior, cfg.BlackGuard, 0.44f, 1.08f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);
            p.BlackLancerBoss = CreateEnemyPrefab<BossLancerAI>("Assets/Prefabs/Enemies/Enemy_BlackLancerBoss.prefab", "Enemy_BlackLancerBoss", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Idle.png", anims.BlackLancer, cfg.BlackLancerBoss, 0.58f, 1.24f, p.FxShockwaveExplosion, p.PickupGold, p.PickupMeat, boss => boss.ConfigureBossFx(p.FxShockwaveExplosion));

            return p;
        }

        private static GameObject CreateFxPrefab(string prefabPath, string sheetPath, float fps)
        {
            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite[] frames = LoadOrderedSprites(sheetPath);
            if (frames.Length > 0) sr.sprite = frames[0];
            sr.sortingLayerName = "FX"; sr.sortingOrder = 100;
            go.AddComponent<OneShotSpriteFX>().Setup(frames, fps);
            return SavePrefab(go, prefabPath);
        }

        private static GameObject CreatePickupPrefab(string prefabPath, string spritePath, PickupType type, int amount, float scale, GameObject fxPrefab, ItemData item, string sparkleSheetPath = null)
        {
            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingLayerName = "Entities";
            CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.radius = 0.55f; col.isTrigger = true;
            go.AddComponent<YSortRenderer>();
            go.AddComponent<PickupItem>().Configure(type, amount, fxPrefab, item);

            if (!string.IsNullOrEmpty(sparkleSheetPath))
            {
                AttachSparkleChild(go.transform, sparkleSheetPath, 1.8f);
            }
            return SavePrefab(go, prefabPath);
        }

        private static void AttachSparkleChild(Transform parent, string highlightSheetPath, float interval)
        {
            Sprite[] frames = LoadOrderedSprites(highlightSheetPath);
            if (frames == null || frames.Length == 0) return;
            GameObject spGo = new GameObject("SparkleHighlight");
            spGo.transform.SetParent(parent, false);
            spGo.transform.localPosition = Vector3.zero;
            SpriteRenderer sr = spGo.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingLayerName = "Entities";
            spGo.AddComponent<YSortRenderer>().Configure(2, 0f, false);
            spGo.AddComponent<SparkleHighlight>().Setup(frames, interval);
        }

        private static GameObject CreateEnemyPrefab<T>(
            string prefabPath, string goName, string idleSheet, AnimatorController ctrl, EnemyData data,
            float colliderRadius, float scale, GameObject deathFx, GameObject goldPrefab, GameObject meatPrefab,
            Action<T> extraSetup = null) where T : EnemyBase
        {
            GameObject go = new GameObject(goName);
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadOrderedSprites(idleSheet).FirstOrDefault();
            sr.sortingLayerName = "Entities";
            Animator anim = go.AddComponent<Animator>(); anim.runtimeAnimatorController = ctrl;
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0f; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            CircleCollider2D col = go.AddComponent<CircleCollider2D>(); col.radius = colliderRadius; col.offset = new Vector2(0f, 0.1f);
            go.AddComponent<YSortRenderer>();
            go.AddComponent<HealthSystem>();
            T ai = go.AddComponent<T>();
            ai.ConfigurePrefabs(data, deathFx, goldPrefab, meatPrefab);
            extraSetup?.Invoke(ai);
            return SavePrefab(go, prefabPath);
        }

        private static GameObject SavePrefab(GameObject tempGo, string path)
        {
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(tempGo, path);
            UnityEngine.Object.DestroyImmediate(tempGo);
            return saved;
        }

        // =====================================================================
        // 7. 5-BIOME OPEN-WORLD ARCHIPELAGO SCENE CONSTRUCTION
        // =====================================================================
        private static void BuildOpenWorldScene(AllBiomesBundle biomes, AnimationBundle anims, ItemCatalogBundle items, PrefabBundle prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Global URP 2D Light
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.0f;
            globalLight.color = new Color(1f, 0.985f, 0.95f, 1f);

            // Main Camera (Pixel Perfect + Open World Bounds)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color(0.24f, 0.62f, 0.69f, 1f);
            cam.allowHDR = false; cam.allowMSAA = false; cam.allowDynamicResolution = false;
            camGo.AddComponent<AudioListener>();

            var ppc = camGo.AddComponent<UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera>();
            ppc.assetsPPU = PPU; ppc.refResolutionX = 640; ppc.refResolutionY = 360;

            CameraRig2D camRig = camGo.AddComponent<CameraRig2D>();
            camRig.SetBounds(new Vector2(-42f, -33f), new Vector2(42f, 33f));

            // --- World Grid & 5-Island Archipelago Tilemaps ---
            GameObject gridGo = new GameObject("WorldGrid");
            gridGo.AddComponent<Grid>().cellSize = Vector3.one;

            Tilemap waterMap = CreateTilemapChild(gridGo.transform, "Tilemap_Water", "Water", 0);
            Tilemap groundMap = CreateTilemapChild(gridGo.transform, "Tilemap_Ground", "Ground", 0);
            Tilemap cliffMap = CreateTilemapChild(gridGo.transform, "Tilemap_Cliffs", "Ground", 2);

            HashSet<Vector2Int> landCells = new HashSet<Vector2Int>();

            void PaintRect(int x0, int x1, int y0, int y1, BiomeTileSet b, bool edges = true)
            {
                for (int x = x0; x <= x1; x++)
                {
                    for (int y = y0; y <= y1; y++)
                    {
                        landCells.Add(new Vector2Int(x, y));
                        Tile t = b.C;
                        if (edges)
                        {
                            if (y == y1) t = x == x0 ? b.TL : (x == x1 ? b.TR : b.T);
                            else if (y == y0) t = x == x0 ? b.BL : (x == x1 ? b.BR : b.B);
                            else if (x == x0) t = b.L;
                            else if (x == x1) t = b.R;
                        }
                        groundMap.SetTile(new Vector3Int(x, y, 0), t);
                    }
                }
            }

            // 1. Paint 5 Distinct Biome Islands
            PaintRect(-16, 15, -10, 9, biomes.Biomes[0]);      // Center: Blue Bastion Sanctuary (Color 1)
            PaintRect(22, 46, -12, 11, biomes.Biomes[1]);      // East:   Emerald Timberwoods (Color 2)
            PaintRect(-46, -22, -12, 11, biomes.Biomes[3]);    // West:   Sunlit Goldfields (Color 4)
            PaintRect(-18, 17, 18, 36, biomes.Biomes[2]);      // North:  Violet Sanctuary (Color 3)
            PaintRect(-20, 19, -36, -18, biomes.Biomes[4]);    // South:  Obsidian Citadel (Color 5)

            // 2. Paint 4 Wide Lush Causeway Bridges connecting Center Hub to all 4 Regions (seamless center grass!)
            PaintRect(15, 22, -2, 2, biomes.Biomes[0], edges: false);     // East Bridge
            PaintRect(-22, -16, -2, 2, biomes.Biomes[3], edges: false);   // West Bridge
            PaintRect(-2, 2, 9, 18, biomes.Biomes[2], edges: false);      // North Bridge
            PaintRect(-2, 2, -18, -10, biomes.Biomes[4], edges: false);   // South Bridge

            // Paint nice bridge borders on top/bottom or left/right edges
            for (int x = 16; x <= 21; x++) { groundMap.SetTile(new Vector3Int(x, 3, 0), biomes.Biomes[0].T); groundMap.SetTile(new Vector3Int(x, -3, 0), biomes.Biomes[0].B); landCells.Add(new Vector2Int(x, 3)); landCells.Add(new Vector2Int(x, -3)); }
            for (int x = -21; x <= -17; x++) { groundMap.SetTile(new Vector3Int(x, 3, 0), biomes.Biomes[3].T); groundMap.SetTile(new Vector3Int(x, -3, 0), biomes.Biomes[3].B); landCells.Add(new Vector2Int(x, 3)); landCells.Add(new Vector2Int(x, -3)); }
            for (int y = 10; y <= 17; y++) { groundMap.SetTile(new Vector3Int(-3, y, 0), biomes.Biomes[2].L); groundMap.SetTile(new Vector3Int(3, y, 0), biomes.Biomes[2].R); landCells.Add(new Vector2Int(-3, y)); landCells.Add(new Vector2Int(3, y)); }
            for (int y = -17; y <= -11; y++) { groundMap.SetTile(new Vector3Int(-3, y, 0), biomes.Biomes[4].L); groundMap.SetTile(new Vector3Int(3, y, 0), biomes.Biomes[4].R); landCells.Add(new Vector2Int(-3, y)); landCells.Add(new Vector2Int(3, y)); }

            // 3. Elevated Cliff Terraces (Blue Keep & Obsidian Citadel)
            void PaintCliff(int x0, int x1, int wallY, BiomeTileSet b)
            {
                for (int x = x0; x <= x1; x++)
                {
                    cliffMap.SetTile(new Vector3Int(x, wallY, 0), x == x0 ? b.CliffWallL : (x == x1 ? b.CliffWallR : b.CliffWallC));
                    cliffMap.SetTile(new Vector3Int(x, wallY + 1, 0), x == x0 ? b.CliffTopL : (x == x1 ? b.CliffTopR : b.CliffTopC));
                    cliffMap.SetTile(new Vector3Int(x, wallY + 2, 0), x == x0 ? b.L : (x == x1 ? b.R : b.C));
                }
            }
            PaintCliff(-11, -4, 5, biomes.Biomes[0]);    // Blue Bastion Keep Ridge (NW of center hub so North bridge stays wide open!)
            PaintCliff(-7, 6, -34, biomes.Biomes[4]);    // Obsidian Citadel Boss Dais

            // 4. Fill Ocean Background
            for (int x = -60; x <= 60; x++)
            {
                for (int y = -48; y <= 48; y++)
                {
                    waterMap.SetTile(new Vector3Int(x, y, 0), biomes.Water);
                }
            }

            // 5. Exact Inset Shoreline BoxColliders (inset ~0.8 units from outer grass edge so characters stay strictly on dry land!)
            BuildInsetShorelineColliders();

            // --- Ocean Foam, Water Rocks & Clouds ---
            GameObject oceanDeco = new GameObject("OceanAtmosphere");
            Vector3[] foamSpots =
            {
                new Vector3(-14, -10.4f, 0), new Vector3(-7, -10.4f, 0), new Vector3(8, -10.4f, 0), new Vector3(14, -10.4f, 0),
                new Vector3(26, -12.4f, 0), new Vector3(36, -12.4f, 0), new Vector3(44, -12.4f, 0),
                new Vector3(-44, -12.4f, 0), new Vector3(-34, -12.4f, 0), new Vector3(-24, -12.4f, 0),
                new Vector3(-14, 36.4f, 0), new Vector3(0, 36.4f, 0), new Vector3(14, 36.4f, 0),
                new Vector3(-16, -36.4f, 0), new Vector3(0, -36.4f, 0), new Vector3(16, -36.4f, 0)
            };
            for (int i = 0; i < foamSpots.Length; i++)
                PlaceAnimatedProp(oceanDeco.transform, $"Foam_{i}", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", anims.WaterFoam, foamSpots[i], "WaterFoam", 0, false, 0f);

            Vector3[] waterRockSpots =
            {
                new Vector3(18, 7.5f, 0), new Vector3(-19, 8f, 0), new Vector3(19, -8.5f, 0),
                new Vector3(-20, -9f, 0), new Vector3(26, 15.5f, 0), new Vector3(-26, 15.5f, 0),
                new Vector3(26, -16f, 0), new Vector3(-28, -16f, 0),
                new Vector3(11.5f, -11.5f, 0), new Vector3(41.5f, -13.2f, 0), new Vector3(-41.5f, 12.6f, 0), new Vector3(0, 39.0f, 0)
            };
            AnimatorController[] rockAnims = { anims.WaterRock1, anims.WaterRock2, anims.WaterRock3, anims.WaterRock4 };
            for (int i = 0; i < waterRockSpots.Length; i++)
            {
                int rIdx = (i % 4) + 1;
                PlaceAnimatedProp(oceanDeco.transform, $"WaterRock_{i}",
                    $"{ArtRoot}/Terrain/Decorations/Rocks in the Water/Water Rocks_0{rIdx}.png",
                    rockAnims[i % 4], waterRockSpots[i], "WaterFoam", 1, false, 0f);
            }

            // Drifting Clouds across the open world (using all Clouds_01..08!)
            GameObject cloudsRoot = new GameObject("AmbientClouds");
            for (int i = 0; i < 12; i++)
            {
                int clIdx = (i % 8) + 1;
                float cx = -48f + i * 8.8f;
                float cy = -34f + ((i * 19) % 68);
                CreateCloud(cloudsRoot.transform, $"Cloud_{i}", $"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_0{clIdx}.png", new Vector3(cx, cy, 0f), 0.25f + (i % 3) * 0.10f);
            }

            // =================================================================
            // ZONE 1: BLUE BASTION SANCTUARY (CENTER HUB — SAFE ZONE!)
            // =================================================================
            GameObject envRoot = new GameObject("WorldProps");

            void PlaceSoftShadow(string name, Vector3 pos, float scale)
            {
                GameObject sh = new GameObject(name);
                sh.transform.SetParent(envRoot.transform, false);
                sh.transform.position = pos;
                sh.transform.localScale = Vector3.one * scale;
                SpriteRenderer sr = sh.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Tileset/Shadow.png");
                sr.sortingLayerName = "GroundDeco";
                sr.sortingOrder = 0;
                sr.color = new Color(1f, 1f, 1f, 0.30f);
            }

            PlaceSoftShadow("Shadow_BlueCastle", new Vector3(-7.5f, 6.4f, 0f), 2.3f);
            PlaceSoftShadow("Shadow_BlueMonastery", new Vector3(9.0f, 4.9f, 0f), 1.6f);
            PlaceSoftShadow("Shadow_BlackCastle", new Vector3(0f, -32.2f, 0f), 2.4f);

            PlaceStaticProp(envRoot.transform, "Blue_Castle", $"{ArtRoot}/Buildings/Blue Buildings/Castle.png", new Vector3(-7.5f, 6.8f, 0f), "Entities", true, 1.9f);
            PlaceStaticProp(envRoot.transform, "Blue_Tower_NW", $"{ArtRoot}/Buildings/Blue Buildings/Tower.png", new Vector3(-11.5f, 6.4f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Blue_MarketHouse", $"{ArtRoot}/Buildings/Blue Buildings/House1.png", new Vector3(-8.5f, 1.8f, 0f), "Entities", true, 0.95f);
            PlaceStaticProp(envRoot.transform, "Blue_Monastery", $"{ArtRoot}/Buildings/Blue Buildings/Monastery.png", new Vector3(9.0f, 5.2f, 0f), "Entities", true, 1.25f);
            PlaceStaticProp(envRoot.transform, "Blue_Tower_NE", $"{ArtRoot}/Buildings/Blue Buildings/Tower.png", new Vector3(13.2f, 5.8f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Blue_Barracks", $"{ArtRoot}/Buildings/Blue Buildings/Barracks.png", new Vector3(-11.2f, -5.8f, 0f), "Entities", true, 1.15f);
            PlaceStaticProp(envRoot.transform, "Blue_House_SE", $"{ArtRoot}/Buildings/Blue Buildings/House2.png", new Vector3(10.5f, -5.6f, 0f), "Entities", true, 0.95f);
            PlaceStaticProp(envRoot.transform, "Blue_ForgeHouse", $"{ArtRoot}/Buildings/Blue Buildings/House3.png", new Vector3(-12.6f, -1.0f, 0f), "Entities", true, 0.95f);

            PlaceAnimatedProp(envRoot.transform, "Hub_Campfire", $"{ArtRoot}/Particle FX/Fire_01.png", anims.Fire1, new Vector3(-4.2f, 1.2f, 0f), "Entities", 0, true, 0.3f);
            PlaceAnimatedProp(envRoot.transform, "Forge_Hearth", $"{ArtRoot}/Particle FX/Fire_03.png", anims.Fire3, new Vector3(-8.1f, -1.6f, 0f), "Entities", 0, true, 0.3f);

            // Living Wandering Sheep (Idle / Move / Graze AI!)
            GameObject s1 = PlaceAnimatedProp(envRoot.transform, "Hub_Sheep_1", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", anims.Sheep, new Vector3(6.5f, -4.2f, 0f), "Entities", 0, true, 0f);
            s1.AddComponent<WanderingSheep>();
            GameObject s2 = PlaceAnimatedProp(envRoot.transform, "Hub_Sheep_2", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", anims.Sheep, new Vector3(2.8f, -6.2f, 0f), "Entities", 0, true, 0f);
            s2.AddComponent<WanderingSheep>();
            GameObject s3 = PlaceAnimatedProp(envRoot.transform, "East_Sheep_1", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", anims.Sheep, new Vector3(25.8f, -3.8f, 0f), "Entities", 0, true, 0f);
            s3.AddComponent<WanderingSheep>();

            // Patrolling Blue Pawn Town Workers (Wood & Gold carriers!)
            GameObject wWood = PlaceAnimatedProp(envRoot.transform, "TownWorker_Wood", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Wood.png", anims.WorkerWood, new Vector3(-2.5f, -3.2f, 0f), "Entities", 0, true, 0f);
            wWood.AddComponent<TownWorkerNPC>().ConfigurePatrol(new Vector3(-2.5f, -3.2f, 0f), new Vector3(6.8f, -3.2f, 0f), 1.6f);
            GameObject wGold = PlaceAnimatedProp(envRoot.transform, "TownWorker_Gold", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Gold.png", anims.WorkerGold, new Vector3(-5.2f, 2.8f, 0f), "Entities", 0, true, 0f);
            wGold.AddComponent<TownWorkerNPC>().ConfigurePatrol(new Vector3(-5.2f, 2.8f, 0f), new Vector3(4.5f, 2.8f, 0f), 1.55f);

            // Friendly NPC 1: Merchant Barnaby (Shop!)
            GameObject merchantGo = PlaceAnimatedProp(envRoot.transform, "NPC_MerchantBarnaby", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Idle Gold.png", anims.BlueMerchant, new Vector3(-6.2f, 1.2f, 0f), "Entities", 0, true, 0.38f);
            merchantGo.AddComponent<WorldNpcInteractable>().Configure(NpcRole.MerchantShop, "Merchant Barnaby", "[F] OPEN SHOP", 2.9f);

            // Friendly NPC 2: Elder Cleric (Free Sanctuary Heal!)
            GameObject healerGo = PlaceAnimatedProp(envRoot.transform, "NPC_ElderCleric", $"{ArtRoot}/Units/Blue Units/Monk/Idle.png", anims.BlueHealer, new Vector3(7.4f, 3.2f, 0f), "Entities", 0, true, 0.38f);
            healerGo.AddComponent<WorldNpcInteractable>().Configure(NpcRole.SanctuaryHealer, "Elder Cleric", "[F] SANCTUARY HEAL", 2.9f, prefabs.FxBlueHealAura);

            // Friendly NPC 3: Blacksmith Borin (Forge & Equipment Upgrade!)
            GameObject smithGo = PlaceAnimatedProp(envRoot.transform, "NPC_BlacksmithBorin", $"{ArtRoot}/Units/Blue Units/Pawn/Pawn_Interact Hammer.png", anims.BlueBlacksmith, new Vector3(-9.6f, -1.6f, 0f), "Entities", 0, true, 0.38f);
            smithGo.AddComponent<WorldNpcInteractable>().Configure(NpcRole.BlacksmithForge, "Blacksmith Borin", "[F] FORGE & UPGRADE", 3.0f);

            // Friendly NPC 4: Captain Aldric (Quest Board!)
            GameObject captainGo = PlaceAnimatedProp(envRoot.transform, "NPC_CaptainAldric", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png", anims.BlueCaptain, new Vector3(-3.4f, 3.9f, 0f), "Entities", 0, true, 0.38f);
            captainGo.AddComponent<WorldNpcInteractable>().Configure(NpcRole.QuestBoard, "Captain Aldric", "[F] QUEST BOARD", 3.0f);

            // Friendly NPC 5: War Master Vance (3-Class Hall & Companion Barracks!)
            GameObject vanceGo = PlaceAnimatedProp(envRoot.transform, "NPC_WarMasterVance", $"{ArtRoot}/Units/Blue Units/Lancer/Lancer_Idle.png", anims.BlueWarMaster, new Vector3(-8.4f, -5.4f, 0f), "Entities", 0, true, 0.42f);
            vanceGo.AddComponent<WorldNpcInteractable>().Configure(NpcRole.BarracksRecruiter, "War Master Vance", "[F] CLASSES & SQUAD", 3.1f);

            // Secret Easter Egg: Floating Rubber Duck in the SE Cove!
            GameObject duckGo = PlaceAnimatedProp(envRoot.transform, "Secret_RubberDuck", $"{ArtRoot}/Terrain/Decorations/Rubber Duck/Rubber duck.png", anims.RubberDuck, new Vector3(15.6f, -9.8f, 0f), "WaterFoam", 4, false, 0f);
            duckGo.transform.localScale = Vector3.one * 1.45f;
            duckGo.AddComponent<WorldNpcInteractable>().Configure(NpcRole.SecretDuckShrine, "Mysterious Sea Duck", "[F] CLAIM SECRET RELIC", 3.4f, null, items.LuckyDuckCharm);

            // 3 Shoreline Fishing Piers (uses Water Splash VFX & Silver Fish / Golden Koi!)
            void PlaceFishingPier(string name, Vector3 pos, Vector3 splashOff)
            {
                GameObject pier = PlaceStaticProp(envRoot.transform, name, $"{ArtRoot}/Terrain/Resources/Wood/Trees/Stump 3.png", pos, "Entities", true, 0f);
                CircleCollider2D trig = pier.AddComponent<CircleCollider2D>();
                trig.radius = 0.85f;
                trig.isTrigger = true;
                pier.AddComponent<FishingSpot>().Configure(splashOff, prefabs.FxWaterSplash, items.SilverFish, items.GoldenKoi);
            }
            PlaceFishingPier("FishingPier_Hub", new Vector3(9.5f, -8.5f, 0f), new Vector3(0f, -1.45f, 0f));
            PlaceFishingPier("FishingPier_East", new Vector3(39.0f, -10.5f, 0f), new Vector3(0f, -1.55f, 0f));
            PlaceFishingPier("FishingPier_West", new Vector3(-39.0f, 9.6f, 0f), new Vector3(0f, 1.55f, 0f));

            // Hub perimeter bushes (including Bushe4!) & decorative trees
            PlaceAnimatedProp(envRoot.transform, "Hub_Tree1", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png", anims.Tree1, new Vector3(-14.2f, 7.6f, 0f), "Entities", 0, true, 0.45f);
            PlaceAnimatedProp(envRoot.transform, "Hub_Tree2", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png", anims.Tree2, new Vector3(14.0f, 8.2f, 0f), "Entities", 0, true, 0.45f);
            PlaceAnimatedProp(envRoot.transform, "Hub_Bush1", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe1.png", anims.Bush1, new Vector3(-4.5f, -7.8f, 0f), "Entities", 0, true, 0f);
            PlaceAnimatedProp(envRoot.transform, "Hub_Bush2", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe2.png", anims.Bush2, new Vector3(4.5f, -7.8f, 0f), "Entities", 0, true, 0f);
            PlaceAnimatedProp(envRoot.transform, "Hub_Bush4_A", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe4.png", anims.Bush4, new Vector3(13.2f, -1.5f, 0f), "Entities", 0, true, 0f);
            PlaceAnimatedProp(envRoot.transform, "Hub_Bush4_B", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe4.png", anims.Bush4, new Vector3(-13.8f, 3.2f, 0f), "Entities", 0, true, 0f);

            // =================================================================
            // ZONE 2: EMERALD TIMBERWOODS (EAST — YELLOW BANDITS + CHOPPABLE TREES)
            // =================================================================
            PlaceStaticProp(envRoot.transform, "Yellow_Barracks", $"{ArtRoot}/Buildings/Yellow Buildings/Barracks.png", new Vector3(38.5f, 5.5f, 0f), "Entities", true, 1.15f);
            PlaceStaticProp(envRoot.transform, "Yellow_Archery", $"{ArtRoot}/Buildings/Yellow Buildings/Archery.png", new Vector3(41.5f, -4.8f, 0f), "Entities", true, 1.15f);
            PlaceStaticProp(envRoot.transform, "Yellow_House1", $"{ArtRoot}/Buildings/Yellow Buildings/House1.png", new Vector3(32.0f, 7.8f, 0f), "Entities", true, 0.95f);
            PlaceStaticProp(envRoot.transform, "Yellow_House3", $"{ArtRoot}/Buildings/Yellow Buildings/House3.png", new Vector3(26.5f, -9.2f, 0f), "Entities", true, 0.95f);
            PlaceAnimatedProp(envRoot.transform, "East_Campfire", $"{ArtRoot}/Particle FX/Fire_01.png", anims.Fire1, new Vector3(35.5f, 1.2f, 0f), "Entities", 0, true, 0.3f);

            Sprite stump1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Wood/Trees/Stump 1.png");
            Sprite stump2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Resources/Wood/Trees/Stump 2.png");
            Vector3[] chopTrees =
            {
                new Vector3(25.5f, 7.5f, 0), new Vector3(28.0f, 4.2f, 0), new Vector3(26.2f, -6.5f, 0),
                new Vector3(30.5f, -8.5f, 0), new Vector3(34.5f, -9.2f, 0), new Vector3(43.2f, 7.2f, 0),
                new Vector3(43.8f, 1.2f, 0), new Vector3(36.2f, 9.2f, 0), new Vector3(29.0f, -3.5f, 0)
            };
            for (int i = 0; i < chopTrees.Length; i++)
            {
                bool t1 = i % 2 == 0;
                GameObject tr = PlaceAnimatedProp(envRoot.transform, $"ChopTree_{i + 1}",
                    t1 ? $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png" : $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png",
                    t1 ? anims.Tree1 : anims.Tree2, chopTrees[i], "Entities", 0, true, 0.55f);
                tr.AddComponent<ResourceNode>().Configure(ResourceNodeKind.TimberTree, 3, t1 ? stump1 : stump2, items.OakTimber, 2, 0, prefabs.FxDustDash);
            }

            // =================================================================
            // ZONE 3: SUNLIT GOLDFIELDS (WEST — RED RAIDERS + SPARKLING GOLD VEINS)
            // =================================================================
            PlaceStaticProp(envRoot.transform, "Red_Barracks", $"{ArtRoot}/Buildings/Red Buildings/Barracks.png", new Vector3(-39.0f, 5.2f, 0f), "Entities", true, 1.15f);
            PlaceStaticProp(envRoot.transform, "Red_Tower", $"{ArtRoot}/Buildings/Red Buildings/Tower.png", new Vector3(-42.5f, -4.5f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Red_House", $"{ArtRoot}/Buildings/Red Buildings/House2.png", new Vector3(-31.5f, 7.6f, 0f), "Entities", true, 0.95f);
            PlaceStaticProp(envRoot.transform, "Red_House3", $"{ArtRoot}/Buildings/Red Buildings/House3.png", new Vector3(-26.5f, -9.2f, 0f), "Entities", true, 0.95f);
            PlaceAnimatedProp(envRoot.transform, "West_Campfire", $"{ArtRoot}/Particle FX/Fire_02.png", anims.Fire2, new Vector3(-35.0f, 0.8f, 0f), "Entities", 0, true, 0.3f);

            Vector3[] goldVeins =
            {
                new Vector3(-25.5f, 7.2f, 0), new Vector3(-28.0f, -7.2f, 0), new Vector3(-32.5f, -9.0f, 0),
                new Vector3(-38.0f, -8.2f, 0), new Vector3(-43.2f, 2.5f, 0), new Vector3(-43.0f, 8.2f, 0),
                new Vector3(-27.2f, 3.0f, 0), new Vector3(-33.8f, -3.5f, 0)
            };
            for (int i = 0; i < goldVeins.Length; i++)
            {
                int gNum = (i % 6) + 1;
                GameObject gv = PlaceStaticProp(envRoot.transform, $"GoldVein_{i + 1}",
                    $"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone {gNum}.png", goldVeins[i], "Entities", true, 0.62f);
                gv.AddComponent<ResourceNode>().Configure(ResourceNodeKind.GoldVein, 3, null, items.GoldOre, 1, 10, prefabs.FxHitExplosion);
                AttachSparkleChild(gv.transform, $"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone {gNum}_Highlight.png", 2.2f);
            }

            // =================================================================
            // ZONE 4: VIOLET SANCTUARY (NORTH — PURPLE CULT & CLERICS)
            // =================================================================
            PlaceStaticProp(envRoot.transform, "Purple_Monastery", $"{ArtRoot}/Buildings/Purple Buildings/Monastery.png", new Vector3(0f, 31.8f, 0f), "Entities", true, 1.35f);
            PlaceStaticProp(envRoot.transform, "Purple_Tower_W", $"{ArtRoot}/Buildings/Purple Buildings/Tower.png", new Vector3(-11.5f, 30.5f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Purple_Tower_E", $"{ArtRoot}/Buildings/Purple Buildings/Tower.png", new Vector3(11.5f, 30.5f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Purple_House3", $"{ArtRoot}/Buildings/Purple Buildings/House3.png", new Vector3(-14.2f, 20.8f, 0f), "Entities", true, 0.95f);
            PlaceAnimatedProp(envRoot.transform, "North_Brazier_L", $"{ArtRoot}/Particle FX/Fire_02.png", anims.Fire2, new Vector3(-4.5f, 27.5f, 0f), "Entities", 0, true, 0.3f);
            PlaceAnimatedProp(envRoot.transform, "North_Brazier_R", $"{ArtRoot}/Particle FX/Fire_02.png", anims.Fire2, new Vector3(4.5f, 27.5f, 0f), "Entities", 0, true, 0.3f);

            PlaceAnimatedProp(envRoot.transform, "North_Tree_1", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree3.png", anims.Tree3, new Vector3(-14.5f, 24.5f, 0f), "Entities", 0, true, 0.45f);
            PlaceAnimatedProp(envRoot.transform, "North_Tree_2", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree4.png", anims.Tree4, new Vector3(14.5f, 24.5f, 0f), "Entities", 0, true, 0.45f);
            PlaceAnimatedProp(envRoot.transform, "North_Bush_1", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe3.png", anims.Bush3, new Vector3(-10.5f, 20.5f, 0f), "Entities", 0, true, 0f);
            PlaceAnimatedProp(envRoot.transform, "North_Bush_2", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe4.png", anims.Bush4, new Vector3(10.5f, 20.5f, 0f), "Entities", 0, true, 0f);

            // =================================================================
            // ZONE 5: OBSIDIAN CITADEL (SOUTH — MULTI-PHASE BLACK LANCER WORLD BOSS!)
            // =================================================================
            PlaceStaticProp(envRoot.transform, "Black_Castle", $"{ArtRoot}/Buildings/Black Buildings/Castle.png", new Vector3(0f, -31.8f, 0f), "Entities", true, 1.95f);
            PlaceStaticProp(envRoot.transform, "Black_Tower_W", $"{ArtRoot}/Buildings/Black Buildings/Tower.png", new Vector3(-12.5f, -30.5f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Black_Tower_E", $"{ArtRoot}/Buildings/Black Buildings/Tower.png", new Vector3(12.5f, -30.5f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Black_Barracks_W", $"{ArtRoot}/Buildings/Black Buildings/Barracks.png", new Vector3(-14.5f, -22.5f, 0f), "Entities", true, 1.15f);
            PlaceStaticProp(envRoot.transform, "Black_Archery_E", $"{ArtRoot}/Buildings/Black Buildings/Archery.png", new Vector3(14.5f, -22.5f, 0f), "Entities", true, 1.15f);
            PlaceStaticProp(envRoot.transform, "Black_House3", $"{ArtRoot}/Buildings/Black Buildings/House3.png", new Vector3(15.2f, -31.5f, 0f), "Entities", true, 0.95f);
            PlaceAnimatedProp(envRoot.transform, "Boss_Fire_L", $"{ArtRoot}/Particle FX/Fire_03.png", anims.Fire3, new Vector3(-5.8f, -28.0f, 0f), "Entities", 0, true, 0.3f);
            PlaceAnimatedProp(envRoot.transform, "Boss_Fire_R", $"{ArtRoot}/Particle FX/Fire_03.png", anims.Fire3, new Vector3(5.8f, -28.0f, 0f), "Entities", 0, true, 0.3f);
            PlaceStaticProp(envRoot.transform, "Obsidian_Rock1", $"{ArtRoot}/Terrain/Decorations/Rocks/Rock3.png", new Vector3(-8.5f, -21.5f, 0f), "Entities", true, 0.35f);
            PlaceStaticProp(envRoot.transform, "Obsidian_Rock2", $"{ArtRoot}/Terrain/Decorations/Rocks/Rock4.png", new Vector3(8.5f, -21.5f, 0f), "Entities", true, 0.35f);

            // =================================================================
            // SPAWN OPEN-WORLD ENEMY CAMPS (4 STRONGHOLDS!)
            // =================================================================
            GameObject enemiesRoot = new GameObject("WorldEnemies");

            EnemyBase SpawnAt(GameObject prefab, Vector3 pos)
            {
                GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.SetParent(enemiesRoot.transform);
                go.transform.position = pos;
                return go.GetComponent<EnemyBase>();
            }

            // Camp 1: Emerald Timberwoods (East)
            var campEast = new WorldCampDefinition { campId = "camp_east", campTitle = "Emerald Timberwoods Outpost", center = new Vector2(34f, 0f), isMainObjective = true };
            campEast.campEnemies.Add(SpawnAt(prefabs.YellowWarrior, new Vector3(31.5f, 2.2f, 0)));
            campEast.campEnemies.Add(SpawnAt(prefabs.YellowWarrior, new Vector3(33.5f, -2.5f, 0)));
            campEast.campEnemies.Add(SpawnAt(prefabs.YellowArcher, new Vector3(37.5f, 2.8f, 0)));
            campEast.campEnemies.Add(SpawnAt(prefabs.YellowArcher, new Vector3(38.0f, -3.5f, 0)));
            campEast.leaderEnemy = SpawnAt(prefabs.YellowCaptain, new Vector3(36.0f, 0.2f, 0));
            campEast.campEnemies.Add(campEast.leaderEnemy);

            // Camp 2: Sunlit Goldfields (West)
            var campWest = new WorldCampDefinition { campId = "camp_west", campTitle = "Sunlit Goldfields Camp", center = new Vector2(-34f, 0f), isMainObjective = true };
            campWest.campEnemies.Add(SpawnAt(prefabs.RedWarrior, new Vector3(-31.0f, 2.5f, 0)));
            campWest.campEnemies.Add(SpawnAt(prefabs.RedWarrior, new Vector3(-33.0f, -2.8f, 0)));
            campWest.campEnemies.Add(SpawnAt(prefabs.RedArcher, new Vector3(-37.2f, 3.2f, 0)));
            campWest.campEnemies.Add(SpawnAt(prefabs.RedArcher, new Vector3(-37.8f, -3.5f, 0)));
            campWest.leaderEnemy = SpawnAt(prefabs.RedCaptain, new Vector3(-36.2f, -0.2f, 0));
            campWest.campEnemies.Add(campWest.leaderEnemy);

            // Camp 3: Violet Sanctuary (North)
            var campNorth = new WorldCampDefinition { campId = "camp_north", campTitle = "Violet Sanctuary Altar", center = new Vector2(0f, 26f), isMainObjective = true };
            campNorth.campEnemies.Add(SpawnAt(prefabs.PurpleWarrior, new Vector3(-4.2f, 24.5f, 0)));
            campNorth.campEnemies.Add(SpawnAt(prefabs.PurpleWarrior, new Vector3(4.2f, 24.5f, 0)));
            campNorth.campEnemies.Add(SpawnAt(prefabs.PurpleArcher, new Vector3(-7.5f, 27.5f, 0)));
            campNorth.campEnemies.Add(SpawnAt(prefabs.PurpleMonk, new Vector3(6.8f, 28.0f, 0)));
            campNorth.leaderEnemy = SpawnAt(prefabs.PurpleBoss, new Vector3(0f, 27.8f, 0));
            campNorth.campEnemies.Add(campNorth.leaderEnemy);

            // Camp 4: Obsidian Citadel (South — World Boss!)
            var campSouth = new WorldCampDefinition { campId = "camp_south", campTitle = "Obsidian Citadel", center = new Vector2(0f, -26f), isMainObjective = true };
            campSouth.campEnemies.Add(SpawnAt(prefabs.BlackGuard, new Vector3(-5.5f, -23.5f, 0)));
            campSouth.campEnemies.Add(SpawnAt(prefabs.BlackGuard, new Vector3(5.5f, -23.5f, 0)));
            campSouth.campEnemies.Add(SpawnAt(prefabs.RedArcher, new Vector3(-9.5f, -26.2f, 0)));
            campSouth.campEnemies.Add(SpawnAt(prefabs.PurpleMonk, new Vector3(9.5f, -26.2f, 0)));
            campSouth.leaderEnemy = SpawnAt(prefabs.BlackLancerBoss, new Vector3(0f, -26.8f, 0));
            campSouth.campEnemies.Add(campSouth.leaderEnemy);

            // --- Player Instance in Center Hub Courtyard ---
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.PlayerWarrior);
            playerObj.transform.position = new Vector3(0f, -0.5f, 0f);
            camRig.SetTarget(playerObj.transform);

            // --- Core Managers + SaveSystem + Forge + Quests + Companions + Cursors ---
            GameObject sysRoot = new GameObject("GameSystems");
            sysRoot.AddComponent<DisplaySettingsManager>();
            sysRoot.AddComponent<WorldLandBounds>();
            sysRoot.AddComponent<SaveSystem>();
            sysRoot.AddComponent<GameManager>();
            sysRoot.AddComponent<HitStopManager>();
            sysRoot.AddComponent<InventorySystem>().ConfigureCatalog(items.IronBlade, items.RoastMeat, items.ShopStock, items.AllItems);

            sysRoot.AddComponent<BlacksmithSystem>().ConfigureRecipes(new List<CraftRecipe>
            {
                new CraftRecipe { recipeId = "recipe_storm_sword", resultItem = items.StormSword, resultCount = 1, goldCost = 90, woodCost = 4, oreCost = 3, fishCost = 0 },
                new CraftRecipe { recipeId = "recipe_dragon_bulwark", resultItem = items.DragonBulwark, resultCount = 1, goldCost = 110, woodCost = 4, oreCost = 4, fishCost = 0 },
                new CraftRecipe { recipeId = "recipe_angler_ring", resultItem = items.AnglerRing, resultCount = 1, goldCost = 70, woodCost = 0, oreCost = 2, fishCost = 2 },
                new CraftRecipe { recipeId = "recipe_elixir_pack", resultItem = items.MonkElixir, resultCount = 2, goldCost = 35, woodCost = 2, oreCost = 0, fishCost = 1 }
            });

            Sprite LoadAv(int n) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Human Avatars/Avatars_{n:00}.png");
            sysRoot.AddComponent<QuestSystem>().ConfigureQuests(new List<QuestEntry>
            {
                new QuestEntry { questId = "q_lumber", goalKind = QuestGoalKind.CollectWood, targetCount = 6, rewardGold = 55, rewardXp = 75, rewardItem = items.RoastMeat, rewardItemCount = 2, giverAvatar = LoadAv(2) },
                new QuestEntry { questId = "q_ore", goalKind = QuestGoalKind.CollectOre, targetCount = 4, rewardGold = 85, rewardXp = 100, rewardItem = items.MonkElixir, rewardItemCount = 1, giverAvatar = LoadAv(3) },
                new QuestEntry { questId = "q_fish", goalKind = QuestGoalKind.CatchFish, targetCount = 3, rewardGold = 70, rewardXp = 80, rewardItem = items.GoldenKoi, rewardItemCount = 1, giverAvatar = LoadAv(4) },
                new QuestEntry { questId = "q_east", goalKind = QuestGoalKind.ClearEastCamp, targetCount = 1, rewardGold = 100, rewardXp = 140, rewardItem = items.MonkElixir, rewardItemCount = 2, giverAvatar = LoadAv(5) },
                new QuestEntry { questId = "q_north", goalKind = QuestGoalKind.ClearNorthCamp, targetCount = 1, rewardGold = 150, rewardXp = 200, rewardItem = items.StormSword, rewardItemCount = 1, giverAvatar = LoadAv(6) },
                new QuestEntry { questId = "q_boss", goalKind = QuestGoalKind.ClearSouthBoss, targetCount = 1, rewardGold = 300, rewardXp = 400, rewardItem = items.DragonBulwark, rewardItemCount = 1, giverAvatar = LoadAv(7) }
            });

            sysRoot.AddComponent<CompanionManager>().ConfigurePrefabs(prefabs.CompanionArcher, prefabs.CompanionLancer, prefabs.CompanionMonk);

            sysRoot.AddComponent<CursorManager>().Configure(
                AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/UI Elements/UI Elements/Cursors/Cursor_01.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/UI Elements/UI Elements/Cursors/Cursor_02.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/UI Elements/UI Elements/Cursors/Cursor_03.png"),
                AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtRoot}/UI Elements/UI Elements/Cursors/Cursor_04.png")
            );

            var zones = new List<WorldZoneInfo>
            {
                new WorldZoneInfo { zoneId = "hub", displayName = "Blue Bastion Sanctuary", subtitle = "Safe Hub · Shop & Healer", worldBounds = new Rect(-17, -11, 34, 22), themeColor = new Color(0.65f, 0.90f, 1f), isSafeZone = true },
                new WorldZoneInfo { zoneId = "east", displayName = "Emerald Timberwoods", subtitle = "Danger Lv.1 · Chop Trees & Bandits", worldBounds = new Rect(17, -14, 34, 28), themeColor = new Color(0.65f, 1f, 0.55f) },
                new WorldZoneInfo { zoneId = "west", displayName = "Sunlit Goldfields", subtitle = "Danger Lv.2 · Mine Gold & Raiders", worldBounds = new Rect(-50, -14, 33, 28), themeColor = new Color(1f, 0.88f, 0.42f) },
                new WorldZoneInfo { zoneId = "north", displayName = "Violet Sanctuary", subtitle = "Danger Lv.3 · Mystic Cult & Clerics", worldBounds = new Rect(-22, 11, 44, 29), themeColor = new Color(0.86f, 0.65f, 1f) },
                new WorldZoneInfo { zoneId = "south", displayName = "Obsidian Citadel", subtitle = "Danger Lv.4 · World Boss Keep", worldBounds = new Rect(-24, -40, 48, 29), themeColor = new Color(1f, 0.48f, 0.45f) }
            };
            sysRoot.AddComponent<OpenWorldDirector>().ConfigureWorld(zones, new List<WorldCampDefinition> { campEast, campWest, campNorth, campSouth });

            AudioManager audioMgr = sysRoot.AddComponent<AudioManager>();
            audioMgr.ConfigureClips(
                LoadAudio("Assets/Audio/BGM/BGM_BastionTheme.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Slash.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_HeavySlash.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Hit.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Parry.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Dash.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Arrow.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Explosion.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Heal.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_PickupGold.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_PickupMeat.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_LevelUp.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_WaveHorn.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Victory.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_Defeat.wav"),
                LoadAudio("Assets/Audio/SFX/SFX_UIClick.wav")
            );

            // --- Build Upgraded HUD + Bag + Shop + Minimap + Shell UI ---
            TinySwordsUiBuilder.BuildCompleteUiAndEventSystem();

            // Save Scene & Register in Build Settings
            string scenePath = "Assets/Scenes/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
        }

        private static void BuildInsetShorelineColliders()
        {
            // Exact ocean barrier slabs inset to match WorldLandBounds dry-land rects
            // Bridges remain wide open: E/W bridges at y in [-2.1, 3.1], N/S bridges at x in [-2.1, 3.1]
            GameObject root = new GameObject("ShorelineColliders");

            void AddOceanSlab(string name, float xMin, float xMax, float yMin, float yMax)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(root.transform, false);
                go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                BoxCollider2D bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(xMax - xMin, yMax - yMin);
            }

            // Four inner-sea quadrants between Center Hub and the 4 outer islands (also act as bridge guardrails!)
            AddOceanSlab("Sea_NE_Corner",  15.2f,  22.8f,   3.1f,  18.8f);
            AddOceanSlab("Sea_SE_Corner",  15.2f,  22.8f, -17.8f,  -2.1f);
            AddOceanSlab("Sea_NW_Corner", -21.8f, -15.2f,   3.1f,  18.8f);
            AddOceanSlab("Sea_SW_Corner", -21.8f, -15.2f, -17.8f,  -2.1f);

            // North/South gap strips between Center Hub & North/South Islands outside the N/S bridges
            AddOceanSlab("Sea_N_LeftGap",  -15.2f,  -2.1f,   9.1f,  18.8f);
            AddOceanSlab("Sea_N_RightGap",   3.1f,  15.2f,   9.1f,  18.8f);
            AddOceanSlab("Sea_S_LeftGap",  -15.2f,  -2.1f, -17.8f,  -9.1f);
            AddOceanSlab("Sea_S_RightGap",   3.1f,  15.2f, -17.8f,  -9.1f);

            // Outer ocean perimeter around East Island
            AddOceanSlab("Sea_East_Far",    46.2f,  56.0f, -16.0f,  16.0f);
            AddOceanSlab("Sea_East_North",  17.2f,  50.0f,  11.1f,  24.0f);
            AddOceanSlab("Sea_East_South",  19.2f,  50.0f, -24.0f, -11.1f);

            // Outer ocean perimeter around West Island
            AddOceanSlab("Sea_West_Far",   -56.0f, -45.2f, -16.0f,  16.0f);
            AddOceanSlab("Sea_West_North", -50.0f, -17.2f,  11.1f,  24.0f);
            AddOceanSlab("Sea_West_South", -50.0f, -19.2f, -24.0f, -11.1f);

            // Outer ocean perimeter around North Island
            AddOceanSlab("Sea_North_Far",  -24.0f,  24.0f,  36.1f,  46.0f);
            AddOceanSlab("Sea_North_West", -28.0f, -17.2f,  18.8f,  38.0f);
            AddOceanSlab("Sea_North_East",  17.2f,  28.0f,  18.8f,  38.0f);

            // Outer ocean perimeter around South Island
            AddOceanSlab("Sea_South_Far",  -26.0f,  26.0f, -46.0f, -35.1f);
            AddOceanSlab("Sea_South_West", -30.0f, -19.2f, -38.0f, -17.8f);
            AddOceanSlab("Sea_South_East",  19.2f,  30.0f, -38.0f, -17.8f);
        }

        private static Tilemap CreateTilemapChild(Transform parent, string name, string sortingLayer, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer r = go.AddComponent<TilemapRenderer>();
            r.sortingLayerName = sortingLayer;
            r.sortingOrder = sortingOrder;
            return tm;
        }

        private static GameObject PlaceStaticProp(Transform parent, string name, string spritePath, Vector3 pos, string sortingLayer, bool ySort, float colliderRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingLayerName = sortingLayer;
            if (ySort) go.AddComponent<YSortRenderer>().Configure(0, 0f, true);
            if (colliderRadius > 0f)
            {
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = colliderRadius;
                col.offset = new Vector2(0f, colliderRadius * 0.4f);
            }
            return go;
        }

        private static GameObject PlaceAnimatedProp(Transform parent, string name, string sheetPath, AnimatorController ctrl, Vector3 pos, string sortingLayer, int order, bool ySort, float colliderRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadOrderedSprites(sheetPath).FirstOrDefault();
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            go.AddComponent<Animator>().runtimeAnimatorController = ctrl;
            if (ySort) go.AddComponent<YSortRenderer>().Configure(0, 0f, true);
            if (colliderRadius > 0f)
            {
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = colliderRadius;
                col.offset = new Vector2(0f, colliderRadius * 0.35f);
            }
            return go;
        }

        private static void CreateCloud(Transform parent, string name, string spritePath, Vector3 pos, float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingLayerName = "Clouds";
            sr.color = new Color(1f, 1f, 1f, 0.52f);
            go.AddComponent<AmbientCloud>().Configure(speed, -56f, 56f);
        }

        private static AudioClip LoadAudio(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }
}
