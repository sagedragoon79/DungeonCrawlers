using System;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The blacksmith: gear, runes for the weapon, and trinkets that work in one place of the formation.
    public sealed partial class Menus
    {
        private const float SmithLeft = 320f;
        private const float SmithWidth = 740f;
        private static readonly string[] SmithPages = { "Gear", "Runes", "Trinkets" };

        /// <summary>A rune or trinket to buy, with a button beside it to use it or put it away.</summary>
        private sealed class EquipmentRow
        {
            public Row Buy;
            public Image Icon;
            public Button Use;
            public Text UseLabel;
        }

        private readonly Row[] _gear = new Row[Gear.All.Count];
        private readonly EquipmentRow[] _runes = new EquipmentRow[Rune.All.Count];
        private readonly EquipmentRow[] _trinkets = new EquipmentRow[Trinket.All.Count];
        private readonly Text[] _smithTabs = new Text[SmithPages.Length];
        private readonly Image[] _smithDots = new Image[SmithPages.Length];
        private readonly GameObject[] _smithBodies = new GameObject[SmithPages.Length];
        private HeroPanel _smith;
        private int _smithPage;

        /// <summary>Shows gear, runes or trinkets at the blacksmith.</summary>
        public void ShowSmithPage(int page)
        {
            _smithPage = page;
            RefreshTown();
        }

        private void BuildSmithScreen()
        {
            _smith = AddHeroPanel("Blacksmith");
            float width = SmithWidth / SmithPages.Length;
            for (int i = 0; i < SmithPages.Length; i++)
            {
                int page = i;
                Button tab = SmallButton(_smith.Body, TopLeft, SmithPages[i], new Vector2(SmithLeft + i * width, -192f),
                    new Vector2(width - 8f, 44f), () => ShowSmithPage(page));
                _smithTabs[i] = tab.GetComponentInChildren<Text>();
                _smithDots[i] = _kit.Box(tab.transform, "News", UiKit.Gold, _kit.Art.Circle);
                UiKit.Place(_smithDots[i].rectTransform, new Vector2(1f, 0.5f), new Vector2(-14f, 0f), Vector2.one * 12f);
                RectTransform body = _kit.Box(_smith.Body, SmithPages[i], Color.clear).rectTransform;
                UiKit.Fill(body);
                _smithBodies[i] = body.gameObject;
            }

            for (int i = 0; i < _gear.Length; i++)
            {
                Gear gear = Gear.All[i];
                _gear[i] = AddRow(_smithBodies[0].transform, new Vector2(SmithLeft, -250f - i * 132f), new Vector2(SmithWidth, 118f), 30, 22,
                    () => Try(_profile.Forge(_chosen, gear)));
            }

            for (int i = 0; i < _runes.Length; i++)
            {
                Rune rune = Rune.All[i];
                _runes[i] = AddEquipmentRow(1, i, _kit.Art.Runes[i], () => Try(_profile.Carve(_chosen, rune)),
                    () => Try(_profile.SwitchRune(_chosen, rune)));
            }

            for (int i = 0; i < _trinkets.Length; i++)
            {
                Trinket trinket = Trinket.All[i];
                _trinkets[i] = AddEquipmentRow(2, i, _kit.Art.Trinkets[i], () => Try(_profile.BuyTrinket(_chosen, trinket)),
                    () => Try(_profile.SwitchTrinket(_chosen, trinket)));
            }
        }

        private EquipmentRow AddEquipmentRow(int page, int index, Sprite icon, Action buy, Action use)
        {
            const float useWidth = 112f, height = 72f;
            Transform body = _smithBodies[page].transform;
            float y = -244f - index * 77f;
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
                _smithTabs[i].color = i == _smithPage ? UiKit.Gold : Color.white;
            }

            _smithDots[0].enabled = CanForge(_chosen);
            _smithDots[1].enabled = CanCarve(_chosen);
            _smithDots[2].enabled = NeedsTrinket(_chosen);
            if (_smithPage == 0) RefreshGear();
            else if (_smithPage == 1) RefreshRunes();
            else RefreshTrinkets();
        }

        private void RefreshGear()
        {
            _smith.Details.text = $"Level {_chosen.Level}. Gear belongs to this hero alone.";
            for (int i = 0; i < _gear.Length; i++)
            {
                Gear gear = Gear.All[i];
                int rank = _profile.GearRank(_chosen, gear);
                _gear[i].Title.text = rank == 0 ? $"Plain {gear.Name.ToLowerInvariant()}"
                    : rank <= Gear.PlainRanks ? $"{gear.Name} +{rank}" : $"Masterwork {gear.Name.ToLowerInvariant()} +{rank}";
                _gear[i].Body.text = gear.Describe(rank);
                ShowGoldCost(_gear[i].Cost, rank >= gear.MaxRank, Gear.CostAfter(rank));
            }
        }

        private void RefreshRunes()
        {
            int next = Rune.NextSocketAt(_profile.GearRank(_chosen, Gear.All[0]));
            _smith.Details.text = _chosen.Runes.Count == 0 ? "Bosses leave rune stones behind. Carve them into the weapon."
                : $"{_profile.SetRunes(_chosen).Count()} of {_profile.Sockets(_chosen)} runes in the weapon." +
                  (next > 0 ? $" Weapon +{next} holds one more." : "");
            for (int i = 0; i < _runes.Length; i++)
            {
                Rune rune = Rune.All[i];
                int rank = _profile.RuneRank(_chosen, rune), stones = _profile.RuneStones(rune), needed = Rune.StonesAfter(rank);
                Row row = _runes[i].Buy;
                row.Title.text = $"{rune.Name} {rank}/{Rune.MaxRank}";
                row.Body.text = rune.Describe(rank);
                bool isFinished = rank >= Rune.MaxRank;
                ShowCost(row.Cost, isFinished, $"{stones}/{needed} stones, {Rune.CostAfter(rank):N0} gold", _profile.CanCarve(_chosen, rune));
                // A rune nobody has found yet stays dark.
                _runes[i].Icon.color = rank > 0 || stones > 0 ? Color.white : new Color(0.3f, 0.3f, 0.35f);
                ShowUse(_runes[i], rank > 0, _profile.SetRunes(_chosen).Contains(rune));
            }
        }

        private void RefreshTrinkets()
        {
            Trinket worn = _profile.WornTrinket(_chosen);
            int slot = Array.IndexOf(_profile.Party, _chosen);
            _smith.Details.text = worn == null ? "A hero wears one. It works only in the right place of the formation."
                : EquipmentInfo.WhereItWorks(worn, slot);
            for (int i = 0; i < _trinkets.Length; i++)
            {
                Trinket trinket = Trinket.All[i];
                int rank = _profile.TrinketRank(_chosen, trinket);
                Row row = _trinkets[i].Buy;
                row.Title.text = rank == 0 ? trinket.Name : $"{trinket.Name} {rank}/{Trinket.MaxRank}";
                row.Body.text = trinket.Describe(rank);
                ShowGoldCost(row.Cost, rank >= Trinket.MaxRank, Trinket.CostAfter(rank));
                ShowUse(_trinkets[i], rank > 0, trinket == worn);
            }
        }

        private static void ShowUse(EquipmentRow row, bool isOwned, bool isUsed)
        {
            row.Use.gameObject.SetActive(isOwned);
            row.UseLabel.text = isUsed ? "In use" : "Use";
            row.UseLabel.color = isUsed ? Done : Color.white;
        }

        private bool HasSmithNews(HeroProgress hero) => CanForge(hero) || CanCarve(hero) || NeedsTrinket(hero);

        private bool CanForge(HeroProgress hero) => Gear.All.Any(g => _profile.CanForge(hero, g));

        private bool CanCarve(HeroProgress hero) => Rune.All.Any(r => _profile.CanCarve(hero, r));

        /// <summary>Only a first trinket is news, or the dot would never go away.</summary>
        private bool NeedsTrinket(HeroProgress hero) => hero.Trinkets.Count == 0 && _profile.CanBuyTrinket(hero, Trinket.All[0]);
    }
}
