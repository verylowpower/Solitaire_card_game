using UnityEngine;
using Core;
using Zones;

namespace DragDrop.Helper
{
    public static class DragStackHelper
    {
        public static Transform[] GetDraggedStack(Transform cardTransform, Transform parent, Card card)
        {
            if (cardTransform == null || parent == null || card == null || !card.IsFaceUp) return null;

            string pileType = DropZoneHelper.GetPileType(parent);
            if (pileType == "Waste" || pileType == "Foundation")
            {
                Card topCard = DropZoneHelper.GetTopCard(parent);
                if (topCard == null || topCard.transform != cardTransform)
                {
                    return null;
                }

                card.WasMovedFromWaste = (pileType == "Waste");
                return new[] { cardTransform };
            }

            if (pileType == "Stock")
            {
                return null;
            }

            int index = cardTransform.GetSiblingIndex();
            int count = parent.childCount;
            var stackList = new System.Collections.Generic.List<Transform>(count - index);

            for (int i = index; i < count; i++)
            {
                Transform child = parent.GetChild(i);
                if (!child.TryGetComponent<Card>(out var childCard)) continue;
                if (!childCard.IsFaceUp) return null;
                childCard.WasMovedFromWaste = false;
                stackList.Add(child);
            }

            return stackList.Count > 0 ? stackList.ToArray() : null;
        }
    }
}
