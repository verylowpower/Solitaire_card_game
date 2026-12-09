using UnityEngine;
using Core;
using Managers;
using Zones;

namespace Undo
{
    public class UndoActionFlipStock : IUndoAction
    {
        private readonly Card _card;
        private readonly Transform _stockPile;
        private readonly Transform _wastePile;

        public UndoActionFlipStock(Card card, Transform stockPile, Transform wastePile)
        {
            _card = card;
            _stockPile = stockPile;
            _wastePile = wastePile;
        }

        public void Undo()
        {
            if (_card != null && _card.transform.parent == _wastePile)
            {
                _card.transform.SetParent(_stockPile, false);
                _card.transform.localPosition = Vector3.zero;
                _card.SetFaceUp(false);
                _card.WasMovedFromWaste = false;
                _card.transform.SetAsLastSibling();

                DeckManager.instance?.PushBackToStock(_card);

                DropZoneHelper.RefreshPile(_stockPile, "Stock");
                DropZoneHelper.RefreshPile(_wastePile, "Waste");
            }
        }
    }
}
