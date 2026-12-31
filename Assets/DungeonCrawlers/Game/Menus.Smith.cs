using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The blacksmith: items, runes for the weapon, trinkets, sets and the bag. All but the runes have their own files.
    public sealed partial class Menus
    {
        private const float SmithLeft = 320f;
        private const float SmithWidth = 740f;

        /// <summary>Where the pages start, below the tabs, and how much room they have.</summary>
        private const float SmithTop = -236f;
        private const float SmithHeight = 476f;

        private static readonly string[] SmithPages = { "Gear", "Runes", "Trinkets", "Sets", "Bag" };

        private static readonly string[] SmithPageTips =
        {
            "What the hero wears in twelve places, and what the smith can do with each item.",
            "Runes make a weapon do something extra every few seconds. Bosses leave the stones for them.",
            "A trinket gives a bonus while its hero stands in the right place of the formation.",
            "Pieces that do more when two or three of them are worn together.",
            "Dress, sell or disenchant everything at once."
        };

        /// <summary>A rune or set piece to make, with a button beside it to use it or put it away.</summary>
        private sealed class EquipmentRow
        {
            public Row Buy;
            public Image Icon;
            public Button Use;
            public Text UseLabel;
        }

        private readonly EquipmentRow[] _runes = new EquipmentRow[Rune.All.Count];
        private readonly Text[] _smithTabs = new Text[SmithPages.Length];
        private readonly Image[] _smithDots = new Image[SmithPages.Length];
        private readonly GameObject[] _smithBodies = new GameObject[SmithPages.Length];
        private HeroPanel _smith;
        private int _smithPage;

        /// <summary>Shows one of the pages of the blacksmith.</summary>
        public void ShowSmithPage(int page)
        {
            _smithPage = page;
            ForgetItem();
            _showsBag = false;
            _firstButton = _smith.First;
            RefreshTown();
        }

        private void BuildSmithScreen()
        {
            _smith = AddHeroPanel("Blacksmith", "The bag, the runes or the trinkets have something for this hero.");
            // Levels don't matter here, and the lists need the room.
            _smith.Experience.transform.parent.gameObject.SetActive(false);
            _smith.Name.rectTransform.anchoredPosition += new Vector2(0f, 6f);
            _smith.Details.rectTransform.anchoredPosition += new Vector2(0f, 11f);
            float width = SmithWidth / SmithPages.Length;
            for (int i = 0; i < SmithPages.Length; i++)
            {
                int page = i;
                Button tab = SmallButton(_smith.Body, TopLeft, SmithPages[i], new Vector2(SmithLeft + i * width, -160f),
                    new Vector2(width - 6f, 72f), () => ShowSmithPage(page));
                WithTip(tab, SmithPageTips[i]);
                _smithTabs[i] = tab.GetComponentInChildren<Text>();
                _smithDots[i] = _kit.Badge(tab.transform, new Vector2(1f, 0.5f), new Vector2(-14f, 16f));
                RectTransform body = _kit.Box(_smith.Body, SmithPages[i], Color.clear).rectTransform;
                UiKit.Fill(body);
                _smithBodies[i] = body.gameObject;
            }

            BuildGearPage(_smithBodies[0].transform);
            BuildTrinketPage(_smithBodies[2].transform);
            BuildSetPage(_smithBodies[3].transform);
            BuildBagPage(_smithBodies[4].transform);
            for (int i = 0; i < _runes.Length; i++)
            {
                Rune rune = Rune.All[i];
                int index = i;
                _runes[i] = AddEquipmentRow(1, i, _kit.Art.Runes[i], () => CarveRune(rune), () => Work(_profile.SwitchRune(_chosen, rune)));
                WithTip(_runes[i].Buy.Button, () => TellRune(index));
                WithTip(_runes[i].Use, () => _profile.SetRunes(_chosen).Contains(rune) ? "Takes the rune out of the weapon. It is not lost, and changing is free."
                    : "Puts the rune into the weapon. If there is no room, it replaces another one, which is not lost. Changing is free.");
            }
        }

        /// <summary>The first press only asks, because someone may just want to know more about the rune.</summary>
        private void CarveRune(Rune rune)
        {
            if (_profile.CanCarve(_chosen, rune) && IsSure(rune)) Work(_profile.Carve(_chosen, rune));
        }

        private EquipmentRow AddEquipmentRow(int page, int index, Sprite icon, Action buy, Action use, float height = 74f)
        {
            const float useWidth = 112f;
            Transform body = _smithBodies[page].transform;
            float y = SmithTop - index * (height + 5f);
            var row = new EquipmentRow { Buy = AddRow(body, new Vector2(SmithLeft, y), new Vector2(SmithWidth - useWidth - 6f, height), 22, 18, buy) };
            row.Icon = _kit.Portrait(row.Buy.Button.transform, "Icon");
            row.Icon.sprite = icon;
            UiKit.Place(row.Icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(4f, 0f), Vector2.one * 64f);
            foreach (Text text in new[] { row.Buy.Title, row.Buy.Body })
            {
                text.rectTransform.anchoredPosition += new Vector2(62f, 0f);
                text.rectTransform.sizeDelta -= new Vector2(62f, 0f);
            }

            row.Use = SmallButton(body, TopLeft, "", new Vector2(SmithLeft + SmithWidth - useWidth, y), new Vector2(useWidth, height), use);
            row.UseLabel = row.Use.GetComponentInChildren<Text>();
            row.UseLabel.fontSize = 22;
            return row;
        }

        private void RefreshSmith()
        {
            RefreshHeroPanel(_smith, HasSmithNews);
            for (int i = 0; i < SmithPages.Length; i++)
            {
                _smithBodies[i].SetActive(i == _smithPage);
                ShowTab(_smithTabs[i], i == _smithPage);
            }

            _smithDots[0].enabled = _profile.HasUpgrade(_chosen);
            _smithDots[1].enabled = CanCarve(_chosen);
            _smithDots[2].enabled = NeedsTrinket(_chosen);
            _smithDots[3].enabled = CanMakePiece(_chosen);
            // Better gear already shows on the first page.
            _smithDots[4].enabled = false;
            if (_smithPage == 0) RefreshGear();
            else if (_smithPage == 1) RefreshRunes();
            else if (_smithPage == 2) RefreshTrinkets();
            else if (_smithPage == 3) RefreshSet();
            else RefreshBagPage();
        }

        private void RefreshRunes()
        {
            _smith.Details.text = _chosen.Runes.Count == 0 ? "Bosses leave rune stones behind. Carve them into the weapon."
                : _profile.Sockets(_chosen) == 0 ? "This weapon has no room for runes. Rarer ones do."
                : $"{_profile.SetRunes(_chosen).Count()} of {_profile.Sockets(_chosen)} runes in the weapon. Better ones hold up to 3.";
            for (int i = 0; i < _runes.Length; i++)
            {
                Rune rune = Rune.All[i];
                int rank = _profile.RuneRank(_chosen, rune), stones = _profile.RuneStones(rune), needed = Rune.StonesAfter(rank);
                Row row = _runes[i].Buy;
                row.Title.text = $"{rune.Name} {rank}/{Rune.MaxRank}";
                row.Body.text = rune.Describe(rank);
                bool isFinished = rank >= Rune.MaxRank;
                string price = _selling == rune ? $"Press again: {Rune.CostAfter(rank):N0} gold" : $"{stones}/{needed} stones, {Rune.CostAfter(rank):N0} gold";
                ShowCost(row.Cost, isFinished, price, _profile.CanCarve(_chosen, rune));
                // A rune nobody has found yet stays dark.
                _runes[i].Icon.color = rank > 0 || stones > 0 ? Color.white : new Color(0.3f, 0.3f, 0.35f);
                ShowUse(_runes[i], rank > 0 && _profile.Sockets(_chosen) > 0, _profile.SetRunes(_chosen).Contains(rune));
            }
        }

        private static void ShowUse(EquipmentRow row, bool isOwned, bool isUsed)
        {
            row.Use.gameObject.SetActive(isOwned);
            row.UseLabel.text = isUsed ? "In use" : "Use";
            row.UseLabel.color = isUsed ? Done : Color.white;
        }

        private bool HasSmithNews(HeroProgress hero) => _profile.HasUpgrade(hero) || CanCarve(hero) || NeedsTrinket(hero) || CanMakePiece(hero);

        private bool CanCarve(HeroProgress hero) => Rune.All.Any(r => _profile.CanCarve(hero, r));

        /// <summary>Only a first trinket is news, or the dot would never go away.</summary>
        private bool NeedsTrinket(HeroProgress hero) => hero.Trinkets.Count == 0 && _profile.CanBuyTrinket(hero, Trinket.All[0]);
    }
}
