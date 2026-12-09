using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Managers;

namespace UI
{
    public class GameHUD : MonoBehaviour
    {
        public static bool IsModalOpen { get; private set; }

        private const float WideLandscapeAspectThreshold = 1.28f;

        private Canvas mainCanvas;
        private RectTransform safeAreaRoot;
        private RectTransform topBarRect;
        private RectTransform toolbarRect;
        private HorizontalLayoutGroup toolbarHorizontalLayout;
        private VerticalLayoutGroup toolbarVerticalLayout;

        private TextMeshProUGUI movesText;
        private TextMeshProUGUI timerText;

        private GameObject winModalRoot;
        private TextMeshProUGUI winSummaryText;

        private TMP_FontAsset uiFont;
        private int movesCount;
        private float elapsedSeconds;
        private bool timerRunning;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;
        private Rect lastSafeArea = Rect.zero;
        private bool? lastWideMode;

        private void Awake()
        {
            IsModalOpen = false;
        }

        private void Start()
        {
            BuildOrAdaptUI();
            SubscribeEvents();
            ResetStats();
            ApplyResponsiveLayout(force: true);
        }

        private void OnDestroy()
        {
            IsModalOpen = false;
            if (DeckManager.instance != null)
            {
                DeckManager.instance.OnGameReset -= ResetStats;
                DeckManager.instance.OnMoveMade -= HandleMoveMade;
            }

            AutoMoveToFoundation autoMove = Object.FindAnyObjectByType<AutoMoveToFoundation>();
            if (autoMove != null)
            {
                autoMove.OnGameWon -= ShowWinModal;
            }
        }

        private void Update()
        {
            if (timerRunning && !IsModalOpen)
            {
                elapsedSeconds += Time.unscaledDeltaTime;
                UpdateTimerText();
            }

            if (Screen.width != lastScreenWidth ||
                Screen.height != lastScreenHeight ||
                Screen.safeArea != lastSafeArea)
            {
                ApplyResponsiveLayout(force: false);
            }
        }

        private void SubscribeEvents()
        {
            if (DeckManager.instance != null)
            {
                DeckManager.instance.OnGameReset -= ResetStats;
                DeckManager.instance.OnGameReset += ResetStats;
                DeckManager.instance.OnMoveMade -= HandleMoveMade;
                DeckManager.instance.OnMoveMade += HandleMoveMade;
            }

            AutoMoveToFoundation autoMove = Object.FindAnyObjectByType<AutoMoveToFoundation>();
            if (autoMove != null)
            {
                autoMove.OnGameWon -= ShowWinModal;
                autoMove.OnGameWon += ShowWinModal;
            }
        }

        private void BuildOrAdaptUI()
        {
            mainCanvas = Object.FindAnyObjectByType<Canvas>();
            if (mainCanvas == null) return;

            if (mainCanvas.TryGetComponent<CanvasScaler>(out var scaler))
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            TextMeshProUGUI existingTmp = mainCanvas.GetComponentInChildren<TextMeshProUGUI>(true);
            uiFont = existingTmp != null ? existingTmp.font : TMP_Settings.defaultFontAsset;

            Transform existingSafe = mainCanvas.transform.Find("SafeAreaRoot");
            if (existingSafe != null)
            {
                safeAreaRoot = existingSafe.GetComponent<RectTransform>();
            }
            else
            {
                GameObject safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
                safeGo.transform.SetParent(mainCanvas.transform, false);
                safeAreaRoot = safeGo.GetComponent<RectTransform>();
                safeAreaRoot.anchorMin = Vector2.zero;
                safeAreaRoot.anchorMax = Vector2.one;
                safeAreaRoot.offsetMin = Vector2.zero;
                safeAreaRoot.offsetMax = Vector2.zero;
            }

            CreateTopBar();
            AdaptToolbarAndButtons();
            CreateWinModal();
        }

        private void CreateTopBar()
        {
            GameObject topBar = new GameObject("TopStatusBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            topBar.transform.SetParent(safeAreaRoot, false);
            topBarRect = topBar.GetComponent<RectTransform>();
            topBarRect.anchorMin = new Vector2(0f, 1f);
            topBarRect.anchorMax = new Vector2(1f, 1f);
            topBarRect.pivot = new Vector2(0.5f, 1f);
            topBarRect.anchoredPosition = new Vector2(0f, -8f);
            topBarRect.sizeDelta = new Vector2(-32f, 76f);

            UnityEngine.UI.Image bg = topBar.GetComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.02f, 0.16f, 0.10f, 0.55f);
            bg.raycastTarget = false;

            HorizontalLayoutGroup layout = topBar.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 28, 6, 6);
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            movesText = CreateHudText(topBar.transform, "MovesText", "Moves: 0", TextAlignmentOptions.Left);
            timerText = CreateHudText(topBar.transform, "TimerText", "Time: 00:00", TextAlignmentOptions.Right);
        }

        private void AdaptToolbarAndButtons()
        {
            GameObject toolbar = new GameObject("ActionToolbar", typeof(RectTransform));
            toolbar.transform.SetParent(safeAreaRoot, false);
            toolbarRect = toolbar.GetComponent<RectTransform>();

            Transform undoT = mainCanvas.transform.Find("Undo Button");
            Transform hintT = mainCanvas.transform.Find("Hint Button");
            Transform resetT = mainCanvas.transform.Find("Replay Button");

            StyleActionButton(undoT, "Undo", new Color(0.95f, 0.94f, 0.89f, 1f), new Color(0.12f, 0.16f, 0.14f, 1f));
            StyleActionButton(hintT, "Hint", new Color(0.98f, 0.84f, 0.36f, 1f), new Color(0.18f, 0.14f, 0.04f, 1f));
            StyleActionButton(resetT, "New", new Color(0.95f, 0.94f, 0.89f, 1f), new Color(0.12f, 0.16f, 0.14f, 1f));

            if (undoT != null) undoT.SetParent(toolbarRect, false);
            if (hintT != null)
            {
                hintT.gameObject.SetActive(true);
                hintT.SetParent(toolbarRect, false);
            }
            if (resetT != null) resetT.SetParent(toolbarRect, false);
        }

        private void StyleActionButton(Transform btnTransform, string label, Color bgColor, Color textColor)
        {
            if (btnTransform == null) return;

            if (btnTransform.TryGetComponent<UnityEngine.UI.Image>(out var img))
            {
                img.color = bgColor;
            }

            if (!btnTransform.TryGetComponent<LayoutElement>(out var le))
            {
                le = btnTransform.gameObject.AddComponent<LayoutElement>();
            }
            le.flexibleWidth = 1f;
            le.flexibleHeight = 1f;
            le.minWidth = 130f;
            le.minHeight = 82f;

            TextMeshProUGUI tmp = btnTransform.GetComponentInChildren<TextMeshProUGUI>(true);
            if (tmp != null)
            {
                tmp.text = label;
                tmp.color = textColor;
                tmp.fontSize = 34f;
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 20f;
                tmp.fontSizeMax = 36f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
            }
        }

        private void CreateWinModal()
        {
            winModalRoot = new GameObject("WinModal", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            winModalRoot.transform.SetParent(mainCanvas.transform, false);
            RectTransform modalRect = winModalRoot.GetComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.offsetMin = Vector2.zero;
            modalRect.offsetMax = Vector2.zero;
            winModalRoot.GetComponent<UnityEngine.UI.Image>().color = new Color(0f, 0f, 0f, 0.65f);

            GameObject cardPanel = new GameObject("WinCard", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            cardPanel.transform.SetParent(winModalRoot.transform, false);
            RectTransform cardRect = cardPanel.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(680f, 440f);
            cardPanel.GetComponent<UnityEngine.UI.Image>().color = new Color(0.08f, 0.36f, 0.24f, 0.98f);

            VerticalLayoutGroup vLayout = cardPanel.AddComponent<VerticalLayoutGroup>();
            vLayout.padding = new RectOffset(40, 40, 44, 44);
            vLayout.spacing = 24f;
            vLayout.childAlignment = TextAnchor.MiddleCenter;
            vLayout.childControlWidth = true;
            vLayout.childControlHeight = false;
            vLayout.childForceExpandWidth = true;

            TextMeshProUGUI title = CreateHudText(cardPanel.transform, "WinTitle", "YOU WIN!", TextAlignmentOptions.Center);
            title.fontSize = 58f;
            title.fontStyle = FontStyles.Bold;
            title.color = new Color(1f, 0.88f, 0.35f, 1f);
            AddFixedLayoutHeight(title.gameObject, 84f);

            winSummaryText = CreateHudText(cardPanel.transform, "WinSummary", "Moves: 0   Time: 00:00", TextAlignmentOptions.Center);
            winSummaryText.fontSize = 36f;
            AddFixedLayoutHeight(winSummaryText.gameObject, 70f);

            GameObject playAgainGo = new GameObject("PlayAgainButton", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            playAgainGo.transform.SetParent(cardPanel.transform, false);
            playAgainGo.GetComponent<UnityEngine.UI.Image>().color = new Color(0.98f, 0.84f, 0.36f, 1f);
            AddFixedLayoutHeight(playAgainGo, 108f);

            TextMeshProUGUI playAgainLabel = CreateHudText(playAgainGo.transform, "Label", "Play Again", TextAlignmentOptions.Center);
            playAgainLabel.color = new Color(0.14f, 0.12f, 0.04f, 1f);
            playAgainLabel.fontSize = 40f;
            playAgainLabel.fontStyle = FontStyles.Bold;
            RectTransform labelRect = playAgainLabel.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            UnityEngine.UI.Button playAgainBtn = playAgainGo.GetComponent<UnityEngine.UI.Button>();
            playAgainBtn.onClick.AddListener(() =>
            {
                HideWinModal();
                DeckManager.instance?.ResetGame();
            });

            winModalRoot.SetActive(false);
        }

        private TextMeshProUGUI CreateHudText(Transform parent, string name, string initialText, TextAlignmentOptions alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
            if (uiFont != null) tmp.font = uiFont;
            tmp.text = initialText;
            tmp.fontSize = 32f;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 20f;
            tmp.fontSizeMax = 42f;
            tmp.color = Color.white;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void AddFixedLayoutHeight(GameObject target, float height)
        {
            LayoutElement le = target.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
        }

        private void ApplyResponsiveLayout(bool force)
        {
            if (mainCanvas == null || safeAreaRoot == null || Screen.width <= 0 || Screen.height <= 0) return;

            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            lastSafeArea = Screen.safeArea;

            Vector2 anchorMin = lastSafeArea.position;
            Vector2 anchorMax = lastSafeArea.position + lastSafeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;
            safeAreaRoot.anchorMin = anchorMin;
            safeAreaRoot.anchorMax = anchorMax;
            safeAreaRoot.offsetMin = Vector2.zero;
            safeAreaRoot.offsetMax = Vector2.zero;

            float aspect = (float)Screen.width / Screen.height;
            bool isWideLandscape = aspect >= WideLandscapeAspectThreshold;

            if (!force && lastWideMode.HasValue && lastWideMode.Value == isWideLandscape) return;
            lastWideMode = isWideLandscape;

            if (toolbarRect == null) return;

            if (toolbarHorizontalLayout != null) DestroyImmediate(toolbarHorizontalLayout);
            if (toolbarVerticalLayout != null) DestroyImmediate(toolbarVerticalLayout);
            toolbarHorizontalLayout = null;
            toolbarVerticalLayout = null;

            if (isWideLandscape)
            {
                toolbarRect.anchorMin = new Vector2(1f, 0.5f);
                toolbarRect.anchorMax = new Vector2(1f, 0.5f);
                toolbarRect.pivot = new Vector2(1f, 0.5f);
                toolbarRect.anchoredPosition = new Vector2(-24f, -20f);
                toolbarRect.sizeDelta = new Vector2(210f, 380f);

                toolbarVerticalLayout = toolbarRect.gameObject.AddComponent<VerticalLayoutGroup>();
                toolbarVerticalLayout.spacing = 20f;
                toolbarVerticalLayout.padding = new RectOffset(8, 8, 8, 8);
                toolbarVerticalLayout.childAlignment = TextAnchor.MiddleCenter;
                toolbarVerticalLayout.childControlWidth = true;
                toolbarVerticalLayout.childControlHeight = true;
                toolbarVerticalLayout.childForceExpandWidth = true;
                toolbarVerticalLayout.childForceExpandHeight = true;

                if (topBarRect != null)
                {
                    topBarRect.sizeDelta = new Vector2(-48f, 64f);
                }
            }
            else
            {
                toolbarRect.anchorMin = new Vector2(0f, 0f);
                toolbarRect.anchorMax = new Vector2(1f, 0f);
                toolbarRect.pivot = new Vector2(0.5f, 0f);
                toolbarRect.anchoredPosition = new Vector2(0f, 18f);
                toolbarRect.sizeDelta = new Vector2(-48f, 112f);

                toolbarHorizontalLayout = toolbarRect.gameObject.AddComponent<HorizontalLayoutGroup>();
                toolbarHorizontalLayout.spacing = 24f;
                toolbarHorizontalLayout.padding = new RectOffset(8, 8, 8, 8);
                toolbarHorizontalLayout.childAlignment = TextAnchor.MiddleCenter;
                toolbarHorizontalLayout.childControlWidth = true;
                toolbarHorizontalLayout.childControlHeight = true;
                toolbarHorizontalLayout.childForceExpandWidth = true;
                toolbarHorizontalLayout.childForceExpandHeight = true;

                if (topBarRect != null)
                {
                    topBarRect.sizeDelta = new Vector2(-32f, 76f);
                }
            }
        }

        private void HandleMoveMade()
        {
            if (!timerRunning) timerRunning = true;
            movesCount++;
            UpdateMovesText();
        }

        private void ResetStats()
        {
            movesCount = 0;
            elapsedSeconds = 0f;
            timerRunning = false;
            HideWinModal();
            UpdateMovesText();
            UpdateTimerText();
        }

        private void UpdateMovesText()
        {
            if (movesText != null)
            {
                movesText.text = $"Moves: {movesCount}";
            }
        }

        private void UpdateTimerText()
        {
            if (timerText == null) return;
            int totalSeconds = Mathf.FloorToInt(elapsedSeconds);
            int mins = totalSeconds / 60;
            int secs = totalSeconds % 60;
            timerText.text = $"Time: {mins:00}:{secs:00}";
        }

        public void ShowWinModal()
        {
            timerRunning = false;
            IsModalOpen = true;
            if (winSummaryText != null)
            {
                int totalSeconds = Mathf.FloorToInt(elapsedSeconds);
                int mins = totalSeconds / 60;
                int secs = totalSeconds % 60;
                winSummaryText.text = $"Moves: {movesCount}  |  Time: {mins:00}:{secs:00}";
            }
            if (winModalRoot != null)
            {
                winModalRoot.SetActive(true);
            }
        }

        public void HideWinModal()
        {
            IsModalOpen = false;
            if (winModalRoot != null)
            {
                winModalRoot.SetActive(false);
            }
        }
    }
}
