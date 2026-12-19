using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Slices all Tiny Swords unit sprite sheets (Blue & Red) on a uniform square grid,
    /// generates 10 fps AnimationClips and Blue/Red AnimatorControllers, and wires them
    /// into the existing unit prefabs and UnitData card assets.
    /// </summary>
    public static class TinySwordsSetup
    {
        private const string UnitsSpritesRoot = "Assets/_Project/Art/Sprites/Units";
        private const string BlueUnitsDir = UnitsSpritesRoot + "/Blue Units";
        private const string RedUnitsDir = UnitsSpritesRoot + "/Red Units";
        private const string OutputAnimationsDir = "Assets/_Project/Art/Animations/TinySwords";
        private const string UnitsPrefabsDir = "Assets/_Project/Prefabs/Units";
        private const string UnitsDataDir = "Assets/_Project/Data/Units";

        private const float PixelsPerUnit = 64f;
        private const float ClipFrameRate = 10f;
        private const string BodyChildPath = "Body";

        private readonly struct UnitMapping
        {
            public readonly string GameUnitName;
            public readonly string TinySwordsFolder;
            public readonly string IdleFile;
            public readonly string RunFile;
            public readonly string AttackFile;

            public UnitMapping(string gameUnitName, string tinySwordsFolder, string idleFile, string runFile, string attackFile)
            {
                GameUnitName = gameUnitName;
                TinySwordsFolder = tinySwordsFolder;
                IdleFile = idleFile;
                RunFile = runFile;
                AttackFile = attackFile;
            }
        }

        [MenuItem("Arcane Towers/Setup Tiny Swords Units")]
        public static void SetupTinySwordsUnits()
        {
            int warnings = 0;

            if (!AssetDatabase.IsValidFolder(BlueUnitsDir) || !AssetDatabase.IsValidFolder(RedUnitsDir))
            {
                Debug.LogError($"[TinySwordsSetup] Expected folders '{BlueUnitsDir}' and '{RedUnitsDir}' were not found.");
                return;
            }

            EnsureFolder(OutputAnimationsDir);

            // 1. Slice all PNG sprite sheets in Blue Units and Red Units
            int slicedCount = SliceAllSheetsInFolder(BlueUnitsDir, ref warnings)
                            + SliceAllSheetsInFolder(RedUnitsDir, ref warnings);

            AssetDatabase.Refresh();

            // 2. Build AnimationClips + Blue/Red AnimatorControllers & wire prefabs/cards
            UnitMapping[] mappings =
            {
                new UnitMapping("Warrior", "Warrior", "Warrior_Idle.png", "Warrior_Run.png", "Warrior_Attack1.png"),
                new UnitMapping("Archer",  "Archer",  "Archer_Idle.png",  "Archer_Run.png",  "Archer_Shoot.png"),
                new UnitMapping("Golem",   "Lancer",  "Lancer_Idle.png",  "Lancer_Run.png",  "Lancer_Right_Attack.png"),
                new UnitMapping("Drone",   "Monk",    "Idle.png",         "Run.png",         "Heal.png"),
            };

            int controllersBuilt = 0;
            int prefabsWired = 0;
            int cardsWired = 0;

            foreach (UnitMapping map in mappings)
            {
                AnimatorController blueController = BuildTeamController(map, "Blue", BlueUnitsDir, out Sprite blueIdleFirst, ref warnings);
                AnimatorController redController = BuildTeamController(map, "Red", RedUnitsDir, out _, ref warnings);

                if (blueController != null) controllersBuilt++;
                if (redController != null) controllersBuilt++;

                if (WireUnitPrefab(map.GameUnitName, blueController, redController, blueIdleFirst, ref warnings))
                    prefabsWired++;

                if (WireUnitCard(map.GameUnitName, blueIdleFirst, ref warnings))
                    cardsWired++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string summary =
                $"[TinySwordsSetup] Complete:\n" +
                $"- Sprite sheets processed: {slicedCount} (PPU = {PixelsPerUnit}, Point, Uncompressed)\n" +
                $"- AnimatorControllers built: {controllersBuilt} in {OutputAnimationsDir}\n" +
                $"- Unit prefabs wired: {prefabsWired}/{mappings.Length}\n" +
                $"- UnitData cards wired: {cardsWired}/{mappings.Length}\n" +
                $"- Warnings: {warnings}";

            if (warnings == 0) Debug.Log(summary);
            else Debug.LogWarning(summary);
        }

        // ====================================================================
        // 1. UNIFORM SQUARE GRID SLICING
        // ====================================================================

        private static int SliceAllSheetsInFolder(string rootFolder, ref int warnings)
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { rootFolder });
            int processed = 0;

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;

                if (SliceTexture(path, ref warnings)) processed++;
            }

            return processed;
        }

        private static bool SliceTexture(string assetPath, ref int warnings)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[TinySwordsSetup] Could not get TextureImporter for '{assetPath}'.");
                warnings++;
                return false;
            }

            importer.GetSourceTextureWidthAndHeight(out int texWidth, out int texHeight);
            if (texWidth <= 0 || texHeight <= 0)
            {
                Debug.LogWarning($"[TinySwordsSetup] Invalid texture dimensions ({texWidth}x{texHeight}) for '{assetPath}'.");
                warnings++;
                return false;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = PixelsPerUnit;

            bool isMultiFrame = texWidth > texHeight && texWidth % texHeight == 0;
            if (!isMultiFrame)
            {
                if (texWidth != texHeight)
                {
                    Debug.LogWarning($"[TinySwordsSetup] '{assetPath}' ({texWidth}x{texHeight}) is not an integer multiple of height; importing as Single sprite.");
                    warnings++;
                }

                importer.spriteImportMode = SpriteImportMode.Single;
                importer.SaveAndReimport();
                return true;
            }

            int frameSize = texHeight;
            int frameCount = texWidth / frameSize;
            string baseName = Path.GetFileNameWithoutExtension(assetPath);

            importer.spriteImportMode = SpriteImportMode.Multiple;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            // Reuse existing spriteIDs by name when re-running so AnimationClip references stay valid.
            var existingIds = new Dictionary<string, GUID>(StringComparer.Ordinal);
            SpriteRect[] previousRects = dataProvider.GetSpriteRects();
            if (previousRects != null)
            {
                foreach (SpriteRect prev in previousRects)
                {
                    if (!string.IsNullOrEmpty(prev.name)) existingIds[prev.name] = prev.spriteID;
                }
            }

            var newRects = new SpriteRect[frameCount];
            var nameFileIdPairs = new List<SpriteNameFileIdPair>(frameCount);

            for (int i = 0; i < frameCount; i++)
            {
                string sliceName = $"{baseName}_{i}";
                GUID spriteId = existingIds.TryGetValue(sliceName, out GUID oldId) ? oldId : GUID.Generate();

                newRects[i] = new SpriteRect
                {
                    name = sliceName,
                    rect = new Rect(i * frameSize, 0f, frameSize, frameSize),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    spriteID = spriteId
                };
                nameFileIdPairs.Add(new SpriteNameFileIdPair(sliceName, spriteId));
            }

            dataProvider.SetSpriteRects(newRects);

            var nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            if (nameFileIdProvider != null)
            {
                nameFileIdProvider.SetNameFileIdPairs(nameFileIdPairs);
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
            return true;
        }

        // ====================================================================
        // 2. ANIMATION CLIPS & ANIMATOR CONTROLLERS
        // ====================================================================

        private static AnimatorController BuildTeamController(
            UnitMapping map,
            string teamLabel,
            string teamRootDir,
            out Sprite firstIdleSprite,
            ref int warnings)
        {
            firstIdleSprite = null;

            string unitAnimDir = $"{OutputAnimationsDir}/{map.GameUnitName}_{teamLabel}";
            EnsureFolder(unitAnimDir);

            string folderPath = $"{teamRootDir}/{map.TinySwordsFolder}";
            Sprite[] idleSprites = LoadOrderedSprites($"{folderPath}/{map.IdleFile}", ref warnings);
            Sprite[] runSprites = LoadOrderedSprites($"{folderPath}/{map.RunFile}", ref warnings);
            Sprite[] attackSprites = LoadOrderedSprites($"{folderPath}/{map.AttackFile}", ref warnings);

            if (idleSprites.Length > 0) firstIdleSprite = idleSprites[0];

            AnimationClip idleClip = CreateOrUpdateClip($"{unitAnimDir}/{map.GameUnitName}_{teamLabel}_Idle.anim", idleSprites, loop: true);
            AnimationClip runClip = CreateOrUpdateClip($"{unitAnimDir}/{map.GameUnitName}_{teamLabel}_Run.anim", runSprites, loop: true);
            AnimationClip attackClip = CreateOrUpdateClip($"{unitAnimDir}/{map.GameUnitName}_{teamLabel}_Attack.anim", attackSprites, loop: false);

            string controllerPath = $"{unitAnimDir}/{map.GameUnitName}_{teamLabel}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;

            AnimatorState runState = sm.AddState("Run");
            runState.motion = runClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            sm.defaultState = idleState;

            AnimatorStateTransition idleToRun = idleState.AddTransition(runState);
            idleToRun.hasExitTime = false;
            idleToRun.duration = 0f;
            idleToRun.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");

            AnimatorStateTransition runToIdle = runState.AddTransition(idleState);
            runToIdle.hasExitTime = false;
            runToIdle.duration = 0f;
            runToIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");

            AnimatorStateTransition anyToAttack = sm.AddAnyStateTransition(attackState);
            anyToAttack.hasExitTime = false;
            anyToAttack.duration = 0f;
            anyToAttack.canTransitionToSelf = true;
            anyToAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");

            AnimatorStateTransition attackToIdle = attackState.AddTransition(idleState);
            attackToIdle.hasExitTime = true;
            attackToIdle.exitTime = 1f;
            attackToIdle.duration = 0f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static Sprite[] LoadOrderedSprites(string sheetPath, ref int warnings)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(sheetPath);
            var sprites = new List<Sprite>();

            foreach (UnityEngine.Object obj in assets)
            {
                if (obj is Sprite sprite) sprites.Add(sprite);
            }

            if (sprites.Count == 0)
            {
                Debug.LogWarning($"[TinySwordsSetup] No sprites found at '{sheetPath}'.");
                warnings++;
                return Array.Empty<Sprite>();
            }

            sprites.Sort((a, b) => ExtractTrailingIndex(a.name).CompareTo(ExtractTrailingIndex(b.name)));
            return sprites.ToArray();
        }

        private static int ExtractTrailingIndex(string spriteName)
        {
            int underscore = spriteName.LastIndexOf('_');
            if (underscore >= 0 && int.TryParse(spriteName.Substring(underscore + 1), out int index))
            {
                return index;
            }
            return 0;
        }

        private static AnimationClip CreateOrUpdateClip(string clipPath, Sprite[] frames, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool created = false;
            if (clip == null)
            {
                clip = new AnimationClip();
                created = true;
            }

            clip.frameRate = ClipFrameRate;

            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = BodyChildPath,
                propertyName = "m_Sprite"
            };

            if (frames.Length > 0)
            {
                var keys = new ObjectReferenceKeyframe[frames.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    keys[i] = new ObjectReferenceKeyframe
                    {
                        time = i / ClipFrameRate,
                        value = frames[i]
                    };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            }

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (created) AssetDatabase.CreateAsset(clip, clipPath);
            else EditorUtility.SetDirty(clip);

            return clip;
        }

        // ====================================================================
        // 3. WIRE UNIT PREFABS & CARD ASSETS
        // ====================================================================

        private static bool WireUnitPrefab(
            string unitName,
            AnimatorController blueController,
            AnimatorController redController,
            Sprite defaultIdleSprite,
            ref int warnings)
        {
            string prefabPath = $"{UnitsPrefabsDir}/Unit_{unitName}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[TinySwordsSetup] Prefab not found: '{prefabPath}'.");
                warnings++;
                return false;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var animator = root.GetComponent<Animator>();
                if (animator != null && blueController != null)
                {
                    animator.runtimeAnimatorController = blueController;
                }
                else
                {
                    Debug.LogWarning($"[TinySwordsSetup] Missing Animator or Blue controller on '{prefabPath}'.");
                    warnings++;
                }

                var unit = root.GetComponent<Unit>();
                if (unit != null)
                {
                    using var unitSo = new SerializedObject(unit);
                    SerializedProperty enemyCtrlProp = unitSo.FindProperty("enemyAnimatorController");
                    if (enemyCtrlProp != null)
                    {
                        enemyCtrlProp.objectReferenceValue = redController;
                        unitSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else
                    {
                        Debug.LogWarning($"[TinySwordsSetup] Property 'enemyAnimatorController' not found on Unit in '{prefabPath}'.");
                        warnings++;
                    }
                }

                Transform body = root.transform.Find(BodyChildPath);
                if (body != null && body.TryGetComponent(out SpriteRenderer bodySr) && defaultIdleSprite != null)
                {
                    bodySr.sprite = defaultIdleSprite;
                }
                else
                {
                    Debug.LogWarning($"[TinySwordsSetup] Could not assign idle sprite to '{BodyChildPath}' on '{prefabPath}'.");
                    warnings++;
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool WireUnitCard(string unitName, Sprite iconSprite, ref int warnings)
        {
            string cardPath = $"{UnitsDataDir}/Unit_{unitName}.asset";
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>(cardPath);
            if (card == null)
            {
                Debug.LogWarning($"[TinySwordsSetup] UnitData card not found: '{cardPath}'.");
                warnings++;
                return false;
            }

            if (iconSprite == null)
            {
                Debug.LogWarning($"[TinySwordsSetup] Missing icon sprite for '{cardPath}'.");
                warnings++;
                return false;
            }

            using (var so = new SerializedObject(card))
            {
                so.FindProperty("icon").objectReferenceValue = iconSprite;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(card);
            return true;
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
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
