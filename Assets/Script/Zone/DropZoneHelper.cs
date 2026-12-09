using UnityEngine;
using Core;
using DragDrop.Helper;
using Managers;

namespace Zones
{
    public static class DropZoneHelper
    {
        public const int BaseCardSortingOrder = 10;
        public const float TableauCardSpacingY = 0.22f;

        /// <summary>
        /// Resolves a drop zone Transform to its actual card container parent
        /// (handles Drop Zone tracker objects with TableauDropZoneUpdater).
        /// </summary>
        public static Transform ResolveZone(Transform zone)
        {
            if (zone == null) return null;
            if (zone.TryGetComponent<TableauDropZoneUpdater>(out var updater) && updater.columnParent != null)
            {
                return updater.columnParent;
            }
            return zone;
        }

        public static string GetPileType(Transform pile)
        {
            pile = ResolveZone(pile);
            if (pile == null) return "";

            if (DeckManager.instance != null)
            {
                if (pile == DeckManager.instance.stockPilePosition) return "Stock";
                if (pile == DeckManager.instance.wastePilePosition) return "Waste";

                if (DeckManager.instance.foundationPiles != null)
                {
                    foreach (Transform f in DeckManager.instance.foundationPiles)
                    {
                        if (pile == f) return "Foundation";
                    }
                }

                if (DeckManager.instance.tableauPiles != null)
                {
                    foreach (Transform t in DeckManager.instance.tableauPiles)
                    {
                        if (pile == t) return "Tableau";
                    }
                }
            }

            if (pile.CompareTag("Foundation")) return "Foundation";
            if (pile.name.Contains("Waste")) return "Waste";
            if (pile.name.Contains("Stock")) return "Stock";
            return "Tableau";
        }

        public static Card GetTopCard(Transform dropZone)
        {
            dropZone = ResolveZone(dropZone);
            if (dropZone == null || dropZone.childCount == 0) return null;

            for (int i = dropZone.childCount - 1; i >= 0; i--)
            {
                if (dropZone.GetChild(i).TryGetComponent<Card>(out var card))
                {
                    return card;
                }
            }
            return null;
        }

        public static void Drop(Transform[] stack, Transform dropZone, string zoneType)
        {
            dropZone = ResolveZone(dropZone);
            if (dropZone == null || stack == null || stack.Length == 0) return;

            for (int i = 0; i < stack.Length; i++)
            {
                Transform cardTransform = stack[i];
                if (cardTransform == null) continue;
                cardTransform.SetParent(dropZone, false);
                cardTransform.SetAsLastSibling();
            }

            RefreshPile(dropZone, string.IsNullOrEmpty(zoneType) ? GetPileType(dropZone) : zoneType);
        }

        /// <summary>
        /// Flips the new last card in a tableau column face-up if it is currently face-down.
        /// Returns the flipped Card, or null if no card was flipped.
        /// </summary>
        public static Card TryFlipLastCard(Transform column)
        {
            column = ResolveZone(column);
            if (column == null) return null;

            string pileType = GetPileType(column);
            if (pileType != "Tableau")
            {
                RefreshPile(column, pileType);
                return null;
            }

            Card lastCard = GetTopCard(column);
            Card flippedCard = null;
            if (lastCard != null && !lastCard.IsFaceUp)
            {
                lastCard.SetFaceUp(true);
                flippedCard = lastCard;
            }

            RefreshPile(column, pileType);
            return flippedCard;
        }

        /// <summary>
        /// Synchronizes local positions, sorting orders, IsTopCard flags, and Collider2D states for all cards in a pile.
        /// </summary>
        public static void RefreshPile(Transform pile, string pileType)
        {
            pile = ResolveZone(pile);
            if (pile == null) return;

            int totalCards = 0;
            for (int i = 0; i < pile.childCount; i++)
            {
                if (pile.GetChild(i).TryGetComponent<Card>(out _))
                    totalCards++;
            }

            int cardIdx = 0;
            for (int i = 0; i < pile.childCount; i++)
            {
                Transform child = pile.GetChild(i);
                if (!child.TryGetComponent<Card>(out var card)) continue;

                bool isLast = (cardIdx == totalCards - 1);
                var col = child.GetComponent<Collider2D>();

                switch (pileType)
                {
                    case "Tableau":
                        child.localPosition = new Vector3(0f, -cardIdx * TableauCardSpacingY, 0f);
                        SortingOrderHelper.ApplySortingOrder(child, BaseCardSortingOrder + cardIdx);
                        card.IsTopCard = isLast;
                        if (col != null) col.enabled = card.IsFaceUp;
                        break;

                    case "Foundation":
                        child.localPosition = Vector3.zero;
                        SortingOrderHelper.ApplySortingOrder(child, BaseCardSortingOrder + cardIdx);
                        card.IsTopCard = isLast;
                        if (col != null) col.enabled = isLast;
                        break;

                    case "Waste":
                        child.localPosition = Vector3.zero;
                        SortingOrderHelper.ApplySortingOrder(child, BaseCardSortingOrder + cardIdx);
                        card.IsTopCard = isLast;
                        if (col != null) col.enabled = isLast;
                        break;

                    case "Stock":
                        child.localPosition = Vector3.zero;
                        SortingOrderHelper.ApplySortingOrder(child, BaseCardSortingOrder + cardIdx);
                        card.IsTopCard = false;
                        if (col != null) col.enabled = false;
                        break;
                }

                cardIdx++;
            }
        }
    }
}
