using System.Collections.Generic;
using UnityEngine;
using Core;
using Managers;
using Zones;

namespace Undo
{
    public class UndoActionRecycleStock : IUndoAction
    {
        private readonly List<Card> _recycledCards;
        private readonly Transform _stockPile;
        private readonly Transform _wastePile;

        public UndoActionRecycleStock(List<Card> recycledCards, Transform stockPile, Transform wastePile)
        {
            _recycledCards = recycledCards;
            _stockPile = stockPile;
            _wastePile = wastePile;
        }

        public void Undo()
        {
            if (_recycledCards == null || _stockPile == null || _wastePile == null) return;

            DeckManager.instance?.ClearStockStack();

            for (int i = 0; i < _recycledCards.Count; i++)
            {
                Card card = _recycledCards[i];
                if (card == null) continue;

                card.transform.SetParent(_wastePile, false);
                card.transform.localPosition = Vector3.zero;
                card.transform.SetAsLastSibling();
                card.SetFaceUp(true);
            }

            DropZoneHelper.RefreshPile(_wastePile, "Waste");
        }
    }
}
