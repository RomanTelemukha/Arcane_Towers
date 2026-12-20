using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// Configures AudioImporter settings for all clips in Assets/_Project/Audio/ and wires
    /// music, UI, combat, spell, and tower sounds into AudioManager, card assets, and tower prefabs.
    /// </summary>
    public static class SetupAudio
    {
        private const string AudioRoot = "Assets/_Project/Audio";
        private const string MusicRootDir = AudioRoot + "/Music";
        private const string CombatSfxDir = AudioRoot + "/SFX/combat";
        private const string ExplosionsSfxDir = AudioRoot + "/SFX/explosions";
        private const string MagicSfxDir = AudioRoot + "/SFX/magic";
        private const string UiSfxDir = AudioRoot + "/SFX/ui";

        private const string UnitsDataDir = "Assets/_Project/Data/Units";
        private const string SpellsDataDir = "Assets/_Project/Data/Spells";
        private const string BuildingsPrefabsDir = "Assets/_Project/Prefabs/Buildings";

        [MenuItem("Arcane Towers/Setup Audio")]
        public static void Run()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[SetupAudio] Open Battle.unity before running this tool.");
                return;
            }

            int warnings = 0;
            var summary = new List<string>();
            var compilations = new List<string>();

            // 1. Configure AudioImporter settings for every clip in Assets/_Project/Audio/
            int musicConfigured = 0;
            int sfxConfigured = 0;
            ConfigureAllAudioImporters(ref musicConfigured, ref sfxConfigured, compilations, ref warnings);
            AssetDatabase.Refresh();

            // 2. Wire AudioManager in the active Battle.unity scene
            AudioManager audioManager = UnityEngine.Object.FindAnyObjectByType<AudioManager>();
            if (audioManager == null)
            {
                Debug.LogError("[SetupAudio] AudioManager not found in the active scene.");
                return;
            }

            AudioClip battleMusic = LoadClip($"{MusicRootDir}/The Other World.mp3", ref warnings);
            AudioClip victoryClip = LoadClip($"{UiSfxDir}/confirm_01.ogg", ref warnings);
            AudioClip defeatClip = LoadClip($"{UiSfxDir}/error_01.ogg", ref warnings);
            AudioClip finalMinuteClip = LoadClip($"{MagicSfxDir}/lightning_01.ogg", ref warnings);

            AudioClip[] uiClicks = LoadClips(new[]
            {
                $"{UiSfxDir}/click_soft_01.ogg",
                $"{UiSfxDir}/click_soft_02.ogg",
                $"{UiSfxDir}/click_soft_03.ogg",
            }, ref warnings);

            AudioClip[] uiErrors = LoadClips(new[]
            {
                $"{UiSfxDir}/error_01.ogg",
                $"{UiSfxDir}/error_02.ogg",
                $"{UiSfxDir}/error_03.ogg",
            }, ref warnings);

            AudioClip[] towerDestroyed = LoadClips(new[]
            {
                $"{ExplosionsSfxDir}/explosion_big_01.ogg",
                $"{ExplosionsSfxDir}/explosion_big_02.ogg",
                $"{ExplosionsSfxDir}/explosion_big_03.ogg",
            }, ref warnings);

            using (var so = new SerializedObject(audioManager))
            {
                so.FindProperty("musicVolume").floatValue = 0.28f;
                so.FindProperty("sfxVolume").floatValue = 0.25f;
                so.FindProperty("sameClipCooldown").floatValue = 0.12f;
                so.FindProperty("battleMusic").objectReferenceValue = battleMusic;
                so.FindProperty("victoryClip").objectReferenceValue = victoryClip;
                so.FindProperty("defeatClip").objectReferenceValue = defeatClip;
                so.FindProperty("finalMinuteClip").objectReferenceValue = finalMinuteClip;
                SetClipArray(so.FindProperty("uiClickClips"), uiClicks);
                SetClipArray(so.FindProperty("uiErrorClips"), uiErrors);
                SetClipArray(so.FindProperty("towerDestroyedClips"), towerDestroyed);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(audioManager);

            summary.Add($"| Background Music   | {NameOrMissing(battleMusic)} |");
            summary.Add($"| Victory            | {NameOrMissing(victoryClip)} |");
            summary.Add($"| Defeat             | {NameOrMissing(defeatClip)} |");
            summary.Add($"| Final Minute Alert | {NameOrMissing(finalMinuteClip)} |");
            summary.Add($"| UI Click (x{uiClicks.Length})      | click_soft_01..03 |");
            summary.Add($"| UI Error (x{uiErrors.Length})      | error_01..03 |");
            summary.Add($"| Tower Destroyed (x{towerDestroyed.Length})| explosion_big_01..03 |");

            // 3. Wire card playSfx & unit attackSfx
            AudioClip deploySoft = LoadClip($"{UiSfxDir}/confirm_02.ogg", ref warnings);
            AudioClip deployHeavy = LoadClip($"{UiSfxDir}/confirm_03.ogg", ref warnings);
            AudioClip swordSwing = LoadClip($"{CombatSfxDir}/sword_swing_02.ogg", ref warnings);
            AudioClip arrowArcher = LoadClip($"{CombatSfxDir}/arrow_shot_01.ogg", ref warnings);
            AudioClip arrowTower = LoadClip($"{CombatSfxDir}/arrow_shot_02.ogg", ref warnings);
            AudioClip arrowDrone = LoadClip($"{CombatSfxDir}/arrow_shot_03.ogg", ref warnings);
            AudioClip golemPunch = LoadClip($"{CombatSfxDir}/punch_01.ogg", ref warnings);
            AudioClip fireballSfx = LoadClip($"{MagicSfxDir}/fireball_01.ogg", ref warnings);
            AudioClip healSfx = LoadClip($"{MagicSfxDir}/heal_01.ogg", ref warnings);

            WireUnitCardAudio($"{UnitsDataDir}/Unit_Warrior.asset", deploySoft, swordSwing, ref warnings, summary);
            WireUnitCardAudio($"{UnitsDataDir}/Unit_Archer.asset", deploySoft, arrowArcher, ref warnings, summary);
            WireUnitCardAudio($"{UnitsDataDir}/Unit_Golem.asset", deployHeavy, golemPunch, ref warnings, summary);
            WireUnitCardAudio($"{UnitsDataDir}/Unit_Drone.asset", deploySoft, arrowDrone, ref warnings, summary);
            WireSpellCardAudio($"{SpellsDataDir}/Spell_Fireball.asset", fireballSfx, ref warnings, summary);
            WireSpellCardAudio($"{SpellsDataDir}/Spell_Heal.asset", healSfx, ref warnings, summary);

            // 4. Wire Tower prefabs attackSfx
            WireTowerAudio($"{BuildingsPrefabsDir}/Tower_Side.prefab", arrowTower, ref warnings, summary);
            WireTowerAudio($"{BuildingsPrefabsDir}/Tower_Fortress.prefab", arrowTower, ref warnings, summary);

            // 5. Save assets & Battle.unity
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            string compilationNote = compilations.Count == 0
                ? "None detected (all files are individual clips)."
                : string.Join(", ", compilations);

            string report =
                $"[SetupAudio] Complete ({musicConfigured} music Streaming/Vorbis, {sfxConfigured} SFX DecompressOnLoad/ADPCM, {warnings} warning(s)):\n" +
                $"Possible compilations: {compilationNote}\n" +
                string.Join("\n", summary);

            if (warnings == 0) Debug.Log(report);
            else Debug.LogWarning(report);
        }

        private static void ConfigureAllAudioImporters(
            ref int musicCount,
            ref int sfxCount,
            List<string> compilations,
            ref int warnings)
        {
            string[] guids = AssetDatabase.FindAssets("t:AudioClip", new[] { AudioRoot });

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null)
                {
                    Debug.LogWarning($"[SetupAudio] Missing AudioImporter for '{path}'.");
                    warnings++;
                    continue;
                }

                string fileName = Path.GetFileNameWithoutExtension(path);
                bool isMusic = path.StartsWith($"{AudioRoot}/Music/", StringComparison.OrdinalIgnoreCase)
                               || fileName.IndexOf("loop", StringComparison.OrdinalIgnoreCase) >= 0;

                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                bool changed = false;

                if (isMusic)
                {
                    if (settings.loadType != AudioClipLoadType.Streaming
                        || settings.compressionFormat != AudioCompressionFormat.Vorbis)
                    {
                        settings.loadType = AudioClipLoadType.Streaming;
                        settings.compressionFormat = AudioCompressionFormat.Vorbis;
                        settings.quality = 0.7f;
                        changed = true;
                    }
                    musicCount++;
                }
                else
                {
                    if (settings.loadType != AudioClipLoadType.DecompressOnLoad
                        || settings.compressionFormat != AudioCompressionFormat.ADPCM)
                    {
                        settings.loadType = AudioClipLoadType.DecompressOnLoad;
                        settings.compressionFormat = AudioCompressionFormat.ADPCM;
                        changed = true;
                    }
                    sfxCount++;
                }

                if (changed)
                {
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }

                // Flag suspiciously long SFX or pack-named files as possible multi-sound compilations
                if (!isMusic)
                {
                    AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    bool nameLooksLikePack =
                        fileName.IndexOf("pack", StringComparison.OrdinalIgnoreCase) >= 0
                        || fileName.IndexOf("collection", StringComparison.OrdinalIgnoreCase) >= 0
                        || fileName.IndexOf("compilation", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (nameLooksLikePack || (clip != null && clip.length > 15f))
                    {
                        compilations.Add($"{path} ({(clip != null ? clip.length : 0f):F1}s)");
                    }
                }
            }
        }

        private static void WireUnitCardAudio(
            string assetPath,
            AudioClip playSfx,
            AudioClip attackSfx,
            ref int warnings,
            List<string> summary)
        {
            UnitData card = AssetDatabase.LoadAssetAtPath<UnitData>(assetPath);
            if (card == null)
            {
                Debug.LogWarning($"[SetupAudio] UnitData not found: '{assetPath}'.");
                warnings++;
                return;
            }

            using (var so = new SerializedObject(card))
            {
                so.FindProperty("playSfx").objectReferenceValue = playSfx;
                so.FindProperty("attackSfx").objectReferenceValue = attackSfx;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(card);
            summary.Add($"| {card.name,-18} | play={NameOrMissing(playSfx)}, attack={NameOrMissing(attackSfx)} |");
        }

        private static void WireSpellCardAudio(
            string assetPath,
            AudioClip playSfx,
            ref int warnings,
            List<string> summary)
        {
            SpellData card = AssetDatabase.LoadAssetAtPath<SpellData>(assetPath);
            if (card == null)
            {
                Debug.LogWarning($"[SetupAudio] SpellData not found: '{assetPath}'.");
                warnings++;
                return;
            }

            using (var so = new SerializedObject(card))
            {
                so.FindProperty("playSfx").objectReferenceValue = playSfx;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(card);
            summary.Add($"| {card.name,-18} | cast={NameOrMissing(playSfx)} |");
        }

        private static void WireTowerAudio(
            string prefabPath,
            AudioClip attackSfx,
            ref int warnings,
            List<string> summary)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null)
            {
                Debug.LogWarning($"[SetupAudio] Tower prefab not found: '{prefabPath}'.");
                warnings++;
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (root.TryGetComponent(out Tower tower))
                {
                    using var so = new SerializedObject(tower);
                    so.FindProperty("attackSfx").objectReferenceValue = attackSfx;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    summary.Add($"| {Path.GetFileNameWithoutExtension(prefabPath),-18} | attack={NameOrMissing(attackSfx)} |");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static AudioClip LoadClip(string path, ref int warnings)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null)
            {
                Debug.LogWarning($"[SetupAudio] AudioClip not found: '{path}'.");
                warnings++;
            }
            return clip;
        }

        private static AudioClip[] LoadClips(string[] paths, ref int warnings)
        {
            var list = new List<AudioClip>(paths.Length);
            foreach (string p in paths)
            {
                AudioClip c = LoadClip(p, ref warnings);
                if (c != null) list.Add(c);
            }
            return list.ToArray();
        }

        private static void SetClipArray(SerializedProperty arrayProp, AudioClip[] clips)
        {
            if (arrayProp == null) return;
            arrayProp.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++)
            {
                arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            }
        }

        private static string NameOrMissing(AudioClip clip) => clip != null ? clip.name : "MISSING";
    }
}
