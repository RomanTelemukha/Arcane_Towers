using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Builds placeholder sprites, 6 card assets, prefabs, and the playable Battle scene
    /// matching ARCHITECTURE.md. Safe to re-run without creating duplicates.
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        private const string SpritesDir = "Assets/_Project/Art/Sprites";
        private const string AnimationsDir = "Assets/_Project/Art/Animations";
        private const string UnitsDataDir = "Assets/_Project/Data/Units";
        private const string SpellsDataDir = "Assets/_Project/Data/Spells";
        private const string UnitsPrefabsDir = "Assets/_Project/Prefabs/Units";
        private const string BuildingsPrefabsDir = "Assets/_Project/Prefabs/Buildings";
        private const string ProjectilesPrefabsDir = "Assets/_Project/Prefabs/Projectiles";
        private const string VfxPrefabsDir = "Assets/_Project/Prefabs/VFX";
        private const string UiPrefabsDir = "Assets/_Project/Prefabs/UI";
        private const string ScenesDir = "Assets/_Project/Scenes";
        private const string BattleScenePath = ScenesDir + "/Battle.unity";

        private struct SpriteSet
        {
            public Sprite Square;
            public Sprite BarFill;
            public Sprite Ring;
            public Sprite Warrior;
            public Sprite Archer;
            public Sprite Golem;
            public Sprite Drone;
            public Sprite Fireball;
            public Sprite Heal;
            public Sprite SideTower;
            public Sprite Fortress;
            public Sprite Ruins;
            public Sprite Projectile;
        }

        private struct PrefabSet
        {
            public GameObject HealthBar;
            public GameObject CardView;
            public Projectile Projectile;
            public GameObject FireballVfx;
            public GameObject HealVfx;
            public Unit Warrior;
            public Unit Archer;
            public Unit Golem;
            public Unit Drone;
            public GameObject SideTower;
            public GameObject Fortress;
        }

        [MenuItem("Arcane Towers/Build Prototype Scene")]
        public static void BuildPrototypeScene()
        {
            TMP_FontAsset font = FindDefaultFont();

            SpriteSet sprites = BuildSprites();
            AnimatorController unitAnimator = BuildUnitAnimatorController();
            PrefabSet prefabs = BuildPrefabs(sprites, unitAnimator, font);
            BuildCardAssets(sprites, prefabs);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Create the new scene first (NewScene can unload unreferenced in-memory assets),
            // then load fresh asset references from AssetDatabase so none are stale/destroyed.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            sprites = LoadSprites();
            prefabs = LoadPrefabs();
            List<CardData> deck = LoadDeck();

            PopulateBattleScene(sprites, prefabs, deck, font);
            EditorSceneManager.SaveScene(scene, BattleScenePath);
            EnsureSceneInBuildSettings(BattleScenePath);
            AssetDatabase.SaveAssets();

            int warnings = ValidateAndLogSummary(deck, prefabs, scene);
            if (warnings == 0)
            {
                Debug.Log("[PrototypeSceneBuilder] Prototype build complete with 0 missing required references. Open Play Mode to test Battle.unity.");
            }
            else
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] Prototype build complete with {warnings} warning(s). Check console for details.");
            }
        }

        // ====================================================================
        // 1. PLACEHOLDER SPRITES
        // ====================================================================

        private static SpriteSet BuildSprites()
        {
            var paths = new List<(string path, float ppu, Vector2 pivot, SpriteAlignment alignment)>();

            string squarePath = WritePng("Sprite_Square.png", CreateSolidTexture(32, 32, Color.white));
            paths.Add((squarePath, 32f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string barFillPath = WritePng("Sprite_BarFill.png", CreateSolidTexture(32, 32, Color.white));
            paths.Add((barFillPath, 32f, new Vector2(0f, 0.5f), SpriteAlignment.LeftCenter));

            string ringPath = WritePng("Sprite_Ring.png", CreateRingTexture(64, Color.white, 0.36f, 0.48f));
            paths.Add((ringPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string warriorPath = WritePng("Sprite_Warrior.png", CreateWarriorTexture(64));
            paths.Add((warriorPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string archerPath = WritePng("Sprite_Archer.png", CreateArcherTexture(64));
            paths.Add((archerPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string golemPath = WritePng("Sprite_Golem.png", CreateGolemTexture(64));
            paths.Add((golemPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string dronePath = WritePng("Sprite_Drone.png", CreateDroneTexture(64));
            paths.Add((dronePath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string fireballPath = WritePng("Sprite_Fireball.png", CreateFireballTexture(64));
            paths.Add((fireballPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string healPath = WritePng("Sprite_Heal.png", CreateHealTexture(64));
            paths.Add((healPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string sideTowerPath = WritePng("Sprite_SideTower.png", CreateTowerTexture(64, false));
            paths.Add((sideTowerPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string fortressPath = WritePng("Sprite_Fortress.png", CreateTowerTexture(64, true));
            paths.Add((fortressPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string ruinsPath = WritePng("Sprite_Ruins.png", CreateRuinsTexture(64));
            paths.Add((ruinsPath, 64f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            string projectilePath = WritePng("Sprite_Projectile.png", CreateProjectileTexture(32, 16));
            paths.Add((projectilePath, 32f, new Vector2(0.5f, 0.5f), SpriteAlignment.Center));

            AssetDatabase.Refresh();

            foreach (var entry in paths)
            {
                ConfigureSpriteImporter(entry.path, entry.ppu, entry.pivot, entry.alignment);
            }

            return new SpriteSet
            {
                Square = AssetDatabase.LoadAssetAtPath<Sprite>(squarePath),
                BarFill = AssetDatabase.LoadAssetAtPath<Sprite>(barFillPath),
                Ring = AssetDatabase.LoadAssetAtPath<Sprite>(ringPath),
                Warrior = AssetDatabase.LoadAssetAtPath<Sprite>(warriorPath),
                Archer = AssetDatabase.LoadAssetAtPath<Sprite>(archerPath),
                Golem = AssetDatabase.LoadAssetAtPath<Sprite>(golemPath),
                Drone = AssetDatabase.LoadAssetAtPath<Sprite>(dronePath),
                Fireball = AssetDatabase.LoadAssetAtPath<Sprite>(fireballPath),
                Heal = AssetDatabase.LoadAssetAtPath<Sprite>(healPath),
                SideTower = AssetDatabase.LoadAssetAtPath<Sprite>(sideTowerPath),
                Fortress = AssetDatabase.LoadAssetAtPath<Sprite>(fortressPath),
                Ruins = AssetDatabase.LoadAssetAtPath<Sprite>(ruinsPath),
                Projectile = AssetDatabase.LoadAssetAtPath<Sprite>(projectilePath),
            };
        }

        private static string WritePng(string fileName, Texture2D tex)
        {
            string assetPath = $"{SpritesDir}/{fileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(fullPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return assetPath;
        }

        private static void ConfigureSpriteImporter(string assetPath, float ppu, Vector2 pivot, SpriteAlignment alignment)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, ppu))
            {
                importer.spritePixelsPerUnit = ppu;
                dirty = true;
            }
            if (importer.mipmapEnabled)
            {
                importer.mipmapEnabled = false;
                dirty = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                dirty = true;
            }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)alignment || settings.spritePivot != pivot)
            {
                settings.spriteAlignment = (int)alignment;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
        }

        private static Texture2D CreateSolidTexture(int w, int h, Color color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRingTexture(int size, Color color, float innerRadius, float outerRadius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size - 0.5f;
                    float ny = (y + 0.5f) / size - 0.5f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    bool inside = d >= innerRadius && d <= outerRadius;
                    tex.SetPixel(x, y, inside ? color : Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateWarriorTexture(int size)
        {
            // Shield + visor silhouette in steel blue & silver
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color body = new(0.28f, 0.52f, 0.85f, 1f);
            Color border = new(0.12f, 0.22f, 0.40f, 1f);
            Color crest = new(0.88f, 0.92f, 0.98f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float shieldWidth = ny > -0.1f ? 0.65f : Mathf.Lerp(0.65f, 0.05f, (-0.1f - ny) / 0.75f);
                    bool inShield = ny <= 0.75f && ny >= -0.82f && Mathf.Abs(nx) <= shieldWidth;

                    if (!inShield)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (Mathf.Abs(nx) > shieldWidth - 0.1f || ny > 0.65f || ny < -0.72f)
                    {
                        tex.SetPixel(x, y, border);
                    }
                    else if (Mathf.Abs(nx) < 0.12f || (ny > 0.1f && ny < 0.32f && Mathf.Abs(nx) < 0.42f))
                    {
                        tex.SetPixel(x, y, crest);
                    }
                    else
                    {
                        tex.SetPixel(x, y, body);
                    }
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateArcherTexture(int size)
        {
            // Green hooded triangle + bow arc
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color cloak = new(0.22f, 0.68f, 0.34f, 1f);
            Color dark = new(0.10f, 0.34f, 0.16f, 1f);
            Color bow = new(0.82f, 0.62f, 0.28f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float halfW = Mathf.Lerp(0.70f, 0.0f, (ny + 0.75f) / 1.55f);
                    bool inTri = ny >= -0.75f && ny <= 0.80f && Mathf.Abs(nx) <= halfW;

                    float distBow = Mathf.Sqrt((nx - 0.15f) * (nx - 0.15f) + ny * ny);
                    bool inBow = nx > 0.30f && distBow >= 0.45f && distBow <= 0.58f;

                    if (inBow) tex.SetPixel(x, y, bow);
                    else if (!inTri) tex.SetPixel(x, y, Color.clear);
                    else if (Mathf.Abs(nx) > halfW - 0.1f || ny < -0.64f) tex.SetPixel(x, y, dark);
                    else tex.SetPixel(x, y, cloak);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateGolemTexture(int size)
        {
            // Heavy octagonal stone body with glowing amber core
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color stone = new(0.54f, 0.46f, 0.40f, 1f);
            Color darkStone = new(0.30f, 0.25f, 0.22f, 1f);
            Color core = new(0.95f, 0.65f, 0.18f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float ny = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    bool inOct = nx <= 0.82f && ny <= 0.82f && (nx + ny) <= 1.28f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);

                    if (!inOct) tex.SetPixel(x, y, Color.clear);
                    else if (d < 0.24f) tex.SetPixel(x, y, core);
                    else if (nx > 0.70f || ny > 0.70f || (nx + ny) > 1.15f) tex.SetPixel(x, y, darkStone);
                    else tex.SetPixel(x, y, stone);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateDroneTexture(int size)
        {
            // Sleek cyan/violet winged diamond
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color wing = new(0.55f, 0.35f, 0.88f, 1f);
            Color hull = new(0.25f, 0.85f, 0.95f, 1f);
            Color eye = new(1f, 0.95f, 0.4f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    bool inWing = Mathf.Abs(nx) <= 0.92f && Mathf.Abs(ny) <= 0.28f * (1f - Mathf.Abs(nx) * 0.4f);
                    bool inHull = Mathf.Abs(nx) + Mathf.Abs(ny) <= 0.58f;
                    bool inEye = nx * nx + ny * ny <= 0.04f;

                    if (inEye) tex.SetPixel(x, y, eye);
                    else if (inHull) tex.SetPixel(x, y, hull);
                    else if (inWing) tex.SetPixel(x, y, wing);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateFireballTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color outer = new(0.92f, 0.22f, 0.08f, 1f);
            Color mid = new(1f, 0.58f, 0.10f, 1f);
            Color core = new(1f, 0.96f, 0.55f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    if (d > 0.85f) tex.SetPixel(x, y, Color.clear);
                    else if (d < 0.35f) tex.SetPixel(x, y, core);
                    else if (d < 0.62f) tex.SetPixel(x, y, mid);
                    else tex.SetPixel(x, y, outer);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateHealTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color bg = new(0.18f, 0.82f, 0.44f, 1f);
            Color rim = new(0.08f, 0.48f, 0.24f, 1f);
            Color cross = Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    bool inCross = (Mathf.Abs(nx) < 0.18f && Mathf.Abs(ny) < 0.52f)
                                   || (Mathf.Abs(ny) < 0.18f && Mathf.Abs(nx) < 0.52f);

                    if (d > 0.85f) tex.SetPixel(x, y, Color.clear);
                    else if (inCross) tex.SetPixel(x, y, cross);
                    else if (d > 0.72f) tex.SetPixel(x, y, rim);
                    else tex.SetPixel(x, y, bg);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateTowerTexture(int size, bool isFortress)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color wall = isFortress ? new(0.84f, 0.84f, 0.88f, 1f) : new(0.76f, 0.78f, 0.82f, 1f);
            Color trim = new(0.32f, 0.34f, 0.40f, 1f);
            Color accent = isFortress ? new(0.95f, 0.78f, 0.22f, 1f) : new(0.45f, 0.48f, 0.56f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float halfW = isFortress ? 0.82f : 0.65f;
                    bool inBase = Mathf.Abs(nx) <= halfW && ny >= -0.82f && ny <= 0.48f;
                    bool inBattlement = Mathf.Abs(nx) <= halfW && ny > 0.48f && ny <= 0.80f
                                        && (Mathf.FloorToInt((nx + 1f) * 3.5f) % 2 == 0);
                    bool inGate = Mathf.Abs(nx) <= 0.22f && ny >= -0.82f && ny <= -0.25f;
                    bool inBanner = Mathf.Abs(nx) <= 0.18f && ny >= 0.0f && ny <= 0.35f;

                    if (!inBase && !inBattlement) tex.SetPixel(x, y, Color.clear);
                    else if (inGate) tex.SetPixel(x, y, trim);
                    else if (inBanner) tex.SetPixel(x, y, accent);
                    else if (Mathf.Abs(nx) > halfW - 0.1f || ny < -0.72f) tex.SetPixel(x, y, trim);
                    else tex.SetPixel(x, y, wall);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRuinsTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color rubble = new(0.36f, 0.35f, 0.34f, 1f);
            Color dark = new(0.20f, 0.19f, 0.19f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float mound = -0.05f - 0.45f * nx * nx + 0.12f * Mathf.Sin(nx * 10f);
                    bool inRubble = Mathf.Abs(nx) <= 0.78f && ny >= -0.75f && ny <= mound;

                    if (!inRubble) tex.SetPixel(x, y, Color.clear);
                    else tex.SetPixel(x, y, ny > mound - 0.12f ? dark : rubble);
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateProjectileTexture(int w, int h)
        {
            // Horizontal arrow facing +X
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            Color shaft = new(1f, 0.90f, 0.35f, 1f);
            Color tip = new(1f, 0.45f, 0.15f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x + 0.5f) / w;
                    float ny = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                    bool inShaft = nx >= 0.1f && nx <= 0.70f && ny <= 0.22f;
                    bool inTip = nx > 0.62f && nx <= 0.96f && ny <= (1f - (nx - 0.62f) / 0.34f) * 0.85f;

                    if (inTip) tex.SetPixel(x, y, tip);
                    else if (inShaft) tex.SetPixel(x, y, shaft);
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            return tex;
        }

        // ====================================================================
        // 2. ANIMATOR CONTROLLER
        // ====================================================================

        private static AnimatorController BuildUnitAnimatorController()
        {
            string controllerPath = $"{AnimationsDir}/UnitPlaceholder.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idle = sm.AddState("Idle");
            AnimatorState move = sm.AddState("Move");
            AnimatorState attack = sm.AddState("Attack");
            sm.defaultState = idle;

            AnimatorStateTransition idleToMove = idle.AddTransition(move);
            idleToMove.hasExitTime = false;
            idleToMove.duration = 0.05f;
            idleToMove.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            AnimatorStateTransition moveToIdle = move.AddTransition(idle);
            moveToIdle.hasExitTime = false;
            moveToIdle.duration = 0.05f;
            moveToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attack);
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0.05f;
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            AnimatorStateTransition attackToIdle = attack.AddTransition(idle);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 0.9f;
            attackToIdle.duration = 0.05f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        // ====================================================================
        // 3. PREFABS
        // ====================================================================

        private static PrefabSet BuildPrefabs(SpriteSet sprites, AnimatorController unitAnimator, TMP_FontAsset font)
        {
            GameObject healthBarPrefab = BuildHealthBarPrefab(sprites, font);
            GameObject cardViewPrefab = BuildCardViewPrefab(sprites, font);
            Projectile projectilePrefab = BuildProjectilePrefab(sprites);
            GameObject fireballVfx = BuildVfxPrefab("VFX_Fireball.prefab", sprites.Fireball, 4f, new Color(1f, 0.6f, 0.2f, 0.7f), 0.5f);
            GameObject healVfx = BuildVfxPrefab("VFX_Heal.prefab", sprites.Heal, 5f, new Color(0.4f, 1f, 0.5f, 0.6f), 0.6f);

            Unit warrior = BuildUnitPrefab("Unit_Warrior.prefab", sprites.Warrior, sprites.Ring, unitAnimator, healthBarPrefab,
                scale: 0.85f, bodyRadius: 0.35f, bodySortingOrder: 5, healthBarY: 0.68f);
            Unit archer = BuildUnitPrefab("Unit_Archer.prefab", sprites.Archer, sprites.Ring, unitAnimator, healthBarPrefab,
                scale: 0.78f, bodyRadius: 0.30f, bodySortingOrder: 5, healthBarY: 0.65f);
            Unit golem = BuildUnitPrefab("Unit_Golem.prefab", sprites.Golem, sprites.Ring, unitAnimator, healthBarPrefab,
                scale: 1.15f, bodyRadius: 0.50f, bodySortingOrder: 6, healthBarY: 0.85f);
            Unit drone = BuildUnitPrefab("Unit_Drone.prefab", sprites.Drone, sprites.Ring, unitAnimator, healthBarPrefab,
                scale: 0.82f, bodyRadius: 0.30f, bodySortingOrder: 12, healthBarY: 0.68f);

            GameObject sideTower = BuildTowerPrefab("Tower_Side.prefab", sprites.SideTower, sprites.Ruins, projectilePrefab, healthBarPrefab,
                TowerType.SideTower, maxHp: 1500, bodyRadius: 0.75f, attackRange: 6f, damage: 50, attackCooldown: 0.8f,
                visualScale: 1.5f, healthBarY: 1.15f, healthBarScale: 1.35f);

            GameObject fortress = BuildTowerPrefab("Tower_Fortress.prefab", sprites.Fortress, sprites.Ruins, projectilePrefab, healthBarPrefab,
                TowerType.Fortress, maxHp: 3000, bodyRadius: 1.0f, attackRange: 7f, damage: 70, attackCooldown: 1.0f,
                visualScale: 2.0f, healthBarY: 1.45f, healthBarScale: 1.65f);

            return new PrefabSet
            {
                HealthBar = healthBarPrefab,
                CardView = cardViewPrefab,
                Projectile = projectilePrefab,
                FireballVfx = fireballVfx,
                HealVfx = healVfx,
                Warrior = warrior,
                Archer = archer,
                Golem = golem,
                Drone = drone,
                SideTower = sideTower,
                Fortress = fortress,
            };
        }

        private static GameObject BuildHealthBarPrefab(SpriteSet sprites, TMP_FontAsset font)
        {
            var root = new GameObject("HealthBar");
            var healthBar = root.AddComponent<HealthBar>();

            var barRoot = new GameObject("BarRoot");
            barRoot.transform.SetParent(root.transform, false);

            var bg = new GameObject("Background");
            bg.transform.SetParent(barRoot.transform, false);
            bg.transform.localScale = new Vector3(1.0f, 0.14f, 1f);
            var bgRenderer = bg.AddComponent<SpriteRenderer>();
            bgRenderer.sprite = sprites.Square;
            bgRenderer.color = new Color(0.1f, 0.1f, 0.12f, 0.85f);
            bgRenderer.sortingOrder = 20;

            var fillHolder = new GameObject("FillHolder");
            fillHolder.transform.SetParent(barRoot.transform, false);
            fillHolder.transform.localPosition = new Vector3(-0.48f, 0f, 0f);
            fillHolder.transform.localScale = new Vector3(0.96f, 0.10f, 1f);

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillHolder.transform, false);
            var fillRenderer = fill.AddComponent<SpriteRenderer>();
            fillRenderer.sprite = sprites.BarFill;
            fillRenderer.color = new Color(0.22f, 0.86f, 0.32f, 1f);
            fillRenderer.sortingOrder = 21;

            var textGo = new GameObject("HpText");
            textGo.transform.SetParent(barRoot.transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            var tmp = textGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = "100";
            tmp.fontSize = 2.4f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.sortingOrder = 22;
            tmp.rectTransform.sizeDelta = new Vector2(2f, 0.5f);

            using (var so = new SerializedObject(healthBar))
            {
                so.FindProperty("barRoot").objectReferenceValue = barRoot;
                so.FindProperty("fill").objectReferenceValue = fill.transform;
                so.FindProperty("hpText").objectReferenceValue = tmp;
                so.FindProperty("hideWhenFull").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{UiPrefabsDir}/HealthBar.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCardViewPrefab(SpriteSet sprites, TMP_FontAsset font)
        {
            var root = new GameObject("CardView", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(CardView));
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(145f, 185f);

            var bgImage = root.GetComponent<Image>();
            bgImage.sprite = sprites.Square;
            bgImage.color = new Color(0.16f, 0.18f, 0.24f, 0.96f);

            var button = root.GetComponent<Button>();
            button.targetGraphic = bgImage;

            var canvasGroup = root.GetComponent<CanvasGroup>();
            var cardView = root.GetComponent<CardView>();

            // Selection highlight frame
            var highlightGo = new GameObject("SelectedHighlight", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            highlightGo.transform.SetParent(root.transform, false);
            var highlightRect = highlightGo.GetComponent<RectTransform>();
            highlightRect.anchorMin = Vector2.zero;
            highlightRect.anchorMax = Vector2.one;
            highlightRect.offsetMin = new Vector2(-6f, -6f);
            highlightRect.offsetMax = new Vector2(6f, 6f);
            var highlightImg = highlightGo.GetComponent<Image>();
            highlightImg.sprite = sprites.Square;
            highlightImg.color = new Color(1f, 0.85f, 0.2f, 0.55f);
            highlightImg.raycastTarget = false;
            highlightGo.transform.SetAsFirstSibling();
            highlightGo.SetActive(false);

            // Icon
            var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(root.transform, false);
            var iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.12f, 0.30f);
            iconRect.anchorMax = new Vector2(0.88f, 0.88f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Name label
            var nameGo = new GameObject("NameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            nameGo.transform.SetParent(root.transform, false);
            var nameRect = nameGo.GetComponent<RectTransform>();
            nameRect.anchorMin = new Vector2(0.05f, 0.04f);
            nameRect.anchorMax = new Vector2(0.95f, 0.28f);
            nameRect.offsetMin = Vector2.zero;
            nameRect.offsetMax = Vector2.zero;
            var nameTmp = nameGo.GetComponent<TextMeshProUGUI>();
            ConfigureUiText(nameTmp, "Card", 20f, Color.white, font);

            // Cost badge
            var badgeGo = new GameObject("CostBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgeGo.transform.SetParent(root.transform, false);
            var badgeRect = badgeGo.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0f, 1f);
            badgeRect.anchorMax = new Vector2(0f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(22f, -22f);
            badgeRect.sizeDelta = new Vector2(40f, 40f);
            var badgeImg = badgeGo.GetComponent<Image>();
            badgeImg.sprite = sprites.Square;
            badgeImg.color = new Color(0.52f, 0.22f, 0.82f, 1f);
            badgeImg.raycastTarget = false;

            var costGo = new GameObject("CostText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            costGo.transform.SetParent(badgeGo.transform, false);
            var costRect = costGo.GetComponent<RectTransform>();
            costRect.anchorMin = Vector2.zero;
            costRect.anchorMax = Vector2.one;
            costRect.offsetMin = Vector2.zero;
            costRect.offsetMax = Vector2.zero;
            var costTmp = costGo.GetComponent<TextMeshProUGUI>();
            ConfigureUiText(costTmp, "3", 24f, Color.white, font, FontStyles.Bold);

            using (var so = new SerializedObject(cardView))
            {
                so.FindProperty("button").objectReferenceValue = button;
                so.FindProperty("icon").objectReferenceValue = iconImg;
                so.FindProperty("nameText").objectReferenceValue = nameTmp;
                so.FindProperty("costText").objectReferenceValue = costTmp;
                so.FindProperty("selectedHighlight").objectReferenceValue = highlightGo;
                so.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{UiPrefabsDir}/CardView.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Projectile BuildProjectilePrefab(SpriteSet sprites)
        {
            var root = new GameObject("Projectile");
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprites.Projectile;
            sr.sortingOrder = 15;
            root.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

            var proj = root.AddComponent<Projectile>();
            using (var so = new SerializedObject(proj))
            {
                so.FindProperty("speed").floatValue = 10f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{ProjectilesPrefabsDir}/Projectile.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Projectile>();
        }

        private static GameObject BuildVfxPrefab(string fileName, Sprite sprite, float scale, Color color, float lifetime)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(fileName));
            var sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 18;
            root.transform.localScale = new Vector3(scale, scale, 1f);

            var autoDestroy = root.AddComponent<AutoDestroy>();
            using (var so = new SerializedObject(autoDestroy))
            {
                so.FindProperty("lifetime").floatValue = lifetime;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{VfxPrefabsDir}/{fileName}";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static Unit BuildUnitPrefab(
            string fileName,
            Sprite bodySprite,
            Sprite ringSprite,
            AnimatorController animatorController,
            GameObject healthBarPrefab,
            float scale,
            float bodyRadius,
            int bodySortingOrder,
            float healthBarY)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(fileName));
            var health = root.AddComponent<Health>();
            root.AddComponent<UnitMovement>();
            var combat = root.AddComponent<UnitCombat>();
            var unit = root.AddComponent<Unit>();
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = animatorController;

            using (var healthSo = new SerializedObject(health))
            {
                healthSo.FindProperty("bodyRadius").floatValue = bodyRadius;
                healthSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var markerGo = new GameObject("TeamMarker");
            markerGo.transform.SetParent(root.transform, false);
            markerGo.transform.localPosition = new Vector3(0f, -0.22f * scale, 0f);
            markerGo.transform.localScale = new Vector3(0.95f * scale, 0.55f * scale, 1f);
            var markerSr = markerGo.AddComponent<SpriteRenderer>();
            markerSr.sprite = ringSprite;
            markerSr.sortingOrder = bodySortingOrder - 1;

            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(root.transform, false);
            bodyGo.transform.localScale = new Vector3(scale, scale, 1f);
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = bodySprite;
            bodySr.sortingOrder = bodySortingOrder;

            var firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(root.transform, false);
            firePoint.transform.localPosition = new Vector3(0f, 0.1f * scale, 0f);

            var hbInstance = (GameObject)PrefabUtility.InstantiatePrefab(healthBarPrefab, root.transform);
            hbInstance.name = "HealthBar";
            hbInstance.transform.localPosition = new Vector3(0f, healthBarY, 0f);
            hbInstance.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            using (var hbSo = new SerializedObject(hbInstance.GetComponent<HealthBar>()))
            {
                hbSo.FindProperty("health").objectReferenceValue = health;
                hbSo.FindProperty("hideWhenFull").boolValue = true;
                hbSo.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var combatSo = new SerializedObject(combat))
            {
                combatSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
                combatSo.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var unitSo = new SerializedObject(unit))
            {
                unitSo.FindProperty("animator").objectReferenceValue = animator;
                unitSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
                unitSo.FindProperty("teamMarker").objectReferenceValue = markerSr;
                unitSo.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{UnitsPrefabsDir}/{fileName}";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Unit>();
        }

        private static GameObject BuildTowerPrefab(
            string fileName,
            Sprite intactSprite,
            Sprite ruinsSprite,
            Projectile projectilePrefab,
            GameObject healthBarPrefab,
            TowerType type,
            int maxHp,
            float bodyRadius,
            float attackRange,
            int damage,
            float attackCooldown,
            float visualScale,
            float healthBarY,
            float healthBarScale)
        {
            var root = new GameObject(Path.GetFileNameWithoutExtension(fileName));
            var health = root.AddComponent<Health>();
            var tower = root.AddComponent<Tower>();

            using (var healthSo = new SerializedObject(health))
            {
                healthSo.FindProperty("bodyRadius").floatValue = bodyRadius;
                healthSo.ApplyModifiedPropertiesWithoutUndo();
            }

            var intactGo = new GameObject("IntactVisual");
            intactGo.transform.SetParent(root.transform, false);
            intactGo.transform.localScale = new Vector3(visualScale, visualScale, 1f);
            var intactSr = intactGo.AddComponent<SpriteRenderer>();
            intactSr.sprite = intactSprite;
            intactSr.sortingOrder = 3;

            var ruinsGo = new GameObject("RuinsVisual");
            ruinsGo.transform.SetParent(root.transform, false);
            ruinsGo.transform.localScale = new Vector3(visualScale, visualScale, 1f);
            var ruinsSr = ruinsGo.AddComponent<SpriteRenderer>();
            ruinsSr.sprite = ruinsSprite;
            ruinsSr.sortingOrder = 2;
            ruinsGo.SetActive(false);

            var firePoint = new GameObject("FirePoint");
            firePoint.transform.SetParent(root.transform, false);
            firePoint.transform.localPosition = new Vector3(0f, 0.35f * visualScale, 0f);

            var hbInstance = (GameObject)PrefabUtility.InstantiatePrefab(healthBarPrefab, root.transform);
            hbInstance.name = "HealthBar";
            hbInstance.transform.localPosition = new Vector3(0f, healthBarY, 0f);
            hbInstance.transform.localScale = new Vector3(healthBarScale, healthBarScale, 1f);

            using (var hbSo = new SerializedObject(hbInstance.GetComponent<HealthBar>()))
            {
                hbSo.FindProperty("health").objectReferenceValue = health;
                hbSo.FindProperty("hideWhenFull").boolValue = false;
                hbSo.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var towerSo = new SerializedObject(tower))
            {
                towerSo.FindProperty("type").enumValueIndex = (int)type;
                towerSo.FindProperty("maxHp").intValue = maxHp;
                towerSo.FindProperty("attackRange").floatValue = attackRange;
                towerSo.FindProperty("damage").intValue = damage;
                towerSo.FindProperty("attackCooldown").floatValue = attackCooldown;
                towerSo.FindProperty("canTarget").intValue = (int)(TargetFlags.Ground | TargetFlags.Air);
                towerSo.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
                towerSo.FindProperty("firePoint").objectReferenceValue = firePoint.transform;
                towerSo.FindProperty("intactVisual").objectReferenceValue = intactGo;
                towerSo.FindProperty("ruinsVisual").objectReferenceValue = ruinsGo;
                towerSo.ApplyModifiedPropertiesWithoutUndo();
            }

            string path = $"{BuildingsPrefabsDir}/{fileName}";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ====================================================================
        // 4. CARD SCRIPTABLEOBJECTS (ARCHITECTURE.md starting values)
        // ====================================================================

        private static List<CardData> BuildCardAssets(SpriteSet sprites, PrefabSet prefabs)
        {
            var warrior = CreateOrUpdateUnitCard(
                $"{UnitsDataDir}/Unit_Warrior.asset",
                displayName: "Warrior",
                icon: sprites.Warrior,
                cost: 3,
                description: "Melee ground unit with balanced HP and damage.",
                prefab: prefabs.Warrior,
                maxHp: 700,
                damage: 90,
                attackCooldown: 1.1f,
                attackRange: 0.4f,
                detectionRange: 4f,
                moveSpeed: 1.2f,
                isFlying: false,
                canTarget: TargetFlags.Ground | TargetFlags.Buildings,
                projectilePrefab: null);

            var archer = CreateOrUpdateUnitCard(
                $"{UnitsDataDir}/Unit_Archer.asset",
                displayName: "Archer",
                icon: sprites.Archer,
                cost: 3,
                description: "Ranged unit that attacks both ground and air targets.",
                prefab: prefabs.Archer,
                maxHp: 300,
                damage: 60,
                attackCooldown: 1.0f,
                attackRange: 4.5f,
                detectionRange: 5.5f,
                moveSpeed: 1.2f,
                isFlying: false,
                canTarget: TargetFlags.Ground | TargetFlags.Air | TargetFlags.Buildings,
                projectilePrefab: prefabs.Projectile);

            var golem = CreateOrUpdateUnitCard(
                $"{UnitsDataDir}/Unit_Golem.asset",
                displayName: "Golem",
                icon: sprites.Golem,
                cost: 5,
                description: "High HP tank that targets only buildings.",
                prefab: prefabs.Golem,
                maxHp: 2500,
                damage: 150,
                attackCooldown: 1.5f,
                attackRange: 0.5f,
                detectionRange: 6f,
                moveSpeed: 0.8f,
                isFlying: false,
                canTarget: TargetFlags.Buildings,
                projectilePrefab: null);

            var drone = CreateOrUpdateUnitCard(
                $"{UnitsDataDir}/Unit_Drone.asset",
                displayName: "Drone",
                icon: sprites.Drone,
                cost: 4,
                description: "Fast flying unit ignored by ground-only troops.",
                prefab: prefabs.Drone,
                maxHp: 250,
                damage: 70,
                attackCooldown: 1.0f,
                attackRange: 1.5f,
                detectionRange: 4f,
                moveSpeed: 1.8f,
                isFlying: true,
                canTarget: TargetFlags.Ground | TargetFlags.Buildings,
                projectilePrefab: prefabs.Projectile);

            var fireball = CreateOrUpdateSpellCard(
                $"{SpellsDataDir}/Spell_Fireball.asset",
                displayName: "Fireball",
                icon: sprites.Fireball,
                cost: 4,
                description: "Deals area damage to all enemy units and buildings.",
                effect: SpellEffect.Damage,
                radius: 2f,
                amount: 350,
                vfxPrefab: prefabs.FireballVfx);

            var heal = CreateOrUpdateSpellCard(
                $"{SpellsDataDir}/Spell_Heal.asset",
                displayName: "Heal",
                icon: sprites.Heal,
                cost: 3,
                description: "Restores HP to allied troops in the target area.",
                effect: SpellEffect.Heal,
                radius: 2.5f,
                amount: 400,
                vfxPrefab: prefabs.HealVfx);

            return new List<CardData> { warrior, archer, golem, drone, fireball, heal };
        }

        private static UnitData CreateOrUpdateUnitCard(
            string assetPath,
            string displayName,
            Sprite icon,
            int cost,
            string description,
            Unit prefab,
            int maxHp,
            int damage,
            float attackCooldown,
            float attackRange,
            float detectionRange,
            float moveSpeed,
            bool isFlying,
            TargetFlags canTarget,
            Projectile projectilePrefab)
        {
            UnitData asset = AssetDatabase.LoadAssetAtPath<UnitData>(assetPath);
            bool created = false;
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<UnitData>();
                AssetDatabase.CreateAsset(asset, assetPath);
                created = true;
            }

            using (var so = new SerializedObject(asset))
            {
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("icon").objectReferenceValue = icon;
                so.FindProperty("cost").intValue = cost;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("prefab").objectReferenceValue = prefab;
                so.FindProperty("count").intValue = 1;
                so.FindProperty("maxHp").intValue = maxHp;
                so.FindProperty("damage").intValue = damage;
                so.FindProperty("attackCooldown").floatValue = attackCooldown;
                so.FindProperty("attackRange").floatValue = attackRange;
                so.FindProperty("detectionRange").floatValue = detectionRange;
                so.FindProperty("moveSpeed").floatValue = moveSpeed;
                so.FindProperty("isFlying").boolValue = isFlying;
                so.FindProperty("canTarget").intValue = (int)canTarget;
                so.FindProperty("projectilePrefab").objectReferenceValue = projectilePrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(asset);
            if (created) AssetDatabase.SaveAssets();
            return asset;
        }

        private static SpellData CreateOrUpdateSpellCard(
            string assetPath,
            string displayName,
            Sprite icon,
            int cost,
            string description,
            SpellEffect effect,
            float radius,
            int amount,
            GameObject vfxPrefab)
        {
            SpellData asset = AssetDatabase.LoadAssetAtPath<SpellData>(assetPath);
            bool created = false;
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SpellData>();
                AssetDatabase.CreateAsset(asset, assetPath);
                created = true;
            }

            using (var so = new SerializedObject(asset))
            {
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("icon").objectReferenceValue = icon;
                so.FindProperty("cost").intValue = cost;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("effect").enumValueIndex = (int)effect;
                so.FindProperty("radius").floatValue = radius;
                so.FindProperty("amount").intValue = amount;
                so.FindProperty("vfxPrefab").objectReferenceValue = vfxPrefab;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(asset);
            if (created) AssetDatabase.SaveAssets();
            return asset;
        }

        private static SpriteSet LoadSprites()
        {
            return new SpriteSet
            {
                Square = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Square.png"),
                BarFill = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_BarFill.png"),
                Ring = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Ring.png"),
                Warrior = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Warrior.png"),
                Archer = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Archer.png"),
                Golem = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Golem.png"),
                Drone = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Drone.png"),
                Fireball = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Fireball.png"),
                Heal = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Heal.png"),
                SideTower = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_SideTower.png"),
                Fortress = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Fortress.png"),
                Ruins = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Ruins.png"),
                Projectile = AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/Sprite_Projectile.png"),
            };
        }

        private static PrefabSet LoadPrefabs()
        {
            return new PrefabSet
            {
                HealthBar = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiPrefabsDir}/HealthBar.prefab"),
                CardView = AssetDatabase.LoadAssetAtPath<GameObject>($"{UiPrefabsDir}/CardView.prefab"),
                Projectile = AssetDatabase.LoadAssetAtPath<GameObject>($"{ProjectilesPrefabsDir}/Projectile.prefab")?.GetComponent<Projectile>(),
                FireballVfx = AssetDatabase.LoadAssetAtPath<GameObject>($"{VfxPrefabsDir}/VFX_Fireball.prefab"),
                HealVfx = AssetDatabase.LoadAssetAtPath<GameObject>($"{VfxPrefabsDir}/VFX_Heal.prefab"),
                Warrior = AssetDatabase.LoadAssetAtPath<GameObject>($"{UnitsPrefabsDir}/Unit_Warrior.prefab")?.GetComponent<Unit>(),
                Archer = AssetDatabase.LoadAssetAtPath<GameObject>($"{UnitsPrefabsDir}/Unit_Archer.prefab")?.GetComponent<Unit>(),
                Golem = AssetDatabase.LoadAssetAtPath<GameObject>($"{UnitsPrefabsDir}/Unit_Golem.prefab")?.GetComponent<Unit>(),
                Drone = AssetDatabase.LoadAssetAtPath<GameObject>($"{UnitsPrefabsDir}/Unit_Drone.prefab")?.GetComponent<Unit>(),
                SideTower = AssetDatabase.LoadAssetAtPath<GameObject>($"{BuildingsPrefabsDir}/Tower_Side.prefab"),
                Fortress = AssetDatabase.LoadAssetAtPath<GameObject>($"{BuildingsPrefabsDir}/Tower_Fortress.prefab"),
            };
        }

        private static List<CardData> LoadDeck()
        {
            return new List<CardData>
            {
                AssetDatabase.LoadAssetAtPath<UnitData>($"{UnitsDataDir}/Unit_Warrior.asset"),
                AssetDatabase.LoadAssetAtPath<UnitData>($"{UnitsDataDir}/Unit_Archer.asset"),
                AssetDatabase.LoadAssetAtPath<UnitData>($"{UnitsDataDir}/Unit_Golem.asset"),
                AssetDatabase.LoadAssetAtPath<UnitData>($"{UnitsDataDir}/Unit_Drone.asset"),
                AssetDatabase.LoadAssetAtPath<SpellData>($"{SpellsDataDir}/Spell_Fireball.asset"),
                AssetDatabase.LoadAssetAtPath<SpellData>($"{SpellsDataDir}/Spell_Heal.asset"),
            };
        }

        // ====================================================================
        // 5. BATTLE SCENE
        // ====================================================================

        private static void PopulateBattleScene(SpriteSet sprites, PrefabSet prefabs, List<CardData> deck, TMP_FontAsset font)
        {
            // Camera
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, -1f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 10.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.13f, 0.18f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            // Global 2D Light (URP 2D requires light for Lit sprites)
            var lightGo = new GameObject("Global Light 2D");
            var light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // Lanes
            var lanesRoot = new GameObject("Lanes");
            Lane leftLane = CreateLane("LeftLane", -2.5f, lanesRoot.transform);
            Lane rightLane = CreateLane("RightLane", 2.5f, lanesRoot.transform);

            // Managers (GameManager, AudioManager + 2 AudioSources, Arena)
            var managersGo = new GameObject("Managers");
            managersGo.AddComponent<GameManager>();
            var audioManager = managersGo.AddComponent<AudioManager>();
            var arena = managersGo.AddComponent<Arena>();

            var musicSourceGo = new GameObject("MusicSource");
            musicSourceGo.transform.SetParent(managersGo.transform, false);
            var musicSource = musicSourceGo.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;

            var sfxSourceGo = new GameObject("SfxSource");
            sfxSourceGo.transform.SetParent(managersGo.transform, false);
            var sfxSource = sfxSourceGo.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;

            using (var audioSo = new SerializedObject(audioManager))
            {
                audioSo.FindProperty("musicSource").objectReferenceValue = musicSource;
                audioSo.FindProperty("sfxSource").objectReferenceValue = sfxSource;
                audioSo.ApplyModifiedPropertiesWithoutUndo();
            }

            using (var arenaSo = new SerializedObject(arena))
            {
                arenaSo.FindProperty("bounds").rectValue = new Rect(-4.5f, -8f, 9f, 16f);
                arenaSo.FindProperty("riverY").floatValue = 0f;
                arenaSo.FindProperty("deployMarginFromRiver").floatValue = 1f;
                arenaSo.FindProperty("leftLane").objectReferenceValue = leftLane;
                arenaSo.FindProperty("rightLane").objectReferenceValue = rightLane;
                arenaSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Arena background visuals
            BuildArenaVisuals(sprites);

            // Buildings (6 structures: 3 per team)
            var buildingsRoot = new GameObject("Buildings");
            Color playerTint = new(0.62f, 0.80f, 1f, 1f);
            Color enemyTint = new(1f, 0.62f, 0.60f, 1f);

            PlaceTower(prefabs.Fortress, "Player_Fortress", new Vector2(0f, -6.5f), Team.Player, playerTint, buildingsRoot.transform);
            PlaceTower(prefabs.SideTower, "Player_LeftTower", new Vector2(-2.5f, -4.5f), Team.Player, playerTint, buildingsRoot.transform);
            PlaceTower(prefabs.SideTower, "Player_RightTower", new Vector2(2.5f, -4.5f), Team.Player, playerTint, buildingsRoot.transform);

            PlaceTower(prefabs.Fortress, "Enemy_Fortress", new Vector2(0f, 6.5f), Team.Enemy, enemyTint, buildingsRoot.transform);
            PlaceTower(prefabs.SideTower, "Enemy_LeftTower", new Vector2(-2.5f, 4.5f), Team.Enemy, enemyTint, buildingsRoot.transform);
            PlaceTower(prefabs.SideTower, "Enemy_RightTower", new Vector2(2.5f, 4.5f), Team.Enemy, enemyTint, buildingsRoot.transform);

            // Player object
            var playerGo = new GameObject("Player");
            var playerEnergy = playerGo.AddComponent<EnergySystem>();
            var playerCards = playerGo.AddComponent<CardSystem>();
            var playerController = playerGo.AddComponent<PlayerController>();

            WireCardSystem(playerCards, Team.Player, playerEnergy, deck);
            using (var pcSo = new SerializedObject(playerController))
            {
                pcSo.FindProperty("cardSystem").objectReferenceValue = playerCards;
                pcSo.FindProperty("worldCamera").objectReferenceValue = cam;
                pcSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // Enemy object
            var enemyGo = new GameObject("Enemy");
            var enemyEnergy = enemyGo.AddComponent<EnergySystem>();
            var enemyCards = enemyGo.AddComponent<CardSystem>();
            var aiController = enemyGo.AddComponent<AIController>();

            WireCardSystem(enemyCards, Team.Enemy, enemyEnergy, deck);
            using (var aiSo = new SerializedObject(aiController))
            {
                aiSo.FindProperty("cardSystem").objectReferenceValue = enemyCards;
                aiSo.ApplyModifiedPropertiesWithoutUndo();
            }

            // EventSystem (New Input System UI module)
            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            var uiInputModule = eventSystemGo.AddComponent<InputSystemUIInputModule>();
            uiInputModule.AssignDefaultActions();

            // HUD Canvas + UIManager
            BuildHudCanvas(sprites, prefabs, playerEnergy, playerController, font);
        }

        private static Lane CreateLane(string name, float x, Transform parent)
        {
            var laneGo = new GameObject(name);
            laneGo.transform.SetParent(parent, false);
            var lane = laneGo.AddComponent<Lane>();

            float[] waypointYs = { -4.5f, -1.5f, 0f, 1.5f, 4.5f };
            var waypoints = new Transform[waypointYs.Length];
            for (int i = 0; i < waypointYs.Length; i++)
            {
                var wp = new GameObject($"Waypoint_{i}");
                wp.transform.SetParent(laneGo.transform, false);
                wp.transform.position = new Vector3(x, waypointYs[i], 0f);
                waypoints[i] = wp.transform;
            }

            var playerSpawn = new GameObject("PlayerSpawnPoint");
            playerSpawn.transform.SetParent(laneGo.transform, false);
            playerSpawn.transform.position = new Vector3(x, -3.2f, 0f);

            var enemySpawn = new GameObject("EnemySpawnPoint");
            enemySpawn.transform.SetParent(laneGo.transform, false);
            enemySpawn.transform.position = new Vector3(x, 3.2f, 0f);

            using (var so = new SerializedObject(lane))
            {
                var wpProp = so.FindProperty("waypoints");
                wpProp.arraySize = waypoints.Length;
                for (int i = 0; i < waypoints.Length; i++)
                {
                    wpProp.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
                }
                so.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawn.transform;
                so.FindProperty("enemySpawnPoint").objectReferenceValue = enemySpawn.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return lane;
        }

        private static void BuildArenaVisuals(SpriteSet sprites)
        {
            var env = new GameObject("ArenaVisuals");

            CreateQuad("PlayerHalf", env.transform, sprites.Square, new Vector2(0f, -4f), new Vector2(9f, 8f), new Color(0.24f, 0.44f, 0.28f, 1f), -10);
            CreateQuad("EnemyHalf", env.transform, sprites.Square, new Vector2(0f, 4f), new Vector2(9f, 8f), new Color(0.32f, 0.40f, 0.25f, 1f), -10);
            CreateQuad("River", env.transform, sprites.Square, new Vector2(0f, 0f), new Vector2(9.2f, 1.2f), new Color(0.18f, 0.48f, 0.72f, 1f), -8);
            CreateQuad("LeftRoad", env.transform, sprites.Square, new Vector2(-2.5f, 0f), new Vector2(1.2f, 13.0f), new Color(0.58f, 0.52f, 0.40f, 1f), -7);
            CreateQuad("RightRoad", env.transform, sprites.Square, new Vector2(2.5f, 0f), new Vector2(1.2f, 13.0f), new Color(0.58f, 0.52f, 0.40f, 1f), -7);
            CreateQuad("LeftBridge", env.transform, sprites.Square, new Vector2(-2.5f, 0f), new Vector2(1.5f, 1.5f), new Color(0.48f, 0.32f, 0.18f, 1f), -6);
            CreateQuad("RightBridge", env.transform, sprites.Square, new Vector2(2.5f, 0f), new Vector2(1.5f, 1.5f), new Color(0.48f, 0.32f, 0.18f, 1f), -6);
        }

        private static void CreateQuad(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }

        private static void PlaceTower(GameObject prefab, string name, Vector2 pos, Team team, Color tint, Transform parent)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.position = pos;

            var tower = instance.GetComponent<Tower>();
            using (var so = new SerializedObject(tower))
            {
                so.FindProperty("team").enumValueIndex = (int)team;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            Transform intact = instance.transform.Find("IntactVisual");
            if (intact != null && intact.TryGetComponent(out SpriteRenderer sr))
            {
                sr.color = tint;
            }
        }

        private static void WireCardSystem(CardSystem cardSystem, Team team, EnergySystem energy, List<CardData> deck)
        {
            using (var so = new SerializedObject(cardSystem))
            {
                so.FindProperty("team").enumValueIndex = (int)team;
                so.FindProperty("energy").objectReferenceValue = energy;
                var deckProp = so.FindProperty("deck");
                deckProp.arraySize = deck.Count;
                for (int i = 0; i < deck.Count; i++)
                {
                    deckProp.GetArrayElementAtIndex(i).objectReferenceValue = deck[i];
                }
                so.FindProperty("shuffleOnStart").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildHudCanvas(
            SpriteSet sprites,
            PrefabSet prefabs,
            EnergySystem playerEnergy,
            PlayerController playerController,
            TMP_FontAsset font)
        {
            var canvasGo = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(UIManager));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var uiManager = canvasGo.GetComponent<UIManager>();

            // Top Timer
            var timerPanel = CreateUiPanel("TimerPanel", canvasGo.transform, sprites.Square, new Color(0.08f, 0.10f, 0.14f, 0.85f));
            var timerPanelRect = timerPanel.GetComponent<RectTransform>();
            timerPanelRect.anchorMin = new Vector2(0.5f, 1f);
            timerPanelRect.anchorMax = new Vector2(0.5f, 1f);
            timerPanelRect.pivot = new Vector2(0.5f, 1f);
            timerPanelRect.anchoredPosition = new Vector2(0f, -20f);
            timerPanelRect.sizeDelta = new Vector2(220f, 70f);

            var timerText = CreateUiText("TimerText", timerPanel.transform, "4:00", 40f, Color.white, font, FontStyles.Bold);
            StretchFull(timerText.rectTransform);

            // Bottom HUD bar
            var bottomBar = CreateUiPanel("BottomHud", canvasGo.transform, sprites.Square, new Color(0.08f, 0.10f, 0.14f, 0.90f));
            var bottomRect = bottomBar.GetComponent<RectTransform>();
            bottomRect.anchorMin = new Vector2(0f, 0f);
            bottomRect.anchorMax = new Vector2(1f, 0f);
            bottomRect.pivot = new Vector2(0.5f, 0f);
            bottomRect.anchoredPosition = Vector2.zero;
            bottomRect.sizeDelta = new Vector2(0f, 290f);

            // Energy bar
            var energyBg = CreateUiPanel("EnergyBarBg", bottomBar.transform, sprites.Square, new Color(0.18f, 0.14f, 0.24f, 1f));
            var energyBgRect = energyBg.GetComponent<RectTransform>();
            energyBgRect.anchorMin = new Vector2(0.08f, 1f);
            energyBgRect.anchorMax = new Vector2(0.92f, 1f);
            energyBgRect.pivot = new Vector2(0.5f, 1f);
            energyBgRect.anchoredPosition = new Vector2(0f, -16f);
            energyBgRect.sizeDelta = new Vector2(0f, 44f);

            var energyFillGo = new GameObject("EnergyFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            energyFillGo.transform.SetParent(energyBg.transform, false);
            var energyFillRect = energyFillGo.GetComponent<RectTransform>();
            StretchFull(energyFillRect, 4f);
            var energyFill = energyFillGo.GetComponent<Image>();
            energyFill.sprite = sprites.Square;
            energyFill.color = new Color(0.68f, 0.28f, 0.96f, 1f);
            energyFill.type = Image.Type.Filled;
            energyFill.fillMethod = Image.FillMethod.Horizontal;
            energyFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            energyFill.fillAmount = 0.5f;

            var energyText = CreateUiText("EnergyText", energyBg.transform, "5", 28f, Color.white, font, FontStyles.Bold);
            StretchFull(energyText.rectTransform);

            // Cards row
            var handRow = new GameObject("CardsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            handRow.transform.SetParent(bottomBar.transform, false);
            var handRowRect = handRow.GetComponent<RectTransform>();
            handRowRect.anchorMin = new Vector2(0.04f, 0f);
            handRowRect.anchorMax = new Vector2(0.80f, 0f);
            handRowRect.pivot = new Vector2(0.5f, 0f);
            handRowRect.anchoredPosition = new Vector2(0f, 22f);
            handRowRect.sizeDelta = new Vector2(0f, 195f);

            var hlg = handRow.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var cardViews = new CardView[CardSystem.HandSize];
            for (int i = 0; i < CardSystem.HandSize; i++)
            {
                var cardGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.CardView, handRow.transform);
                cardGo.name = $"CardSlot_{i}";
                cardViews[i] = cardGo.GetComponent<CardView>();
            }

            // Next card preview
            var nextPanel = CreateUiPanel("NextCardPanel", bottomBar.transform, sprites.Square, new Color(0.14f, 0.16f, 0.22f, 0.95f));
            var nextPanelRect = nextPanel.GetComponent<RectTransform>();
            nextPanelRect.anchorMin = new Vector2(0.82f, 0f);
            nextPanelRect.anchorMax = new Vector2(0.96f, 0f);
            nextPanelRect.pivot = new Vector2(0.5f, 0f);
            nextPanelRect.anchoredPosition = new Vector2(0f, 40f);
            nextPanelRect.sizeDelta = new Vector2(0f, 150f);

            var nextLabel = CreateUiText("NextLabel", nextPanel.transform, "NEXT", 18f, new Color(0.75f, 0.78f, 0.85f, 1f), font, FontStyles.Bold);
            nextLabel.rectTransform.anchorMin = new Vector2(0f, 0.72f);
            nextLabel.rectTransform.anchorMax = new Vector2(1f, 1f);
            nextLabel.rectTransform.offsetMin = Vector2.zero;
            nextLabel.rectTransform.offsetMax = Vector2.zero;

            var nextIconGo = new GameObject("NextCardIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            nextIconGo.transform.SetParent(nextPanel.transform, false);
            var nextIconRect = nextIconGo.GetComponent<RectTransform>();
            nextIconRect.anchorMin = new Vector2(0.15f, 0.10f);
            nextIconRect.anchorMax = new Vector2(0.85f, 0.72f);
            nextIconRect.offsetMin = Vector2.zero;
            nextIconRect.offsetMax = Vector2.zero;
            var nextCardIcon = nextIconGo.GetComponent<Image>();
            nextCardIcon.preserveAspect = true;

            // End-game Result Panel (inactive by default; Restart button is bound in UIManager.Start)
            var resultPanel = CreateUiPanel("ResultPanel", canvasGo.transform, sprites.Square, new Color(0f, 0f, 0f, 0.78f));
            StretchFull(resultPanel.GetComponent<RectTransform>());

            var resultCard = CreateUiPanel("ResultCard", resultPanel.transform, sprites.Square, new Color(0.14f, 0.16f, 0.22f, 0.98f));
            var resultCardRect = resultCard.GetComponent<RectTransform>();
            resultCardRect.anchorMin = new Vector2(0.5f, 0.5f);
            resultCardRect.anchorMax = new Vector2(0.5f, 0.5f);
            resultCardRect.sizeDelta = new Vector2(560f, 340f);

            var resultText = CreateUiText("ResultText", resultCard.transform, "Victory", 64f, Color.white, font, FontStyles.Bold);
            resultText.rectTransform.anchorMin = new Vector2(0.05f, 0.52f);
            resultText.rectTransform.anchorMax = new Vector2(0.95f, 0.92f);
            resultText.rectTransform.offsetMin = Vector2.zero;
            resultText.rectTransform.offsetMax = Vector2.zero;

            var restartGo = new GameObject("RestartButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            restartGo.transform.SetParent(resultCard.transform, false);
            var restartRect = restartGo.GetComponent<RectTransform>();
            restartRect.anchorMin = new Vector2(0.5f, 0.14f);
            restartRect.anchorMax = new Vector2(0.5f, 0.14f);
            restartRect.pivot = new Vector2(0.5f, 0f);
            restartRect.anchoredPosition = Vector2.zero;
            restartRect.sizeDelta = new Vector2(280f, 84f);
            var restartImg = restartGo.GetComponent<Image>();
            restartImg.sprite = sprites.Square;
            restartImg.color = new Color(0.22f, 0.62f, 0.92f, 1f);
            var restartButton = restartGo.GetComponent<Button>();
            restartButton.targetGraphic = restartImg;

            var restartLabel = CreateUiText("Label", restartGo.transform, "Restart", 34f, Color.white, font, FontStyles.Bold);
            StretchFull(restartLabel.rectTransform);

            resultPanel.SetActive(false);

            // Wire UIManager fields
            using (var uiSo = new SerializedObject(uiManager))
            {
                uiSo.FindProperty("playerEnergy").objectReferenceValue = playerEnergy;
                uiSo.FindProperty("playerController").objectReferenceValue = playerController;
                uiSo.FindProperty("timerText").objectReferenceValue = timerText;
                uiSo.FindProperty("energyFill").objectReferenceValue = energyFill;
                uiSo.FindProperty("energyText").objectReferenceValue = energyText;

                var viewsProp = uiSo.FindProperty("cardViews");
                viewsProp.arraySize = cardViews.Length;
                for (int i = 0; i < cardViews.Length; i++)
                {
                    viewsProp.GetArrayElementAtIndex(i).objectReferenceValue = cardViews[i];
                }

                uiSo.FindProperty("nextCardIcon").objectReferenceValue = nextCardIcon;
                uiSo.FindProperty("resultPanel").objectReferenceValue = resultPanel;
                uiSo.FindProperty("resultText").objectReferenceValue = resultText;
                uiSo.FindProperty("restartButton").objectReferenceValue = restartButton;
                uiSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static GameObject CreateUiPanel(string name, Transform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static TextMeshProUGUI CreateUiText(
            string name,
            Transform parent,
            string text,
            float fontSize,
            Color color,
            TMP_FontAsset font,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            ConfigureUiText(tmp, text, fontSize, color, font, style);
            return tmp;
        }

        private static void ConfigureUiText(
            TextMeshProUGUI tmp,
            string text,
            float fontSize,
            Color color,
            TMP_FontAsset font,
            FontStyles style = FontStyles.Normal)
        {
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        private static void StretchFull(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static TMP_FontAsset FindDefaultFont()
        {
            if (TMP_Settings.defaultFontAsset != null) return TMP_Settings.defaultFontAsset;

            string[] guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
            if (guids.Length > 0)
            {
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            Debug.LogWarning("[PrototypeSceneBuilder] No TMP_FontAsset found. Import TMP Essential Resources (Window -> TextMeshPro -> Import TMP Essential Resources) if text does not render.");
            return null;
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int existingIndex = scenes.FindIndex(s => s.path == scenePath);

            if (existingIndex >= 0)
            {
                scenes[existingIndex].enabled = true;
            }
            else
            {
                scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ====================================================================
        // 6. VALIDATION & SUMMARY
        // ====================================================================

        private static int ValidateAndLogSummary(List<CardData> deck, PrefabSet prefabs, Scene scene)
        {
            int warnings = 0;

            for (int i = 0; i < deck.Count; i++)
            {
                CardData card = deck[i];
                if (card == null)
                {
                    Debug.LogWarning($"[PrototypeSceneBuilder] Deck card at index {i} is null or destroyed.");
                    warnings++;
                    continue;
                }
                warnings += CheckRef(card, "icon", card.name);
                if (card is UnitData) warnings += CheckRef(card, "prefab", card.name);
            }

            warnings += CheckRef(prefabs.HealthBar.GetComponent<HealthBar>(), "barRoot", "HealthBar.prefab");
            warnings += CheckRef(prefabs.HealthBar.GetComponent<HealthBar>(), "fill", "HealthBar.prefab");
            warnings += CheckRef(prefabs.HealthBar.GetComponent<HealthBar>(), "hpText", "HealthBar.prefab");

            CardView cv = prefabs.CardView.GetComponent<CardView>();
            warnings += CheckRef(cv, "button", "CardView.prefab");
            warnings += CheckRef(cv, "icon", "CardView.prefab");
            warnings += CheckRef(cv, "nameText", "CardView.prefab");
            warnings += CheckRef(cv, "costText", "CardView.prefab");
            warnings += CheckRef(cv, "selectedHighlight", "CardView.prefab");
            warnings += CheckRef(cv, "canvasGroup", "CardView.prefab");

            Unit[] unitPrefabs = { prefabs.Warrior, prefabs.Archer, prefabs.Golem, prefabs.Drone };
            foreach (Unit u in unitPrefabs)
            {
                warnings += CheckRef(u, "animator", u.name);
                warnings += CheckRef(u, "bodyRenderer", u.name);
                warnings += CheckRef(u, "teamMarker", u.name);
                warnings += CheckRef(u.GetComponent<UnitCombat>(), "firePoint", u.name);
                warnings += CheckRef(u.GetComponentInChildren<HealthBar>(), "health", $"{u.name}/HealthBar");
            }

            GameObject[] towerPrefabs = { prefabs.SideTower, prefabs.Fortress };
            foreach (GameObject tp in towerPrefabs)
            {
                Tower t = tp.GetComponent<Tower>();
                warnings += CheckRef(t, "projectilePrefab", tp.name);
                warnings += CheckRef(t, "firePoint", tp.name);
                warnings += CheckRef(t, "intactVisual", tp.name);
                warnings += CheckRef(t, "ruinsVisual", tp.name);
                warnings += CheckRef(tp.GetComponentInChildren<HealthBar>(), "health", $"{tp.name}/HealthBar");
            }

            var arena = Object.FindAnyObjectByType<Arena>();
            warnings += CheckRef(arena, "leftLane", "Managers/Arena");
            warnings += CheckRef(arena, "rightLane", "Managers/Arena");

            var audio = Object.FindAnyObjectByType<AudioManager>();
            warnings += CheckRef(audio, "musicSource", "Managers/AudioManager");
            warnings += CheckRef(audio, "sfxSource", "Managers/AudioManager");

            var pc = Object.FindAnyObjectByType<PlayerController>();
            warnings += CheckRef(pc, "cardSystem", "Player/PlayerController");
            warnings += CheckRef(pc, "worldCamera", "Player/PlayerController");

            var ai = Object.FindAnyObjectByType<AIController>();
            warnings += CheckRef(ai, "cardSystem", "Enemy/AIController");

            var ui = Object.FindAnyObjectByType<UIManager>();
            warnings += CheckRef(ui, "playerEnergy", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "playerController", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "timerText", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "energyFill", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "energyText", "HUDCanvas/UIManager");
            warnings += CheckArrayRefs(ui, "cardViews", CardSystem.HandSize, "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "nextCardIcon", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "resultPanel", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "resultText", "HUDCanvas/UIManager");
            warnings += CheckRef(ui, "restartButton", "HUDCanvas/UIManager");

            foreach (CardSystem cs in Object.FindObjectsByType<CardSystem>())
            {
                warnings += CheckRef(cs, "energy", $"{cs.name}/CardSystem");
                warnings += CheckArrayRefs(cs, "deck", CardSystem.DeckSize, $"{cs.name}/CardSystem");
            }

            foreach (Lane lane in Object.FindObjectsByType<Lane>())
            {
                warnings += CheckRef(lane, "playerSpawnPoint", lane.name);
                warnings += CheckRef(lane, "enemySpawnPoint", lane.name);
                warnings += CheckArrayRefs(lane, "waypoints", 1, lane.name);
            }

            Debug.Log(
                $"[PrototypeSceneBuilder] Summary:\n" +
                $"- Sprites: 13 generated in {SpritesDir}\n" +
                $"- Cards: {deck.Count} assets in {UnitsDataDir} & {SpellsDataDir}\n" +
                $"- Prefabs: 4 units, 2 towers, 1 projectile, 2 VFX, HealthBar, CardView\n" +
                $"- Scene: {scene.path} (added to Build Settings)");

            return warnings;
        }

        private static int CheckRef(Object target, string propertyName, string context)
        {
            if (target == null)
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] Missing component/asset in {context} (checking '{propertyName}').");
                return 1;
            }

            using var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null)
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] Property '{propertyName}' not found on {context}.");
                return 1;
            }

            if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] Required reference '{propertyName}' is null on {context}.");
                return 1;
            }

            return 0;
        }

        private static int CheckArrayRefs(Object target, string propertyName, int minCount, string context)
        {
            if (target == null)
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] Missing component/asset in {context} (checking '{propertyName}').");
                return 1;
            }

            using var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(propertyName);
            if (prop == null || !prop.isArray)
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] Array property '{propertyName}' not found on {context}.");
                return 1;
            }

            int warnings = 0;
            if (prop.arraySize < minCount)
            {
                Debug.LogWarning($"[PrototypeSceneBuilder] '{propertyName}' on {context} has {prop.arraySize} elements (expected >= {minCount}).");
                warnings++;
            }

            for (int i = 0; i < prop.arraySize; i++)
            {
                SerializedProperty elem = prop.GetArrayElementAtIndex(i);
                if (elem.propertyType == SerializedPropertyType.ObjectReference && elem.objectReferenceValue == null)
                {
                    Debug.LogWarning($"[PrototypeSceneBuilder] '{propertyName}[{i}]' is null on {context}.");
                    warnings++;
                }
            }

            return warnings;
        }
    }
}
