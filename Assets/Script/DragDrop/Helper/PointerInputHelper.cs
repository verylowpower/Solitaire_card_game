using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Core;

namespace DragDrop.Helper
{
    public static class PointerInputHelper
    {
        private static readonly List<RaycastResult> s_RaycastResults = new();
        private static float s_SuppressMouseUntilTime = -1f;
        private static int s_ActiveTouchId = -1;

        /// <summary>
        /// Unified pointer event polling for Touch (mobile) and Mouse (desktop/WebGL).
        /// Suppresses simulated mouse events immediately after touch input to prevent double-firing.
        /// </summary>
        public static bool TryGetPointerEvent(out int pointerId, out Vector2 screenPos, out TouchPhase phase)
        {
            if (Input.touchCount > 0)
            {
                s_SuppressMouseUntilTime = Time.unscaledTime + 0.15f;

                Touch selectedTouch = Input.GetTouch(0);
                if (s_ActiveTouchId != -1)
                {
                    bool foundActive = false;
                    for (int i = 0; i < Input.touchCount; i++)
                    {
                        if (Input.GetTouch(i).fingerId == s_ActiveTouchId)
                        {
                            selectedTouch = Input.GetTouch(i);
                            foundActive = true;
                            break;
                        }
                    }

                    if (!foundActive)
                    {
                        s_ActiveTouchId = -1;
                        pointerId = 0;
                        screenPos = Vector2.zero;
                        phase = TouchPhase.Canceled;
                        return false;
                    }
                }
                else if (selectedTouch.phase == TouchPhase.Began)
                {
                    s_ActiveTouchId = selectedTouch.fingerId;
                }

                pointerId = selectedTouch.fingerId;
                screenPos = selectedTouch.position;
                phase = selectedTouch.phase;

                if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
                {
                    s_ActiveTouchId = -1;
                }

                return true;
            }

            if (s_ActiveTouchId != -1)
            {
                s_ActiveTouchId = -1;
                pointerId = 0;
                screenPos = Vector2.zero;
                phase = TouchPhase.Canceled;
                return true;
            }

            if (Time.unscaledTime < s_SuppressMouseUntilTime)
            {
                pointerId = -1;
                screenPos = Vector2.zero;
                phase = TouchPhase.Canceled;
                return false;
            }

            if (Input.GetMouseButtonDown(0))
            {
                pointerId = -1;
                screenPos = Input.mousePosition;
                phase = TouchPhase.Began;
                return true;
            }

            if (Input.GetMouseButton(0))
            {
                pointerId = -1;
                screenPos = Input.mousePosition;
                phase = TouchPhase.Moved;
                return true;
            }

            if (Input.GetMouseButtonUp(0))
            {
                pointerId = -1;
                screenPos = Input.mousePosition;
                phase = TouchPhase.Ended;
                return true;
            }

            pointerId = -1;
            screenPos = Vector2.zero;
            phase = TouchPhase.Canceled;
            return false;
        }

        public static bool IsScreenPointOverUI(Vector2 screenPos)
        {
            if (EventSystem.current == null) return false;

            var eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPos
            };

            s_RaycastResults.Clear();
            EventSystem.current.RaycastAll(eventData, s_RaycastResults);
            return s_RaycastResults.Count > 0;
        }

        public static Card PickTopmostFaceUpCard(Vector2 worldPos)
        {
            Collider2D[] hits = Physics2D.OverlapPointAll(worldPos);
            Card bestCard = null;
            int bestOrder = int.MinValue;
            int bestSibling = int.MinValue;

            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null) continue;
                if (!hits[i].TryGetComponent<Card>(out var card)) continue;
                if (!card.IsFaceUp) continue;

                var sr = card.GetComponent<SpriteRenderer>();
                int order = sr != null ? sr.sortingOrder : 0;
                int sibling = card.transform.GetSiblingIndex();

                if (bestCard == null ||
                    order > bestOrder ||
                    (order == bestOrder && sibling > bestSibling))
                {
                    bestCard = card;
                    bestOrder = order;
                    bestSibling = sibling;
                }
            }

            return bestCard;
        }
    }
}
