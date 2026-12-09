using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Core;
using DragDrop.Helper;
using Zones;

namespace Managers
{
    public class AutoMoveToFoundation : MonoBehaviour
    {
        [SerializeField] private List<Transform> tableauZones;
        [SerializeField] private List<Transform> foundationZones;

        public static bool IsBusy { get; private set; }
        public event Action OnGameWon;

        private Coroutine autoCompleteRoutine;
        private bool hasWonCurrentGame;

        private void OnEnable()
        {
            if (DeckManager.instance != null)
            {
                DeckManager.instance.OnGameReset += HandleGameReset;
            }
        }

        private void Start()
        {
            if (DeckManager.instance != null)
            {
                DeckManager.instance.OnGameReset -= HandleGameReset;
                DeckManager.instance.OnGameReset += HandleGameReset;
            }
        }

        private void OnDisable()
        {
            if (DeckManager.instance != null)
            {
                DeckManager.instance.OnGameReset -= HandleGameReset;
            }
            IsBusy = false;
        }

        private void HandleGameReset()
        {
            hasWonCurrentGame = false;
            CancelAutoComplete();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                TryAutoComplete();
            }
        }

        public void TryAutoComplete()
        {
            if (IsBusy || hasWonCurrentGame) return;
            if (!CanAutoComplete()) return;

            autoCompleteRoutine = StartCoroutine(AutoCompleteCoroutine());
        }

        public void CancelAutoComplete()
        {
            if (autoCompleteRoutine != null)
            {
                StopCoroutine(autoCompleteRoutine);
                autoCompleteRoutine = null;
            }
            IsBusy = false;
        }

        public void CheckWinCondition()
        {
            if (hasWonCurrentGame) return;
            Transform[] foundations = GetFoundationPiles();
            if (foundations == null || foundations.Length == 0) return;

            int total = 0;
            for (int i = 0; i < foundations.Length; i++)
            {
                if (foundations[i] == null) continue;
                for (int c = 0; c < foundations[i].childCount; c++)
                {
                    if (foundations[i].GetChild(c).TryGetComponent<Card>(out _))
                        total++;
                }
            }

            if (total >= 52)
            {
                hasWonCurrentGame = true;
                OnGameWon?.Invoke();
            }
        }

        public bool CanAutoComplete()
        {
            Transform[] foundations = GetFoundationPiles();
            Transform[] tableaus = GetTableauPiles();
            if (foundations == null || foundations.Length == 0 || tableaus == null) return false;
            if (DeckManager.instance == null) return false;

            // Only auto-complete when Stock is empty and no face-down cards remain in Tableau
            if (DeckManager.instance.StockCount > 0) return false;

            for (int i = 0; i < tableaus.Length; i++)
            {
                Transform col = tableaus[i];
                if (col == null) continue;
                for (int c = 0; c < col.childCount; c++)
                {
                    if (col.GetChild(c).TryGetComponent<Card>(out var card) && !card.IsFaceUp)
                    {
                        return false;
                    }
                }
            }

            // Simulate virtual foundation state to confirm remaining cards can finish cleanly
            int[] suitMax = new int[4];
            int inFoundations = 0;
            for (int f = 0; f < foundations.Length; f++)
            {
                Card top = DropZoneHelper.GetTopCard(foundations[f]);
                if (top != null)
                {
                    suitMax[(int)top.CardSuit] = Mathf.Max(suitMax[(int)top.CardSuit], (int)top.Value);
                }
                for (int c = 0; c < foundations[f].childCount; c++)
                {
                    if (foundations[f].GetChild(c).TryGetComponent<Card>(out _))
                        inFoundations++;
                }
            }

            if (inFoundations >= 52) return false;

            var remaining = new List<Card>();
            for (int i = 0; i < tableaus.Length; i++)
            {
                Transform col = tableaus[i];
                if (col == null) continue;
                for (int c = 0; c < col.childCount; c++)
                {
                    if (col.GetChild(c).TryGetComponent<Card>(out var card))
                        remaining.Add(card);
                }
            }

            Transform waste = DeckManager.instance.wastePilePosition;
            if (waste != null)
            {
                for (int c = 0; c < waste.childCount; c++)
                {
                    if (waste.GetChild(c).TryGetComponent<Card>(out var card))
                        remaining.Add(card);
                }
            }

            if (remaining.Count == 0) return false;

            bool movedAny;
            do
            {
                movedAny = false;
                for (int i = remaining.Count - 1; i >= 0; i--)
                {
                    Card card = remaining[i];
                    int s = (int)card.CardSuit;
                    if ((int)card.Value == suitMax[s] + 1)
                    {
                        suitMax[s] = (int)card.Value;
                        remaining.RemoveAt(i);
                        movedAny = true;
                    }
                }
            } while (movedAny);

            return remaining.Count == 0;
        }

        private IEnumerator AutoCompleteCoroutine()
        {
            IsBusy = true;
            Transform[] foundations = GetFoundationPiles();
            Transform[] tableaus = GetTableauPiles();
            Transform waste = DeckManager.instance != null ? DeckManager.instance.wastePilePosition : null;

            int safety = 60;
            while (safety-- > 0)
            {
                Card bestCard = null;
                Transform bestFoundation = null;
                Transform sourcePile = null;

                // Pick lowest-value movable top card from Tableau or Waste
                if (waste != null)
                {
                    Card wasteTop = DropZoneHelper.GetTopCard(waste);
                    TryConsiderCard(wasteTop, waste, foundations, ref bestCard, ref bestFoundation, ref sourcePile);
                }

                if (tableaus != null)
                {
                    for (int i = 0; i < tableaus.Length; i++)
                    {
                        Card top = DropZoneHelper.GetTopCard(tableaus[i]);
                        TryConsiderCard(top, tableaus[i], foundations, ref bestCard, ref bestFoundation, ref sourcePile);
                    }
                }

                if (bestCard == null || bestFoundation == null) break;

                Vector3 startPos = bestCard.transform.position;
                Vector3 targetPos = bestFoundation.position;
                SortingOrderHelper.ApplySortingOrder(bestCard.transform, 600);

                float elapsed = 0f;
                const float duration = 0.06f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    if (bestCard == null) break;
                    bestCard.transform.position = Vector3.Lerp(startPos, targetPos, Mathf.Clamp01(elapsed / duration));
                    yield return null;
                }

                if (bestCard != null)
                {
                    DropZoneHelper.Drop(new[] { bestCard.transform }, bestFoundation, "Foundation");
                    if (sourcePile != null)
                    {
                        DropZoneHelper.RefreshPile(sourcePile, DropZoneHelper.GetPileType(sourcePile));
                    }
                    DeckManager.instance?.NotifyMoveMade();
                }

                yield return new WaitForSeconds(0.015f);
            }

            IsBusy = false;
            autoCompleteRoutine = null;
            CheckWinCondition();
        }

        private static void TryConsiderCard(
            Card candidate,
            Transform candidateSource,
            Transform[] foundations,
            ref Card bestCard,
            ref Transform bestFoundation,
            ref Transform bestSource)
        {
            if (candidate == null || !candidate.IsFaceUp || RuleManager.instance == null) return;
            if (bestCard != null && (int)candidate.Value >= (int)bestCard.Value) return;

            for (int f = 0; f < foundations.Length; f++)
            {
                Transform foundation = foundations[f];
                if (foundation == null) continue;
                Card top = DropZoneHelper.GetTopCard(foundation);
                if (RuleManager.instance.IsValidFoundationDrop(candidate, top))
                {
                    bestCard = candidate;
                    bestFoundation = foundation;
                    bestSource = candidateSource;
                    return;
                }
            }
        }

        private Transform[] GetFoundationPiles()
        {
            if (DeckManager.instance != null && DeckManager.instance.foundationPiles != null &&
                DeckManager.instance.foundationPiles.Length > 0)
            {
                return DeckManager.instance.foundationPiles;
            }
            return foundationZones != null ? foundationZones.ToArray() : null;
        }

        private Transform[] GetTableauPiles()
        {
            if (DeckManager.instance != null && DeckManager.instance.tableauPiles != null &&
                DeckManager.instance.tableauPiles.Length > 0)
            {
                return DeckManager.instance.tableauPiles;
            }
            return tableauZones != null ? tableauZones.ToArray() : null;
        }
    }
}
