using UnityEngine;

namespace DragDrop.Helper
{
    public static class SortingOrderHelper
    {
        public static void BringToFront(Transform[] stack)
        {
            if (stack == null) return;
            int maxOrder = Mathf.Max(GetMaxSortingOrderInScene(), 200);

            for (int i = 0; i < stack.Length; i++)
            {
                if (stack[i] == null) continue;
                var sr = stack[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = maxOrder + i + 1;
                }
            }
        }

        private static int GetMaxSortingOrderInScene()
        {
            SpriteRenderer[] allRenderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
            int maxOrder = 0;

            foreach (var sr in allRenderers)
            {
                if (sr.sortingOrder > maxOrder)
                {
                    maxOrder = sr.sortingOrder;
                }
            }

            return maxOrder;
        }

        public static int[] RecordSortingOrders(Transform[] stack)
        {
            int[] orders = new int[stack.Length];
            for (int i = 0; i < stack.Length; i++)
            {
                var sr = stack[i] != null ? stack[i].GetComponent<SpriteRenderer>() : null;
                orders[i] = sr != null ? sr.sortingOrder : 0;
            }
            return orders;
        }

        public static void ApplySortingOrder(Transform card, int sortingOrder)
        {
            if (card == null) return;
            var sr = card.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.sortingOrder = sortingOrder;
            }
        }

        public static void ApplySortingOrders(Transform[] stack, int[] orders)
        {
            if (stack == null || orders == null) return;
            for (int i = 0; i < stack.Length && i < orders.Length; i++)
            {
                if (stack[i] == null) continue;
                var sr = stack[i].GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = orders[i];
                }
            }
        }
    }
}
