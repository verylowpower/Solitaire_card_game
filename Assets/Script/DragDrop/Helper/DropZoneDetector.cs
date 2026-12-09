using UnityEngine;
using Core;
using Managers;
using Zones;

namespace DragDrop.Helper
{
    public static class DropZoneDetector
    {
        private const float MaxHorizontalDistance = 0.68f;
        private const float MaxTableauVerticalDistance = 1.15f;
        private const float MaxFoundationVerticalDistance = 1.05f;

        /// <summary>
        /// Finds the best drop zone near dropWorldPos, preferring rule-valid targets over invalid ones.
        /// </summary>
        public static Transform GetValidDropZone(
            Vector2 dropWorldPos,
            Transform originalParent,
            Card draggedCard,
            int stackLength,
            out string zoneType)
        {
            zoneType = "";
            if (DeckManager.instance == null) return null;

            Transform bestZone = null;
            string bestZoneType = "";
            bool bestIsValid = false;
            float bestDistance = float.MaxValue;

            if (DeckManager.instance.foundationPiles != null)
            {
                foreach (Transform zone in DeckManager.instance.foundationPiles)
                {
                    EvaluateCandidate(
                        zone,
                        "Foundation",
                        dropWorldPos,
                        originalParent,
                        draggedCard,
                        stackLength,
                        MaxFoundationVerticalDistance,
                        ref bestZone,
                        ref bestZoneType,
                        ref bestIsValid,
                        ref bestDistance);
                }
            }

            if (DeckManager.instance.tableauPiles != null)
            {
                foreach (Transform zone in DeckManager.instance.tableauPiles)
                {
                    EvaluateCandidate(
                        zone,
                        "Tableau",
                        dropWorldPos,
                        originalParent,
                        draggedCard,
                        stackLength,
                        MaxTableauVerticalDistance,
                        ref bestZone,
                        ref bestZoneType,
                        ref bestIsValid,
                        ref bestDistance);
                }
            }

            zoneType = bestZoneType;
            return bestZone;
        }

        private static void EvaluateCandidate(
            Transform zone,
            string candidateType,
            Vector2 dropWorldPos,
            Transform originalParent,
            Card draggedCard,
            int stackLength,
            float maxVerticalDist,
            ref Transform bestZone,
            ref string bestZoneType,
            ref bool bestIsValid,
            ref float bestDistance)
        {
            if (zone == null || zone == originalParent) return;

            Vector2 targetPos = zone.position;
            if (candidateType == "Tableau")
            {
                Card topCard = DropZoneHelper.GetTopCard(zone);
                if (topCard != null)
                    targetPos = topCard.transform.position;
            }

            float dx = Mathf.Abs(dropWorldPos.x - targetPos.x);
            float dy = Mathf.Abs(dropWorldPos.y - targetPos.y);
            if (dx > MaxHorizontalDistance || dy > maxVerticalDist) return;

            float dist = Vector2.Distance(dropWorldPos, targetPos);
            Card zoneTopCard = DropZoneHelper.GetTopCard(zone);
            bool isRuleValid = RuleManager.instance != null &&
                               RuleManager.instance.ValidateMove(draggedCard, zoneTopCard, candidateType, stackLength);

            if (bestZone == null ||
                (isRuleValid && !bestIsValid) ||
                (isRuleValid == bestIsValid && dist < bestDistance))
            {
                bestZone = zone;
                bestZoneType = candidateType;
                bestIsValid = isRuleValid;
                bestDistance = dist;
            }
        }
    }
}
