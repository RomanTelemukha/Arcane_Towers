using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Upgrades Battle.unity, building/VFX/UI prefabs, and spell cards with Tiny Swords art
    /// while preserving gameplay logic, Tiny Swords unit animations, and the aligned HUD layout.
    /// </summary>
    public static class TinySwordsWorldUpgrade
    {
        private const string SpritesRoot = "Assets/_Project/Art/Sprites";
        private const string BlueBuildingsDir = SpritesRoot + "/Blue Buildings";
        private const string RedBuildingsDir = SpritesRoot + "/Red Buildings";
        private const string ParticleFxDir = SpritesRoot + "/Particle FX";
        private const string TerrainDir = SpritesRoot + "/Terrain";
        private const string TilesetDir = TerrainDir + "/Tileset";
        private const string TreesDir = TerrainDir + "/Resources/Wood/Trees";
        private const string BushesDir = TerrainDir + "/Decorations/Bushes";
        private const string RocksDir = TerrainDir + "/Decorations/Rocks";
        private const string UiElementsDir = SpritesRoot + "/UI Elements/UI Elements";

        private const string GeneratedUiDir = SpritesRoot + "/UI Elements";
        private const string VfxAnimDir = "Assets/_Project/Art/Animations/TinySwords/VFX";
        private const string UnitsPrefabsDir = "Assets/_Project/Prefabs/Units";
        private const string BuildingsPrefabsDir = "Assets/_Project/Prefabs/Buildings";
        private const string ProjectilesPrefabsDir = "Assets/_Project/Prefabs/Projectiles";
        private const string VfxPrefabsDir = "Assets/_Project/Prefabs/VFX";
        private const string UiPrefabsDir = "Assets/_Project/Prefabs/UI";
        private const string SpellsDataDir = "Assets/_Project/Data/Spells";

        private const string MonkHealEffectPath = SpritesRoot + "/Units/Blue Units/Monk/Heal_Effect.png";
        private const string ArcherArrowPath = SpritesRoot + "/Units/Blue Units/Archer/Arrow.png";

        private const float WorldPpu = 64f;
        private const float VfxFps = 14f;

        [MenuItem("Arcane Towers/Upgrade World With Tiny Swords")]
        public static void UpgradeWorld()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[TinySwordsWorldUpgrade] Open Battle.unity before running this tool.");
                return;
            }

            int warnings = 0;
            var mappedLog = new List<string>();

            // 1. Configure import settings for all newly copied PNGs outside Units/
            int configuredCount = ConfigureNonUnitSprites(ref warnings);
            AssetDatabase.Refresh();

            // 1b. Stitch Tiny Swords spaced 9-slice UI sheets into clean gap-free 9-slice sprites
            Sprite uiCardFrame = BuildStitched9Slice(
                $"{UiElementsDir}/Papers/SpecialPaper.png",
                $"{GeneratedUiDir}/UI_CardFrame_9Slice.png",
                is3x3: true,
                ref warnings);
            Sprite uiButtonBlue = BuildStitched9Slice(
                $"{UiElementsDir}/Buttons/BigBlueButton_Regular.png",
                $"{GeneratedUiDir}/UI_ButtonBlue_9Slice.png",
                is3x3: true,
                ref warnings);
            Sprite uiEnergyBar = BuildStitched9Slice(
                $"{UiElementsDir}/Bars/BigBar_Base.png",
                $"{GeneratedUiDir}/UI_EnergyBar_9Slice.png",
                is3x3: false,
                ref warnings);

            AssetDatabase.Refresh();

            // Load core sprites
            Sprite shadowSprite = LoadSprite($"{TilesetDir}/Shadow.png", ref warnings);
            Sprite blueTower = LoadSprite($"{BlueBuildingsDir}/Tower.png", ref warnings);
            Sprite blueCastle = LoadSprite($"{BlueBuildingsDir}/Castle.png", ref warnings);
            Sprite redTower = LoadSprite($"{RedBuildingsDir}/Tower.png", ref warnings);
            Sprite redCastle = LoadSprite($"{RedBuildingsDir}/Castle.png", ref warnings);
            Sprite rubbleSprite = LoadSprite($"{RocksDir}/Rock2.png", ref warnings);
            Sprite arrowSprite = LoadSprite(ArcherArrowPath, ref warnings);
            Sprite costBadgeSprite = LoadSprite($"{UiElementsDir}/Buttons/TinyRoundBlueButton.png", ref warnings);

            // 2. Upgrade Building prefabs & scene towers
            UpgradeTowerPrefabs(blueTower, blueCastle, rubbleSprite, shadowSprite, ref warnings, mappedLog);
            UpgradeSceneTowers(blueTower, blueCastle, redTower, redCastle, ref warnings, mappedLog);

            // 3. Upgrade Arena visuals & outer woodland decorations in Battle.unity
            UpgradeArenaAndDecor(shadowSprite, ref warnings, mappedLog);

            // 4. Add ground shadows to Unit prefabs (without touching Animator or unit animations)
            AddShadowsToUnitPrefabs(shadowSprite, ref warnings, mappedLog);

            // 4b. Upgrade Projectile, Spell VFX prefabs (animated), and Spell card icons
            UpgradeProjectilePrefab(arrowSprite, ref warnings, mappedLog);
            UpgradeSpellsAndVfx(ref warnings, mappedLog);

            // 4c. Upgrade HUDCanvas & CardView styling (preserving aligned RectTransforms)
            UpgradeUiStyling(uiCardFrame, uiButtonBlue, uiEnergyBar, costBadgeSprite, ref warnings, mappedLog);

            // 5. Save everything
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report =
                $"[TinySwordsWorldUpgrade] Complete ({configuredCount} non-unit PNGs configured, {warnings} warning(s)):\n" +
                string.Join("\n", mappedLog);

            if (warnings == 0) Debug.Log(report);
            else Debug.LogWarning(report);
        }

        // ====================================================================
        // 1. IMPORT SETTINGS & SLICING (OUTSIDE Units/)
        // ====================================================================

        private static int ConfigureNonUnitSprites(ref int warnings)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { SpritesRoot });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;

                // Skip Units/ (handled by TinySwordsSetup) and top-level placeholder Sprite_*.png
                if (path.StartsWith($"{SpritesRoot}/Units/", StringComparison.OrdinalIgnoreCase)) continue;
                string dir = Path.GetDirectoryName(path)?.Replace('\\', '/');
                if (string.Equals(dir, SpritesRoot, StringComparison.OrdinalIgnoreCase)) continue;

                if (ConfigureTextureImporter(path, ref warnings)) count++;
            }

            return count;
        }

        private static bool ConfigureTextureImporter(string assetPath, ref int warnings)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] Missing TextureImporter for '{assetPath}'.");
                warnings++;
                return false;
            }

            importer.GetSourceTextureWidthAndHeight(out int w, out int h);
            if (w <= 0 || h <= 0) return false;

            importer.textureType = TextureImporterType.Sprite;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = WorldPpu;

            // Tilemap_color*.png (576x384): slice as 64x64 grid so we can grab the seamless center grass tile
            if (assetPath.Contains("/Tileset/Tilemap_color"))
            {
                SliceGrid(importer, w, h, 64, 64, Path.GetFileNameWithoutExtension(assetPath));
                importer.SaveAndReimport();
                return true;
            }

            // Tall pine trees (Tree1.png, Tree2.png are 1536x256 = 8 frames of 192x256)
            if ((assetPath.EndsWith("/Tree1.png", StringComparison.OrdinalIgnoreCase)
                 || assetPath.EndsWith("/Tree2.png", StringComparison.OrdinalIgnoreCase))
                && w == 1536 && h == 256)
            {
                SliceGrid(importer, w, h, 192, 256, Path.GetFileNameWithoutExtension(assetPath));
                importer.SaveAndReimport();
                return true;
            }

            // Multi-frame horizontal strips (Particle FX, Trees, Bushes, Water Foam, Water Rocks, etc.)
            bool isHorizontalStrip =
                w > h && w % h == 0
                && !assetPath.Contains("/UI Elements/")
                && !assetPath.Contains("/Buildings/");

            if (isHorizontalStrip)
            {
                SliceGrid(importer, w, h, h, h, Path.GetFileNameWithoutExtension(assetPath));
                importer.SaveAndReimport();
                return true;
            }

            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            return true;
        }

        private static void SliceGrid(TextureImporter importer, int texW, int texH, int cellW, int cellH, string baseName)
        {
            importer.spriteImportMode = SpriteImportMode.Multiple;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            var existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] prevRects = dataProvider.GetSpriteRects();
            if (prevRects != null)
            {
                foreach (SpriteRect r in prevRects)
                    if (!string.IsNullOrEmpty(r.name)) existingIds[r.name] = r.spriteID;
            }

            int cols = texW / cellW;
            int rows = texH / cellH;
            var rects = new List<SpriteRect>(cols * rows);
            var pairs = new List<SpriteNameFileIdPair>(cols * rows);

            int index = 0;
            // Top-to-bottom, left-to-right ordering
            for (int r = rows - 1; r >= 0; r--)
            {
                for (int c = 0; c < cols; c++)
                {
                    string sliceName = $"{baseName}_{index}";
                    GUID id = existingIds.TryGetValue(sliceName, out GUID oldId) ? oldId : GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = sliceName,
                        rect = new Rect(c * cellW, r * cellH, cellW, cellH),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = id
                    });
                    pairs.Add(new SpriteNameFileIdPair(sliceName, id));
                    index++;
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameProvider != null) nameProvider.SetNameFileIdPairs(pairs);
            dataProvider.Apply();
        }

        /// <summary>
        /// Tiny Swords UI sheets place 64x64 9-slice pieces at cols/rows (0, 2, 4) with empty gaps at (1, 3).
        /// Stitches the non-empty cells into a compact gap-free 192x192 (or 192x64) sprite with 9-slice borders.
        /// </summary>
        private static Sprite BuildStitched9Slice(string sourcePath, string outputPath, bool is3x3, ref int warnings)
        {
            string fullSrc = Path.Combine(Directory.GetCurrentDirectory(), sourcePath);
            if (!File.Exists(fullSrc))
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] Source UI sheet not found: '{sourcePath}'.");
                warnings++;
                return null;
            }

            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            srcTex.LoadImage(File.ReadAllBytes(fullSrc));

            const int cell = 64;
            int outW = cell * 3;
            int outH = is3x3 ? cell * 3 : cell;
            var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);

            int[] srcCols = { 0, 2, 4 };
            int[] srcRows = is3x3 ? new[] { 0, 2, 4 } : new[] { 0 };

            for (int r = 0; r < srcRows.Length; r++)
            {
                for (int c = 0; c < srcCols.Length; c++)
                {
                    Color[] block = srcTex.GetPixels(srcCols[c] * cell, srcRows[r] * cell, cell, cell);
                    outTex.SetPixels(c * cell, r * cell, cell, cell, block);
                }
            }

            outTex.Apply();
            string fullOut = Path.Combine(Directory.GetCurrentDirectory(), outputPath);
            File.WriteAllBytes(fullOut, outTex.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(srcTex);
            UnityEngine.Object.DestroyImmediate(outTex);

            AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(outputPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = WorldPpu;
                importer.spriteBorder = is3x3 ? new Vector4(48f, 48f, 48f, 48f) : new Vector4(48f, 0f, 48f, 0f);
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(outputPath);
        }

        // ====================================================================
        // 2. BUILDINGS (PREFABS & SCENE TOWERS)
        // ====================================================================

        private static void UpgradeTowerPrefabs(
            Sprite blueTower,
            Sprite blueCastle,
            Sprite rubbleSprite,
            Sprite shadowSprite,
            ref int warnings,
            List<string> log)
        {
            UpdateTowerPrefab(
                $"{BuildingsPrefabsDir}/Tower_Side.prefab",
                intactSprite: blueTower,
                ruinsSprite: rubbleSprite,
                shadowSprite: shadowSprite,
                intactScale: 0.72f,
                ruinsScale: 1.15f,
                firePointY: 0.72f,
                healthBarY: 1.08f,
                healthBarScale: 0.94f,
                shadowOffset: new Vector2(0f, -0.72f),
                shadowScale: new Vector2(1.05f, 0.42f),
                ref warnings);
            log.Add("- Tower_Side.prefab -> Blue Buildings/Tower.png + Rock2 ruins + GroundShadow");

            UpdateTowerPrefab(
                $"{BuildingsPrefabsDir}/Tower_Fortress.prefab",
                intactSprite: blueCastle,
                ruinsSprite: rubbleSprite,
                shadowSprite: shadowSprite,
                intactScale: 0.68f,
                ruinsScale: 1.60f,
                firePointY: 0.78f,
                healthBarY: 1.00f,
                healthBarScale: 0.98f,
                shadowOffset: new Vector2(0f, -0.78f),
                shadowScale: new Vector2(1.65f, 0.52f),
                ref warnings);
            log.Add("- Tower_Fortress.prefab -> Blue Buildings/Castle.png + Rock2 ruins + GroundShadow");
        }

        private static void UpdateTowerPrefab(
            string prefabPath,
            Sprite intactSprite,
            Sprite ruinsSprite,
            Sprite shadowSprite,
            float intactScale,
            float ruinsScale,
            float firePointY,
            float healthBarY,
            float healthBarScale,
            Vector2 shadowOffset,
            Vector2 shadowScale,
            ref int warnings)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] Prefab not found: '{prefabPath}'.");
                warnings++;
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                Transform intact = root.transform.Find("IntactVisual");
                if (intact != null && intact.TryGetComponent(out SpriteRenderer intactSr) && intactSprite != null)
                {
                    intactSr.sprite = intactSprite;
                    intactSr.color = Color.white;
                    intactSr.sortingOrder = 3;
                    intact.localScale = new Vector3(intactScale, intactScale, 1f);
                }

                Transform ruins = root.transform.Find("RuinsVisual");
                if (ruins != null && ruins.TryGetComponent(out SpriteRenderer ruinsSr) && ruinsSprite != null)
                {
                    ruinsSr.sprite = ruinsSprite;
                    ruinsSr.color = new Color(0.65f, 0.62f, 0.60f, 1f);
                    ruinsSr.sortingOrder = 2;
                    ruins.localScale = new Vector3(ruinsScale, ruinsScale, 1f);
                }

                Transform firePoint = root.transform.Find("FirePoint");
                if (firePoint != null) firePoint.localPosition = new Vector3(0f, firePointY, 0f);

                Transform hb = root.transform.Find("HealthBar");
                if (hb != null)
                {
                    hb.localPosition = new Vector3(0f, healthBarY, 0f);
                    hb.localScale = new Vector3(healthBarScale, healthBarScale, 1f);
                }

                EnsureGroundShadow(root.transform, shadowSprite, shadowOffset, shadowScale, sortingOrder: 1);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeSceneTowers(
            Sprite blueTower,
            Sprite blueCastle,
            Sprite redTower,
            Sprite redCastle,
            ref int warnings,
            List<string> log)
        {
            Arena arena = UnityEngine.Object.FindAnyObjectByType<Arena>();
            Rect arenaBounds = GetArenaBounds(arena);

            Tower[] towers = UnityEngine.Object.FindObjectsByType<Tower>();
            int updated = 0;

            foreach (Tower tower in towers)
            {
                bool isEnemy = tower.Team == Team.Enemy;
                bool isFortress = tower.Type == TowerType.Fortress;
                Sprite targetSprite = isFortress
                    ? (isEnemy ? redCastle : blueCastle)
                    : (isEnemy ? redTower : blueTower);

                Transform intact = tower.transform.Find("IntactVisual");
                if (intact != null && intact.TryGetComponent(out SpriteRenderer sr) && targetSprite != null)
                {
                    sr.sprite = targetSprite;
                    sr.color = Color.white;
                    EditorUtility.SetDirty(sr);
                }

                // Clamp tower HealthBar world Y strictly inside arena bounds
                HealthBar hb = tower.GetComponentInChildren<HealthBar>(true);
                if (hb != null)
                {
                    Transform hbT = hb.transform;
                    hbT.localPosition = new Vector3(0f, isFortress ? 1.00f : 1.08f, 0f);
                    hbT.localScale = isFortress ? new Vector3(0.98f, 0.98f, 1f) : new Vector3(0.94f, 0.94f, 1f);

                    Vector3 worldPos = hbT.position;
                    float clampedY = Mathf.Clamp(worldPos.y, arenaBounds.yMin + 0.42f, arenaBounds.yMax - 0.42f);
                    if (!Mathf.Approximately(worldPos.y, clampedY))
                    {
                        worldPos.y = clampedY;
                        hbT.position = worldPos;
                    }
                    EditorUtility.SetDirty(hbT);
                }

                updated++;
            }

            if (updated == 0)
            {
                Debug.LogWarning("[TinySwordsWorldUpgrade] No Tower components found in scene.");
                warnings++;
            }
            log.Add($"- Scene Towers: {updated} towers updated with Blue (Player) / Red (Enemy) Tiny Swords sprites");
        }

        // ====================================================================
        // 3. ARENA TERRAIN, WATER, BRIDGES & OUTER WOODLAND DECOR
        // ====================================================================

        private static void UpgradeArenaAndDecor(Sprite shadowSprite, ref int warnings, List<string> log)
        {
            Arena arena = UnityEngine.Object.FindAnyObjectByType<Arena>();
            Rect bounds = GetArenaBounds(arena);

            // Tilemap_color1 (9x6 grid of 64x64): index 10 = col 1, row 1 (seamless grass center tile)
            Sprite grassPlayer = LoadSubSprite($"{TilesetDir}/Tilemap_color1.png", 10, ref warnings);
            Sprite grassEnemy = LoadSubSprite($"{TilesetDir}/Tilemap_color3.png", 10, ref warnings);
            Sprite grassBackdrop = LoadSubSprite($"{TilesetDir}/Tilemap_color5.png", 10, ref warnings);
            Sprite waterTile = LoadSprite($"{TilesetDir}/Water Background color.png", ref warnings);
            Sprite roadTile = LoadSprite($"{UiElementsDir}/Banners/Banner_Slots.png", ref warnings);
            Sprite bridgeSprite = LoadSprite($"{UiElementsDir}/Wood Table/WoodTable_Slots.png", ref warnings);
            Sprite squareSprite = LoadSprite($"{SpritesRoot}/Sprite_Square.png", ref warnings);

            GameObject arenaVisuals = GameObject.Find("ArenaVisuals");
            if (arenaVisuals == null)
            {
                arenaVisuals = new GameObject("ArenaVisuals");
            }

            // Replace flat rectangles with tiled Tiny Swords terrain
            ConfigureTiledQuad(arenaVisuals.transform, "PlayerHalf", grassPlayer,
                new Vector2(bounds.center.x, bounds.yMin + bounds.height * 0.25f),
                new Vector2(bounds.width, bounds.height * 0.5f),
                Color.white, sortingOrder: -10);

            ConfigureTiledQuad(arenaVisuals.transform, "EnemyHalf", grassEnemy,
                new Vector2(bounds.center.x, bounds.yMin + bounds.height * 0.75f),
                new Vector2(bounds.width, bounds.height * 0.5f),
                Color.white, sortingOrder: -10);

            // River strictly clipped to arena width
            ConfigureTiledQuad(arenaVisuals.transform, "River", waterTile,
                new Vector2(bounds.center.x, 0f),
                new Vector2(bounds.width, 1.30f),
                Color.white, sortingOrder: -8);

            // Dirt/parchment lane roads
            Color roadTint = new(0.90f, 0.85f, 0.75f, 0.92f);
            ConfigureTiledQuad(arenaVisuals.transform, "LeftRoad", roadTile,
                new Vector2(-2.5f, 0f), new Vector2(1.25f, 13.0f), roadTint, sortingOrder: -7);
            ConfigureTiledQuad(arenaVisuals.transform, "RightRoad", roadTile,
                new Vector2(2.5f, 0f), new Vector2(1.25f, 13.0f), roadTint, sortingOrder: -7);

            // Wooden bridges over the river on both lanes
            ConfigureScaledQuad(arenaVisuals.transform, "LeftBridge", bridgeSprite,
                new Vector2(-2.5f, 0f), new Vector2(1.55f, 1.65f), Color.white, sortingOrder: -6);
            ConfigureScaledQuad(arenaVisuals.transform, "RightBridge", bridgeSprite,
                new Vector2(2.5f, 0f), new Vector2(1.55f, 1.65f), Color.white, sortingOrder: -6);

            // Framed dark-green woodland backdrop filling 1920x1080 side margins
            ConfigureTiledQuad(arenaVisuals.transform, "OuterBackdrop", grassBackdrop,
                new Vector2(bounds.center.x, bounds.center.y - 1.5f),
                new Vector2(46f, 26f),
                new Color(0.42f, 0.50f, 0.48f, 1f), sortingOrder: -20);

            ConfigureScaledQuad(arenaVisuals.transform, "ArenaFrame", squareSprite,
                bounds.center,
                new Vector2(bounds.width + 0.42f, bounds.height + 0.42f),
                new Color(0.14f, 0.19f, 0.15f, 0.92f), sortingOrder: -15);

            // Subtle outer river extension across the shaded woodland backdrop (dimmed so arena river stands out)
            ConfigureTiledQuad(arenaVisuals.transform, "OuterRiverLeft", waterTile,
                new Vector2(bounds.xMin - 9.0f, 0f), new Vector2(17.6f, 1.30f),
                new Color(0.45f, 0.55f, 0.62f, 1f), sortingOrder: -18);
            ConfigureTiledQuad(arenaVisuals.transform, "OuterRiverRight", waterTile,
                new Vector2(bounds.xMax + 9.0f, 0f), new Vector2(17.6f, 1.30f),
                new Color(0.45f, 0.55f, 0.62f, 1f), sortingOrder: -18);

            // Rebuild outer decorations cleanly (no duplicates on re-run)
            Transform oldDecor = arenaVisuals.transform.Find("EnvironmentDecor");
            if (oldDecor != null) UnityEngine.Object.DestroyImmediate(oldDecor.gameObject);

            var decorRoot = new GameObject("EnvironmentDecor");
            decorRoot.transform.SetParent(arenaVisuals.transform, false);

            Sprite[] trees =
            {
                LoadSubSprite($"{TreesDir}/Tree1.png", 0, ref warnings),
                LoadSubSprite($"{TreesDir}/Tree2.png", 0, ref warnings),
                LoadSubSprite($"{TreesDir}/Tree3.png", 0, ref warnings),
                LoadSubSprite($"{TreesDir}/Tree4.png", 0, ref warnings),
            };
            Sprite[] bushes =
            {
                LoadSubSprite($"{BushesDir}/Bushe1.png", 0, ref warnings),
                LoadSubSprite($"{BushesDir}/Bushe2.png", 0, ref warnings),
                LoadSubSprite($"{BushesDir}/Bushe3.png", 0, ref warnings),
                LoadSubSprite($"{BushesDir}/Bushe4.png", 0, ref warnings),
            };
            Sprite[] rocks =
            {
                LoadSprite($"{RocksDir}/Rock1.png", ref warnings),
                LoadSprite($"{RocksDir}/Rock2.png", ref warnings),
                LoadSprite($"{RocksDir}/Rock3.png", ref warnings),
                LoadSprite($"{RocksDir}/Rock4.png", ref warnings),
            };

            // Strictly outside playable arena bounds (x < -5.3 or x > +5.3) and outside the river (|y| > 1.6)
            Vector2[] treePositions =
            {
                new(-6.0f,  6.4f), new(-8.2f,  7.2f), new(-10.8f,  5.6f),
                new(-6.2f,  3.2f), new(-8.8f,  3.8f), new(-11.4f,  2.4f),
                new(-6.0f, -2.8f), new(-8.5f, -3.6f), new(-11.0f, -2.5f),
                new(-6.3f, -6.2f), new(-8.9f, -6.8f), new(-11.2f, -5.8f),
                new( 6.0f,  6.5f), new( 8.4f,  7.0f), new( 10.9f,  5.5f),
                new( 6.2f,  3.0f), new( 8.9f,  3.6f), new( 11.4f,  2.3f),
                new( 6.1f, -2.9f), new( 8.6f, -3.5f), new( 11.1f, -2.6f),
                new( 6.3f, -6.1f), new( 8.8f, -6.7f), new( 11.3f, -5.7f),
            };

            for (int i = 0; i < treePositions.Length; i++)
            {
                Sprite treeSprite = trees[i % trees.Length];
                if (treeSprite == null) continue;
                var go = new GameObject($"Tree_{i}");
                go.transform.SetParent(decorRoot.transform, false);
                go.transform.position = treePositions[i];
                go.transform.localScale = new Vector3(0.78f, 0.78f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = treeSprite;
                sr.color = new Color(0.86f, 0.90f, 0.86f, 1f);
                sr.sortingOrder = -4;
                EnsureGroundShadow(go.transform, shadowSprite, new Vector2(0f, -1.05f), new Vector2(0.85f, 0.32f), sortingOrder: -5);
            }

            Vector2[] bushPositions =
            {
                new(-5.4f,  5.0f), new(-5.5f,  1.6f), new(-5.4f, -1.5f), new(-5.5f, -4.8f),
                new(-7.4f,  5.4f), new(-7.3f, -4.8f),
                new( 5.4f,  5.1f), new( 5.5f,  1.6f), new( 5.4f, -1.5f), new( 5.5f, -4.9f),
                new( 7.4f,  5.3f), new( 7.3f, -4.7f),
            };

            for (int i = 0; i < bushPositions.Length; i++)
            {
                Sprite bushSprite = bushes[i % bushes.Length];
                if (bushSprite == null) continue;
                var go = new GameObject($"Bush_{i}");
                go.transform.SetParent(decorRoot.transform, false);
                go.transform.position = bushPositions[i];
                go.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bushSprite;
                sr.color = new Color(0.88f, 0.92f, 0.88f, 1f);
                sr.sortingOrder = -5;
            }

            Vector2[] rockPositions =
            {
                new(-5.3f,  0.95f), new(-5.3f, -0.95f), new(-7.0f,  1.1f), new(-7.2f, -1.05f),
                new( 5.3f,  0.95f), new( 5.3f, -0.95f), new( 7.0f,  1.1f), new( 7.2f, -1.05f),
                new(-5.5f, -7.2f),  new( 5.5f,  7.2f),
            };

            for (int i = 0; i < rockPositions.Length; i++)
            {
                Sprite rockSprite = rocks[i % rocks.Length];
                if (rockSprite == null) continue;
                var go = new GameObject($"Rock_{i}");
                go.transform.SetParent(decorRoot.transform, false);
                go.transform.position = rockPositions[i];
                go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = rockSprite;
                sr.sortingOrder = -5;
            }

            log.Add("- ArenaVisuals -> Tilemap_color1/3 grass, Banner_Slots roads, Water Background river (clipped to arena width), WoodTable_Slots bridges");
            log.Add($"- Outer Backdrop & Decor -> Tilemap_color5 woodland + {treePositions.Length} trees, {bushPositions.Length} bushes, {rockPositions.Length} rocks");
        }

        private static void ConfigureTiledQuad(Transform parent, string childName, Sprite sprite, Vector2 pos, Vector2 size, Color color, int sortingOrder)
        {
            Transform child = parent.Find(childName);
            GameObject go = child != null ? child.gameObject : new GameObject(childName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one;

            if (!go.TryGetComponent(out SpriteRenderer sr)) sr = go.AddComponent<SpriteRenderer>();
            if (sprite != null) sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            EditorUtility.SetDirty(go);
            EditorUtility.SetDirty(sr);
        }

        private static void ConfigureScaledQuad(Transform parent, string childName, Sprite sprite, Vector2 pos, Vector2 targetWorldSize, Color color, int sortingOrder)
        {
            Transform child = parent.Find(childName);
            GameObject go = child != null ? child.gameObject : new GameObject(childName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            if (!go.TryGetComponent(out SpriteRenderer sr)) sr = go.AddComponent<SpriteRenderer>();
            sr.drawMode = SpriteDrawMode.Simple;
            if (sprite != null)
            {
                sr.sprite = sprite;
                Vector2 nativeSize = sprite.bounds.size;
                go.transform.localScale = new Vector3(
                    nativeSize.x > 0.001f ? targetWorldSize.x / nativeSize.x : targetWorldSize.x,
                    nativeSize.y > 0.001f ? targetWorldSize.y / nativeSize.y : targetWorldSize.y,
                    1f);
            }
            else
            {
                go.transform.localScale = new Vector3(targetWorldSize.x, targetWorldSize.y, 1f);
            }

            sr.color = color;
            sr.sortingOrder = sortingOrder;
            EditorUtility.SetDirty(go);
            EditorUtility.SetDirty(sr);
        }

        // ====================================================================
        // 4. SHADOWS, PROJECTILES, SPELL VFX & CARDS
        // ====================================================================

        private static void AddShadowsToUnitPrefabs(Sprite shadowSprite, ref int warnings, List<string> log)
        {
            string[] unitNames = { "Unit_Warrior", "Unit_Archer", "Unit_Golem", "Unit_Drone" };
            int updated = 0;

            foreach (string name in unitNames)
            {
                string path = $"{UnitsPrefabsDir}/{name}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogWarning($"[TinySwordsWorldUpgrade] Unit prefab not found: '{path}'.");
                    warnings++;
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    bool isGolem = name == "Unit_Golem";
                    bool isDrone = name == "Unit_Drone";
                    Vector2 offset = isDrone ? new Vector2(0f, -0.45f) : new Vector2(0f, -0.28f);
                    Vector2 scale = isGolem ? new Vector2(0.70f, 0.34f) : new Vector2(0.52f, 0.26f);

                    EnsureGroundShadow(root.transform, shadowSprite, offset, scale, sortingOrder: 2);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    updated++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            log.Add($"- Ground shadows added to {updated}/{unitNames.Length} Unit prefabs (unit animations untouched)");
        }

        private static void EnsureGroundShadow(Transform parent, Sprite shadowSprite, Vector2 localOffset, Vector2 localScale, int sortingOrder)
        {
            if (shadowSprite == null) return;

            Transform existing = parent.Find("GroundShadow");
            GameObject go = existing != null ? existing.gameObject : new GameObject("GroundShadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localOffset.x, localOffset.y, 0f);
            go.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);

            if (!go.TryGetComponent(out SpriteRenderer sr)) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shadowSprite;
            sr.color = new Color(0f, 0f, 0f, 0.42f);
            sr.sortingOrder = sortingOrder;
        }

        private static void UpgradeProjectilePrefab(Sprite arrowSprite, ref int warnings, List<string> log)
        {
            string path = $"{ProjectilesPrefabsDir}/Projectile.prefab";
            if (arrowSprite == null || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                warnings++;
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.sprite = arrowSprite;
                    sr.color = Color.white;
                    sr.sortingOrder = 15;
                }
                root.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
                PrefabUtility.SaveAsPrefabAsset(root, path);
                log.Add("- Projectile.prefab -> Blue Units/Archer/Arrow.png");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeSpellsAndVfx(ref int warnings, List<string> log)
        {
            EnsureFolder(VfxAnimDir);

            Sprite[] explosionFrames = LoadOrderedSprites($"{ParticleFxDir}/Explosion_01.png", ref warnings);
            Sprite[] healFrames = LoadOrderedSprites(MonkHealEffectPath, ref warnings);

            // Animated VFX_Fireball
            if (explosionFrames.Length > 0)
            {
                AnimatorController fireballCtrl = BuildOneShotVfxController("VFX_Fireball", explosionFrames);
                UpgradeVfxPrefab($"{VfxPrefabsDir}/VFX_Fireball.prefab", explosionFrames[0], fireballCtrl,
                    scale: 1.55f, lifetime: explosionFrames.Length / VfxFps + 0.05f, ref warnings);

                Sprite fireballIcon = explosionFrames[Mathf.Min(2, explosionFrames.Length - 1)];
                UpdateSpellIcon($"{SpellsDataDir}/Spell_Fireball.asset", fireballIcon, ref warnings);
                log.Add($"- Fireball -> Particle FX/Explosion_01.png ({explosionFrames.Length} frames animated VFX + card icon)");
            }

            // Animated VFX_Heal
            if (healFrames.Length > 0)
            {
                AnimatorController healCtrl = BuildOneShotVfxController("VFX_Heal", healFrames);
                UpgradeVfxPrefab($"{VfxPrefabsDir}/VFX_Heal.prefab", healFrames[0], healCtrl,
                    scale: 1.85f, lifetime: healFrames.Length / VfxFps + 0.05f, ref warnings);

                Sprite healIcon = healFrames[Mathf.Min(5, healFrames.Length - 1)];
                UpdateSpellIcon($"{SpellsDataDir}/Spell_Heal.asset", healIcon, ref warnings);
                log.Add($"- Heal -> Monk/Heal_Effect.png ({healFrames.Length} frames animated VFX + card icon)");
            }
        }

        private static AnimatorController BuildOneShotVfxController(string name, Sprite[] frames)
        {
            string clipPath = $"{VfxAnimDir}/{name}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool created = clip == null;
            if (created) clip = new AnimationClip();

            clip.frameRate = VfxFps;
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };

            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / VfxFps, value = frames[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (created) AssetDatabase.CreateAsset(clip, clipPath);
            else EditorUtility.SetDirty(clip);

            string ctrlPath = $"{VfxAnimDir}/{name}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            AnimatorState playState = ctrl.layers[0].stateMachine.AddState("Play");
            playState.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = playState;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void UpgradeVfxPrefab(string prefabPath, Sprite firstFrame, AnimatorController controller, float scale, float lifetime, ref int warnings)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] VFX prefab not found: '{prefabPath}'.");
                warnings++;
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.TryGetComponent(out SpriteRenderer sr))
                {
                    sr.sprite = firstFrame;
                    sr.color = Color.white;
                    sr.sortingOrder = 18;
                }
                root.transform.localScale = new Vector3(scale, scale, 1f);

                if (!root.TryGetComponent(out Animator animator)) animator = root.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;

                if (root.TryGetComponent(out AutoDestroy autoDestroy))
                {
                    using var so = new SerializedObject(autoDestroy);
                    so.FindProperty("lifetime").floatValue = lifetime;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpdateSpellIcon(string assetPath, Sprite icon, ref int warnings)
        {
            SpellData card = AssetDatabase.LoadAssetAtPath<SpellData>(assetPath);
            if (card == null || icon == null)
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] Could not update spell icon on '{assetPath}'.");
                warnings++;
                return;
            }

            using var so = new SerializedObject(card);
            so.FindProperty("icon").objectReferenceValue = icon;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(card);
        }

        // ====================================================================
        // 5. HUDCANVAS & CARDVIEW STYLING (PRESERVES ALIGNED LAYOUT)
        // ====================================================================

        private static void UpgradeUiStyling(
            Sprite uiCardFrame,
            Sprite uiButtonBlue,
            Sprite uiEnergyBar,
            Sprite costBadgeSprite,
            ref int warnings,
            List<string> log)
        {
            // CardView.prefab styling
            string cardViewPath = $"{UiPrefabsDir}/CardView.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(cardViewPath) != null)
            {
                GameObject root = PrefabUtility.LoadPrefabContents(cardViewPath);
                try
                {
                    if (root.TryGetComponent(out Image cardBg) && uiCardFrame != null)
                    {
                        cardBg.sprite = uiCardFrame;
                        cardBg.type = Image.Type.Sliced;
                        cardBg.pixelsPerUnitMultiplier = 2.2f;
                        cardBg.color = Color.white;
                    }

                    Transform badge = root.transform.Find("CostBadge");
                    if (badge != null && badge.TryGetComponent(out Image badgeImg) && costBadgeSprite != null)
                    {
                        badgeImg.sprite = costBadgeSprite;
                        badgeImg.type = Image.Type.Simple;
                        badgeImg.color = Color.white;
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, cardViewPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            // HUDCanvas in Battle.unity (styling only — keep RectTransforms untouched!)
            UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            if (ui == null)
            {
                Debug.LogWarning("[TinySwordsWorldUpgrade] UIManager not found in scene.");
                warnings++;
                return;
            }

            Transform canvasT = ui.transform;

            StyleSlicedImage(canvasT.Find("TimerPanel"), uiButtonBlue, Color.white, ppuMultiplier: 2.0f);
            StyleSlicedImage(canvasT.Find("BottomHud/EnergyBarBg"), uiEnergyBar, Color.white, ppuMultiplier: 2.2f);
            StyleSlicedImage(canvasT.Find("BottomHud/NextCardPanel"), uiCardFrame, new Color(0.90f, 0.92f, 0.98f, 0.96f), ppuMultiplier: 2.2f);
            StyleSlicedImage(canvasT.Find("ResultPanel/ResultCard"), uiCardFrame, Color.white, ppuMultiplier: 1.5f);
            StyleSlicedImage(canvasT.Find("ResultPanel/ResultCard/RestartButton"), uiButtonBlue, Color.white, ppuMultiplier: 1.8f);

            // Keep EnergyFill neatly inset inside the wooden frame
            Transform energyFill = canvasT.Find("BottomHud/EnergyBarBg/EnergyFill");
            if (energyFill is RectTransform fillRect)
            {
                fillRect.offsetMin = new Vector2(10f, 7f);
                fillRect.offsetMax = new Vector2(-10f, -7f);
                EditorUtility.SetDirty(fillRect);
            }

            log.Add("- HUDCanvas & CardView -> Stitched Tiny Swords UI frames (SpecialPaper cards, BigBar energy bar, BigBlueButton timer/restart, TinyRoundBlueButton cost badge)");
        }

        private static void StyleSlicedImage(Transform target, Sprite sprite, Color color, float ppuMultiplier)
        {
            if (target == null || sprite == null) return;
            if (!target.TryGetComponent(out Image img)) return;

            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = color;
            EditorUtility.SetDirty(img);
        }

        // ====================================================================
        // HELPERS
        // ====================================================================

        private static Sprite LoadSprite(string path, ref int warnings)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] Sprite not found: '{path}'.");
                warnings++;
            }
            return s;
        }

        private static Sprite LoadSubSprite(string sheetPath, int index, ref int warnings)
        {
            Sprite[] sprites = LoadOrderedSprites(sheetPath, ref warnings);
            if (index >= 0 && index < sprites.Length) return sprites[index];

            Debug.LogWarning($"[TinySwordsWorldUpgrade] Sub-sprite index {index} out of range on '{sheetPath}' (count {sprites.Length}).");
            warnings++;
            return null;
        }

        private static Sprite[] LoadOrderedSprites(string sheetPath, ref int warnings)
        {
            UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            var list = new List<Sprite>();
            foreach (UnityEngine.Object o in all)
                if (o is Sprite s) list.Add(s);

            if (list.Count == 0)
            {
                Debug.LogWarning($"[TinySwordsWorldUpgrade] No sprites found at '{sheetPath}'.");
                warnings++;
                return Array.Empty<Sprite>();
            }

            list.Sort((a, b) => ExtractTrailingIndex(a.name).CompareTo(ExtractTrailingIndex(b.name)));
            return list.ToArray();
        }

        private static int ExtractTrailingIndex(string name)
        {
            int idx = name.LastIndexOf('_');
            if (idx >= 0 && int.TryParse(name.Substring(idx + 1), out int n)) return n;
            return 0;
        }

        private static Rect GetArenaBounds(Arena arena)
        {
            if (arena != null)
            {
                using var so = new SerializedObject(arena);
                SerializedProperty prop = so.FindProperty("bounds");
                if (prop != null && prop.propertyType == SerializedPropertyType.Rect && prop.rectValue.width > 0f)
                    return prop.rectValue;
            }
            return new Rect(-4.5f, -8f, 9f, 16f);
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            if (AssetDatabase.IsValidFolder(assetFolderPath)) return;

            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
