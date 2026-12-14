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
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Combat;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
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
            Debug.Log("[TinySwordsBuilder] Entire ARPG Demo rebuilt successfully!");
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

            // 1. Compile 9-slice UI sprites & synthesize WAV audio
            CompileUiSprites();
            TinySwordsAudioSynth.GenerateAllAudioAssets();

            // 2. Slice & configure all Tiny Swords sprite sheets (Point, PPU=64, No MipMaps, Uncompressed)
            SliceAllTinySwordsAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 3. Create Tiles from Tilemap_color1 & Water
            var tiles = CreateTileAssets();

            // 4. Create Animations & AnimatorControllers
            var anims = CreateAllAnimations();

            // 5. Create ScriptableObject configs
            var configs = CreateScriptableObjectConfigs();

            // 6. Create Prefabs
            var prefabs = CreateAllPrefabs(anims, configs);

            // 7. Construct MainGame.unity scene
            BuildMainGameScene(tiles, anims, prefabs);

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
            PlayerSettings.productName = "Tiny Swords Bastion Blade";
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
        // 1. UI 9-SLICE COMPILER
        // =====================================================================
        private static void CompileUiSprites()
        {
            Stitch3x3SpacedSheet(
                $"{ArtRoot}/UI Elements/UI Elements/Papers/RegularPaper.png",
                $"{CompiledUiRoot}/UI_PaperPanel.png",
                new Vector4(48, 48, 48, 48));

            Stitch3x3SpacedSheet(
                $"{ArtRoot}/UI Elements/UI Elements/Papers/SpecialPaper.png",
                $"{CompiledUiRoot}/UI_SpecialPanel.png",
                new Vector4(48, 48, 48, 48));

            Stitch3x3SpacedSheet(
                $"{ArtRoot}/UI Elements/UI Elements/Buttons/BigBlueButton_Regular.png",
                $"{CompiledUiRoot}/UI_BlueButton.png",
                new Vector4(48, 48, 48, 48));

            Stitch3x3SpacedSheet(
                $"{ArtRoot}/UI Elements/UI Elements/Buttons/BigRedButton_Regular.png",
                $"{CompiledUiRoot}/UI_RedButton.png",
                new Vector4(48, 48, 48, 48));

            Stitch3x1SpacedBar(
                $"{ArtRoot}/UI Elements/UI Elements/Bars/BigBar_Base.png",
                $"{CompiledUiRoot}/UI_BarFrame.png",
                new Vector4(44, 16, 44, 16));

            CreateTintedFillStrip(
                $"{ArtRoot}/UI Elements/UI Elements/Bars/BigBar_Fill.png",
                $"{CompiledUiRoot}/UI_BarFill_Red.png",
                Color.white);

            CreateSolidBarTexture($"{CompiledUiRoot}/UI_BarFill_Gold.png", new Color(0.98f, 0.78f, 0.22f, 1f), new Color(1f, 0.92f, 0.55f, 1f), new Color(0.75f, 0.50f, 0.10f, 1f));
            CreateSolidBarTexture($"{CompiledUiRoot}/UI_BarFill_Boss.png", new Color(0.72f, 0.14f, 0.35f, 1f), new Color(0.95f, 0.32f, 0.45f, 1f), new Color(0.45f, 0.06f, 0.20f, 1f));
            CreateSolidBarTexture($"{CompiledUiRoot}/UI_SolidWhite.png", Color.white, Color.white, Color.white);

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            ConfigureSingleSprite($"{CompiledUiRoot}/UI_PaperPanel.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_SpecialPanel.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BlueButton.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_RedButton.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(48, 48, 48, 48));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFrame.png", PPU, new Vector2(0.5f, 0.5f), new Vector4(44, 16, 44, 16));
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFill_Red.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFill_Gold.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_BarFill_Boss.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{CompiledUiRoot}/UI_SolidWhite.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
        }

        private static void Stitch3x3SpacedSheet(string srcAssetPath, string dstAssetPath, Vector4 border)
        {
            string srcFull = Path.GetFullPath(srcAssetPath);
            if (!File.Exists(srcFull)) return;

            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(srcFull));

            // Source is 320x320: 64px tiles at offsets 0, 128, 256 on both axes
            Texture2D dst = new Texture2D(192, 192, TextureFormat.RGBA32, false);
            int[] offsets = { 0, 128, 256 };
            for (int ty = 0; ty < 3; ty++)
            {
                for (int tx = 0; tx < 3; tx++)
                {
                    Color[] block = src.GetPixels(offsets[tx], offsets[ty], 64, 64);
                    dst.SetPixels(tx * 64, ty * 64, 64, 64, block);
                }
            }
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(dstAssetPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void Stitch3x1SpacedBar(string srcAssetPath, string dstAssetPath, Vector4 border)
        {
            string srcFull = Path.GetFullPath(srcAssetPath);
            if (!File.Exists(srcFull)) return;

            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            src.LoadImage(File.ReadAllBytes(srcFull));

            Texture2D dst = new Texture2D(192, 64, TextureFormat.RGBA32, false);
            int[] offsets = { 0, 128, 256 };
            for (int tx = 0; tx < 3; tx++)
            {
                Color[] block = src.GetPixels(offsets[tx], 0, 64, 64);
                dst.SetPixels(tx * 64, 0, 64, 64, block);
            }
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

            // Find vertical opaque bounds of BigBar_Fill.png
            int minY = src.height;
            int maxY = 0;
            for (int y = 0; y < src.height; y++)
            {
                for (int x = 0; x < src.width; x++)
                {
                    if (src.GetPixel(x, y).a > 0.1f)
                    {
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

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
        // 2. SPRITE SLICING VIA ISpriteEditorDataProvider
        // =====================================================================
        private static void SliceAllTinySwordsAssets()
        {
            // Player: Blue Warrior (192x192 frames, feet pivot 0.5, 0.36)
            Vector2 unitPivot = new Vector2(0.5f, 0.36f);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack1.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack2.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Guard.png", 192, 192, unitPivot);

            // Enemy 1: Red Warrior
            SliceGridSheet($"{ArtRoot}/Units/Red Units/Warrior/Warrior_Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Red Units/Warrior/Warrior_Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Red Units/Warrior/Warrior_Attack1.png", 192, 192, unitPivot);

            // Enemy 2: Red Archer
            SliceGridSheet($"{ArtRoot}/Units/Red Units/Archer/Archer_Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Red Units/Archer/Archer_Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Red Units/Archer/Archer_Shoot.png", 192, 192, unitPivot);
            ConfigureSingleSprite($"{ArtRoot}/Units/Red Units/Archer/Arrow.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);

            // Enemy 3: Black Lancer Boss (320x320 frames)
            Vector2 lancerPivot = new Vector2(0.5f, 0.40f);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Idle.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Run.png", 320, 320, lancerPivot);
            SliceGridSheet($"{ArtRoot}/Units/Black Units/Lancer/Lancer_Right_Attack.png", 320, 320, lancerPivot);

            // Enemy 4: Purple Monk Support
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Idle.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Run.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Heal.png", 192, 192, unitPivot);
            SliceGridSheet($"{ArtRoot}/Units/Purple Units/Monk/Heal_Effect.png", 192, 192, new Vector2(0.5f, 0.4f));

            // Particle FX
            SliceGridSheet($"{ArtRoot}/Particle FX/Dust_01.png", 64, 64, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Dust_02.png", 64, 64, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Explosion_01.png", 192, 192, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Explosion_02.png", 192, 192, new Vector2(0.5f, 0.5f));
            SliceGridSheet($"{ArtRoot}/Particle FX/Fire_01.png", 64, 64, new Vector2(0.5f, 0.25f));

            // Terrain Tileset & Foam
            SliceGridSheet($"{ArtRoot}/Terrain/Tileset/Tilemap_color1.png", 64, 64, new Vector2(0.5f, 0.5f));
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Tileset/Water Background color.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            SliceGridSheet($"{ArtRoot}/Terrain/Tileset/Water Foam.png", 192, 192, new Vector2(0.5f, 0.5f));

            // Environment Animated Props & Static Props
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png", 192, 256, new Vector2(0.5f, 0.14f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png", 192, 256, new Vector2(0.5f, 0.14f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree3.png", 192, 192, new Vector2(0.5f, 0.18f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree4.png", 192, 192, new Vector2(0.5f, 0.18f));
            SliceGridSheet($"{ArtRoot}/Terrain/Decorations/Bushes/Bushe1.png", 128, 128, new Vector2(0.5f, 0.28f));
            SliceGridSheet($"{ArtRoot}/Terrain/Decorations/Bushes/Bushe2.png", 128, 128, new Vector2(0.5f, 0.28f));
            SliceGridSheet($"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", 128, 128, new Vector2(0.5f, 0.35f));

            // Buildings (base pivot for Y-sorting)
            Vector2 bldgPivot = new Vector2(0.5f, 0.14f);
            ConfigureSingleSprite($"{ArtRoot}/Buildings/Blue Buildings/Castle.png", PPU, bldgPivot, Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Buildings/Blue Buildings/Tower.png", PPU, bldgPivot, Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Buildings/Blue Buildings/House1.png", PPU, bldgPivot, Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Buildings/Blue Buildings/House2.png", PPU, bldgPivot, Vector4.zero);

            // Pickups, Rocks, Gold Stones, Clouds, UI Avatars & Icons
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource.png", PPU, new Vector2(0.5f, 0.4f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Meat/Meat Resource/Meat Resource.png", PPU, new Vector2(0.5f, 0.4f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone 1.png", PPU, new Vector2(0.5f, 0.28f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone 3.png", PPU, new Vector2(0.5f, 0.28f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Rocks/Rock1.png", PPU, new Vector2(0.5f, 0.35f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Rocks/Rock2.png", PPU, new Vector2(0.5f, 0.35f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Rocks/Rock3.png", PPU, new Vector2(0.5f, 0.35f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_01.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_02.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_03.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/UI Elements/UI Elements/Human Avatars/Avatars_01.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_01.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
            ConfigureSingleSprite($"{ArtRoot}/UI Elements/UI Elements/Icons/Icon_02.png", PPU, new Vector2(0.5f, 0.5f), Vector4.zero);
        }

        private static void ConfigureSingleSprite(string assetPath, int ppu, Vector2 pivot, Vector4 border)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning("[TinySwordsBuilder] Missing texture: " + assetPath);
                return;
            }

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
            if (importer == null)
            {
                Debug.LogWarning("[TinySwordsBuilder] Missing sheet: " + assetPath);
                return;
            }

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

            // Read true original pixel size from disk
            int origW = 0, origH = 0;
            Texture2D probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            probe.LoadImage(File.ReadAllBytes(Path.GetFullPath(assetPath)));
            origW = probe.width;
            origH = probe.height;
            UnityEngine.Object.DestroyImmediate(probe);

            int cols = origW / cellW;
            int rows = origH / cellH;
            if (cols <= 0 || rows <= 0) return;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null)
            {
                Debug.LogError("[TinySwordsBuilder] ISpriteEditorDataProvider unavailable for: " + assetPath);
                return;
            }
            dataProvider.InitSpriteEditorDataProvider();

            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            List<SpriteRect> rects = new List<SpriteRect>();
            List<SpriteNameFileIdPair> pairs = new List<SpriteNameFileIdPair>();

            int index = 0;
            // Top-to-bottom row ordering (row 0 = top)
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
            if (nameFileIdProvider != null)
            {
                nameFileIdProvider.SetNameFileIdPairs(pairs);
            }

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
        // 3. TILE ASSETS
        // =====================================================================
        private struct TilePaletteBundle
        {
            public Tile Water;
            public Tile GrassTL, GrassT, GrassTR;
            public Tile GrassL, GrassC, GrassR;
            public Tile GrassBL, GrassB, GrassBR;
            public Tile CliffTopL, CliffTopC, CliffTopR;
            public Tile CliffWallL, CliffWallC, CliffWallR;
        }

        private static TilePaletteBundle CreateTileAssets()
        {
            Sprite[] sheet = LoadOrderedSprites($"{ArtRoot}/Terrain/Tileset/Tilemap_color1.png");
            Sprite waterSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Terrain/Tileset/Water Background color.png");

            // Tilemap_color1 is 9 cols x 6 rows (top-to-bottom index = row * 9 + col)
            Tile MakeTile(string name, Sprite sp)
            {
                string path = $"Assets/Tilemaps/{name}.asset";
                Tile t = AssetDatabase.LoadAssetAtPath<Tile>(path);
                if (t == null)
                {
                    t = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(t, path);
                }
                t.sprite = sp;
                t.color = Color.white;
                EditorUtility.SetDirty(t);
                return t;
            }

            Sprite At(int col, int rowFromTop) => sheet[rowFromTop * 9 + col];

            return new TilePaletteBundle
            {
                Water = MakeTile("Tile_Water", waterSprite),
                GrassTL = MakeTile("Tile_Grass_TL", At(0, 0)),
                GrassT = MakeTile("Tile_Grass_T", At(1, 0)),
                GrassTR = MakeTile("Tile_Grass_TR", At(2, 0)),
                GrassL = MakeTile("Tile_Grass_L", At(0, 1)),
                GrassC = MakeTile("Tile_Grass_C", At(1, 1)),
                GrassR = MakeTile("Tile_Grass_R", At(2, 1)),
                GrassBL = MakeTile("Tile_Grass_BL", At(0, 2)),
                GrassB = MakeTile("Tile_Grass_B", At(1, 2)),
                GrassBR = MakeTile("Tile_Grass_BR", At(2, 2)),
                CliffTopL = MakeTile("Tile_CliffTop_L", At(5, 3)),
                CliffTopC = MakeTile("Tile_CliffTop_C", At(6, 3)),
                CliffTopR = MakeTile("Tile_CliffTop_R", At(7, 3)),
                CliffWallL = MakeTile("Tile_CliffWall_L", At(5, 4)),
                CliffWallC = MakeTile("Tile_CliffWall_C", At(6, 4)),
                CliffWallR = MakeTile("Tile_CliffWall_R", At(7, 4))
            };
        }

        // =====================================================================
        // 4. ANIMATIONS & ANIMATOR CONTROLLERS
        // =====================================================================
        private struct AnimationBundle
        {
            public AnimatorController PlayerWarrior;
            public AnimatorController RedWarrior;
            public AnimatorController RedArcher;
            public AnimatorController BlackLancer;
            public AnimatorController PurpleMonk;
            public AnimatorController Tree1, Tree2, Tree3;
            public AnimatorController Bush1, Bush2;
            public AnimatorController WaterFoam;
            public AnimatorController Fire;
            public AnimatorController Sheep;
        }

        private static AnimationBundle CreateAllAnimations()
        {
            AnimationBundle b = new AnimationBundle();

            // Player Blue Warrior
            var pIdle = CreateSpriteClip("Assets/Animations/Player/Player_Idle.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png", 10f, true);
            var pRun = CreateSpriteClip("Assets/Animations/Player/Player_Run.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Run.png", 12f, true);
            var pGuard = CreateSpriteClip("Assets/Animations/Player/Player_Guard.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Guard.png", 10f, true);
            var pAtk1 = CreateSpriteClip("Assets/Animations/Player/Player_Attack1.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack1.png", 14f, false);
            var pAtk2 = CreateSpriteClip("Assets/Animations/Player/Player_Attack2.anim", $"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Attack2.png", 14f, false);
            b.PlayerWarrior = CreatePlayerController("Assets/Animations/Player/AC_PlayerWarrior.controller", pIdle, pRun, pGuard, pAtk1, pAtk2);

            // Red Warrior
            var rwIdle = CreateSpriteClip("Assets/Animations/Enemies/RedWarrior_Idle.anim", $"{ArtRoot}/Units/Red Units/Warrior/Warrior_Idle.png", 9f, true);
            var rwRun = CreateSpriteClip("Assets/Animations/Enemies/RedWarrior_Run.anim", $"{ArtRoot}/Units/Red Units/Warrior/Warrior_Run.png", 11f, true);
            var rwAtk = CreateSpriteClip("Assets/Animations/Enemies/RedWarrior_Attack.anim", $"{ArtRoot}/Units/Red Units/Warrior/Warrior_Attack1.png", 12f, false);
            b.RedWarrior = CreateEnemyController("Assets/Animations/Enemies/AC_RedWarrior.controller", rwIdle, rwRun, rwAtk);

            // Red Archer
            var raIdle = CreateSpriteClip("Assets/Animations/Enemies/RedArcher_Idle.anim", $"{ArtRoot}/Units/Red Units/Archer/Archer_Idle.png", 9f, true);
            var raRun = CreateSpriteClip("Assets/Animations/Enemies/RedArcher_Run.anim", $"{ArtRoot}/Units/Red Units/Archer/Archer_Run.png", 10f, true);
            var raAtk = CreateSpriteClip("Assets/Animations/Enemies/RedArcher_Shoot.anim", $"{ArtRoot}/Units/Red Units/Archer/Archer_Shoot.png", 13f, false);
            b.RedArcher = CreateEnemyController("Assets/Animations/Enemies/AC_RedArcher.controller", raIdle, raRun, raAtk);

            // Black Lancer Boss
            var blIdle = CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_Idle.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Idle.png", 10f, true);
            var blRun = CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_Run.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Run.png", 12f, true);
            var blAtk = CreateSpriteClip("Assets/Animations/Enemies/BlackLancer_Attack.anim", $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Right_Attack.png", 11f, false);
            b.BlackLancer = CreateEnemyController("Assets/Animations/Enemies/AC_BlackLancer.controller", blIdle, blRun, blAtk);

            // Purple Monk
            var pmIdle = CreateSpriteClip("Assets/Animations/Enemies/PurpleMonk_Idle.anim", $"{ArtRoot}/Units/Purple Units/Monk/Idle.png", 9f, true);
            var pmRun = CreateSpriteClip("Assets/Animations/Enemies/PurpleMonk_Run.anim", $"{ArtRoot}/Units/Purple Units/Monk/Run.png", 10f, true);
            var pmHeal = CreateSpriteClip("Assets/Animations/Enemies/PurpleMonk_Heal.anim", $"{ArtRoot}/Units/Purple Units/Monk/Heal.png", 13f, false);
            b.PurpleMonk = CreateEnemyController("Assets/Animations/Enemies/AC_PurpleMonk.controller", pmIdle, pmRun, pmHeal);

            // Environment Loops
            b.Tree1 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree1.controller",
                CreateSpriteClip("Assets/Animations/Environment/Tree1_Sway.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png", 7f, true));
            b.Tree2 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree2.controller",
                CreateSpriteClip("Assets/Animations/Environment/Tree2_Sway.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png", 7f, true));
            b.Tree3 = CreateSingleLoopController("Assets/Animations/Environment/AC_Tree3.controller",
                CreateSpriteClip("Assets/Animations/Environment/Tree3_Sway.anim", $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree3.png", 7f, true));
            b.Bush1 = CreateSingleLoopController("Assets/Animations/Environment/AC_Bush1.controller",
                CreateSpriteClip("Assets/Animations/Environment/Bush1_Sway.anim", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe1.png", 7f, true));
            b.Bush2 = CreateSingleLoopController("Assets/Animations/Environment/AC_Bush2.controller",
                CreateSpriteClip("Assets/Animations/Environment/Bush2_Sway.anim", $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe2.png", 7f, true));
            b.WaterFoam = CreateSingleLoopController("Assets/Animations/Environment/AC_WaterFoam.controller",
                CreateSpriteClip("Assets/Animations/Environment/WaterFoam.anim", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", 10f, true));
            b.Fire = CreateSingleLoopController("Assets/Animations/Environment/AC_Fire.controller",
                CreateSpriteClip("Assets/Animations/Environment/Fire.anim", $"{ArtRoot}/Particle FX/Fire_01.png", 12f, true));
            b.Sheep = CreateSingleLoopController("Assets/Animations/Environment/AC_Sheep.controller",
                CreateSpriteClip("Assets/Animations/Environment/Sheep.anim", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", 6f, true));

            return b;
        }

        private static AnimationClip CreateSpriteClip(string clipPath, string sheetPath, float fps, bool loop)
        {
            Sprite[] sprites = LoadOrderedSprites(sheetPath);
            AnimationClip clip = new AnimationClip { frameRate = fps };

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = sprites[i]
                };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
            {
                AssetDatabase.DeleteAsset(clipPath);
            }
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

            // Idle <-> Run
            var t1 = sIdle.AddTransition(sRun); t1.hasExitTime = false; t1.duration = 0f; t1.AddCondition(AnimatorConditionMode.If, 0, "IsMoving");
            var t2 = sRun.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "IsMoving");

            // Guard
            var tG1 = sIdle.AddTransition(sGuard); tG1.hasExitTime = false; tG1.duration = 0f; tG1.AddCondition(AnimatorConditionMode.If, 0, "IsGuarding");
            var tG2 = sRun.AddTransition(sGuard); tG2.hasExitTime = false; tG2.duration = 0f; tG2.AddCondition(AnimatorConditionMode.If, 0, "IsGuarding");
            var tGOut = sGuard.AddTransition(sIdle); tGOut.hasExitTime = false; tGOut.duration = 0f; tGOut.AddCondition(AnimatorConditionMode.IfNot, 0, "IsGuarding");

            // AnyState -> Attack1 / Attack2 -> Idle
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

        // =====================================================================
        // 5. SCRIPTABLE OBJECT CONFIGS
        // =====================================================================
        private struct ConfigBundle
        {
            public PlayerStatsData PlayerStats;
            public EnemyData RedWarrior;
            public EnemyData RedArcher;
            public EnemyData PurpleMonk;
            public EnemyData BlackLancerBoss;
        }

        private static ConfigBundle CreateScriptableObjectConfigs()
        {
            PlayerStatsData pStats = CreateOrUpdateAsset<PlayerStatsData>("Assets/ScriptableObjects/Config/PlayerStats.asset", s =>
            {
                s.maxHp = 130;
                s.moveSpeed = 5.6f;
                s.dashSpeed = 14f;
                s.dashDuration = 0.20f;
                s.dashCooldown = 0.85f;
                s.attack1Damage = 24;
                s.attack2Damage = 38;
                s.spinSkillDamage = 55;
                s.spinSkillRadius = 2.6f;
                s.spinSkillCooldown = 4.2f;
                s.perfectParryWindow = 0.26f;
            });

            EnemyData rw = CreateOrUpdateAsset<EnemyData>("Assets/ScriptableObjects/Config/Enemy_RedWarrior.asset", e =>
            {
                e.displayName = "Crimson Raider";
                e.role = EnemyRole.MeleeWarrior;
                e.isBoss = false;
                e.maxHp = 65;
                e.moveSpeed = 2.85f;
                e.attackDamage = 14;
                e.attackRange = 1.5f;
                e.attackCooldown = 1.35f;
                e.telegraphDuration = 0.42f;
                e.scoreValue = 100;
                e.xpValue = 28;
                e.goldDropCount = 2;
                e.meatDropChance = 0.28f;
            });

            EnemyData ra = CreateOrUpdateAsset<EnemyData>("Assets/ScriptableObjects/Config/Enemy_RedArcher.asset", e =>
            {
                e.displayName = "Crimson Marksman";
                e.role = EnemyRole.RangedArcher;
                e.isBoss = false;
                e.maxHp = 48;
                e.moveSpeed = 2.55f;
                e.attackDamage = 12;
                e.attackRange = 7.8f;
                e.preferredRange = 5.6f;
                e.attackCooldown = 2.05f;
                e.telegraphDuration = 0.46f;
                e.projectileSpeed = 9.0f;
                e.scoreValue = 120;
                e.xpValue = 32;
                e.goldDropCount = 2;
                e.meatDropChance = 0.24f;
            });

            EnemyData pm = CreateOrUpdateAsset<EnemyData>("Assets/ScriptableObjects/Config/Enemy_PurpleMonk.asset", e =>
            {
                e.displayName = "Violet Cleric";
                e.role = EnemyRole.SupportMonk;
                e.isBoss = false;
                e.maxHp = 58;
                e.moveSpeed = 2.4f;
                e.attackDamage = 8;
                e.attackCooldown = 3.2f;
                e.telegraphDuration = 0.55f;
                e.healAmount = 26;
                e.healRadius = 4.6f;
                e.scoreValue = 160;
                e.xpValue = 40;
                e.goldDropCount = 3;
                e.meatDropChance = 0.45f;
            });

            EnemyData boss = CreateOrUpdateAsset<EnemyData>("Assets/ScriptableObjects/Config/Enemy_BlackLancerBoss.asset", e =>
            {
                e.displayName = "Black Lancer Commander";
                e.role = EnemyRole.EliteLancerBoss;
                e.isBoss = true;
                e.maxHp = 340;
                e.moveSpeed = 3.15f;
                e.knockbackResistance = 0.65f;
                e.attackDamage = 24;
                e.attackRange = 2.25f;
                e.attackCooldown = 1.65f;
                e.telegraphDuration = 0.50f;
                e.scoreValue = 650;
                e.xpValue = 120;
                e.goldDropCount = 8;
                e.meatDropChance = 1.0f;
            });

            return new ConfigBundle
            {
                PlayerStats = pStats,
                RedWarrior = rw,
                RedArcher = ra,
                PurpleMonk = pm,
                BlackLancerBoss = boss
            };
        }

        private static T CreateOrUpdateAsset<T>(string path, Action<T> setup) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            setup(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        // =====================================================================
        // 6. PREFABS
        // =====================================================================
        private struct PrefabBundle
        {
            public GameObject PlayerWarrior;
            public GameObject RedWarrior;
            public GameObject RedArcher;
            public GameObject PurpleMonk;
            public GameObject BlackLancerBoss;
            public GameObject EnemyArrow;
            public GameObject PickupGold;
            public GameObject PickupMeat;
            public GameObject FxDustDash;
            public GameObject FxHitExplosion;
            public GameObject FxBigExplosion;
            public GameObject FxHealAura;
        }

        private static PrefabBundle CreateAllPrefabs(AnimationBundle anims, ConfigBundle cfg)
        {
            PrefabBundle p = new PrefabBundle();

            // FX Prefabs
            p.FxDustDash = CreateFxPrefab("Assets/Prefabs/FX/FX_DustDash.prefab", $"{ArtRoot}/Particle FX/Dust_01.png", 16f);
            p.FxHitExplosion = CreateFxPrefab("Assets/Prefabs/FX/FX_HitExplosion.prefab", $"{ArtRoot}/Particle FX/Dust_02.png", 20f);
            p.FxBigExplosion = CreateFxPrefab("Assets/Prefabs/FX/FX_BigExplosion.prefab", $"{ArtRoot}/Particle FX/Explosion_01.png", 16f);
            p.FxHealAura = CreateFxPrefab("Assets/Prefabs/FX/FX_HealAura.prefab", $"{ArtRoot}/Units/Purple Units/Monk/Heal_Effect.png", 16f);

            // Pickups
            p.PickupGold = CreatePickupPrefab("Assets/Prefabs/Pickups/Pickup_Gold.prefab",
                $"{ArtRoot}/Terrain/Resources/Gold/Gold Resource/Gold_Resource.png", PickupType.Gold, 1, 0.78f, p.FxDustDash);
            p.PickupMeat = CreatePickupPrefab("Assets/Prefabs/Pickups/Pickup_Meat.prefab",
                $"{ArtRoot}/Terrain/Resources/Meat/Meat Resource/Meat Resource.png", PickupType.Meat, 32, 0.95f, p.FxHealAura);

            // Enemy Arrow Projectile
            {
                GameObject go = new GameObject("EnemyArrow");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/Units/Red Units/Archer/Arrow.png");
                sr.sortingLayerName = "FX";
                sr.sortingOrder = 50;

                Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.24f;
                col.isTrigger = true;

                go.AddComponent<Projectile2D>();
                p.EnemyArrow = SavePrefab(go, "Assets/Prefabs/Combat/EnemyArrow.prefab");
            }

            // Player Warrior Prefab
            {
                GameObject go = new GameObject("PlayerWarrior");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = LoadOrderedSprites($"{ArtRoot}/Units/Blue Units/Warrior/Warrior_Idle.png").FirstOrDefault();
                sr.sortingLayerName = "Entities";

                Animator anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = anims.PlayerWarrior;

                Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;

                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = 0.42f;
                col.offset = new Vector2(0f, 0.08f);

                go.AddComponent<YSortRenderer>();
                go.AddComponent<HealthSystem>();
                PlayerController pc = go.AddComponent<PlayerController>();
                pc.ConfigurePrefabs(cfg.PlayerStats, p.FxDustDash, p.FxHitExplosion, p.FxBigExplosion);

                p.PlayerWarrior = SavePrefab(go, "Assets/Prefabs/Player/PlayerWarrior.prefab");
            }

            // Enemies
            p.RedWarrior = CreateEnemyPrefab<EnemyMeleeAI>(
                "Assets/Prefabs/Enemies/Enemy_RedWarrior.prefab",
                "Enemy_RedWarrior",
                $"{ArtRoot}/Units/Red Units/Warrior/Warrior_Idle.png",
                anims.RedWarrior, cfg.RedWarrior, 0.42f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);

            p.RedArcher = CreateEnemyPrefab<EnemyArcherAI>(
                "Assets/Prefabs/Enemies/Enemy_RedArcher.prefab",
                "Enemy_RedArcher",
                $"{ArtRoot}/Units/Red Units/Archer/Archer_Idle.png",
                anims.RedArcher, cfg.RedArcher, 0.38f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat,
                ai => ai.ConfigureArrow(p.EnemyArrow, p.FxHitExplosion));

            p.PurpleMonk = CreateEnemyPrefab<EnemyMonkAI>(
                "Assets/Prefabs/Enemies/Enemy_PurpleMonk.prefab",
                "Enemy_PurpleMonk",
                $"{ArtRoot}/Units/Purple Units/Monk/Idle.png",
                anims.PurpleMonk, cfg.PurpleMonk, 0.40f, 1.0f, p.FxBigExplosion, p.PickupGold, p.PickupMeat,
                ai => ai.ConfigureHealFx(p.FxHealAura));

            p.BlackLancerBoss = CreateEnemyPrefab<EnemyMeleeAI>(
                "Assets/Prefabs/Enemies/Enemy_BlackLancerBoss.prefab",
                "Enemy_BlackLancerBoss",
                $"{ArtRoot}/Units/Black Units/Lancer/Lancer_Idle.png",
                anims.BlackLancer, cfg.BlackLancerBoss, 0.58f, 1.15f, p.FxBigExplosion, p.PickupGold, p.PickupMeat);

            return p;
        }

        private static GameObject CreateFxPrefab(string prefabPath, string sheetPath, float fps)
        {
            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite[] frames = LoadOrderedSprites(sheetPath);
            if (frames.Length > 0) sr.sprite = frames[0];
            sr.sortingLayerName = "FX";
            sr.sortingOrder = 100;

            OneShotSpriteFX fx = go.AddComponent<OneShotSpriteFX>();
            fx.Setup(frames, fps);
            return SavePrefab(go, prefabPath);
        }

        private static GameObject CreatePickupPrefab(string prefabPath, string spritePath, PickupType type, int amount, float scale, GameObject fxPrefab)
        {
            GameObject go = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            go.transform.localScale = Vector3.one * scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingLayerName = "Entities";

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.55f;
            col.isTrigger = true;

            go.AddComponent<YSortRenderer>();
            PickupItem item = go.AddComponent<PickupItem>();
            item.Configure(type, amount, fxPrefab);

            return SavePrefab(go, prefabPath);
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

            Animator anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = colliderRadius;
            col.offset = new Vector2(0f, 0.1f);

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
        // 7. MAIN GAME SCENE CONSTRUCTION
        // =====================================================================
        private static void BuildMainGameScene(TilePaletteBundle tiles, AnimationBundle anims, PrefabBundle prefabs)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Global URP 2D Light ---
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D globalLight = lightGo.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1.0f;
            globalLight.color = new Color(1f, 0.985f, 0.95f, 1f);

            // --- Main Camera (Pixel Perfect + CameraRig2D) ---
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.625f;
            cam.backgroundColor = new Color(0.24f, 0.62f, 0.69f, 1f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.allowDynamicResolution = false;
            camGo.AddComponent<AudioListener>();

            UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera ppc = camGo.AddComponent<UnityEngine.Experimental.Rendering.Universal.PixelPerfectCamera>();
            ppc.assetsPPU = PPU;
            ppc.refResolutionX = 640;
            ppc.refResolutionY = 360;

            CameraRig2D camRig = camGo.AddComponent<CameraRig2D>();
            camRig.SetBounds(new Vector2(-9.5f, -4.5f), new Vector2(9.5f, 5.2f));

            // --- World Grid & Tilemaps ---
            GameObject gridGo = new GameObject("WorldGrid");
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            // Water Tilemap
            Tilemap waterMap = CreateTilemapChild(gridGo.transform, "Tilemap_Water", "Water", 0);
            for (int x = -28; x <= 28; x++)
            {
                for (int y = -18; y <= 18; y++)
                {
                    waterMap.SetTile(new Vector3Int(x, y, 0), tiles.Water);
                }
            }

            // Island Ground Tilemap (28 x 16 lush island: x in [-14..13], y in [-8..7])
            Tilemap groundMap = CreateTilemapChild(gridGo.transform, "Tilemap_Ground", "Ground", 0);
            int minX = -14, maxX = 13, minY = -8, maxY = 7;
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Tile tile = tiles.GrassC;
                    if (y == maxY) tile = x == minX ? tiles.GrassTL : (x == maxX ? tiles.GrassTR : tiles.GrassT);
                    else if (y == minY) tile = x == minX ? tiles.GrassBL : (x == maxX ? tiles.GrassBR : tiles.GrassB);
                    else if (x == minX) tile = tiles.GrassL;
                    else if (x == maxX) tile = tiles.GrassR;
                    groundMap.SetTile(new Vector3Int(x, y, 0), tile);
                }
            }

            // Northern Bastion Cliff Terrace (x in [-6..5], y = 4..7)
            Tilemap cliffMap = CreateTilemapChild(gridGo.transform, "Tilemap_BastionCliff", "Ground", 2);
            for (int x = -6; x <= 5; x++)
            {
                cliffMap.SetTile(new Vector3Int(x, 4, 0), x == -6 ? tiles.CliffWallL : (x == 5 ? tiles.CliffWallR : tiles.CliffWallC));
                cliffMap.SetTile(new Vector3Int(x, 5, 0), x == -6 ? tiles.CliffTopL : (x == 5 ? tiles.CliffTopR : tiles.CliffTopC));
                cliffMap.SetTile(new Vector3Int(x, 6, 0), x == -6 ? tiles.GrassL : (x == 5 ? tiles.GrassR : tiles.GrassC));
                cliffMap.SetTile(new Vector3Int(x, 7, 0), x == -6 ? tiles.GrassTL : (x == 5 ? tiles.GrassTR : tiles.GrassT));
            }

            // Shoreline Boundary Colliders (keeps player & enemies on the island)
            GameObject boundsRoot = new GameObject("ArenaBounds");
            CreateWallCollider(boundsRoot.transform, "Wall_North", new Vector2(0f, 5.15f), new Vector2(30f, 1f));
            CreateWallCollider(boundsRoot.transform, "Wall_South", new Vector2(0f, -7.85f), new Vector2(30f, 1f));
            CreateWallCollider(boundsRoot.transform, "Wall_West", new Vector2(-13.85f, -1f), new Vector2(1f, 18f));
            CreateWallCollider(boundsRoot.transform, "Wall_East", new Vector2(13.85f, -1f), new Vector2(1f, 18f));

            // --- Animated Shoreline Water Foam ---
            GameObject foamRoot = new GameObject("WaterFoam");
            for (int x = -13; x <= 13; x += 3)
            {
                PlaceAnimatedProp(foamRoot.transform, $"Foam_S_{x}", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", anims.WaterFoam, new Vector3(x, -8.3f, 0f), "WaterFoam", 0, false, 0f);
                PlaceAnimatedProp(foamRoot.transform, $"Foam_N_{x}", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", anims.WaterFoam, new Vector3(x, 8.2f, 0f), "WaterFoam", 0, false, 0f);
            }
            for (int y = -6; y <= 6; y += 3)
            {
                PlaceAnimatedProp(foamRoot.transform, $"Foam_W_{y}", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", anims.WaterFoam, new Vector3(-14.4f, y, 0f), "WaterFoam", 0, false, 0f);
                PlaceAnimatedProp(foamRoot.transform, $"Foam_E_{y}", $"{ArtRoot}/Terrain/Tileset/Water Foam.png", anims.WaterFoam, new Vector3(14.4f, y, 0f), "WaterFoam", 0, false, 0f);
            }

            // --- Environment Props & Blue Kingdom Landmarks ---
            GameObject envRoot = new GameObject("Environment");

            // Bastion Keep (Castle + Towers + House on North Ridge)
            PlaceStaticProp(envRoot.transform, "Blue_Castle", $"{ArtRoot}/Buildings/Blue Buildings/Castle.png", new Vector3(-0.5f, 5.75f, 0f), "Entities", true, 1.9f);
            PlaceStaticProp(envRoot.transform, "Blue_Tower_L", $"{ArtRoot}/Buildings/Blue Buildings/Tower.png", new Vector3(-4.8f, 5.55f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Blue_Tower_R", $"{ArtRoot}/Buildings/Blue Buildings/Tower.png", new Vector3(3.8f, 5.55f, 0f), "Entities", true, 0.9f);
            PlaceStaticProp(envRoot.transform, "Blue_House_W", $"{ArtRoot}/Buildings/Blue Buildings/House1.png", new Vector3(-10.2f, 4.4f, 0f), "Entities", true, 0.95f);
            PlaceStaticProp(envRoot.transform, "Blue_House_E", $"{ArtRoot}/Buildings/Blue Buildings/House2.png", new Vector3(9.8f, 4.3f, 0f), "Entities", true, 0.95f);

            // Warm Campfire & Grazing Sheep in courtyard
            PlaceAnimatedProp(envRoot.transform, "Campfire", $"{ArtRoot}/Particle FX/Fire_01.png", anims.Fire, new Vector3(-3.0f, 2.8f, 0f), "Entities", 0, true, 0.3f);
            PlaceAnimatedProp(envRoot.transform, "Sheep_1", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", anims.Sheep, new Vector3(6.8f, 3.2f, 0f), "Entities", 0, true, 0.3f);
            PlaceAnimatedProp(envRoot.transform, "Sheep_2", $"{ArtRoot}/Terrain/Resources/Meat/Sheep/Sheep_Idle.png", anims.Sheep, new Vector3(-7.6f, 2.7f, 0f), "Entities", 0, true, 0.3f);

            // Swaying Perimeter Trees
            Vector3[] treePositions =
            {
                new Vector3(-12.2f, 5.2f, 0f), new Vector3(-12.5f, 1.8f, 0f), new Vector3(-12.0f, -4.8f, 0f),
                new Vector3(11.8f, 5.1f, 0f),  new Vector3(12.2f, 1.2f, 0f),  new Vector3(11.6f, -5.0f, 0f),
                new Vector3(-7.2f, -6.4f, 0f), new Vector3(6.8f, -6.3f, 0f)
            };
            AnimatorController[] treeAnims = { anims.Tree1, anims.Tree2, anims.Tree3 };
            string[] treeSheets =
            {
                $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree1.png",
                $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree2.png",
                $"{ArtRoot}/Terrain/Resources/Wood/Trees/Tree3.png"
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                int k = i % 3;
                PlaceAnimatedProp(envRoot.transform, $"Tree_{i + 1}", treeSheets[k], treeAnims[k], treePositions[i], "Entities", 0, true, 0.48f);
            }

            // Bushes, Rocks & Gold Stones
            Vector3[] bushPos =
            {
                new Vector3(-9.0f, 3.3f, 0f), new Vector3(8.2f, 2.8f, 0f),
                new Vector3(-10.8f, -2.5f, 0f), new Vector3(10.5f, -2.8f, 0f),
                new Vector3(-3.8f, -6.5f, 0f), new Vector3(3.4f, -6.6f, 0f)
            };
            for (int i = 0; i < bushPos.Length; i++)
            {
                bool b1 = i % 2 == 0;
                PlaceAnimatedProp(envRoot.transform, $"Bush_{i + 1}",
                    b1 ? $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe1.png" : $"{ArtRoot}/Terrain/Decorations/Bushes/Bushe2.png",
                    b1 ? anims.Bush1 : anims.Bush2, bushPos[i], "Entities", 0, true, 0f);
            }

            PlaceStaticProp(envRoot.transform, "GoldStone_E1", $"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone 1.png", new Vector3(10.6f, -0.5f, 0f), "Entities", true, 0.55f);
            PlaceStaticProp(envRoot.transform, "GoldStone_W1", $"{ArtRoot}/Terrain/Resources/Gold/Gold Stones/Gold Stone 3.png", new Vector3(-11.2f, -0.6f, 0f), "Entities", true, 0.55f);
            PlaceStaticProp(envRoot.transform, "Rock_1", $"{ArtRoot}/Terrain/Decorations/Rocks/Rock1.png", new Vector3(-5.8f, -1.8f, 0f), "Entities", true, 0.32f);
            PlaceStaticProp(envRoot.transform, "Rock_2", $"{ArtRoot}/Terrain/Decorations/Rocks/Rock2.png", new Vector3(5.6f, -2.2f, 0f), "Entities", true, 0.32f);
            PlaceStaticProp(envRoot.transform, "Rock_3", $"{ArtRoot}/Terrain/Decorations/Rocks/Rock3.png", new Vector3(1.5f, -5.2f, 0f), "Entities", true, 0.30f);

            // Drifting Ambient Clouds
            GameObject cloudsRoot = new GameObject("AmbientClouds");
            CreateCloud(cloudsRoot.transform, "Cloud_1", $"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_01.png", new Vector3(-10f, 7.2f, 0f), 0.38f);
            CreateCloud(cloudsRoot.transform, "Cloud_2", $"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_02.png", new Vector3(4f, 8.8f, 0f), 0.28f);
            CreateCloud(cloudsRoot.transform, "Cloud_3", $"{ArtRoot}/Terrain/Decorations/Clouds/Clouds_03.png", new Vector3(14f, -9.2f, 0f), 0.34f);

            // --- Player Instance ---
            GameObject playerObj = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.PlayerWarrior);
            playerObj.transform.position = new Vector3(0f, 0.5f, 0f);
            camRig.SetTarget(playerObj.transform);

            // --- Core Managers ---
            GameObject sysRoot = new GameObject("GameSystems");
            sysRoot.AddComponent<GameManager>();
            sysRoot.AddComponent<HitStopManager>();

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

            // Spawn Points around the island perimeter
            GameObject spawnRoot = new GameObject("EnemySpawnPoints");
            Vector3[] spawnCoords =
            {
                new Vector3(-10.5f, -5.2f, 0f),
                new Vector3(10.5f, -5.2f, 0f),
                new Vector3(-10.8f, 1.5f, 0f),
                new Vector3(10.8f, 1.5f, 0f),
                new Vector3(0f, -6.2f, 0f),
                new Vector3(-5.5f, -5.8f, 0f)
            };
            Transform[] spawnPoints = new Transform[spawnCoords.Length];
            for (int i = 0; i < spawnCoords.Length; i++)
            {
                GameObject pt = new GameObject($"SpawnPoint_{i + 1}");
                pt.transform.SetParent(spawnRoot.transform);
                pt.transform.position = spawnCoords[i];
                spawnPoints[i] = pt.transform;
            }

            WaveSpawner spawner = sysRoot.AddComponent<WaveSpawner>();
            spawner.Configure(prefabs.RedWarrior, prefabs.RedArcher, prefabs.PurpleMonk, prefabs.BlackLancerBoss, prefabs.FxHitExplosion, spawnPoints);

            // --- Full Canvas UI & EventSystem ---
            BuildUiCanvas();
            BuildEventSystem();

            // Save Scene & Register in Build Settings
            string scenePath = "Assets/Scenes/MainGame.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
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

        private static void CreateWallCollider(Transform parent, string name, Vector2 center, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void PlaceStaticProp(Transform parent, string name, string spritePath, Vector3 pos, string sortingLayer, bool ySort, float colliderRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingLayerName = sortingLayer;
            if (ySort)
            {
                YSortRenderer ys = go.AddComponent<YSortRenderer>();
                ys.Configure(0, 0f, true);
            }
            if (colliderRadius > 0f)
            {
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = colliderRadius;
                col.offset = new Vector2(0f, colliderRadius * 0.4f);
            }
        }

        private static void PlaceAnimatedProp(Transform parent, string name, string sheetPath, AnimatorController ctrl, Vector3 pos, string sortingLayer, int order, bool ySort, float colliderRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = LoadOrderedSprites(sheetPath).FirstOrDefault();
            sr.sortingLayerName = sortingLayer;
            sr.sortingOrder = order;
            Animator anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            if (ySort)
            {
                YSortRenderer ys = go.AddComponent<YSortRenderer>();
                ys.Configure(0, 0f, true);
            }
            if (colliderRadius > 0f)
            {
                CircleCollider2D col = go.AddComponent<CircleCollider2D>();
                col.radius = colliderRadius;
                col.offset = new Vector2(0f, colliderRadius * 0.35f);
            }
        }

        private static void CreateCloud(Transform parent, string name, string spritePath, Vector3 pos, float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            sr.sortingLayerName = "Clouds";
            sr.color = new Color(1f, 1f, 1f, 0.58f);
            AmbientCloud c = go.AddComponent<AmbientCloud>();
            c.Configure(speed, -22f, 22f);
        }

        private static AudioClip LoadAudio(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);

        // =====================================================================
        // 8. UI CANVAS (TINY SWORDS THEMED HUD + SHELL)
        // =====================================================================
        private static void BuildUiCanvas()
        {
            Font uiFont = GetEditorSafeFont();
            Sprite paperSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_PaperPanel.png");
            Sprite specialSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_SpecialPanel.png");
            Sprite blueBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_BlueButton.png");
            Sprite redBtnSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_RedButton.png");
            Sprite barFrameSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_BarFrame.png");
            Sprite barRedSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_BarFill_Red.png");
            Sprite barGoldSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_BarFill_Gold.png");
            Sprite barBossSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_BarFill_Boss.png");
            Sprite whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{CompiledUiRoot}/UI_SolidWhite.png");
            Sprite avatarSp = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtRoot}/UI Elements/UI Elements/Human Avatars/Avatars_01.png");

            GameObject canvasGo = new GameObject("GameCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            // ---------------- HUD ROOT ----------------
            GameObject hudRoot = CreateRect("HUD_Root", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Top-Left Player Status Card
            GameObject tlCard = CreateSlicedPanel("PlayerCard", hudRoot.transform, paperSp,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -24f), new Vector2(540f, 168f), new Vector2(0f, 1f));

            // Avatar
            GameObject avatarGo = CreateRect("Avatar", tlCard.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(74f, 2f), new Vector2(118f, 118f));
            Image avatarImg = avatarGo.AddComponent<Image>();
            avatarImg.sprite = avatarSp;
            avatarImg.preserveAspect = true;

            // Level badge
            Text levelTxt = CreateText("LevelBadge", tlCard.transform, uiFont, "LV.1", 26, FontStyle.Bold,
                new Color(0.18f, 0.28f, 0.45f), TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(146f, -34f), new Vector2(120f, 36f), false);

            // HP Bar
            GameObject hpFrame = CreateRect("HPBarFrame", tlCard.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(325f, -74f), new Vector2(360f, 44f));
            Image hpFrameImg = hpFrame.AddComponent<Image>();
            hpFrameImg.sprite = barFrameSp;
            hpFrameImg.type = Image.Type.Sliced;

            GameObject hpFillGo = CreateRect("HPFill", hpFrame.transform, new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            RectTransform hpFillRt = hpFillGo.GetComponent<RectTransform>();
            hpFillRt.offsetMin = new Vector2(18f, 10f);
            hpFillRt.offsetMax = new Vector2(-18f, -10f);
            Image hpFillImg = hpFillGo.AddComponent<Image>();
            hpFillImg.sprite = barRedSp;
            hpFillImg.type = Image.Type.Filled;
            hpFillImg.fillMethod = Image.FillMethod.Horizontal;
            hpFillImg.fillOrigin = 0;

            Text hpValTxt = CreateText("HPValue", hpFrame.transform, uiFont, "130 / 130", 22, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // XP Bar
            GameObject xpBg = CreateRect("XPBarBg", tlCard.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(325f, -118f), new Vector2(356f, 22f));
            Image xpBgImg = xpBg.AddComponent<Image>();
            xpBgImg.sprite = whiteSp;
            xpBgImg.color = new Color(0.16f, 0.14f, 0.20f, 0.9f);

            GameObject xpFillGo = CreateRect("XPFill", xpBg.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RectTransform xpFillRt = xpFillGo.GetComponent<RectTransform>();
            xpFillRt.offsetMin = new Vector2(3f, 3f);
            xpFillRt.offsetMax = new Vector2(-3f, -3f);
            Image xpFillImg = xpFillGo.AddComponent<Image>();
            xpFillImg.sprite = barGoldSp;
            xpFillImg.type = Image.Type.Filled;
            xpFillImg.fillMethod = Image.FillMethod.Horizontal;
            xpFillImg.fillAmount = 0f;

            // Skill Cooldown Cards (Bottom-Left)
            var (dashOverlay, dashStatus) = CreateSkillBadge(hudRoot.transform, uiFont, blueBtnSp, whiteSp, "SPACE", "DASH", new Vector2(32f, 34f));
            var (spinOverlay, spinStatus) = CreateSkillBadge(hudRoot.transform, uiFont, redBtnSp, whiteSp, "Q", "CLEAVE", new Vector2(162f, 34f));

            // Top-Center Wave Objective & Boss HP Bar
            GameObject tcPanel = CreateSlicedPanel("ObjectivePanel", hudRoot.transform, specialSp,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(540f, 74f), new Vector2(0.5f, 1f));
            Text waveGoalTxt = CreateText("WaveGoalText", tcPanel.transform, uiFont, "WAVE 1/3   ·   DEFEAT ENEMIES: 5", 24, FontStyle.Bold,
                new Color(0.18f, 0.14f, 0.12f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            GameObject bossRoot = CreateRect("BossBarRoot", hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(640f, 76f));
            Text bossNameTxt = CreateText("BossName", bossRoot.transform, uiFont, "BLACK LANCER COMMANDER", 24, FontStyle.Bold,
                new Color(1f, 0.88f, 0.42f), TextAnchor.UpperCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -14f), new Vector2(0f, 32f), true);
            GameObject bossFrame = CreateRect("BossFrame", bossRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(600f, 38f));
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

            // Top-Right Score & Gold + Combo
            GameObject trCard = CreateSlicedPanel("ScoreCard", hudRoot.transform, paperSp,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(310f, 118f), new Vector2(1f, 1f));
            Text goldTxt = CreateText("GoldText", trCard.transform, uiFont, "GOLD  0", 26, FontStyle.Bold,
                new Color(0.68f, 0.42f, 0.04f), TextAnchor.MiddleRight, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -38f), new Vector2(-40f, 38f), false);
            Text scoreTxt = CreateText("ScoreText", trCard.transform, uiFont, "SCORE  0", 24, FontStyle.Bold,
                new Color(0.20f, 0.18f, 0.24f), TextAnchor.MiddleRight, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -78f), new Vector2(-40f, 36f), false);

            GameObject comboRoot = CreateRect("ComboBadge", hudRoot.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-185f, -172f), new Vector2(260f, 52f));
            Text comboTxt = CreateText("ComboText", comboRoot.transform, uiFont, "3x COMBO!", 34, FontStyle.Bold,
                new Color(1f, 0.86f, 0.25f), TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // Bottom-Center Controls Hint Bar
            GameObject hintBar = CreateRect("ControlsHint", hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(1060f, 40f));
            Image hintBg = hintBar.AddComponent<Image>();
            hintBg.sprite = whiteSp;
            hintBg.color = new Color(0.08f, 0.12f, 0.18f, 0.68f);
            CreateText("HintLabel", hintBar.transform, uiFont,
                "WASD Move   ·   LMB / J Sword Combo   ·   RMB / K Shield & Parry   ·   SPACE Dash   ·   Q Whirlwind   ·   ESC Pause",
                20, FontStyle.Bold, new Color(0.92f, 0.94f, 0.96f), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, false);

            // ---------------- TITLE OVERLAY ----------------
            GameObject titlePanel = CreateRect("TitlePanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image titleScrim = titlePanel.AddComponent<Image>();
            titleScrim.sprite = whiteSp;
            titleScrim.color = new Color(0.06f, 0.11f, 0.17f, 0.42f);

            GameObject titleCard = CreateSlicedPanel("TitleBanner", titlePanel.transform, specialSp,
                new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), Vector2.zero, new Vector2(860f, 230f), new Vector2(0.5f, 0.5f));
            CreateText("GameTitle", titleCard.transform, uiFont, "TINY SWORDS", 74, FontStyle.Bold,
                new Color(0.16f, 0.24f, 0.40f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(780f, 96f), false);
            CreateText("GameSubtitle", titleCard.transform, uiFont, "BASTION BLADE  ·  2D ARPG DEMO", 28, FontStyle.Bold,
                new Color(0.54f, 0.28f, 0.14f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.26f), new Vector2(0.5f, 0.26f), Vector2.zero, new Vector2(740f, 44f), false);

            Button startBtn = CreateStyledButton("StartButton", titlePanel.transform, blueBtnSp, uiFont, "START ADVENTURE",
                new Vector2(0.5f, 0.36f), new Vector2(360f, 86f), 30);
            Button titleSetBtn = CreateStyledButton("TitleSettingsButton", titlePanel.transform, paperSp, uiFont, "AUDIO SETTINGS",
                new Vector2(0.5f, 0.24f), new Vector2(300f, 68f), 24, new Color(0.18f, 0.16f, 0.14f));
            Text promptTxt = CreateText("TitlePrompt", titlePanel.transform, uiFont, "PRESS SPACE OR CLICK TO DEFEND THE ISLAND", 22, FontStyle.Bold,
                new Color(0.95f, 0.94f, 0.88f, 0.85f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.14f), new Vector2(0.5f, 0.14f), Vector2.zero, new Vector2(780f, 40f), true);

            // ---------------- PAUSE OVERLAY ----------------
            GameObject pausePanel = CreateRect("PausePanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image pauseScrim = pausePanel.AddComponent<Image>();
            pauseScrim.sprite = whiteSp;
            pauseScrim.color = new Color(0.06f, 0.09f, 0.14f, 0.70f);

            GameObject pauseBox = CreateSlicedPanel("PauseCard", pausePanel.transform, paperSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(520f, 510f), new Vector2(0.5f, 0.5f));
            CreateText("PauseTitle", pauseBox.transform, uiFont, "PAUSED", 46, FontStyle.Bold,
                new Color(0.16f, 0.20f, 0.30f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.85f), new Vector2(0.5f, 0.85f), Vector2.zero, new Vector2(400f, 60f), false);

            Button resumeBtn = CreateStyledButton("ResumeBtn", pauseBox.transform, blueBtnSp, uiFont, "RESUME", new Vector2(0.5f, 0.65f), new Vector2(320f, 74f), 28);
            Button pauseSetBtn = CreateStyledButton("PauseSettingsBtn", pauseBox.transform, specialSp, uiFont, "SETTINGS", new Vector2(0.5f, 0.48f), new Vector2(320f, 70f), 26, new Color(0.18f, 0.16f, 0.14f));
            Button pauseRestartBtn = CreateStyledButton("PauseRestartBtn", pauseBox.transform, specialSp, uiFont, "RESTART RUN", new Vector2(0.5f, 0.32f), new Vector2(320f, 70f), 26, new Color(0.18f, 0.16f, 0.14f));
            Button pauseTitleBtn = CreateStyledButton("PauseTitleBtn", pauseBox.transform, redBtnSp, uiFont, "TITLE SCREEN", new Vector2(0.5f, 0.16f), new Vector2(320f, 70f), 26);

            // ---------------- SETTINGS OVERLAY ----------------
            GameObject settingsPanel = CreateRect("SettingsPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image setScrim = settingsPanel.AddComponent<Image>();
            setScrim.sprite = whiteSp;
            setScrim.color = new Color(0.06f, 0.09f, 0.14f, 0.72f);

            GameObject setBox = CreateSlicedPanel("SettingsCard", settingsPanel.transform, paperSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 440f), new Vector2(0.5f, 0.5f));
            CreateText("SettingsTitle", setBox.transform, uiFont, "AUDIO SETTINGS", 40, FontStyle.Bold,
                new Color(0.16f, 0.20f, 0.30f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.84f), new Vector2(0.5f, 0.84f), Vector2.zero, new Vector2(460f, 54f), false);

            var (musicSlider, musicValTxt) = CreateVolumeSlider(setBox.transform, uiFont, whiteSp, blueBtnSp, "MUSIC VOLUME", new Vector2(0f, 45f));
            var (sfxSlider, sfxValTxt) = CreateVolumeSlider(setBox.transform, uiFont, whiteSp, redBtnSp, "SFX VOLUME", new Vector2(0f, -45f));
            Button setBackBtn = CreateStyledButton("SettingsBackBtn", setBox.transform, blueBtnSp, uiFont, "BACK", new Vector2(0.5f, 0.16f), new Vector2(260f, 72f), 28);

            // ---------------- END SCREEN OVERLAY ----------------
            GameObject endPanel = CreateRect("EndPanel", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image endScrim = endPanel.AddComponent<Image>();
            endScrim.sprite = whiteSp;
            endScrim.color = new Color(0.05f, 0.08f, 0.13f, 0.76f);

            GameObject endBox = CreateSlicedPanel("EndCard", endPanel.transform, specialSp,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720f, 540f), new Vector2(0.5f, 0.5f));
            Text endTitleTxt = CreateText("EndTitle", endBox.transform, uiFont, "VICTORY!", 48, FontStyle.Bold,
                new Color(1f, 0.88f, 0.35f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), Vector2.zero, new Vector2(660f, 70f), true);
            Text endStatsTxt = CreateText("EndStats", endBox.transform, uiFont, "SCORE: 0", 28, FontStyle.Bold,
                new Color(0.18f, 0.15f, 0.14f), TextAnchor.MiddleCenter, new Vector2(0.5f, 0.50f), new Vector2(0.5f, 0.50f), Vector2.zero, new Vector2(620f, 220f), false);

            Button endRestartBtn = CreateStyledButton("EndRestartBtn", endBox.transform, blueBtnSp, uiFont, "PLAY AGAIN", new Vector2(0.30f, 0.16f), new Vector2(260f, 78f), 28);
            Button endTitleBtn = CreateStyledButton("EndTitleBtn", endBox.transform, redBtnSp, uiFont, "TITLE SCREEN", new Vector2(0.70f, 0.16f), new Vector2(260f, 78f), 26);

            // ---------------- MILESTONE TOAST, FLASH & FADE ----------------
            GameObject toastRoot = CreateSlicedPanel("MilestoneToast", canvasGo.transform, specialSp,
                new Vector2(0.5f, 0.74f), new Vector2(0.5f, 0.74f), Vector2.zero, new Vector2(780f, 94f), new Vector2(0.5f, 0.5f));
            Text toastTxt = CreateText("ToastText", toastRoot.transform, uiFont, "WAVE 1", 34, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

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

            // Bind HUD & Shell scripts
            GameHUD hud = canvasGo.AddComponent<GameHUD>();
            hud.BindReferences(hudRoot, hpFillImg, hpValTxt, xpFillImg, levelTxt,
                dashOverlay, dashStatus, spinOverlay, spinStatus,
                waveGoalTxt, bossRoot, bossNameTxt, bossFillImg,
                goldTxt, scoreTxt, comboRoot, comboTxt);

            GameShellUI shell = canvasGo.AddComponent<GameShellUI>();
            shell.BindReferences(titlePanel, promptTxt, pausePanel, settingsPanel, endPanel,
                endTitleTxt, endStatsTxt, toastRoot, toastTxt, flashImg, fadeImg,
                musicSlider, sfxSlider, musicValTxt, sfxValTxt,
                startBtn, titleSetBtn, resumeBtn, pauseSetBtn, pauseRestartBtn, pauseTitleBtn, setBackBtn,
                endRestartBtn, endTitleBtn);
        }

        private static (Image cdOverlay, Text statusTxt) CreateSkillBadge(Transform parent, Font font, Sprite btnSp, Sprite whiteSp, string keyText, string nameText, Vector2 pos)
        {
            GameObject card = CreateSlicedPanel($"Skill_{nameText}", parent, btnSp,
                new Vector2(0f, 0f), new Vector2(0f, 0f), pos, new Vector2(114f, 114f), new Vector2(0f, 0f));

            CreateText("Key", card.transform, font, keyText, 22, FontStyle.Bold,
                new Color(1f, 0.93f, 0.52f), TextAnchor.UpperCenter, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -14f), new Vector2(0f, 34f), true);
            CreateText("Name", card.transform, font, nameText, 18, FontStyle.Bold,
                Color.white, TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0f, -4f), new Vector2(0f, 30f), true);

            GameObject cdGo = CreateRect("CooldownMask", card.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            cdGo.GetComponent<RectTransform>().offsetMin = new Vector2(8f, 8f);
            cdGo.GetComponent<RectTransform>().offsetMax = new Vector2(-8f, -8f);
            Image cdImg = cdGo.AddComponent<Image>();
            cdImg.sprite = whiteSp;
            cdImg.color = new Color(0.06f, 0.08f, 0.14f, 0.72f);
            cdImg.type = Image.Type.Filled;
            cdImg.fillMethod = Image.FillMethod.Vertical;
            cdImg.fillOrigin = 0;
            cdImg.fillAmount = 0f;

            Text status = CreateText("Status", card.transform, font, "READY", 16, FontStyle.Bold,
                new Color(0.85f, 1f, 0.85f), TextAnchor.LowerCenter, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), new Vector2(0f, 28f), true);

            return (cdImg, status);
        }

        private static (Slider slider, Text valueTxt) CreateVolumeSlider(Transform parent, Font font, Sprite whiteSp, Sprite fillSp, string label, Vector2 centerPos)
        {
            GameObject row = CreateRect($"Row_{label}", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), centerPos, new Vector2(500f, 64f));
            CreateText("Label", row.transform, font, label, 24, FontStyle.Bold,
                new Color(0.18f, 0.16f, 0.14f), TextAnchor.UpperLeft, new Vector2(0f, 1f), new Vector2(0.75f, 1f), Vector2.zero, new Vector2(0f, 32f), false);
            Text valTxt = CreateText("Value", row.transform, font, "80%", 24, FontStyle.Bold,
                new Color(0.18f, 0.28f, 0.46f), TextAnchor.UpperRight, new Vector2(0.75f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(0f, 32f), false);

            GameObject sliderGo = CreateRect("Slider", row.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 16f), new Vector2(0f, 26f));
            Slider s = sliderGo.AddComponent<Slider>();
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = 0.75f;

            GameObject bg = CreateRect("Background", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image bgImg = bg.AddComponent<Image>();
            bgImg.sprite = whiteSp;
            bgImg.color = new Color(0.20f, 0.18f, 0.22f, 0.85f);

            GameObject fillArea = CreateRect("FillArea", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject fill = CreateRect("Fill", fillArea.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image fillImg = fill.AddComponent<Image>();
            fillImg.sprite = fillSp;
            fillImg.type = Image.Type.Sliced;

            GameObject handleArea = CreateRect("HandleSlideArea", sliderGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            GameObject handle = CreateRect("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30f, 36f));
            Image handleImg = handle.AddComponent<Image>();
            handleImg.sprite = whiteSp;
            handleImg.color = new Color(1f, 0.94f, 0.78f, 1f);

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
            ColorBlock cb = btn.colors;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            cb.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = cb;

            CreateText("Label", go.transform, font, label, fontSize, FontStyle.Bold,
                textColor ?? Color.white, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, !textColor.HasValue);
            return btn;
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
                o.effectColor = new Color(0.08f, 0.08f, 0.12f, 0.9f);
                o.effectDistance = new Vector2(2f, -2f);
            }
            return txt;
        }

        private static Font GetEditorSafeFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }

        private static void BuildEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }
}
