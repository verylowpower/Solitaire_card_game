using UnityEngine;
using Zones;

namespace DragDrop.Helper
{
    public static class PositionHelper
    {
        public static Vector3[] RecordLocalPositions(Transform[] cards)
        {
            Vector3[] positions = new Vector3[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                positions[i] = cards[i].localPosition;
            }
            return positions;
        }

        public static int[] RecordSiblingIndexes(Transform[] cards)
        {
            int[] indexes = new int[cards.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                indexes[i] = cards[i].GetSiblingIndex();
            }
            return indexes;
        }

        public static Vector3 CalculateOffset(Vector3 cardWorldPos, Vector3 pointerWorldPos)
        {
            return new Vector3(cardWorldPos.x - pointerWorldPos.x, cardWorldPos.y - pointerWorldPos.y, 0f);
        }

        public static void MoveStack(Transform[] stack, Vector3 basePosition)
        {
            if (stack == null || stack.Length == 0) return;
            float baseZ = stack[0].position.z;
            for (int i = 0; i < stack.Length; i++)
            {
                stack[i].position = new Vector3(
                    basePosition.x,
                    basePosition.y - i * DropZoneHelper.TableauCardSpacingY,
                    baseZ
                );
            }
        }
    }
}
