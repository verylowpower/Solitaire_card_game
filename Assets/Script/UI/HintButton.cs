using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Core;
using Hint;
using Managers;
using Zones;

namespace UI
{
    [RequireComponent(typeof(Button))]
    public class HintButton : MonoBehaviour
    {
        private Button hintButton;
        private HintManager hintManager;
        private readonly List<GameObject> activeHighlights = new();

        [SerializeField] private GameObject cardHighlightPrefab;
        [SerializeField] private GameObject zoneHighlightPrefab;

        private void Awake()
        {
            hintButton = GetComponent<Button>();
            hintManager = new HintManager(new DropZoneHintProvider());
            if (hintButton.onClick.GetPersistentEventCount() == 0)
            {
                hintButton.onClick.AddListener(OnHintClicked);
            }
        }

        public void OnHintClicked()
        {
            if (AutoMoveToFoundation.IsBusy || GameHUD.IsModalOpen || DeckManager.instance == null) return;

            ClearHighlights();

            List<Transform> foundationZones = GetFoundationZones();
            List<Transform> tableauZones = GetTableauZones();

            // 1. Check Waste top card -> Foundation, then Tableau top cards -> Foundation
            Card wasteTop = DropZoneHelper.GetTopCard(DeckManager.instance.wastePilePosition);
            if (wasteTop != null && TryShowHintForCard(wasteTop, foundationZones)) return;

            foreach (Transform col in tableauZones)
            {
                Card top = DropZoneHelper.GetTopCard(col);
                if (top != null && top.IsFaceUp && TryShowHintForCard(top, foundationZones)) return;
            }

            // 2. Check Tableau stack roots (deepest face-up card in each column) -> Tableau
            foreach (Transform col in tableauZones)
            {
                Card rootFaceUp = GetDeepestFaceUpCard(col);
                if (rootFaceUp != null && TryShowHintForCard(rootFaceUp, tableauZones)) return;
            }

            // 3. Check Waste top card -> Tableau
            if (wasteTop != null && TryShowHintForCard(wasteTop, tableauZones)) return;

            // 4. Fallback: suggest drawing or recycling from Stock
            if (DeckManager.instance.StockCount > 0 || DeckManager.instance.WasteCount > 0)
            {
                if (DeckManager.instance.stockPilePosition != null)
                {
                    SpawnHighlight(cardHighlightPrefab, DeckManager.instance.stockPilePosition.position);
                }
            }
        }

        private bool TryShowHintForCard(Card card, List<Transform> targetZones)
        {
            Transform hintZone = hintManager.GetHint(card, targetZones);
            if (hintZone == null) return false;

            SpawnHighlight(cardHighlightPrefab, card.transform.position);

            Vector3 zonePos = hintZone.position;
            if (DropZoneHelper.GetPileType(hintZone) == "Tableau")
            {
                Card targetTop = DropZoneHelper.GetTopCard(hintZone);
                if (targetTop != null) zonePos = targetTop.transform.position;
            }

            SpawnHighlight(zoneHighlightPrefab, zonePos);
            return true;
        }

        private static Card GetDeepestFaceUpCard(Transform column)
        {
            if (column == null) return null;
            for (int i = 0; i < column.childCount; i++)
            {
                if (column.GetChild(i).TryGetComponent<Card>(out var card) && card.IsFaceUp)
                {
                    return card;
                }
            }
            return null;
        }

        private static List<Transform> GetFoundationZones()
        {
            var zones = new List<Transform>();
            if (DeckManager.instance != null && DeckManager.instance.foundationPiles != null)
            {
                foreach (Transform t in DeckManager.instance.foundationPiles)
                {
                    if (t != null) zones.Add(t);
                }
            }
            return zones;
        }

        private static List<Transform> GetTableauZones()
        {
            var zones = new List<Transform>();
            if (DeckManager.instance != null && DeckManager.instance.tableauPiles != null)
            {
                foreach (Transform t in DeckManager.instance.tableauPiles)
                {
                    if (t != null) zones.Add(t);
                }
            }
            return zones;
        }

        private void SpawnHighlight(GameObject prefab, Vector3 worldPos)
        {
            if (prefab == null) return;
            GameObject instance = Instantiate(prefab, new Vector3(worldPos.x, worldPos.y, 0f), Quaternion.identity);
            instance.transform.localScale = new Vector3(0.84f, 1.36f, 1f);
            if (instance.TryGetComponent<SpriteRenderer>(out var sr))
            {
                sr.sortingOrder = 400;
            }
            activeHighlights.Add(instance);
        }

        public void ClearHighlights()
        {
            for (int i = 0; i < activeHighlights.Count; i++)
            {
                if (activeHighlights[i] != null)
                {
                    Destroy(activeHighlights[i]);
                }
            }
            activeHighlights.Clear();
        }
    }
}
