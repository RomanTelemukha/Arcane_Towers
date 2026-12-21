using System;
using System.Collections.Generic;
using System.IO;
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
    /// Upgrades Battle.unity arena visuals and wires combat juice (hit flash, squash/wobble,
    /// floating damage numbers, camera shake, deploy/death dust, tower fire ruins, arrow trails,
    /// spell/deploy cursor preview, animated water/trees/clouds, and trimmed HUD bar/card portraits)
    /// while preserving all gameplay rules, Tiny Swords unit animations, and custom unit tweaks.
    /// </summary>
    public static class PolishArenaAndJuice
    {
        private const string SpritesRoot = "Assets/_Project/Art/Sprites";
        private const string TerrainDir = SpritesRoot + "/Terrain";
        private const string TilesetDir = TerrainDir + "/Tileset";
        private const string TreesDir = TerrainDir + "/Resources/Wood/Trees";
        private const string BushesDir = TerrainDir + "/Decorations/Bushes";
        private const string RocksDir = TerrainDir + "/Decorations/Rocks";
        private const string WaterRocksDir = TerrainDir + "/Decorations/Rocks in the Water";
        private const string CloudsDir = TerrainDir + "/Decorations/Clouds";
        private const string DuckPath = TerrainDir + "/Decorations/Rubber Duck/Rubber duck.png";
        private const string SheepIdlePath = TerrainDir + "/Resources/Meat/Sheep/Sheep_Idle.png";
        private const string GoldStonePath = TerrainDir + "/Resources/Gold/Gold Stones/Gold Stone 1.png";
        private const string BlueBuildingsDir = SpritesRoot + "/Blue Buildings";
        private const string RedBuildingsDir = SpritesRoot + "/Red Buildings";
        private const string ParticleFxDir = SpritesRoot + "/Particle FX";
        private const string UiElementsDir = SpritesRoot + "/UI Elements/UI Elements";
        private const string GeneratedUiDir = SpritesRoot + "/UI Elements";

        private const string EnvAnimDir = "Assets/_Project/Art/Animations/TinySwords/Environment";
        private const string VfxAnimDir = "Assets/_Project/Art/Animations/TinySwords/VFX";
        private const string UnitsPrefabsDir = "Assets/_Project/Prefabs/Units";
        private const string BuildingsPrefabsDir = "Assets/_Project/Prefabs/Buildings";
        private const string ProjectilesPrefabsDir = "Assets/_Project/Prefabs/Projectiles";
        private const string VfxPrefabsDir = "Assets/_Project/Prefabs/VFX";
        private const string UnitsDataDir = "Assets/_Project/Data/Units";

        private const float WorldPpu = 64f;

        [MenuItem("Arcane Towers/Polish Arena And Combat Juice")]
        public static void Run()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[PolishArenaAndJuice] Exit Play Mode before running this tool.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[PolishArenaAndJuice] Open Battle.unity before running this tool.");
                return;
            }

            int warnings = 0;
            var summary = new List<string>();

            int removedMissing = RemoveMissingScriptsInSceneAndPrefabs();
            if (removedMissing > 0)
                summary.Add($"- Removed {removedMissing} missing script component(s) from scene/prefabs");

            EnsureFolder(EnvAnimDir);
            EnsureFolder(VfxAnimDir);

            // 1. Generate crisp pixel-art arena sprites & trimmed UI bar
            FixTallPineTreeSlicing(ref warnings);
            EnsureFullRect($"{TilesetDir}/Tilemap_color5.png");
            EnsureFullRect($"{TilesetDir}/Water Background color.png");
            Sprite pathTile = GeneratePathTileSprite();
            Sprite stonePad = GenerateStonePadSprite();
            Sprite woodenBridge = GenerateWoodenBridgeSprite();
            Sprite softCircle = GenerateSoftCircleSprite();
            Sprite fixedEnergyBar = BuildTrimmedEnergyBarSprite(ref warnings);

            AssetDatabase.Refresh();

            // 2. Build combat VFX prefabs (deploy dust, hit dust, death dust, tower explosion, ruins fire)
            GameObject deployDustVfx = BuildAnimatedVfxPrefab("VFX_DeployDust", $"{ParticleFxDir}/Dust_02.png", 16f, loop: false, scale: 0.95f, sortingOrder: 16, shakeIntensity: 0f, shakeDuration: 0f, ref warnings);
            GameObject hitDustVfx = BuildAnimatedVfxPrefab("VFX_HitDust", $"{ParticleFxDir}/Dust_01.png", 18f, loop: false, scale: 0.55f, sortingOrder: 17, shakeIntensity: 0f, shakeDuration: 0f, ref warnings);
            GameObject deathDustVfx = BuildAnimatedVfxPrefab("VFX_DeathDust", $"{ParticleFxDir}/Dust_01.png", 14f, loop: false, scale: 1.15f, sortingOrder: 17, shakeIntensity: 0f, shakeDuration: 0f, ref warnings);
            GameObject towerExplosionVfx = BuildAnimatedVfxPrefab("VFX_TowerExplosion", $"{ParticleFxDir}/Explosion_02.png", 14f, loop: false, scale: 1.65f, sortingOrder: 19, shakeIntensity: 0.20f, shakeDuration: 0.28f, ref warnings);
            GameObject ruinsFireVfx = BuildAnimatedVfxPrefab("VFX_RuinsFire", $"{ParticleFxDir}/Fire_01.png", 10f, loop: true, scale: 1.15f, sortingOrder: 4, shakeIntensity: 0f, shakeDuration: 0f, ref warnings);

            AddShakeToFireballVfx();
            UpgradeProjectileJuice(hitDustVfx, ref warnings);
            summary.Add("- Combat VFX prefabs: DeployDust, HitDust, DeathDust, TowerExplosion, RuinsFire + Fireball shake + Arrow trail");

            // 3. Wire CombatFeedback + death VFX on all Unit & Tower prefabs (preserving user edits)
            int unitsWired = WireUnitPrefabsJuice(deployDustVfx, hitDustVfx, deathDustVfx, ref warnings);
            WireTowerPrefabsJuice(hitDustVfx, towerExplosionVfx, ruinsFireVfx, ref warnings);
            summary.Add($"- CombatFeedback wired on {unitsWired} unit prefab(s) + SideTower & Fortress prefabs (hit flash, squash/wobble, floating numbers, ruins fire)");

            // 4. Rebuild ArenaVisuals with sculpted Tiny Swords islands, cliff lips, animated water/foam, crisp roads, bridges, animated trees/bushes/sheep & drifting clouds
            RebuildArenaVisuals(pathTile, stonePad, woodenBridge, ref warnings, summary);

            // 5. Wire CameraShake on Main Camera + PlacementIndicator in scene
            WireCameraShakeAndPlacement(softCircle, ref warnings, summary);

            // 6. Fix EnergyBar overhang + generate tight-cropped crisp unit card portraits
            FixEnergyBarAndCardIcons(fixedEnergyBar, ref warnings, summary);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string report = $"[PolishArenaAndJuice] Complete ({warnings} warning(s)):\n" + string.Join("\n", summary);
            if (warnings == 0) Debug.Log(report);
            else Debug.LogWarning(report);
        }

        // ====================================================================
        // 1. PROCEDURAL PIXEL-ART ARENA & UI SPRITES (TINY SWORDS PALETTE)
        // ====================================================================

        /// <summary>
        /// Tree1.png and Tree2.png are 1536x256 with 8 tall frames of 192x256 (not 6 square 256x256 frames).
        /// Re-slices them cleanly so pine trees sway gently in place without horizontal jumping or clipping.
        /// </summary>
        private static void FixTallPineTreeSlicing(ref int warnings)
        {
            string[] pinePaths = { $"{TreesDir}/Tree1.png", $"{TreesDir}/Tree2.png" };

            foreach (string path in pinePaths)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[PolishArenaAndJuice] Missing TextureImporter for '{path}'.");
                    warnings++;
                    continue;
                }

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = WorldPpu;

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

                const int frameW = 192;
                const int frameH = 256;
                const int frameCount = 8;
                string baseName = Path.GetFileNameWithoutExtension(path);

                var rects = new SpriteRect[frameCount];
                var pairs = new List<SpriteNameFileIdPair>(frameCount);
                for (int i = 0; i < frameCount; i++)
                {
                    string sliceName = $"{baseName}_{i}";
                    GUID id = existingIds.TryGetValue(sliceName, out GUID oldId) ? oldId : GUID.Generate();
                    rects[i] = new SpriteRect
                    {
                        name = sliceName,
                        rect = new Rect(i * frameW, 0f, frameW, frameH),
                        alignment = SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f),
                        spriteID = id
                    };
                    pairs.Add(new SpriteNameFileIdPair(sliceName, id));
                }

                dataProvider.SetSpriteRects(rects);
                var nameProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
                if (nameProvider != null) nameProvider.SetNameFileIdPairs(pairs);
                dataProvider.Apply();
                importer.SaveAndReimport();
            }
        }

        private static Sprite GeneratePathTileSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);

            Color baseDirt = new(0.76f, 0.64f, 0.44f, 1f);
            Color lightDirt = new(0.82f, 0.71f, 0.50f, 1f);
            Color darkDirt = new(0.65f, 0.53f, 0.35f, 1f);
            Color edgeDark = new(0.52f, 0.42f, 0.27f, 0.85f);
            Color pebble = new(0.58f, 0.55f, 0.49f, 1f);
            Color pebbleHi = new(0.74f, 0.71f, 0.64f, 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    // Soft organic wavy edge on left & right borders (4..7 px inset)
                    int wave = Mathf.RoundToInt(Mathf.Sin(y * 0.28f) * 1.5f + Mathf.Cos(y * 0.14f) * 1.2f);
                    int leftEdge = 5 + wave;
                    int rightEdge = s - 6 - wave;

                    if (x < leftEdge || x > rightEdge)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    if (x == leftEdge || x == rightEdge)
                    {
                        tex.SetPixel(x, y, edgeDark);
                        continue;
                    }

                    // Pixel-art cobblestone / packed-earth pattern (2x2 pixel texels)
                    int gx = x / 2;
                    int gy = y / 2;
                    int h = ((gx * 73856093) ^ (gy * 19349663)) & 31;

                    Color c = baseDirt;
                    if (x <= leftEdge + 2 || x >= rightEdge - 2) c = darkDirt;
                    else if (h < 5) c = lightDirt;
                    else if (h < 10) c = darkDirt;
                    else if (h == 15) c = pebble;
                    else if (h == 16) c = pebbleHi;

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();

            return SaveSpritePng($"{SpritesRoot}/Sprite_PathTile.png", tex, WorldPpu, FilterMode.Point, Vector4.zero);
        }

        private static Sprite GenerateStonePadSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);

            Color stone = new(0.62f, 0.61f, 0.58f, 1f);
            Color stoneHi = new(0.74f, 0.73f, 0.69f, 1f);
            Color stoneLo = new(0.46f, 0.45f, 0.43f, 1f);
            Color mortar = new(0.28f, 0.29f, 0.30f, 0.90f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f) / s * 2f - 1f;
                    float ny = (y + 0.5f) / s * 2f - 1f;
                    // Rounded octagonal stone pad
                    float d = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny)) * 0.85f + (Mathf.Abs(nx) + Mathf.Abs(ny)) * 0.20f;
                    if (d > 0.98f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }
                    if (d > 0.90f)
                    {
                        tex.SetPixel(x, y, mortar);
                        continue;
                    }

                    // Brick/flagstone grid
                    int row = y / 12;
                    int bx = (x + (row % 2) * 8) % 16;
                    int by = y % 12;
                    if (bx == 0 || by == 0)
                    {
                        tex.SetPixel(x, y, mortar);
                    }
                    else if (by == 1 || bx == 1)
                    {
                        tex.SetPixel(x, y, stoneHi);
                    }
                    else
                    {
                        int h = (((x / 16) * 37) ^ (row * 91)) & 7;
                        tex.SetPixel(x, y, h < 2 ? stoneLo : stone);
                    }
                }
            }
            tex.Apply();

            return SaveSpritePng($"{SpritesRoot}/Sprite_StonePad.png", tex, WorldPpu, FilterMode.Point, Vector4.zero);
        }

        private static Sprite GenerateWoodenBridgeSprite()
        {
            const int w = 96;
            const int h = 112;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);

            Color outline = new(0.14f, 0.13f, 0.17f, 1f);
            Color woodMain = new(0.62f, 0.42f, 0.26f, 1f);
            Color woodLight = new(0.75f, 0.55f, 0.35f, 1f);
            Color woodDark = new(0.44f, 0.28f, 0.17f, 1f);
            Color rail = new(0.50f, 0.33f, 0.20f, 1f);
            Color railTop = new(0.80f, 0.62f, 0.40f, 1f);
            Color shadow = new(0.05f, 0.10f, 0.15f, 0.36f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Soft water drop shadow below/beside bridge
                    if (x < 6 || x >= w - 6 || y < 4 || y >= h - 4)
                    {
                        bool inShadow = x >= 2 && x < w - 2 && y >= 0 && y < h - 6;
                        tex.SetPixel(x, y, inShadow ? shadow : Color.clear);
                        continue;
                    }

                    // Outer dark pixel outline
                    if (x == 6 || x == w - 7 || y == 4 || y == h - 5)
                    {
                        tex.SetPixel(x, y, outline);
                        continue;
                    }

                    // Side handrails (left x=7..14, right x=w-15..w-8)
                    bool leftRail = x >= 7 && x <= 14;
                    bool rightRail = x >= w - 15 && x <= w - 8;
                    if (leftRail || rightRail)
                    {
                        bool isPost = (y >= 6 && y <= 18) || (y >= h - 19 && y <= h - 7) || (y >= h / 2 - 6 && y <= h / 2 + 6);
                        bool innerBorder = x == 14 || x == w - 15;
                        if (innerBorder) tex.SetPixel(x, y, outline);
                        else if (isPost && (y == 6 || y == 18 || y == h - 19 || y == h - 7 || y == h / 2 - 6 || y == h / 2 + 6)) tex.SetPixel(x, y, outline);
                        else if (isPost) tex.SetPixel(x, y, (x <= 10 || x >= w - 11) ? railTop : rail);
                        else tex.SetPixel(x, y, (x == 8 || x == w - 9) ? railTop : woodDark);
                        continue;
                    }

                    // Horizontal wooden deck planks (every 10 px)
                    int plankY = (y - 5) % 10;
                    int plankId = (y - 5) / 10;
                    int grain = ((x / 3 + plankId * 5) * 17) & 7;

                    if (plankY == 0)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (plankY == 9)
                    {
                        tex.SetPixel(x, y, woodLight);
                    }
                    else if (plankY == 1)
                    {
                        tex.SetPixel(x, y, woodDark);
                    }
                    else
                    {
                        // Nail heads near rails
                        bool nail = (plankY == 5) && (x == 18 || x == 19 || x == w - 19 || x == w - 20);
                        if (nail) tex.SetPixel(x, y, outline);
                        else if (grain == 0) tex.SetPixel(x, y, woodLight);
                        else if (grain == 1) tex.SetPixel(x, y, woodDark);
                        else tex.SetPixel(x, y, woodMain);
                    }
                }
            }
            tex.Apply();

            return SaveSpritePng($"{SpritesRoot}/Sprite_WoodenBridge.png", tex, WorldPpu, FilterMode.Point, Vector4.zero);
        }

        private static Sprite GenerateSoftCircleSprite()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x + 0.5f) / s * 2f - 1f;
                    float ny = (y + 0.5f) / s * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);

                    if (d > 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (d >= 0.88f)
                    {
                        // Crisp bright border ring
                        float edgeFade = Mathf.Clamp01((1f - d) / 0.04f);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.95f * edgeFade));
                    }
                    else
                    {
                        // Soft translucent interior fill
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0.28f));
                    }
                }
            }
            tex.Apply();

            return SaveSpritePng($"{SpritesRoot}/Sprite_SoftCircle.png", tex, 128f, FilterMode.Bilinear, Vector4.zero);
        }

        /// <summary>
        /// Trims the 40px transparent padding off BigBar_Base.png left/right cells so EnergyFill never overhangs.
        /// </summary>
        private static Sprite BuildTrimmedEnergyBarSprite(ref int warnings)
        {
            string srcPath = $"{UiElementsDir}/Bars/BigBar_Base.png";
            string fullSrc = Path.Combine(Directory.GetCurrentDirectory(), srcPath);
            if (!File.Exists(fullSrc))
            {
                Debug.LogWarning($"[PolishArenaAndJuice] Missing '{srcPath}'.");
                warnings++;
                return null;
            }

            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            srcTex.LoadImage(File.ReadAllBytes(fullSrc));

            // Verified pixel bounds: cell0 x=[40..63] (24px), cell2 x=[0..63] (64px), cell4 x=[0..23] (24px), y=[4..55] (52px)
            const int trimY = 4;
            const int outH = 52;
            const int leftW = 24;
            const int midW = 64;
            const int rightW = 24;
            const int outW = leftW + midW + rightW; // 112 px

            var outTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
            outTex.SetPixels(0, 0, leftW, outH, srcTex.GetPixels(40, trimY, leftW, outH));
            outTex.SetPixels(leftW, 0, midW, outH, srcTex.GetPixels(128, trimY, midW, outH));
            outTex.SetPixels(leftW + midW, 0, rightW, outH, srcTex.GetPixels(256, trimY, rightW, outH));
            outTex.Apply();

            UnityEngine.Object.DestroyImmediate(srcTex);
            return SaveSpritePng($"{GeneratedUiDir}/UI_EnergyBar_9Slice.png", outTex, WorldPpu, FilterMode.Point, new Vector4(24f, 10f, 24f, 10f));
        }

        private static Sprite SaveSpritePng(string assetPath, Texture2D tex, float ppu, FilterMode filter, Vector4 border)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.filterMode = filter;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spritePixelsPerUnit = ppu;
                importer.spriteBorder = border;

                var texSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(texSettings);
                texSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(texSettings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void EnsureFullRect(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        // ====================================================================
        // 2. COMBAT JUICE VFX PREFABS & PROJECTILES
        // ====================================================================

        private static GameObject BuildAnimatedVfxPrefab(
            string prefabName,
            string sheetPath,
            float fps,
            bool loop,
            float scale,
            int sortingOrder,
            float shakeIntensity,
            float shakeDuration,
            ref int warnings)
        {
            Sprite[] frames = LoadOrderedSprites(sheetPath, ref warnings);
            if (frames.Length == 0) return null;

            AnimatorController ctrl = BuildSpriteAnimController($"{VfxAnimDir}/{prefabName}", frames, fps, loop);

            var root = new GameObject(prefabName);
            root.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = sortingOrder;

            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = ctrl;

            if (!loop)
            {
                var autoDestroy = root.AddComponent<AutoDestroy>();
                using var so = new SerializedObject(autoDestroy);
                so.FindProperty("lifetime").floatValue = frames.Length / fps + 0.05f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (shakeIntensity > 0f)
            {
                var shaker = root.AddComponent<CameraShakeTrigger>();
                using var so = new SerializedObject(shaker);
                so.FindProperty("intensity").floatValue = shakeIntensity;
                so.FindProperty("duration").floatValue = shakeDuration;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{VfxPrefabsDir}/{prefabName}.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AddShakeToFireballVfx()
        {
            string path = $"{VfxPrefabsDir}/VFX_Fireball.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) return;

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (!root.TryGetComponent(out CameraShakeTrigger shaker))
                    shaker = root.AddComponent<CameraShakeTrigger>();

                using var so = new SerializedObject(shaker);
                so.FindProperty("intensity").floatValue = 0.10f;
                so.FindProperty("duration").floatValue = 0.16f;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeProjectileJuice(GameObject hitDustVfx, ref int warnings)
        {
            string path = $"{ProjectilesPrefabsDir}/Projectile.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                warnings++;
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.TryGetComponent(out Projectile proj))
                {
                    using var so = new SerializedObject(proj);
                    so.FindProperty("hitVfx").objectReferenceValue = hitDustVfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                if (!root.TryGetComponent(out TrailRenderer trail))
                    trail = root.AddComponent<TrailRenderer>();

                trail.time = 0.13f;
                trail.startWidth = 0.08f;
                trail.endWidth = 0.0f;
                trail.minVertexDistance = 0.08f;
                trail.sortingOrder = 14;
                trail.sharedMaterial = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(new Color(1f, 0.94f, 0.68f), 0f), new GradientColorKey(new Color(1f, 0.85f, 0.45f), 1f) },
                    new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = grad;

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ====================================================================
        // 3. WIRE COMBAT FEEDBACK ON ALL UNIT & TOWER PREFABS
        // ====================================================================

        private static int WireUnitPrefabsJuice(GameObject deployDust, GameObject hitDust, GameObject deathDust, ref int warnings)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { UnitsPrefabsDir });
            int count = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (!root.TryGetComponent(out Health health)) continue;

                    using (var hSo = new SerializedObject(health))
                    {
                        hSo.FindProperty("deathVfx").objectReferenceValue = deathDust;
                        hSo.ApplyModifiedPropertiesWithoutUndo();
                    }

                    if (!root.TryGetComponent(out CombatFeedback fb))
                        fb = root.AddComponent<CombatFeedback>();

                    Transform body = root.transform.Find("Body");
                    SpriteRenderer bodySr = null;
                    if (body != null) body.TryGetComponent(out bodySr);

                    using (var fbSo = new SerializedObject(fb))
                    {
                        fbSo.FindProperty("targetRenderer").objectReferenceValue = bodySr;
                        fbSo.FindProperty("punchTarget").objectReferenceValue = body;
                        fbSo.FindProperty("isBuilding").boolValue = false;
                        fbSo.FindProperty("numberOffsetY").floatValue = 0.55f;
                        fbSo.FindProperty("spawnVfx").objectReferenceValue = deployDust;
                        fbSo.FindProperty("hitSparkVfx").objectReferenceValue = hitDust;
                        fbSo.FindProperty("ruinsFireVfx").objectReferenceValue = null;
                        fbSo.ApplyModifiedPropertiesWithoutUndo();
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    count++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            if (count == 0) warnings++;
            return count;
        }

        private static void WireTowerPrefabsJuice(GameObject hitDust, GameObject towerExplosion, GameObject ruinsFire, ref int warnings)
        {
            string[] paths = { $"{BuildingsPrefabsDir}/Tower_Side.prefab", $"{BuildingsPrefabsDir}/Tower_Fortress.prefab" };

            foreach (string path in paths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    warnings++;
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.TryGetComponent(out Health health))
                    {
                        using var hSo = new SerializedObject(health);
                        hSo.FindProperty("deathVfx").objectReferenceValue = towerExplosion;
                        hSo.ApplyModifiedPropertiesWithoutUndo();
                    }

                    if (!root.TryGetComponent(out CombatFeedback fb))
                        fb = root.AddComponent<CombatFeedback>();

                    Transform intact = root.transform.Find("IntactVisual");
                    SpriteRenderer intactSr = null;
                    if (intact != null) intact.TryGetComponent(out intactSr);

                    bool isFortress = path.Contains("Fortress");
                    using (var fbSo = new SerializedObject(fb))
                    {
                        fbSo.FindProperty("targetRenderer").objectReferenceValue = intactSr;
                        fbSo.FindProperty("punchTarget").objectReferenceValue = intact;
                        fbSo.FindProperty("isBuilding").boolValue = true;
                        fbSo.FindProperty("numberOffsetY").floatValue = isFortress ? 1.05f : 0.95f;
                        fbSo.FindProperty("spawnVfx").objectReferenceValue = null;
                        fbSo.FindProperty("hitSparkVfx").objectReferenceValue = hitDust;
                        fbSo.FindProperty("ruinsFireVfx").objectReferenceValue = ruinsFire;
                        fbSo.ApplyModifiedPropertiesWithoutUndo();
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        // ====================================================================
        // 4. SCULPTED TINY SWORDS ARENA, ANIMATED WATER, WOODLAND & CLOUDS
        // ====================================================================

        private static void RebuildArenaVisuals(Sprite pathTile, Sprite stonePad, Sprite woodenBridge, ref int warnings, List<string> summary)
        {
            Arena arena = UnityEngine.Object.FindAnyObjectByType<Arena>();
            Rect bounds = GetArenaBounds(arena);

            GameObject arenaVisuals = GameObject.Find("ArenaVisuals");
            if (arenaVisuals != null) UnityEngine.Object.DestroyImmediate(arenaVisuals);
            arenaVisuals = new GameObject("ArenaVisuals");

            // Load tileset sprites (Tilemap_color* is sliced 9x6 = 54 sprites top-to-bottom)
            Sprite[] playerTiles = LoadOrderedSprites($"{TilesetDir}/Tilemap_color1.png", ref warnings);
            Sprite[] enemyTiles = LoadOrderedSprites($"{TilesetDir}/Tilemap_color3.png", ref warnings);
            Sprite[] backdropTiles = LoadOrderedSprites($"{TilesetDir}/Tilemap_color5.png", ref warnings);
            Sprite waterTile = LoadSprite($"{TilesetDir}/Water Background color.png", ref warnings);
            Sprite shadowSprite = LoadSprite($"{TilesetDir}/Shadow.png", ref warnings);

            // 4a. Shaded woodland outer backdrop + full-width river channel
            if (backdropTiles.Length > 10)
            {
                CreateTiled(arenaVisuals.transform, "OuterBackdrop", backdropTiles[10],
                    new Vector2(bounds.center.x, bounds.center.y - 1.5f), new Vector2(46f, 26f),
                    new Color(0.38f, 0.46f, 0.45f, 1f), sortingOrder: -20);
            }

            CreateTiled(arenaVisuals.transform, "OuterRiver", waterTile,
                new Vector2(bounds.center.x, 0f), new Vector2(46f, 1.85f),
                new Color(0.50f, 0.66f, 0.72f, 1f), sortingOrder: -18);

            // Brighter water inside arena channel
            CreateTiled(arenaVisuals.transform, "River", waterTile,
                new Vector2(bounds.center.x, 0f), new Vector2(bounds.width + 0.6f, 1.85f),
                Color.white, sortingOrder: -14);

            // Subtle deep-water sheen stripe along river center
            Sprite square = LoadSprite($"{SpritesRoot}/Sprite_Square.png", ref warnings);
            CreateSimple(arenaVisuals.transform, "RiverDepth", square,
                new Vector2(bounds.center.x, 0f), new Vector2(bounds.width + 0.6f, 0.55f),
                new Color(0.08f, 0.28f, 0.42f, 0.22f), sortingOrder: -13);

            // 4b. Sculpted 9-tile grassy islands with real Tiny Swords edges & stone cliff banks!
            // Player island: x = -4.5..+4.5 (9 tiles), y = -8.0..-0.65 (7 rows, scaled slightly to cover y=-8.0..-0.65)
            BuildGrassIsland(arenaVisuals.transform, "PlayerIsland", playerTiles,
                xMin: bounds.xMin, yMin: bounds.yMin, cols: 9, rows: 7, tileHeight: 1.05f,
                addSouthCliff: true, cliffSortingOrder: -12, grassSortingOrder: -10);

            // Enemy island: x = -4.5..+4.5 (9 tiles), y = +0.65..+8.0 (7 rows) + cliff facing the river!
            BuildGrassIsland(arenaVisuals.transform, "EnemyIsland", enemyTiles,
                xMin: bounds.xMin, yMin: 0.65f, cols: 9, rows: 7, tileHeight: 1.05f,
                addSouthCliff: true, cliffSortingOrder: -11, grassSortingOrder: -10);

            // 4c. Crisp cobblestone/dirt paths strictly INSIDE the arena + tower courtyard pads
            var roadsRoot = new GameObject("Roads");
            roadsRoot.transform.SetParent(arenaVisuals.transform, false);

            // Vertical lane paths on each half (never crossing outside [-8..+8] or over the river)
            CreateTiled(roadsRoot.transform, "LeftRoad_Player", pathTile, new Vector2(-2.5f, -3.75f), new Vector2(1.15f, 5.75f), Color.white, -7);
            CreateTiled(roadsRoot.transform, "RightRoad_Player", pathTile, new Vector2(2.5f, -3.75f), new Vector2(1.15f, 5.75f), Color.white, -7);
            CreateTiled(roadsRoot.transform, "LeftRoad_Enemy", pathTile, new Vector2(-2.5f, 3.75f), new Vector2(1.15f, 5.75f), Color.white, -7);
            CreateTiled(roadsRoot.transform, "RightRoad_Enemy", pathTile, new Vector2(2.5f, 3.75f), new Vector2(1.15f, 5.75f), Color.white, -7);

            // Horizontal fortress connector paths (rotated 90 deg so road edges align horizontally)
            Transform pConn = CreateTiled(roadsRoot.transform, "Connector_Player", pathTile, new Vector2(0f, -6.5f), new Vector2(1.0f, 5.1f), Color.white, -8);
            pConn.rotation = Quaternion.Euler(0f, 0f, 90f);
            Transform eConn = CreateTiled(roadsRoot.transform, "Connector_Enemy", pathTile, new Vector2(0f, 6.5f), new Vector2(1.0f, 5.1f), Color.white, -8);
            eConn.rotation = Quaternion.Euler(0f, 0f, 90f);

            // Stone courtyard pads beneath all 6 structures
            CreateSimple(roadsRoot.transform, "Pad_PlayerFortress", stonePad, new Vector2(0f, -6.55f), new Vector2(2.75f, 2.05f), Color.white, -6);
            CreateSimple(roadsRoot.transform, "Pad_EnemyFortress", stonePad, new Vector2(0f, 6.55f), new Vector2(2.75f, 2.05f), Color.white, -6);
            CreateSimple(roadsRoot.transform, "Pad_PlayerLeft", stonePad, new Vector2(-2.5f, -4.55f), new Vector2(1.60f, 1.40f), Color.white, -6);
            CreateSimple(roadsRoot.transform, "Pad_PlayerRight", stonePad, new Vector2(2.5f, -4.55f), new Vector2(1.60f, 1.40f), Color.white, -6);
            CreateSimple(roadsRoot.transform, "Pad_EnemyLeft", stonePad, new Vector2(-2.5f, 4.55f), new Vector2(1.60f, 1.40f), Color.white, -6);
            CreateSimple(roadsRoot.transform, "Pad_EnemyRight", stonePad, new Vector2(2.5f, 4.55f), new Vector2(1.60f, 1.40f), Color.white, -6);

            // 4d. Proper planked wooden bridges on both lanes
            CreateSimple(arenaVisuals.transform, "LeftBridge", woodenBridge, new Vector2(-2.5f, 0f), new Vector2(1.50f, 1.85f), Color.white, -5);
            CreateSimple(arenaVisuals.transform, "RightBridge", woodenBridge, new Vector2(2.5f, 0f), new Vector2(1.50f, 1.85f), Color.white, -5);

            // 4e. Animated Water Foam, Water Rocks & Rubber Duck
            var riverDetails = new GameObject("RiverDetails");
            riverDetails.transform.SetParent(arenaVisuals.transform, false);

            AnimatorController foamCtrl = BuildSheetLoopController("WaterFoam", $"{TilesetDir}/Water Foam.png", 8f, ref warnings);
            Sprite foamFirst = LoadSubSprite($"{TilesetDir}/Water Foam.png", 0, ref warnings);
            float[] foamXs = { -4.0f, -1.1f, 0.0f, 1.1f, 4.0f, -6.4f, 6.4f, -9.2f, 9.2f };
            for (int i = 0; i < foamXs.Length; i++)
            {
                bool isOuter = Mathf.Abs(foamXs[i]) > 4.6f;
                Color c = isOuter ? new Color(0.75f, 0.85f, 0.90f, 0.45f) : new Color(1f, 1f, 1f, 0.72f);
                SpawnAnimatedProp(riverDetails.transform, $"FoamTop_{i}", foamFirst, foamCtrl, new Vector2(foamXs[i], 0.52f), 0.72f, c, -12);
                SpawnAnimatedProp(riverDetails.transform, $"FoamBot_{i}", foamFirst, foamCtrl, new Vector2(foamXs[i], -0.58f), 0.72f, c, -12);
            }

            AnimatorController[] waterRockCtrls =
            {
                BuildSheetLoopController("WaterRock1", $"{WaterRocksDir}/Water Rocks_01.png", 7f, ref warnings),
                BuildSheetLoopController("WaterRock2", $"{WaterRocksDir}/Water Rocks_02.png", 7f, ref warnings),
                BuildSheetLoopController("WaterRock3", $"{WaterRocksDir}/Water Rocks_03.png", 7f, ref warnings),
            };
            Sprite[] waterRockFirsts =
            {
                LoadSubSprite($"{WaterRocksDir}/Water Rocks_01.png", 0, ref warnings),
                LoadSubSprite($"{WaterRocksDir}/Water Rocks_02.png", 0, ref warnings),
                LoadSubSprite($"{WaterRocksDir}/Water Rocks_03.png", 0, ref warnings),
            };
            Vector2[] waterRockPos = { new(0.1f, -0.05f), new(-6.2f, 0.05f), new(6.1f, -0.10f), new(-10.2f, -0.15f), new(10.5f, 0.12f) };
            for (int i = 0; i < waterRockPos.Length; i++)
            {
                int k = i % waterRockCtrls.Length;
                SpawnAnimatedProp(riverDetails.transform, $"WaterRock_{i}", waterRockFirsts[k], waterRockCtrls[k], waterRockPos[i], 0.9f, Color.white, -11);
            }

            // Floating rubber duck in the outer right river
            Sprite duckFirst = LoadSubSprite(DuckPath, 0, ref warnings);
            AnimatorController duckCtrl = BuildSheetLoopController("RubberDuck", DuckPath, 4f, ref warnings);
            GameObject duck = SpawnAnimatedProp(riverDetails.transform, "RubberDuck", duckFirst, duckCtrl, new Vector2(8.0f, 0.05f), 0.9f, Color.white, -10);
            if (duck != null)
            {
                var drift = duck.AddComponent<DriftLoop>();
                using var so = new SerializedObject(drift);
                so.FindProperty("speedX").floatValue = 0f;
                so.FindProperty("bobAmplitude").floatValue = 0.06f;
                so.FindProperty("bobSpeed").floatValue = 2.2f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 4f. Animated Trees, Bushes, Rocks, Village Props & Grazing Sheep in outer woodland
            var decorRoot = new GameObject("EnvironmentDecor");
            decorRoot.transform.SetParent(arenaVisuals.transform, false);

            AnimatorController[] treeCtrls =
            {
                BuildSheetLoopController("Tree1", $"{TreesDir}/Tree1.png", 5f, ref warnings),
                BuildSheetLoopController("Tree2", $"{TreesDir}/Tree2.png", 5f, ref warnings),
                BuildSheetLoopController("Tree3", $"{TreesDir}/Tree3.png", 5f, ref warnings),
                BuildSheetLoopController("Tree4", $"{TreesDir}/Tree4.png", 5f, ref warnings),
            };
            Sprite[] treeFirsts =
            {
                LoadSubSprite($"{TreesDir}/Tree1.png", 0, ref warnings),
                LoadSubSprite($"{TreesDir}/Tree2.png", 0, ref warnings),
                LoadSubSprite($"{TreesDir}/Tree3.png", 0, ref warnings),
                LoadSubSprite($"{TreesDir}/Tree4.png", 0, ref warnings),
            };

            Vector2[] treePositions =
            {
                new(-6.0f,  6.8f), new(-8.5f,  7.5f), new(-11.4f,  6.2f), new(-14.2f,  7.0f),
                new(-6.2f,  3.5f), new(-9.0f,  4.0f), new(-12.2f,  2.8f), new(-15.0f,  3.6f),
                new(-6.1f, -2.7f), new(-8.8f, -3.5f), new(-12.0f, -2.6f), new(-14.8f, -3.4f),
                new(-6.3f, -6.5f), new(-9.2f, -7.2f), new(-12.4f, -6.2f), new(-15.2f, -6.8f),
                new( 6.0f,  6.7f), new( 8.6f,  7.4f), new( 11.5f,  6.1f), new( 14.4f,  7.0f),
                new( 6.2f,  3.4f), new( 9.1f,  3.9f), new( 12.2f,  2.7f), new( 15.1f,  3.5f),
                new( 6.1f, -2.8f), new( 8.9f, -3.6f), new( 12.1f, -2.5f), new( 14.9f, -3.3f),
                new( 6.3f, -6.4f), new( 9.3f, -7.1f), new( 12.5f, -6.1f), new( 15.3f, -6.7f),
            };

            for (int i = 0; i < treePositions.Length; i++)
            {
                int k = i % treeCtrls.Length;
                float s = (i % 3 == 0) ? 0.85f : 0.76f;
                GameObject tree = SpawnAnimatedProp(decorRoot.transform, $"Tree_{i}", treeFirsts[k], treeCtrls[k], treePositions[i], s, new Color(0.84f, 0.88f, 0.84f, 1f), -4);
                if (tree != null) EnsureGroundShadow(tree.transform, shadowSprite, new Vector2(0f, -1.0f), new Vector2(0.85f, 0.32f), -5);
            }

            AnimatorController[] bushCtrls =
            {
                BuildSheetLoopController("Bush1", $"{BushesDir}/Bushe1.png", 6f, ref warnings),
                BuildSheetLoopController("Bush2", $"{BushesDir}/Bushe2.png", 6f, ref warnings),
                BuildSheetLoopController("Bush3", $"{BushesDir}/Bushe3.png", 6f, ref warnings),
                BuildSheetLoopController("Bush4", $"{BushesDir}/Bushe4.png", 6f, ref warnings),
            };
            Sprite[] bushFirsts =
            {
                LoadSubSprite($"{BushesDir}/Bushe1.png", 0, ref warnings),
                LoadSubSprite($"{BushesDir}/Bushe2.png", 0, ref warnings),
                LoadSubSprite($"{BushesDir}/Bushe3.png", 0, ref warnings),
                LoadSubSprite($"{BushesDir}/Bushe4.png", 0, ref warnings),
            };
            Vector2[] bushPositions =
            {
                new(-5.4f,  5.2f), new(-5.5f,  1.8f), new(-5.4f, -1.7f), new(-5.5f, -4.9f),
                new(-7.6f,  5.5f), new(-7.2f, -4.5f), new(-10.5f,  4.8f), new(-13.4f, -4.5f),
                new( 5.4f,  5.3f), new( 5.5f,  1.8f), new( 5.4f, -1.7f), new( 5.5f, -5.0f),
                new( 7.6f,  5.4f), new( 7.2f, -4.4f), new( 13.4f,  4.5f), new( 10.6f, -4.9f),
            };
            for (int i = 0; i < bushPositions.Length; i++)
            {
                int k = i % bushCtrls.Length;
                SpawnAnimatedProp(decorRoot.transform, $"Bush_{i}", bushFirsts[k], bushCtrls[k], bushPositions[i], 0.72f, new Color(0.86f, 0.90f, 0.86f, 1f), -5);
            }

            // Outer rocks, village houses, gold stones, and animated grazing sheep
            Sprite[] rocks =
            {
                LoadSprite($"{RocksDir}/Rock1.png", ref warnings),
                LoadSprite($"{RocksDir}/Rock2.png", ref warnings),
                LoadSprite($"{RocksDir}/Rock3.png", ref warnings),
                LoadSprite($"{RocksDir}/Rock4.png", ref warnings),
            };
            Vector2[] rockPositions =
            {
                new(-5.3f, 1.05f), new(-5.3f, -1.10f), new(-7.2f, 1.2f), new(-7.4f, -1.15f),
                new( 5.3f, 1.05f), new( 5.3f, -1.10f), new( 7.2f, 1.2f), new( 7.4f, -1.15f),
            };
            for (int i = 0; i < rockPositions.Length; i++)
            {
                Sprite r = rocks[i % rocks.Length];
                if (r != null) CreateSimple(decorRoot.transform, $"Rock_{i}", r, rockPositions[i], new Vector2(0.85f, 0.85f), new Color(0.85f, 0.88f, 0.88f, 1f), -5);
            }

            Sprite blueHouse = LoadSprite($"{BlueBuildingsDir}/House1.png", ref warnings);
            Sprite redHouse = LoadSprite($"{RedBuildingsDir}/House1.png", ref warnings);
            Sprite goldStone = LoadSprite(GoldStonePath, ref warnings);
            Color outerPropTint = new(0.74f, 0.78f, 0.78f, 1f);

            PlaceDecorProp(decorRoot.transform, "Village_BlueHouse", blueHouse, shadowSprite, new Vector2(-10.5f, -5.0f), 0.72f, outerPropTint, -4);
            PlaceDecorProp(decorRoot.transform, "Village_RedHouse", redHouse, shadowSprite, new Vector2(10.6f, 4.9f), 0.72f, outerPropTint, -4);
            PlaceDecorProp(decorRoot.transform, "GoldMine_Left", goldStone, shadowSprite, new Vector2(-7.8f, 1.9f), 0.70f, outerPropTint, -5);
            PlaceDecorProp(decorRoot.transform, "GoldMine_Right", goldStone, shadowSprite, new Vector2(7.9f, -2.0f), 0.70f, outerPropTint, -5);

            AnimatorController sheepCtrl = BuildSheetLoopController("SheepIdle", SheepIdlePath, 6f, ref warnings);
            Sprite sheepFirst = LoadSubSprite(SheepIdlePath, 0, ref warnings);
            SpawnAnimatedProp(decorRoot.transform, "Sheep_0", sheepFirst, sheepCtrl, new Vector2(-8.4f, -5.5f), 0.65f, outerPropTint, -4);
            SpawnAnimatedProp(decorRoot.transform, "Sheep_1", sheepFirst, sheepCtrl, new Vector2(8.5f, -5.6f), 0.65f, outerPropTint, -4);

            // 4g. Soft drifting clouds across the sky
            var cloudsRoot = new GameObject("Clouds");
            cloudsRoot.transform.SetParent(arenaVisuals.transform, false);
            string[] cloudFiles = { "Clouds_01.png", "Clouds_02.png", "Clouds_03.png", "Clouds_04.png" };
            Vector2[] cloudPos = { new(-12f, 5.5f), new(10f, 1.5f), new(-8f, -4.5f), new(14f, -6.5f) };
            float[] cloudSpeeds = { 0.28f, 0.22f, 0.32f, 0.20f };

            for (int i = 0; i < cloudFiles.Length; i++)
            {
                Sprite cs = LoadSprite($"{CloudsDir}/{cloudFiles[i]}", ref warnings);
                if (cs == null) continue;
                var go = new GameObject($"Cloud_{i}");
                go.transform.SetParent(cloudsRoot.transform, false);
                go.transform.position = cloudPos[i];
                go.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = cs;
                sr.color = new Color(1f, 1f, 1f, 0.14f);
                sr.sortingOrder = 19;

                var drift = go.AddComponent<DriftLoop>();
                using var so = new SerializedObject(drift);
                so.FindProperty("speedX").floatValue = cloudSpeeds[i];
                so.FindProperty("minX").floatValue = -23f;
                so.FindProperty("maxX").floatValue = 23f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            summary.Add("- ArenaVisuals rebuilt: 9-tile sculpted Player/Enemy islands with stone cliffs, crisp internal cobblestone paths & tower pads, wooden pixel-art bridges, animated water foam/rocks, swaying trees/bushes/sheep, village props, and drifting clouds");
        }

        private static void BuildGrassIsland(
            Transform parent,
            string name,
            Sprite[] tiles,
            float xMin,
            float yMin,
            int cols,
            int rows,
            float tileHeight,
            bool addSouthCliff,
            int cliffSortingOrder,
            int grassSortingOrder)
        {
            if (tiles == null || tiles.Length < 53) return;

            var island = new GameObject(name);
            island.transform.SetParent(parent, false);

            // Tilemap_color* (9x6 grid, top-to-bottom):
            // Grass 3x3: top=[0,1,2], mid=[9,10,11], bot=[18,19,20]
            // Cliff base row 5 (cols 5..7): [50, 51, 52]
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int tileCol = c == 0 ? 0 : (c == cols - 1 ? 2 : 1);
                    int tileRow = r == rows - 1 ? 0 : (r == 0 ? 2 : 1);
                    int spriteIdx = tileRow * 9 + tileCol;

                    var go = new GameObject($"Tile_{c}_{r}");
                    go.transform.SetParent(island.transform, false);
                    go.transform.position = new Vector3(xMin + c + 0.5f, yMin + (r + 0.5f) * tileHeight, 0f);
                    go.transform.localScale = new Vector3(1.01f, tileHeight * 1.01f, 1f);

                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = tiles[spriteIdx];
                    sr.sortingOrder = grassSortingOrder;
                }
            }

            if (addSouthCliff)
            {
                for (int c = 0; c < cols; c++)
                {
                    int cliffIdx = c == 0 ? 50 : (c == cols - 1 ? 52 : 51);
                    var go = new GameObject($"Cliff_{c}");
                    go.transform.SetParent(island.transform, false);
                    go.transform.position = new Vector3(xMin + c + 0.5f, yMin - 0.36f, 0f);
                    go.transform.localScale = new Vector3(1.01f, 0.85f, 1f);

                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = tiles[cliffIdx];
                    sr.sortingOrder = cliffSortingOrder;
                }
            }
        }

        // ====================================================================
        // 5. CAMERA SHAKE & PLACEMENT INDICATOR
        // ====================================================================

        private static void WireCameraShakeAndPlacement(Sprite softCircle, ref int warnings, List<string> summary)
        {
            Camera cam = Camera.main;
            if (cam == null) cam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                if (!cam.TryGetComponent(out CameraShake _))
                {
                    cam.gameObject.AddComponent<CameraShake>();
                    EditorUtility.SetDirty(cam.gameObject);
                }
            }
            else
            {
                warnings++;
            }

            PlayerController pc = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            Arena arena = UnityEngine.Object.FindAnyObjectByType<Arena>();
            Rect bounds = GetArenaBounds(arena);

            GameObject existing = GameObject.Find("PlacementIndicator");
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            var piGo = new GameObject("PlacementIndicator");
            var pi = piGo.AddComponent<PlacementIndicator>();

            var cursorGo = new GameObject("CursorRing");
            cursorGo.transform.SetParent(piGo.transform, false);
            var cursorSr = cursorGo.AddComponent<SpriteRenderer>();
            cursorSr.sprite = softCircle;
            cursorSr.sortingOrder = 17;
            cursorSr.enabled = false;

            Sprite square = LoadSprite($"{SpritesRoot}/Sprite_Square.png", ref warnings);
            var zoneGo = new GameObject("DeployZoneOverlay");
            zoneGo.transform.SetParent(piGo.transform, false);
            // Player deploy zone: y from bounds.yMin (-8) to riverY - margin (-1)
            float deployTop = -1f;
            float deployHeight = deployTop - bounds.yMin;
            zoneGo.transform.position = new Vector3(bounds.center.x, bounds.yMin + deployHeight * 0.5f, 0f);
            zoneGo.transform.localScale = new Vector3(bounds.width, deployHeight, 1f);
            var zoneSr = zoneGo.AddComponent<SpriteRenderer>();
            zoneSr.sprite = square;
            zoneSr.color = new Color(0.28f, 0.72f, 1f, 0.13f);
            zoneSr.sortingOrder = -3;
            zoneSr.enabled = false;

            using (var so = new SerializedObject(pi))
            {
                so.FindProperty("playerController").objectReferenceValue = pc;
                so.FindProperty("worldCamera").objectReferenceValue = cam;
                so.FindProperty("cursorRing").objectReferenceValue = cursorSr;
                so.FindProperty("deployZoneOverlay").objectReferenceValue = zoneSr;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            summary.Add("- Added CameraShake on Main Camera + PlacementIndicator (AoE spell radius ring & troop deploy highlight)");
        }

        // ====================================================================
        // 6. FIX ENERGY BAR OVERHANG & CROP CRISP UNIT CARD PORTRAITS
        // ====================================================================

        private static void FixEnergyBarAndCardIcons(Sprite fixedEnergyBar, ref int warnings, List<string> summary)
        {
            UIManager ui = UnityEngine.Object.FindAnyObjectByType<UIManager>();
            if (ui != null)
            {
                Transform energyBg = ui.transform.Find("BottomHud/EnergyBarBg");
                if (energyBg != null && energyBg.TryGetComponent(out Image bgImg) && fixedEnergyBar != null)
                {
                    bgImg.sprite = fixedEnergyBar;
                    bgImg.type = Image.Type.Sliced;
                    bgImg.pixelsPerUnitMultiplier = 1.6f;
                    bgImg.color = Color.white;
                    EditorUtility.SetDirty(bgImg);
                }

                Transform energyFill = ui.transform.Find("BottomHud/EnergyBarBg/EnergyFill");
                if (energyFill is RectTransform fillRect)
                {
                    fillRect.anchorMin = Vector2.zero;
                    fillRect.anchorMax = Vector2.one;
                    fillRect.offsetMin = new Vector2(10f, 7f);
                    fillRect.offsetMax = new Vector2(-10f, -7f);
                    EditorUtility.SetDirty(fillRect);
                }
            }

            // Auto-crop tight portraits from Blue Units idle first frames so Lancer/Archer/Warrior/Monk fill their cards nicely
            var cardPortraits = new (string cardFile, string sheetPath)[]
            {
                ("Unit_Warrior.asset", $"{SpritesRoot}/Units/Blue Units/Warrior/Warrior_Idle.png"),
                ("Unit_Archer.asset",  $"{SpritesRoot}/Units/Blue Units/Archer/Archer_Idle.png"),
                ("Unit_Lancer.asset",  $"{SpritesRoot}/Units/Blue Units/Lancer/Lancer_Idle.png"),
                ("Unit_Monk.asset",    $"{SpritesRoot}/Units/Blue Units/Monk/Idle.png"),
            };

            int croppedCount = 0;
            foreach (var entry in cardPortraits)
            {
                string cardPath = $"{UnitsDataDir}/{entry.cardFile}";
                UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>(cardPath);
                if (card == null) continue;

                string iconName = $"Icon_{Path.GetFileNameWithoutExtension(entry.cardFile)}.png";
                Sprite portrait = CreateCroppedFirstFrameIcon(entry.sheetPath, $"{GeneratedUiDir}/{iconName}", ref warnings);
                if (portrait != null)
                {
                    using var so = new SerializedObject(card);
                    so.FindProperty("icon").objectReferenceValue = portrait;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(card);
                    croppedCount++;
                }
            }

            summary.Add($"- Fixed EnergyBar 9-slice padding (no left overhang) + cropped {croppedCount} crisp unit card portraits");
        }

        private static Sprite CreateCroppedFirstFrameIcon(string sheetPath, string outputPath, ref int warnings)
        {
            string fullSrc = Path.Combine(Directory.GetCurrentDirectory(), sheetPath);
            if (!File.Exists(fullSrc))
            {
                warnings++;
                return null;
            }

            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            srcTex.LoadImage(File.ReadAllBytes(fullSrc));

            int frameSize = srcTex.height;
            Color[] framePx = srcTex.GetPixels(0, 0, frameSize, frameSize);
            UnityEngine.Object.DestroyImmediate(srcTex);

            int minX = frameSize, maxX = 0, minY = frameSize, maxY = 0;
            for (int y = 0; y < frameSize; y++)
            {
                for (int x = 0; x < frameSize; x++)
                {
                    if (framePx[y * frameSize + x].a > 0.1f)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            if (maxX <= minX || maxY <= minY) return null;

            int contentW = maxX - minX + 1;
            int contentH = maxY - minY + 1;
            int side = Mathf.Max(contentW, contentH) + 10;
            var outTex = new Texture2D(side, side, TextureFormat.RGBA32, false);
            var clear = new Color[side * side];
            outTex.SetPixels(clear);

            int offsetX = (side - contentW) / 2;
            int offsetY = (side - contentH) / 2;
            for (int y = 0; y < contentH; y++)
            {
                for (int x = 0; x < contentW; x++)
                {
                    outTex.SetPixel(offsetX + x, offsetY + y, framePx[(minY + y) * frameSize + (minX + x)]);
                }
            }
            outTex.Apply();

            return SaveSpritePng(outputPath, outTex, WorldPpu, FilterMode.Point, Vector4.zero);
        }

        [MenuItem("Arcane Towers/Clean Missing Scripts")]
        public static void CleanMissingScriptsMenu()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[PolishArenaAndJuice] Exit Play Mode before cleaning missing scripts.");
                return;
            }

            int removed = RemoveMissingScriptsInSceneAndPrefabs();
            Scene scene = SceneManager.GetActiveScene();
            if (removed > 0 && scene.IsValid() && !string.IsNullOrEmpty(scene.path))
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
            }

            Debug.Log($"[PolishArenaAndJuice] Missing script cleanup complete. Removed {removed} missing component(s).");
        }

        private static int RemoveMissingScriptsInSceneAndPrefabs()
        {
            int totalRemoved = 0;

            // 1. Active scene
            Scene scene = SceneManager.GetActiveScene();
            if (scene.IsValid())
            {
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        int count = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                        if (count > 0)
                        {
                            Debug.Log($"[PolishArenaAndJuice] Removed {count} missing script(s) from scene object '{t.name}'.");
                            totalRemoved += count;
                        }
                    }
                }
            }

            // 2. Project prefabs
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    int prefabRemoved = 0;
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        prefabRemoved += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    }

                    if (prefabRemoved > 0)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        Debug.Log($"[PolishArenaAndJuice] Removed {prefabRemoved} missing script(s) from prefab '{path}'.");
                        totalRemoved += prefabRemoved;
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            return totalRemoved;
        }

        // ====================================================================
        // HELPERS
        // ====================================================================

        private static AnimatorController BuildSheetLoopController(string name, string sheetPath, float fps, ref int warnings)
        {
            Sprite[] frames = LoadOrderedSprites(sheetPath, ref warnings);
            if (frames.Length == 0) return null;
            return BuildSpriteAnimController($"{EnvAnimDir}/{name}", frames, fps, loop: true);
        }

        private static AnimatorController BuildSpriteAnimController(string basePathNoExt, Sprite[] frames, float fps, bool loop)
        {
            string clipPath = $"{basePathNoExt}.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool created = clip == null;
            if (created) clip = new AnimationClip();

            clip.frameRate = fps;
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };

            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (created) AssetDatabase.CreateAsset(clip, clipPath);
            else EditorUtility.SetDirty(clip);

            string ctrlPath = $"{basePathNoExt}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);

            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            AnimatorState state = ctrl.layers[0].stateMachine.AddState("Play");
            state.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = state;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static GameObject SpawnAnimatedProp(Transform parent, string name, Sprite firstFrame, AnimatorController ctrl, Vector2 pos, float scale, Color color, int sortingOrder)
        {
            if (firstFrame == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = firstFrame;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (ctrl != null)
            {
                var anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                go.AddComponent<RandomAnimOffset>();
            }
            return go;
        }

        private static void PlaceDecorProp(Transform parent, string name, Sprite sprite, Sprite shadowSprite, Vector2 pos, float scale, Color color, int sortingOrder)
        {
            if (sprite == null) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            EnsureGroundShadow(go.transform, shadowSprite, new Vector2(0f, -0.75f), new Vector2(1.0f, 0.38f), sortingOrder - 1);
        }

        private static Transform CreateTiled(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go.transform;
        }

        private static void CreateSimple(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 targetSize, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;

            if (sprite != null)
            {
                Vector2 native = sprite.bounds.size;
                go.transform.localScale = new Vector3(
                    native.x > 0.001f ? targetSize.x / native.x : targetSize.x,
                    native.y > 0.001f ? targetSize.y / native.y : targetSize.y,
                    1f);
            }
            else
            {
                go.transform.localScale = new Vector3(targetSize.x, targetSize.y, 1f);
            }
        }

        private static void EnsureGroundShadow(Transform parent, Sprite shadowSprite, Vector2 offset, Vector2 scale, int sortingOrder)
        {
            if (shadowSprite == null) return;
            var go = new GameObject("GroundShadow");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            go.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = shadowSprite;
            sr.color = new Color(0f, 0f, 0f, 0.38f);
            sr.sortingOrder = sortingOrder;
        }

        private static Sprite LoadSprite(string path, ref int warnings)
        {
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
            {
                Debug.LogWarning($"[PolishArenaAndJuice] Missing sprite: '{path}'.");
                warnings++;
            }
            return s;
        }

        private static Sprite LoadSubSprite(string sheetPath, int index, ref int warnings)
        {
            Sprite[] list = LoadOrderedSprites(sheetPath, ref warnings);
            if (index >= 0 && index < list.Length) return list[index];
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
                Debug.LogWarning($"[PolishArenaAndJuice] No sprites found at '{sheetPath}'.");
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
