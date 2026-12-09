using System;
using System.Collections.Generic;
using UnityEngine;
using Core;
using Zones;
using UI;

namespace Managers
{
    public class DeckManager : MonoBehaviour
    {
        public static DeckManager instance;

        public GameObject cardPrefabs;
        public Sprite[] cardSprite;
        public Transform[] tableauPiles;
        public Transform[] foundationPiles;
        public Sprite backSprite;

        public Transform stockPilePosition;
        public Transform wastePilePosition;

        private readonly Stack<Card> stockPile = new();
        private readonly List<Card> deck = new();

        public int StockCount => stockPile.Count;
        public int WasteCount => wastePilePosition != null ? wastePilePosition.childCount : 0;

        public event Action OnGameReset;
        public event Action OnMoveMade;

        void Awake()
        {
            instance = this;
            EnsureResponsiveComponents();

            DeckCreate();
            DeckSuffle();
            DealToTableau();
            SetupStockPile();
        }

        private void EnsureResponsiveComponents()
        {
            if (UnityEngine.Object.FindAnyObjectByType<ResponsiveLayoutManager>() == null)
            {
                gameObject.AddComponent<ResponsiveLayoutManager>();
            }

            if (UnityEngine.Object.FindAnyObjectByType<GameHUD>() == null)
            {
                gameObject.AddComponent<GameHUD>();
            }
        }

        void DeckCreate()
        {
            foreach (Card.Suit suit in Enum.GetValues(typeof(Card.Suit)))
            {
                for (int val = 1; val <= 13; val++)
                {
                    GameObject cardObj = Instantiate(cardPrefabs, transform);
                    Card card = cardObj.GetComponent<Card>();
                    cardObj.name = $"{suit}_{(Card.CardValue)val}";

                    card.SetSuitAndValue(suit, (Card.CardValue)val);
                    int index = (int)suit * 13 + val - 1;
                    card.SetSprites(cardSprite[index], backSprite);
                    card.SetFaceUp(false);

                    deck.Add(card);
                }
            }
        }

        void DeckSuffle()
        {
            for (int i = deck.Count - 1; i > 0; i--)
            {
                int randIndex = UnityEngine.Random.Range(0, i + 1);
                (deck[i], deck[randIndex]) = (deck[randIndex], deck[i]);
            }

            for (int i = 0; i < deck.Count; i++)
            {
                deck[i].transform.SetSiblingIndex(i);
                deck[i].IsTopCard = false;
            }
        }

        void DealToTableau()
        {
            int deckIndex = 0;

            for (int col = 0; col < 7; col++)
            {
                for (int row = 0; row <= col; row++)
                {
                    Card card = deck[deckIndex++];
                    card.transform.SetParent(tableauPiles[col], false);
                    bool isLastCard = row == col;
                    card.SetFaceUp(isLastCard);
                }

                DropZoneHelper.RefreshPile(tableauPiles[col], "Tableau");
            }

            deck.RemoveRange(0, 28);
        }

        void SetupStockPile()
        {
            foreach (Card card in deck)
            {
                card.transform.SetParent(stockPilePosition, false);
                card.SetFaceUp(false);
                card.WasMovedFromWaste = false;
                stockPile.Push(card);
            }

            DropZoneHelper.RefreshPile(stockPilePosition, "Stock");
            deck.Clear();
        }

        public void OnStockPileClicked()
        {
            if (AutoMoveToFoundation.IsBusy || GameHUD.IsModalOpen) return;

            if (stockPile.Count > 0)
            {
                Card card = stockPile.Pop();
                UndoManager.Instance?.RecordFlipStock(card);

                card.transform.SetParent(wastePilePosition, false);
                card.SetFaceUp(true);
                card.transform.SetAsLastSibling();

                DropZoneHelper.RefreshPile(wastePilePosition, "Waste");
                NotifyMoveMade();
            }
            else if (wastePilePosition != null && wastePilePosition.childCount > 0)
            {
                var recycledCards = new List<Card>(wastePilePosition.childCount);
                for (int i = 0; i < wastePilePosition.childCount; i++)
                {
                    if (wastePilePosition.GetChild(i).TryGetComponent<Card>(out var wc))
                    {
                        recycledCards.Add(wc);
                    }
                }

                if (recycledCards.Count == 0) return;

                UndoManager.Instance?.RecordRecycleStock(recycledCards);

                for (int i = recycledCards.Count - 1; i >= 0; i--)
                {
                    Card card = recycledCards[i];
                    card.transform.SetParent(stockPilePosition, false);
                    card.SetFaceUp(false);
                    card.WasMovedFromWaste = false;
                    card.transform.SetAsLastSibling();
                    stockPile.Push(card);
                }

                DropZoneHelper.RefreshPile(stockPilePosition, "Stock");
                NotifyMoveMade();
            }
        }

        public void ResetGame()
        {
            AutoMoveToFoundation autoMove = UnityEngine.Object.FindAnyObjectByType<AutoMoveToFoundation>();
            autoMove?.CancelAutoComplete();
            UnityEngine.Object.FindAnyObjectByType<HintButton>()?.ClearHighlights();

            DestroyCardsUnder(tableauPiles);
            DestroyCardsUnder(foundationPiles);
            DestroyChildren(stockPilePosition);
            DestroyChildren(wastePilePosition);
            DestroyChildren(transform);

            deck.Clear();
            stockPile.Clear();
            UndoManager.Instance?._undoStack.Clear();

            DeckCreate();
            DeckSuffle();
            DealToTableau();
            SetupStockPile();

            OnGameReset?.Invoke();
        }

        private static void DestroyCardsUnder(Transform[] piles)
        {
            if (piles == null) return;
            foreach (Transform pile in piles)
            {
                DestroyChildren(pile);
            }
        }

        private static void DestroyChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.TryGetComponent<Card>(out _))
                {
                    Destroy(child.gameObject);
                }
            }
        }

        public void NotifyMoveMade()
        {
            OnMoveMade?.Invoke();
        }

        public void PushBackToStock(Card card) => stockPile.Push(card);
        public void ClearStockStack() => stockPile.Clear();
    }
}
