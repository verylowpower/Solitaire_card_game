using System.Collections.Generic;
using UnityEngine;
using Core;
using Managers;
using Zones;

namespace Hint
{
    public class DropZoneHintProvider : IHintProvider
    {
        public Transform GetHintDropZone(Card card, List<Transform> allDropZones)
        {
            if (card == null || allDropZones == null || RuleManager.instance == null) return null;

            Transform sourcePile = card.transform.parent;

            // 1. Prefer Foundation moves when card is the top card of its pile
            if (card.IsTopCard)
            {
                foreach (var dropZone in allDropZones)
                {
                    if (dropZone == null || dropZone == sourcePile) continue;
                    if (DropZoneHelper.GetPileType(dropZone) != "Foundation") continue;

                    Card topCard = DropZoneHelper.GetTopCard(dropZone);
                    if (RuleManager.instance.IsValidFoundationDrop(card, topCard))
                    {
                        return dropZone;
                    }
                }
            }

            // 2. Tableau moves
            foreach (var dropZone in allDropZones)
            {
                if (dropZone == null || dropZone == sourcePile) continue;
                if (DropZoneHelper.GetPileType(dropZone) != "Tableau") continue;

                Card topCard = DropZoneHelper.GetTopCard(dropZone);
                if (topCard == null && card.Value == Card.CardValue.King &&
                    DropZoneHelper.GetPileType(sourcePile) == "Tableau" &&
                    card.transform.GetSiblingIndex() == 0)
                {
                    // Avoid pointless King-at-base to empty column loop
                    continue;
                }

                if (RuleManager.instance.IsValidTableauDrop(card, topCard))
                {
                    return dropZone;
                }
            }

            return null;
        }
    }
}
