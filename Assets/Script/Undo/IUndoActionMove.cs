using UnityEngine;
using Core;
using Zones;

namespace Undo
{
    public class UndoActionMove : IUndoAction
    {
        private readonly Transform[] _cards;
        private readonly Transform _fromParent;
        private readonly Transform _toParent;
        private readonly Vector3[] _originalPositions;
        private readonly bool[] _originalFaceUp;
        private readonly int[] _originalSiblingIndexes;
        private readonly int[] _originalSortingOrders;
        private readonly Card _flippedCard;

        public UndoActionMove(
            Transform[] cards,
            Transform fromParent,
            Transform toParent,
            Vector3[] originalPositions,
            bool[] originalFaceUp,
            int[] originalSiblingIndexes,
            int[] originalSortingOrders,
            Card flippedCard)
        {
            _cards = cards;
            _fromParent = fromParent;
            _toParent = toParent;
            _originalPositions = originalPositions;
            _originalFaceUp = originalFaceUp;
            _originalSiblingIndexes = originalSiblingIndexes;
            _originalSortingOrders = originalSortingOrders;
            _flippedCard = flippedCard;
        }

        public void Undo()
        {
            if (_flippedCard != null)
            {
                _flippedCard.SetFaceUp(false);
                var col = _flippedCard.GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
            }

            if (_cards != null && _fromParent != null)
            {
                for (int i = 0; i < _cards.Length; i++)
                {
                    Transform card = _cards[i];
                    if (card == null) continue;

                    card.SetParent(_fromParent, false);
                    card.localPosition = _originalPositions[i];
                    card.SetSiblingIndex(_originalSiblingIndexes[i]);

                    if (card.TryGetComponent<Card>(out var cardComp))
                    {
                        cardComp.SetFaceUp(_originalFaceUp[i]);
                    }

                    if (card.TryGetComponent<SpriteRenderer>(out var sr))
                    {
                        sr.sortingOrder = _originalSortingOrders[i];
                    }
                }
            }

            if (_fromParent != null)
            {
                DropZoneHelper.RefreshPile(_fromParent, DropZoneHelper.GetPileType(_fromParent));
            }

            if (_toParent != null && _toParent != _fromParent)
            {
                DropZoneHelper.RefreshPile(_toParent, DropZoneHelper.GetPileType(_toParent));
            }
        }
    }
}
