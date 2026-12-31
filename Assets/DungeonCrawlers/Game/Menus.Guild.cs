using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // The guild hall: improvements for every party, and the great works that cost a fortune.
    public sealed partial class Menus
    {
        private static readonly string[] GuildPages = { "Improvements", "Great works" };

        private readonly Row[] _guild = new Row[GuildUpgrade.All.Count];
        private readonly Row[] _works = new Row[GreatWork.All.Count];
        private readonly Text[] _guildTabs = new Text[GuildPages.Length];
        private readonly Image[] _guildDots = new Image[GuildPages.Length];
        private readonly GameObject[] _guildBodies = new GameObject[GuildPages.Length];
        private GameObject _guildScreen;
        private Text _guildGold;
        private int _guildPage;

        /// <summary>Shows the improvements or the great works at the guild hall.</summary>
        public void ShowGuildPage(int page)
        {
            _guildPage = page;
            RefreshTown();
        }

        private void BuildGuildScreen()
        {
            _guildScreen = Room("Guild screen", "Guild hall");
            _guildGold = AddHeader(_guildScreen);
            for (int i = 0; i < GuildPages.Length; i++)
            {
                int page = i;
                Button tab = SmallButton(_guildScreen.transform, Top, GuildPages[i], new Vector2((i - 0.5f) * 432f, -96f),
                    new Vector2(428f, 44f), () => ShowGuildPage(page));
                WithTip(tab, i == 0 ? "Improvements that help every party in every run." : "Great works cost a lot of gold and change more than numbers.");
                _guildTabs[i] = tab.GetComponentInChildren<Text>();
                _guildDots[i] = _kit.Badge(tab.transform, new Vector2(1f, 0.5f), new Vector2(-20f, 0f));
                RectTransform body = _kit.Box(_guildScreen.transform, GuildPages[i], Color.clear).rectTransform;
                UiKit.Fill(body);
                _guildBodies[i] = body.gameObject;
            }

            for (int i = 0; i < _guild.Length; i++)
            {
                GuildUpgrade upgrade = GuildUpgrade.All[i];
                _guild[i] = AddGuildRow(0, i, () => Try(_profile.Buy(upgrade)));
            }

            for (int i = 0; i < _works.Length; i++)
            {
                GreatWork work = GreatWork.All[i];
                _works[i] = AddGuildRow(1, i, () => Try(_profile.Build(work)));
            }
        }

        private Row AddGuildRow(int page, int index, System.Action buy)
        {
            var size = new Vector2(860f, 118f);
            Row row = AddRow(_guildBodies[page].transform, Vector2.zero, size, 30, 22, buy);
            UiKit.Place((RectTransform)row.Button.transform, Top, new Vector2(0f, -154f - index * 134f), size);
            WithTip(row.Button, page == 0 ? "Buys the next rank. It lasts for good and helps every hero, new ones too." : "Pays for the next step of this work. It lasts for good.");
            return row;
        }

        private void RefreshGuild()
        {
            _guildGold.text = GoldText;
            for (int i = 0; i < GuildPages.Length; i++)
            {
                _guildBodies[i].SetActive(i == _guildPage);
                ShowTab(_guildTabs[i], i == _guildPage);
            }

            _guildDots[0].enabled = CanImprove;
            _guildDots[1].enabled = CanBuildSomethingNew;
            for (int i = 0; i < _guild.Length; i++)
            {
                GuildUpgrade upgrade = GuildUpgrade.All[i];
                int rank = _profile.GuildRank(upgrade);
                _guild[i].Title.text = $"{upgrade.Name} {rank}/{upgrade.MaxRank}";
                _guild[i].Body.text = upgrade.Describe(rank);
                ShowGoldCost(_guild[i].Cost, rank >= upgrade.MaxRank, GuildUpgrade.CostAfter(rank));
            }

            for (int i = 0; i < _works.Length; i++)
            {
                GreatWork work = GreatWork.All[i];
                int rank = _profile.WorkRank(work);
                _works[i].Title.text = work.MaxRank == 1 ? work.Name : work == GreatWork.HallOfHeroes ? $"{work.Name}, rank {rank}" : $"{work.Name} {rank}/{work.MaxRank}";
                _works[i].Body.text = work.Describe(rank);
                ShowGoldCost(_works[i].Cost, rank >= work.MaxRank, work.CostAfter(rank));
            }
        }

        private bool HasGuildNews => CanImprove || CanBuildSomethingNew;

        private bool CanImprove => GuildUpgrade.All.Any(_profile.CanBuy);

        /// <summary>Leaves out the one that never ends, or the dot would never go away.</summary>
        private bool CanBuildSomethingNew => GreatWork.All.Any(w => w != GreatWork.HallOfHeroes && _profile.CanBuild(w));
    }
}
