using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // A page of the blacksmith: what is done with the whole bag at once.
    public sealed partial class Menus
    {
        private const float BagRowStep = 96f;

        private Row _wearBest;
        private Row _leaning;
        private Row _sellRest;
        private Row _disenchantRest;
        private Row _tidyUp;

        private void BuildBagPage(Transform body)
        {
            _wearBest = AddBagRow(body, 0, () => Dress(_profile.WearBest()));
            _leaning = AddBagRow(body, 1, () =>
            {
                Profile.ChangeLeaning(_chosen);
                Work(true);
            });
            _sellRest = AddBagRow(body, 2, SellRest);
            _disenchantRest = AddBagRow(body, 3, DisenchantRest);
            _tidyUp = AddBagRow(body, 4, () =>
            {
                _profile.TidiesUp = !_profile.TidiesUp;
                Work(true);
            });
            WithTip(_wearBest.Button, "Goes through the four heroes of the party and puts on whatever is better than what they wear. Locked items stay on. What is new gets bound to its hero.");
            WithTip(_leaning.Button, "Decides what the green and red numbers in the bag count, and what \"Dress\" picks. Goes through everything, damage, helping others and toughness.");
            WithTip(_sellRest.Button, "Sells what is worse than what your heroes have, those at home included. The first press only asks.");
            WithTip(_disenchantRest.Button, "Destroys what is worse than what your heroes have, for essence instead of gold. The first press only asks.");
            WithTip(_tidyUp.Button, "While this is on, the bag clears itself after each run. Rare and better items always stay.");
        }

        private Row AddBagRow(Transform body, int index, Action onClick) =>
            AddRow(body, new Vector2(SmithLeft, SmithTop - index * BagRowStep), new Vector2(SmithWidth, BagRowStep - 6f), 24, 20, onClick);

        private void SellRest()
        {
            if (_profile.Leftovers.Count == 0 || !IsSure(_sellRest)) return;
            ForgetItem();
            Work(_profile.SellLeftovers());
        }

        private void DisenchantRest()
        {
            if (_profile.Leftovers.Count == 0 || !IsSure(_disenchantRest)) return;
            ForgetItem();
            Work(_profile.DisenchantLeftovers());
        }

        /// <summary>What belongs to a hero takes no room, but it can be spare as well.</summary>
        private string BagText
        {
            get
            {
                int bound = _profile.Bag.Count() - _profile.BagCount;
                return $"Bag: {_profile.BagCount} of {Profile.BagSize}{(bound == 0 ? "" : $", plus {bound} bound")}. Essence: {_profile.Essence:N0}.";
            }
        }

        private void RefreshBagPage()
        {
            _smith.Details.text = BagText;
            IReadOnlyList<Item> spare = _profile.Leftovers;
            int count = spare.Count;
            string name = Profile.NameOf(_chosen);
            ShowBagRow(_wearBest, "Dress the whole party", "Everyone puts on the best the bag has for them.", "",
                _profile.Party.Any(_profile.HasUpgrade) ? UiKit.Gold : UiKit.Muted);
            HeroRole? leaning = Profile.LeaningOf(_chosen);
            ShowBagRow(_leaning, $"{name} dresses for: {LeaningName(leaning)}", "What counts most when gear is picked and compared. Press to change it.", "",
                leaning == null ? Color.white : UiKit.Gold);
            Color any = count == 0 ? UiKit.Muted : Color.white;
            ShowBagRow(_sellRest, count == 0 ? "Nothing to sell" : _selling == (object)_sellRest ? $"Sell {count} for good?" : $"Sell {count} spare",
                "No hero would put them on. Legendary, set and locked items stay.", count == 0 ? "" : $"{spare.Sum(Profile.SellPrice):N0} gold", any);
            ShowBagRow(_disenchantRest, count == 0 ? "Nothing to disenchant" : _selling == (object)_disenchantRest ? $"Destroy {count} for good?" : $"Disenchant {count} spare",
                "Essence pays for better levels and new bonuses.", count == 0 ? "" : $"{spare.Sum(Profile.EssenceFrom):N0} essence", any);
            ShowBagRow(_tidyUp, "Tidy up after runs: " + (_profile.TidiesUp ? "on" : "off"), "Spare common and magic items turn into essence after each run.", "", _profile.TidiesUp ? Done : Color.white);
        }

        private static void ShowBagRow(Row row, string title, string body, string gain, Color color)
        {
            row.Title.text = title;
            row.Title.color = color;
            row.Body.text = body;
            row.Cost.text = gain;
            row.Cost.color = UiKit.Gold;
        }

        private static string LeaningName(HeroRole? leaning) => leaning switch
        {
            HeroRole.Tank => "toughness",
            HeroRole.Damage => "damage",
            HeroRole.Support => "helping others",
            _ => "everything"
        };
    }
}
