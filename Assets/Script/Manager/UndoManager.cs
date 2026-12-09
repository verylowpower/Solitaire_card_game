using System.Collections.Generic;
using UnityEngine;
using Core;
using Undo;

namespace Managers
{
    public class UndoManager : MonoBehaviour
    {
        public static UndoManager Instance;
        public Stack<IUndoAction> _undoStack = new();

        public Transform stockPileTransform;
        public Transform wastePileTransform;

        private void Awake()
        {
            Instance = this;
        }

        public void RecordMove(
            Transform[] cards,
            Transform fromParent,
            Transform toParent,
            Vector3[] originalPositions,
            int[] originalSortingOrders,
            int[] originalSiblingIndexes,
            Card flippedCard)
        {
            bool[] faceUp = new bool[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                var card = cards[i].GetComponent<Card>();
                faceUp[i] = card != null && card.IsFaceUp;
            }

            _undoStack.Push(new UndoActionMove(
                cards,
                fromParent,
                toParent,
                originalPositions,
                faceUp,
                originalSiblingIndexes,
                originalSortingOrders,
                flippedCard));
        }

        public void RecordFlipStock(Card card)
        {
            _undoStack.Push(new UndoActionFlipStock(card, stockPileTransform, wastePileTransform));
        }

        public void RecordRecycleStock(List<Card> recycledCards)
        {
            _undoStack.Push(new UndoActionRecycleStock(recycledCards, stockPileTransform, wastePileTransform));
        }

        public void Undo()
        {
            if (AutoMoveToFoundation.IsBusy) return;
            if (_undoStack.Count == 0) return;
            _undoStack.Pop().Undo();
        }
    }
}
