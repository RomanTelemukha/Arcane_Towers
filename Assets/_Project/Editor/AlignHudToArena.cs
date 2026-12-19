using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ArcaneTowers.Editor
{
    /// <summary>
    /// One-shot scene layout tool for 1920x1080 landscape Game view.
    /// Aligns Main Camera, clips River overhang, tucks Tower HP bars inside arena bounds,
    /// and aligns HUDCanvas (Timer, EnergyBar, 4 CardViews, NEXT card) to the exact arena pixel width.
    /// </summary>
    public static class AlignHudToArena
    {
        private const float RefWidth = 1920f;
        private const float RefHeight = 1080f;

        // Vertical screen budget (in 1080p pixels, bottom-up):
        // [0 .. 220]   Bottom HUD (cards + energy bar)
        // [220 .. 1004] Arena (784 px tall -> exact 49 px/world unit for 16-unit arena)
        // [1004 .. 1080] Top Timer band (76 px tall)
        private const float BottomHudHeight = 220f;
        private const float TopBandHeight = 76f;

        private const float EnergyBarHeight = 36f;
        private const float EnergyTopGap = 8f;
        private const float CardsTopGap = 10f;
        private const float CardSpacing = 8f;
        private const float CardHeight = 144f;
        private const float NextCardMargin = 14f;

        private const float TimerWidth = 180f;
        private const float TimerHeight = 52f;

        [MenuItem("Arcane Towers/Align HUD To Arena")]
        public static void Align()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || string.IsNullOrEmpty(scene.path))
            {
                Debug.LogError("[AlignHudToArena] Open Battle.unity before running this tool.");
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) cam = Object.FindAnyObjectByType<Camera>();
            Arena arena = Object.FindAnyObjectByType<Arena>();
            UIManager uiManager = Object.FindAnyObjectByType<UIManager>();

            if (cam == null || arena == null || uiManager == null)
            {
                Debug.LogError("[AlignHudToArena] Missing Main Camera, Arena, or UIManager in the active scene.");
                return;
            }

            // 1. Read exact Arena bounds
            Rect arenaBounds = GetArenaBounds(arena);

            // 2. Frame Main Camera for 1920x1080 landscape
            float arenaPixelHeight = RefHeight - BottomHudHeight - TopBandHeight; // 784 px
            float pixelsPerWorldUnit = arenaPixelHeight / arenaBounds.height;
            float orthoSize = RefHeight / (2f * pixelsPerWorldUnit);

            float arenaCenterScreenY = BottomHudHeight + arenaPixelHeight * 0.5f;
            float screenCenterY = RefHeight * 0.5f;
            float cameraY = arenaBounds.center.y - (arenaCenterScreenY - screenCenterY) / pixelsPerWorldUnit;

            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.transform.position = new Vector3(arenaBounds.center.x, cameraY, -10f);
            EditorUtility.SetDirty(cam);
            EditorUtility.SetDirty(cam.transform);

            // Compute exact arena width on the 1920x1080 Canvas (Match Height = 1.0 keeps this exact at any landscape ratio)
            float arenaPixelWidth = arenaBounds.width * pixelsPerWorldUnit;

            // 3. Clip River sprite width to match arena width exactly
            ClipRiverWidth(arenaBounds.width);

            // 4. Tuck Tower HP bars close to towers and strictly inside arena bounds
            TuckTowerHealthBars(arenaBounds);

            // 5. Align HUDCanvas layout
            UpdateHudCanvas(uiManager, arenaPixelWidth);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            float cardWidth = (arenaPixelWidth - CardSpacing * (CardSystem.HandSize - 1)) / CardSystem.HandSize;
            Debug.Log(
                $"[AlignHudToArena] Saved '{scene.path}'.\n" +
                $"- Arena world bounds: {arenaBounds} -> {arenaPixelWidth:F1} x {arenaPixelHeight:F1} px on {RefWidth}x{RefHeight} Canvas\n" +
                $"- Main Camera: orthoSize = {orthoSize:F4}, pos = ({cam.transform.position.x:F2}, {cam.transform.position.y:F4}, -10)\n" +
                $"- EnergyBar width = {arenaPixelWidth:F1} px | 4 Cards & NEXT size = {cardWidth:F1} x {CardHeight:F0} px (spacing {CardSpacing:F0} px)");
        }

        private static Rect GetArenaBounds(Arena arena)
        {
            using var so = new SerializedObject(arena);
            SerializedProperty prop = so.FindProperty("bounds");
            if (prop != null && prop.propertyType == SerializedPropertyType.Rect && prop.rectValue.width > 0f && prop.rectValue.height > 0f)
            {
                return prop.rectValue;
            }

            Debug.LogWarning("[AlignHudToArena] Could not read Arena.bounds; falling back to (-4.5, -8, 9, 16).");
            return new Rect(-4.5f, -8f, 9f, 16f);
        }

        private static void ClipRiverWidth(float arenaWidth)
        {
            GameObject arenaVisuals = GameObject.Find("ArenaVisuals");
            if (arenaVisuals == null)
            {
                Debug.LogWarning("[AlignHudToArena] 'ArenaVisuals' not found; skipped clipping River.");
                return;
            }

            Transform river = arenaVisuals.transform.Find("River");
            if (river == null)
            {
                Debug.LogWarning("[AlignHudToArena] 'ArenaVisuals/River' not found; skipped clipping River.");
                return;
            }

            Vector3 scale = river.localScale;
            scale.x = arenaWidth;
            river.localScale = scale;
            EditorUtility.SetDirty(river);
        }

        private static void TuckTowerHealthBars(Rect arenaBounds)
        {
            Tower[] towers = Object.FindObjectsByType<Tower>();
            foreach (Tower tower in towers)
            {
                HealthBar hb = tower.GetComponentInChildren<HealthBar>(true);
                if (hb == null) continue;

                bool isFortress = tower.Type == TowerType.Fortress;
                float localY = isFortress ? 0.90f : 0.78f;
                float localScale = isFortress ? 0.98f : 0.92f;

                Transform hbT = hb.transform;
                hbT.localPosition = new Vector3(0f, localY, 0f);
                hbT.localScale = new Vector3(localScale, localScale, 1f);

                // Clamp world Y so bar + HP text never cross arena top/bottom boundaries
                float marginY = 0.42f;
                Vector3 worldPos = hbT.position;
                float clampedY = Mathf.Clamp(worldPos.y, arenaBounds.yMin + marginY, arenaBounds.yMax - marginY);
                if (!Mathf.Approximately(worldPos.y, clampedY))
                {
                    worldPos.y = clampedY;
                    hbT.position = worldPos;
                }

                // Tighten HP text slightly closer to the bar
                Transform hpTextT = hbT.Find("BarRoot/HpText");
                if (hpTextT != null)
                {
                    hpTextT.localPosition = new Vector3(0f, 0.18f, 0f);
                    if (hpTextT.TryGetComponent(out TextMeshPro tmp))
                    {
                        tmp.fontSize = 2.0f;
                        EditorUtility.SetDirty(tmp);
                    }
                    EditorUtility.SetDirty(hpTextT);
                }

                EditorUtility.SetDirty(hbT);
            }
        }

        private static void UpdateHudCanvas(UIManager uiManager, float arenaPixelWidth)
        {
            Transform canvasT = uiManager.transform;

            if (canvasT.TryGetComponent(out CanvasScaler scaler))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 1f;
                EditorUtility.SetDirty(scaler);
            }

            // Top Timer pill strictly above the arena upper limit
            Transform timerPanel = canvasT.Find("TimerPanel");
            if (timerPanel is RectTransform timerRect)
            {
                float topMargin = (TopBandHeight - TimerHeight) * 0.5f;
                timerRect.anchorMin = new Vector2(0.5f, 1f);
                timerRect.anchorMax = new Vector2(0.5f, 1f);
                timerRect.pivot = new Vector2(0.5f, 1f);
                timerRect.anchoredPosition = new Vector2(0f, -topMargin);
                timerRect.sizeDelta = new Vector2(TimerWidth, TimerHeight);
                EditorUtility.SetDirty(timerRect);

                Transform timerTextT = timerPanel.Find("TimerText");
                if (timerTextT != null && timerTextT.TryGetComponent(out TextMeshProUGUI timerTmp))
                {
                    timerTmp.fontSize = 32f;
                    EditorUtility.SetDirty(timerTmp);
                }
            }
            else
            {
                Debug.LogWarning("[AlignHudToArena] 'HUDCanvas/TimerPanel' not found.");
            }

            // Bottom HUD container: hide dark background Image without deleting parent GameObject
            Transform bottomHud = canvasT.Find("BottomHud");
            if (bottomHud is RectTransform bottomRect)
            {
                bottomRect.anchorMin = new Vector2(0f, 0f);
                bottomRect.anchorMax = new Vector2(1f, 0f);
                bottomRect.pivot = new Vector2(0.5f, 0f);
                bottomRect.anchoredPosition = Vector2.zero;
                bottomRect.sizeDelta = new Vector2(0f, BottomHudHeight);
                EditorUtility.SetDirty(bottomRect);

                if (bottomHud.TryGetComponent(out Image bgImg))
                {
                    bgImg.color = new Color(bgImg.color.r, bgImg.color.g, bgImg.color.b, 0f);
                    bgImg.raycastTarget = false;
                    bgImg.enabled = false;
                    EditorUtility.SetDirty(bgImg);
                }
            }
            else
            {
                Debug.LogWarning("[AlignHudToArena] 'HUDCanvas/BottomHud' not found.");
                return;
            }

            // EnergyBar centered directly underneath the arena, exact width = arenaPixelWidth
            float energyTopY = BottomHudHeight - EnergyTopGap;
            Transform energyBg = bottomHud.Find("EnergyBarBg");
            if (energyBg is RectTransform energyRect)
            {
                energyRect.anchorMin = new Vector2(0.5f, 0f);
                energyRect.anchorMax = new Vector2(0.5f, 0f);
                energyRect.pivot = new Vector2(0.5f, 1f);
                energyRect.anchoredPosition = new Vector2(0f, energyTopY);
                energyRect.sizeDelta = new Vector2(arenaPixelWidth, EnergyBarHeight);
                EditorUtility.SetDirty(energyRect);

                Transform energyTextT = energyBg.Find("EnergyText");
                if (energyTextT != null && energyTextT.TryGetComponent(out TextMeshProUGUI energyTmp))
                {
                    energyTmp.fontSize = 22f;
                    EditorUtility.SetDirty(energyTmp);
                }
            }
            else
            {
                Debug.LogWarning("[AlignHudToArena] 'BottomHud/EnergyBarBg' not found.");
            }

            // 4 CardView slots fitting cleanly inside arenaPixelWidth directly below EnergyBar
            float cardsTopY = energyTopY - EnergyBarHeight - CardsTopGap;
            float cardsBottomY = cardsTopY - CardHeight;
            float cardWidth = (arenaPixelWidth - CardSpacing * (CardSystem.HandSize - 1)) / CardSystem.HandSize;

            Transform cardsRow = bottomHud.Find("CardsRow");
            if (cardsRow is RectTransform cardsRect)
            {
                cardsRect.anchorMin = new Vector2(0.5f, 0f);
                cardsRect.anchorMax = new Vector2(0.5f, 0f);
                cardsRect.pivot = new Vector2(0.5f, 0f);
                cardsRect.anchoredPosition = new Vector2(0f, cardsBottomY);
                cardsRect.sizeDelta = new Vector2(arenaPixelWidth, CardHeight);
                EditorUtility.SetDirty(cardsRect);

                if (cardsRow.TryGetComponent(out HorizontalLayoutGroup hlg))
                {
                    hlg.spacing = CardSpacing;
                    hlg.padding = new RectOffset(0, 0, 0, 0);
                    hlg.childAlignment = TextAnchor.MiddleCenter;
                    hlg.childControlWidth = false;
                    hlg.childControlHeight = false;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = false;
                    EditorUtility.SetDirty(hlg);
                }

                for (int i = 0; i < cardsRow.childCount; i++)
                {
                    if (cardsRow.GetChild(i) is RectTransform slotRect)
                    {
                        slotRect.sizeDelta = new Vector2(cardWidth, CardHeight);
                        EditorUtility.SetDirty(slotRect);
                        TuneCardSlotChildren(slotRect);
                    }
                }
            }
            else
            {
                Debug.LogWarning("[AlignHudToArena] 'BottomHud/CardsRow' not found.");
            }

            // NEXT card preview: same size as the other cards, neatly tucked immediately to the right of the arena
            Transform nextPanel = bottomHud.Find("NextCardPanel");
            if (nextPanel is RectTransform nextRect)
            {
                nextRect.anchorMin = new Vector2(0.5f, 0f);
                nextRect.anchorMax = new Vector2(0.5f, 0f);
                nextRect.pivot = new Vector2(0f, 0f);
                nextRect.anchoredPosition = new Vector2(arenaPixelWidth * 0.5f + NextCardMargin, cardsBottomY);
                nextRect.sizeDelta = new Vector2(cardWidth, CardHeight);
                EditorUtility.SetDirty(nextRect);

                Transform nextLabelT = nextPanel.Find("NextLabel");
                if (nextLabelT != null && nextLabelT.TryGetComponent(out TextMeshProUGUI nextTmp))
                {
                    nextTmp.fontSize = 15f;
                    EditorUtility.SetDirty(nextTmp);
                }
            }
            else
            {
                Debug.LogWarning("[AlignHudToArena] 'BottomHud/NextCardPanel' not found.");
            }
        }

        private static void TuneCardSlotChildren(RectTransform slotRect)
        {
            Transform nameT = slotRect.Find("NameText");
            if (nameT != null && nameT.TryGetComponent(out TextMeshProUGUI nameTmp))
            {
                nameTmp.enableAutoSizing = true;
                nameTmp.fontSizeMin = 10f;
                nameTmp.fontSizeMax = 15f;
                nameTmp.fontSize = 15f;
                EditorUtility.SetDirty(nameTmp);
            }

            Transform badgeT = slotRect.Find("CostBadge");
            if (badgeT is RectTransform badgeRect)
            {
                badgeRect.anchoredPosition = new Vector2(16f, -16f);
                badgeRect.sizeDelta = new Vector2(28f, 28f);
                EditorUtility.SetDirty(badgeRect);

                Transform costT = badgeT.Find("CostText");
                if (costT != null && costT.TryGetComponent(out TextMeshProUGUI costTmp))
                {
                    costTmp.fontSize = 17f;
                    EditorUtility.SetDirty(costTmp);
                }
            }
        }
    }
}
