using UnityEngine;
using Core;
using Managers;

namespace UI
{
    public class ResponsiveLayoutManager : MonoBehaviour
    {
        private const float BoardCenterX = 0.0f;
        private const float BoardWidth = 5.95f;
        private const float BoardTopY = 5.48f;
        private const float DefaultBoardBottomY = -1.25f;
        private const float WideLandscapeAspectThreshold = 1.28f;

        private Camera mainCamera;
        private Transform tableBaseTransform;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea = Rect.zero;
        private float lastLowestCardY = float.MaxValue;
        private float nextCardScanTime;

        private static readonly Color FeltGreenColor = new Color(0.080f, 0.565f, 0.365f, 1f);

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
#else
            Application.targetFrameRate = 60;
#endif
            mainCamera = Camera.main;
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = FeltGreenColor;
                mainCamera.orthographic = true;
            }

            GameObject baseObj = GameObject.Find("Base");
            if (baseObj != null)
            {
                tableBaseTransform = baseObj.transform;
                if (baseObj.TryGetComponent<SpriteRenderer>(out var baseRenderer))
                {
                    baseRenderer.color = FeltGreenColor;
                    baseRenderer.sortingOrder = -10;
                }
            }
        }

        private void Start()
        {
            UpdateLayout(force: true);
        }

        private void LateUpdate()
        {
            bool screenChanged = Screen.width != lastScreenWidth ||
                                 Screen.height != lastScreenHeight ||
                                 Screen.safeArea != lastSafeArea;

            if (screenChanged || Time.unscaledTime >= nextCardScanTime)
            {
                nextCardScanTime = Time.unscaledTime + 0.15f;
                float lowestY = ComputeLowestTableauCardY();
                if (screenChanged || Mathf.Abs(lowestY - lastLowestCardY) > 0.05f)
                {
                    lastLowestCardY = lowestY;
                    UpdateLayout(force: true);
                }
            }
        }

        public void UpdateLayout(bool force = false)
        {
            if (mainCamera == null) mainCamera = Camera.main;
            if (mainCamera == null || Screen.width <= 0 || Screen.height <= 0) return;

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastSafeArea = Screen.safeArea;

            float aspect = (float)Screen.width / Screen.height;
            bool isWideLandscape = aspect >= WideLandscapeAspectThreshold;

            float safeLeft = Mathf.Clamp01(lastSafeArea.xMin / Screen.width);
            float safeRight = Mathf.Clamp01((Screen.width - lastSafeArea.xMax) / Screen.width);
            float safeBottom = Mathf.Clamp01(lastSafeArea.yMin / Screen.height);
            float safeTop = Mathf.Clamp01((Screen.height - lastSafeArea.yMax) / Screen.height);

            float leftReserve = safeLeft;
            float rightReserve = safeRight + (isWideLandscape ? 0.15f : 0f);
            float topReserve = safeTop + (isWideLandscape ? 0.055f : 0.065f);
            float bottomReserve = safeBottom + (isWideLandscape ? 0.03f : 0.115f);

            float availW = Mathf.Max(0.35f, 1f - leftReserve - rightReserve);
            float availH = Mathf.Max(0.35f, 1f - topReserve - bottomReserve);

            if (lastLowestCardY > 100f) lastLowestCardY = ComputeLowestTableauCardY();
            float boardBottomY = Mathf.Min(DefaultBoardBottomY, lastLowestCardY - 0.78f);
            float boardHeight = Mathf.Max(5.5f, BoardTopY - boardBottomY);
            float boardCenterY = (BoardTopY + boardBottomY) * 0.5f;

            float orthoFromWidth = BoardWidth / (2f * aspect * availW);
            float orthoFromHeight = boardHeight / (2f * availH);
            float orthoSize = Mathf.Max(orthoFromWidth, orthoFromHeight);

            mainCamera.orthographicSize = orthoSize;

            float camX = BoardCenterX + orthoSize * aspect * (rightReserve - leftReserve);
            float camY = boardCenterY + orthoSize * (topReserve - bottomReserve);
            mainCamera.transform.position = new Vector3(camX, camY, -8f);

            if (tableBaseTransform != null)
            {
                float worldHeight = orthoSize * 2f + 2f;
                float worldWidth = worldHeight * aspect + 2f;
                tableBaseTransform.position = new Vector3(camX, camY, 1f);
                tableBaseTransform.localScale = new Vector3(worldWidth, worldHeight, 1f);
            }
        }

        private static float ComputeLowestTableauCardY()
        {
            float lowestY = 1.5f;
            if (DeckManager.instance == null || DeckManager.instance.tableauPiles == null)
            {
                return lowestY;
            }

            foreach (Transform col in DeckManager.instance.tableauPiles)
            {
                if (col == null) continue;
                for (int i = col.childCount - 1; i >= 0; i--)
                {
                    Transform child = col.GetChild(i);
                    if (child.TryGetComponent<Card>(out _))
                    {
                        lowestY = Mathf.Min(lowestY, child.position.y);
                        break;
                    }
                }
            }
            return lowestY;
        }
    }
}
