using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DealGame
{
    public class ShopDeckBuilder : MonoBehaviour
    {
        static readonly Color[] CardColors =
        {
            new Color(0.93f, 0.78f, 0.32f, 1f),
            new Color(0.90f, 0.62f, 0.38f, 1f),
            new Color(0.62f, 0.74f, 0.32f, 1f),
            new Color(0.86f, 0.70f, 0.48f, 1f),
            new Color(0.74f, 0.58f, 0.36f, 1f),
            new Color(0.78f, 0.82f, 0.42f, 1f),
        };

        public ShopDeckView view;

        Font font;
        BattleSetup setup;
        readonly List<CardDefinition> collection = new List<CardDefinition>();
        readonly List<CardDefinition> working = new List<CardDefinition>();

        int CopyLimit => setup != null && setup.rules != null ? setup.rules.CopyLimit : 4;
        int DeckLimit => setup != null && setup.rules != null ? setup.rules.DeckLimit : 20;

        public static ShopDeckBuilder Create(Transform canvas, Font font)
        {
            var overlay = ShopDeckFactory.Create(font);
            overlay.transform.SetParent(canvas, false);
            Stretch(overlay.GetComponent<RectTransform>());
            overlay.transform.SetAsLastSibling();
            var texts = overlay.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
                texts[i].font = font;
            var builder = overlay.GetComponent<ShopDeckBuilder>();
            builder.font = font;
            builder.view = overlay.GetComponent<ShopDeckView>();
            builder.Wire();
            overlay.SetActive(false);
            return builder;
        }

        public void Open()
        {
            if (view == null)
                view = GetComponent<ShopDeckView>();
            if (font == null)
                font = LoadFont();
            LoadSetup();
            working.Clear();
            working.AddRange(RunState.CopyDeck());
            RebuildAlbum();
            RefreshDeck();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
        }

        public void Add(CardDefinition card)
        {
            if (!CanAdd(card))
                return;
            working.Add(card);
            RefreshDeck();
        }

        public void Remove(CardDefinition card)
        {
            if (card == null)
                return;
            for (int i = working.Count - 1; i >= 0; i--)
            {
                if (working[i] != card)
                    continue;
                working.RemoveAt(i);
                RefreshDeck();
                return;
            }
        }

        void Wire()
        {
            if (view == null)
                return;
            Bind(view.saveButton, SaveAndClose);
            Bind(view.leaveButton, Close);
            Bind(view.clearButton, ClearWorking);
        }

        void LoadSetup()
        {
            if (setup == null)
                setup = Resources.Load<BattleSetup>("Deal/BattleSetup");
            collection.Clear();
            if (setup == null || setup.cardChoices == null)
                return;
            for (int i = 0; i < setup.cardChoices.Count; i++)
            {
                var card = setup.cardChoices[i];
                if (card == null || card.isPressureCard || !card.isStarter || collection.Contains(card))
                    continue;
                collection.Add(card);
            }
        }

        void RebuildAlbum()
        {
            if (view == null || view.albumGrid == null)
                return;
            ClearChildren(view.albumGrid);
            int shown = 0;
            for (int i = 0; i < collection.Count; i++)
            {
                var card = collection[i];
                var frame = ShopDeckFactory.MakeAlbumCard(view.albumGrid, font, card, CardColors[i % CardColors.Length]);
                var click = frame.gameObject.AddComponent<ShopDeckCardClick>();
                click.host = this;
                click.card = card;
                shown++;
            }

            int slots = shown < 6 ? 6 : shown;
            int remainder = slots % 3;
            if (remainder != 0)
                slots += 3 - remainder;
            for (int i = shown; i < slots; i++)
                ShopDeckFactory.MakeAlbumCard(view.albumGrid, font, null, new Color(0.86f, 0.80f, 0.62f, 1f));
        }

        void RefreshDeck()
        {
            if (view == null)
                return;
            if (view.deckList != null)
            {
                ClearChildren(view.deckList);
                for (int i = 0; i < collection.Count; i++)
                {
                    var card = collection[i];
                    int count = CountOf(card);
                    if (count <= 0)
                        continue;
                    var row = ShopDeckFactory.MakeDeckRow(view.deckList, font, card, count);
                    var click = row.gameObject.AddComponent<ShopDeckCardClick>();
                    click.host = this;
                    click.card = card;
                    click.removeOnly = true;
                }
            }

            int total = working.Count;
            int limit = DeckLimit;
            if (view.countText != null)
                view.countText.text = total + "/" + limit;
            if (view.countFill != null)
            {
                float amount = limit <= 0 ? 0f : Mathf.Clamp01(total / (float)limit);
                view.countFill.anchorMin = Vector2.zero;
                view.countFill.anchorMax = new Vector2(amount, 1f);
                view.countFill.offsetMin = Vector2.zero;
                view.countFill.offsetMax = Vector2.zero;
            }
            if (view.saveButton != null)
                view.saveButton.interactable = total > 0 && total <= limit;
        }

        bool CanAdd(CardDefinition card)
        {
            if (card == null || card.isPressureCard)
                return false;
            if (working.Count >= DeckLimit)
                return false;
            return CountOf(card) < CopyLimit;
        }

        int CountOf(CardDefinition card)
        {
            int total = 0;
            for (int i = 0; i < working.Count; i++)
            {
                if (working[i] == card)
                    total++;
            }

            return total;
        }

        void SaveAndClose()
        {
            if (working.Count <= 0 || working.Count > DeckLimit)
                return;
            RunState.SaveDeck(working);
            Close();
        }

        void ClearWorking()
        {
            working.Clear();
            RefreshDeck();
        }

        void Close()
        {
            gameObject.SetActive(false);
        }

        static void Bind(Button button, UnityAction action)
        {
            if (button == null || action == null)
                return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(action);
        }

        static void ClearChildren(RectTransform parent)
        {
            if (parent == null)
                return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                if (Application.isPlaying)
                    Destroy(child);
                else
                    DestroyImmediate(child);
            }
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        static Font LoadFont()
        {
            string[] prefer = { "Microsoft YaHei", "微软雅黑", "SimHei", "黑体" };
            var installed = Font.GetOSInstalledFontNames();
            for (int i = 0; i < prefer.Length; i++)
            {
                if (System.Array.Exists(installed, name => name == prefer[i]))
                    return Font.CreateDynamicFontFromOSFont(prefer[i], 32);
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
    }
}
