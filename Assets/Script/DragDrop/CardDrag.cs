using UnityEngine;
using Core;
using Managers;
using Zones;
using DragDrop.Helper;
using UI;

namespace DragDrop
{
    [RequireComponent(typeof(Card))]
    public class CardDrag : MonoBehaviour, IDraggable
    {
        private static int s_LastProcessedFrame = -1;
        private static CardDrag s_ActiveDrag;
        private static int s_ActivePointerId = int.MinValue;
        private static bool s_PendingStockClick;
        private static Vector2 s_StockPressWorldPos;
        private static Card s_LastTappedCard;
        private static float s_LastTapTime = -10f;

        private Vector3 offset;
        private Transform originalParent;
        private Transform[] draggedStack;
        private Vector3[] originalLocalPositions;
        private int[] originalSortingOrders;
        private int[] originalSiblingIndexes;
        private Vector2 dragStartWorldPos;
        private float dragStartTime;

        private void OnDestroy()
        {
            if (s_ActiveDrag == this)
            {
                s_ActiveDrag = null;
                s_ActivePointerId = int.MinValue;
            }
        }

        private void Update()
        {
            if (Time.frameCount == s_LastProcessedFrame) return;
            s_LastProcessedFrame = Time.frameCount;

            if (AutoMoveToFoundation.IsBusy || GameHUD.IsModalOpen)
            {
                CancelActiveDrag();
                s_PendingStockClick = false;
                return;
            }

            Camera cam = Camera.main;
            if (cam == null) return;

            if (!PointerInputHelper.TryGetPointerEvent(out int pointerId, out Vector2 screenPos, out TouchPhase phase))
            {
                return;
            }

            Vector3 pointerWorld = cam.ScreenToWorldPoint(screenPos);
            pointerWorld.z = 0f;

            switch (phase)
            {
                case TouchPhase.Began:
                    HandlePointerBegan(pointerId, screenPos, pointerWorld);
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    if (s_ActiveDrag != null && pointerId == s_ActivePointerId)
                    {
                        s_ActiveDrag.DragMove(pointerWorld);
                    }
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    HandlePointerEnded(pointerId, pointerWorld, phase == TouchPhase.Canceled);
                    break;
            }
        }

        private static void HandlePointerBegan(int pointerId, Vector2 screenPos, Vector3 pointerWorld)
        {
            if (PointerInputHelper.IsScreenPointOverUI(screenPos)) return;

            Card pickedCard = PointerInputHelper.PickTopmostFaceUpCard(pointerWorld);
            if (pickedCard != null && pickedCard.TryGetComponent<CardDrag>(out var cardDrag))
            {
                cardDrag.TryStartDrag(pointerId, pointerWorld, pickedCard);
                return;
            }

            if (IsPointOverStockPile(pointerWorld))
            {
                s_PendingStockClick = true;
                s_ActivePointerId = pointerId;
                s_StockPressWorldPos = pointerWorld;
            }
        }

        private static void HandlePointerEnded(int pointerId, Vector3 pointerWorld, bool isCanceled)
        {
            if (s_PendingStockClick && pointerId == s_ActivePointerId)
            {
                s_PendingStockClick = false;
                s_ActivePointerId = int.MinValue;

                if (!isCanceled && Vector2.Distance(s_StockPressWorldPos, pointerWorld) <= 0.65f)
                {
                    DeckManager.instance?.OnStockPileClicked();
                }
                return;
            }

            if (s_ActiveDrag != null && pointerId == s_ActivePointerId)
            {
                CardDrag drag = s_ActiveDrag;
                s_ActiveDrag = null;
                s_ActivePointerId = int.MinValue;
                drag.EndDrag(pointerWorld, isCanceled);
            }
        }

        private static void CancelActiveDrag()
        {
            if (s_ActiveDrag != null)
            {
                s_ActiveDrag.ReturnToOriginalPosition();
                s_ActiveDrag = null;
                s_ActivePointerId = int.MinValue;
            }
        }

        private static bool IsPointOverStockPile(Vector2 worldPos)
        {
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && hits[i].TryGetComponent<StockPileClick>(out _))
                {
                    return true;
                }
            }
            return false;
        }

        private void TryStartDrag(int pointerId, Vector3 pointerWorldPos, Card card)
        {
            originalParent = transform.parent;
            draggedStack = DragStackHelper.GetDraggedStack(transform, originalParent, card);
            if (draggedStack == null || draggedStack.Length == 0) return;

            s_ActiveDrag = this;
            s_ActivePointerId = pointerId;
            dragStartWorldPos = pointerWorldPos;
            dragStartTime = Time.unscaledTime;

            originalLocalPositions = PositionHelper.RecordLocalPositions(draggedStack);
            originalSortingOrders = SortingOrderHelper.RecordSortingOrders(draggedStack);
            originalSiblingIndexes = PositionHelper.RecordSiblingIndexes(draggedStack);
            offset = PositionHelper.CalculateOffset(transform.position, pointerWorldPos);
            SortingOrderHelper.BringToFront(draggedStack);
        }

        private void DragMove(Vector3 pointerWorldPos)
        {
            if (draggedStack == null || draggedStack.Length == 0) return;
            Vector3 basePosition = pointerWorldPos + offset;
            PositionHelper.MoveStack(draggedStack, basePosition);
        }

        private void EndDrag(Vector3 pointerWorldPos, bool isCanceled)
        {
            if (draggedStack == null || draggedStack.Length == 0) return;

            if (isCanceled)
            {
                ReturnToOriginalPosition();
                return;
            }

            Card currentCard = draggedStack[0].GetComponent<Card>();
            float pointerTravel = Vector2.Distance(dragStartWorldPos, pointerWorldPos);
            float duration = Time.unscaledTime - dragStartTime;

            if (pointerTravel < 0.15f && duration < 0.30f)
            {
                bool isDoubleTap = (s_LastTappedCard == currentCard) && (Time.unscaledTime - s_LastTapTime <= 0.40f);
                s_LastTappedCard = currentCard;
                s_LastTapTime = Time.unscaledTime;

                ReturnToOriginalPosition();
                if (isDoubleTap)
                {
                    s_LastTappedCard = null;
                    TryQuickMove(currentCard);
                }
                return;
            }

            s_LastTappedCard = null;
            Vector2 dropCenter = draggedStack[0].position;
            Transform dropZone = DropZoneDetector.GetValidDropZone(
                dropCenter,
                originalParent,
                currentCard,
                draggedStack.Length,
                out string zoneType);

            if (dropZone == null)
            {
                ReturnToOriginalPosition();
                return;
            }

            Card topCard = DropZoneHelper.GetTopCard(dropZone);
            bool isValid = RuleManager.instance != null &&
                           RuleManager.instance.ValidateMove(currentCard, topCard, zoneType, draggedStack.Length);

            if (isValid)
            {
                ExecuteValidDrop(dropZone, zoneType);
            }
            else
            {
                ReturnToOriginalPosition();
            }
        }

        private void TryQuickMove(Card currentCard)
        {
            if (DeckManager.instance == null || RuleManager.instance == null || currentCard == null) return;

            if (draggedStack.Length == 1 && DeckManager.instance.foundationPiles != null)
            {
                foreach (Transform foundation in DeckManager.instance.foundationPiles)
                {
                    if (foundation == null || foundation == originalParent) continue;
                    Card top = DropZoneHelper.GetTopCard(foundation);
                    if (RuleManager.instance.IsValidFoundationDrop(currentCard, top))
                    {
                        ExecuteValidDrop(foundation, "Foundation");
                        return;
                    }
                }
            }

            if (DeckManager.instance.tableauPiles != null)
            {
                foreach (Transform tableau in DeckManager.instance.tableauPiles)
                {
                    if (tableau == null || tableau == originalParent) continue;
                    Card top = DropZoneHelper.GetTopCard(tableau);
                    if (top == null && originalSiblingIndexes[0] == 0 &&
                        DropZoneHelper.GetPileType(originalParent) == "Tableau")
                    {
                        continue;
                    }

                    if (RuleManager.instance.IsValidTableauDrop(currentCard, top))
                    {
                        ExecuteValidDrop(tableau, "Tableau");
                        return;
                    }
                }
            }
        }

        private void ExecuteValidDrop(Transform dropZone, string zoneType)
        {
            DropZoneHelper.Drop(draggedStack, dropZone, zoneType);
            Card flippedCard = DropZoneHelper.TryFlipLastCard(originalParent);

            UndoManager.Instance?.RecordMove(
                draggedStack,
                originalParent,
                dropZone,
                originalLocalPositions,
                originalSortingOrders,
                originalSiblingIndexes,
                flippedCard);

            DeckManager.instance?.NotifyMoveMade();

            AutoMoveToFoundation autoMove = Object.FindAnyObjectByType<AutoMoveToFoundation>();
            if (autoMove != null)
            {
                autoMove.CheckWinCondition();
                autoMove.TryAutoComplete();
            }
        }

        private void ReturnToOriginalPosition()
        {
            if (draggedStack == null) return;

            for (int i = 0; i < draggedStack.Length; i++)
            {
                Transform card = draggedStack[i];
                if (card == null) continue;
                card.SetParent(originalParent, false);
                card.localPosition = originalLocalPositions[i];
                card.SetSiblingIndex(originalSiblingIndexes[i]);
            }
            SortingOrderHelper.ApplySortingOrders(draggedStack, originalSortingOrders);
            DropZoneHelper.RefreshPile(originalParent, DropZoneHelper.GetPileType(originalParent));
        }
    }
}
