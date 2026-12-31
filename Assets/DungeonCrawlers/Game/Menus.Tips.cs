using System;
using System.Collections.Generic;
using System.Linq;
using DungeonCrawlers.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace DungeonCrawlers.Game
{
    // What buttons say about themselves when a mouse rests on them, a finger holds them or a gamepad asks.
    public sealed partial class Menus
    {
        private readonly List<Text> _tipHints = new List<Text>();
        private TipBox _tips;

        /// <summary>Set by the game, because the hint has to name the right button.</summary>
        public bool HasGamepad { get; set; }

        public bool IsTipShown => _tips.IsShown;

        /// <summary>Explains the button that is highlighted, or stops explaining.</summary>
        public void ToggleTip()
        {
            if (_open != null) _tips.Toggle();
        }

        /// <summary>A press somewhere else puts an explanation away.</summary>
        public void HideTip()
        {
            if (_tips.IsShown) _tips.Hide();
        }

        /// <summary>Comes after the screens, so it is drawn above them.</summary>
        private void BuildTips()
        {
            var holder = new GameObject("Tips", typeof(RectTransform));
            holder.transform.SetParent(transform, false);
            UiKit.Fill((RectTransform)holder.transform);
            _tips = holder.AddComponent<TipBox>();
            _tips.Build(_kit);
            _kit.IsHeld = () => _tips.WasHeld;
            foreach (Tip tip in _newTips) tip.Box = _tips;
            _newTips.Clear();
        }

        private readonly List<Tip> _newTips = new List<Tip>();

        private Button WithTip(Button button, Func<string> words)
        {
            Tip tip = button.gameObject.AddComponent<Tip>();
            tip.Words = words;
            _newTips.Add(tip);
            return button;
        }

        private Button WithTip(Button button, string words) => WithTip(button, () => words);

        /// <summary>Nobody would find the explanations by themselves.</summary>
        private void AddTipHint(GameObject room)
        {
            Text hint = _kit.Label(room.transform, 18, TextAnchor.MiddleLeft);
            hint.color = UiKit.Muted;
            UiKit.Place(hint.rectTransform, TopLeft, new Vector2(188f, -12f), new Vector2(240f, 60f));
            _tipHints.Add(hint);
        }

        private void RefreshTipHints()
        {
            string how = (Application.isMobilePlatform ? "Hold a button" : "Point at a button") + (HasGamepad ? " or press Y" : "");
            foreach (Text hint in _tipHints) hint.text = how + "\nto see what it does";
        }

        // Items

        private static string InColor(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";

        /// <summary>Everything about an item, for places where only its picture or name shows.</summary>
        private string TellItem(Item item)
        {
            string power = PowerOf(item);
            IEnumerable<string> lines = new[] { InColor(item.Name, ItemInfo.ColorOf(item.Quality)), InColor(ItemInfo.Describe(item), UiKit.Muted) }
                .Concat(item.RawTexts)
                .Concat(item.Affixes.Select(a => Affix.Find(a.Id)?.Describe(a.Value)).Where(t => t != null).Select(t => InColor(t, ItemInfo.ColorOf(Rarity.Magic))))
                .Concat(PartyNote(item) == "" ? Array.Empty<string>() : new[] { InColor("If several heroes bring the same party bonus, only the best one counts.", UiKit.Muted) })
                .Concat(power == "" ? Array.Empty<string>() : new[] { InColor(power, ItemInfo.ColorOf(item.Quality)) });
            return string.Join("\n", lines);
        }

        private string TellSquare(ItemSlot slot)
        {
            string place = ItemInfo.NameOf(slot).ToLowerInvariant();
            Item worn = _profile.WornBy(_chosen, slot);
            string better = _profile.UpgradesFor(_chosen).Contains(slot) ? "\n" + InColor("The bag has something better.", UiKit.Gold) : "";
            if (Profile.IsSlotLocked(_chosen, slot)) better += "\n" + InColor("This slot is locked.", UiKit.Gold);
            if (worn != null) return $"{TellItem(worn)}{better}\nPress to change it.";
            if (slot == ItemSlot.Offhand && _profile.WornBy(_chosen, ItemSlot.Weapon)?.Kind.IsTwoHanded == true)
                return "The weapon needs both hands. Wearing something here swaps it for a one-handed one.";
            return $"No {place} yet.{better}\nPress to see what the bag has.";
        }

        private string TellBagItem(int row)
        {
            Item[] items = BagOf(_chosen, _itemSlot);
            int index = _bagPage * BagRows + row;
            if (index >= items.Length) return "";
            float gain = _profile.GainFrom(_chosen, items[index], _itemSlot);
            string compared = Mathf.Abs(gain) < 0.5f ? "About as good as what is worn now."
                : gain > 0f ? InColor($"+{gain:0}: better than what is worn now.", Done)
                : InColor($"-{-gain:0}: worse than what is worn now.", CannotAfford);
            return $"{TellItem(items[index])}\n{compared}\nPress to look at it. That does not put it on.";
        }

        private string TellBonus(int index)
        {
            Item item = ShownItem;
            if (item == null || index >= item.Affixes.Count) return "";
            string party = Affix.Find(item.Affixes[index].Id)?.OnlyBestCounts == true ? "Helps the whole party. If several heroes bring it, only the best one counts.\n" : "";
            return party + (index == _bonus ? "This bonus is chosen. The button at the bottom swaps it for another random one."
                : "A random bonus of this item. Press it if you want to swap it for another. Nothing is paid yet.");
        }

        private string TellWear()
        {
            Item item = ShownItem;
            string name = Profile.NameOf(_chosen);
            if (item == null) return "";
            if (_item == null) return $"Puts it back into the bag. Only {name} can wear it again.";
            return item.IsBound ? $"{name} puts it on. What it replaces goes into the bag."
                : $"{name} puts it on. From then on it belongs to {name}, and no other hero can wear it.";
        }

        private string TellImprove()
        {
            Item item = ShownItem;
            if (item == null) return "";
            if (item.Kind.IsUnique) return "The blacksmith can't change this one.";
            if (_bonus >= 0) return "Swaps the chosen bonus for another random one. Each time costs more gold than the last. The rest of the item stays.";
            if (item.Level < _profile.SmithLevel) return $"Raises the item from level {item.Level} to {_profile.SmithLevel}, which makes its numbers bigger. Its bonuses stay the same.";
            return "Items can be raised to the deepest depth you have opened, and this one is there already. Open a deeper one to raise it further.";
        }

        private string TellRune(int index)
        {
            Rune rune = Rune.All[index];
            int rank = _profile.RuneRank(_chosen, rune), stones = _profile.RuneStones(rune), needed = Rune.StonesAfter(rank);
            string from = rune == Rune.OfGravewarden ? "The Gravewarden leaves" : $"The bosses of {InSentence(Dungeon.All.First(d => Rune.OfBoss(d) == rune))} leave";
            string source = $"{from} its stones.";
            if (rank >= Rune.MaxRank) return $"{rune.Name} is as strong as it gets.";
            string next = rank == 0 ? "Carves the rune" : $"Raises it to rank {rank + 1}, so it goes off more often";
            string missing = stones < needed ? $"\n{InColor($"You have {stones} of the {needed} stones it takes.", CannotAfford)}"
                : _profile.Gold < Rune.CostAfter(rank) ? $"\n{InColor("Not enough gold yet.", CannotAfford)}" : "\nThe first press only asks.";
            return $"{next} for {Profile.NameOf(_chosen)}. {source}{missing}";
        }

        private string TellPiece(int index)
        {
            Item piece = _profile.PieceFor(_chosen, ShownSet, ShownSet.Places[index]);
            return piece != null ? TellItem(piece)
                : $"This piece is missing. {Profile.ShardsForPiece} relic shards make one. A shard is left over whenever you disenchant a set piece.";
        }

        // Heroes

        private string TellHero(HeroButton[] buttons, int row, string news)
        {
            if (!buttons[row].Portrait.enabled) return "Shows the other heroes.";
            HeroProgress[] roster = _profile.Roster.ToArray();
            int index = _page * HeroesPerPage(roster.Length) + row;
            if (index >= roster.Length) return "";
            HeroProgress hero = roster[index];
            int place = Array.IndexOf(_profile.Party, hero);
            string where = place < 0 ? "Not in the party now." : $"In the party, number {place + 1}.";
            return $"{InColor(Profile.NameOf(hero), HeroInfo.For(hero.Type).Color)}, {_profile.TitleOf(hero)}\n{where}" + (buttons[row].Dot.enabled ? $"\n{InColor(news, UiKit.Gold)}" : "");
        }

        /// <summary>Where a place of the party is in each formation.</summary>
        private static string Where(int place)
        {
            var config = new SimConfig();
            string In(Formation formation) => Trinket.PlaceOf(config, formation, place) switch
            {
                PartyPlace.Front => "in front",
                PartyPlace.Back => "at the back",
                _ => "in the middle"
            };
            return string.Join(", ", EquipmentInfo.Formations.Select(f => $"{f}: {In(f)}")) + ".";
        }

        private string TellClass(int index)
        {
            HeroClass heroClass = AllClasses[index];
            string summary = HeroInfo.For(heroClass).Summary.Split('\n')[0];
            if (_profile.CountOf(heroClass) == 0) return $"{heroClass}: {summary}\nNot found yet. Look in dungeon cages and at the tavern.";
            HeroProgress hero = _profile.Candidate(_slot, heroClass);
            return $"{heroClass}: {summary}\n" + (hero == null ? "Already in the party." : $"Press to put {Profile.NameOf(hero)} in place {_slot + 1}.");
        }

        private string TellDungeon(Dungeon dungeon)
        {
            if (!_profile.IsOpen(dungeon)) return dungeon == _profile.NextLocked ? WayInto(dungeon) : "The dungeons before this one have to be opened first.";
            string List(IEnumerable<DamageKind> kinds) => string.Join(", ", kinds);
            string text = $"{dungeon.Element} weapons are found here more often than elsewhere.";
            if (dungeon.Weak.Count > 0) text += $"\nElements of your weapons that do more here: {List(dungeon.Weak)}.";
            if (dungeon.Tough.Count > 0) text += $"\nElements that do less: {List(dungeon.Tough)}.";
            return text + "\nPress to pick the party and the depth.";
        }

        private string TellOmen(RunRule omen) =>
            omen == _profile.Omen ? "This changes the next run and is gone after it. Press again to give it back."
            : "Changes the next run only, for better and worse. Taking it is free." + (_profile.Omen == null ? "" : $" It replaces {_profile.Omen.Name}.");

        private string TellPatron(RunRule patron)
        {
            if (patron == _profile.Patron) return "The party follows this god in every run. Press again to follow none.";
            string press = "Free, and it lasts until you change it." + (_profile.Patron == null ? "" : $" You would leave {_profile.Patron.Name}.");
            return string.Join("\n", PatronCard.Of(patron).Select(c => $"{InColor(c.Name, RuleInfo.ColorOf(patron))}: {c.Describe(1)}.").Append(press));
        }

        private string TellPrestige(int index)
        {
            IReadOnlyList<PrestigeClass> choices = PrestigeClass.For(_chosen.Type);
            if (index >= choices.Count) return "";
            PrestigeClass choice = choices[index], taken = _profile.PrestigeOf(_chosen), second = _profile.SecondPrestigeOf(_chosen);
            if (choice == taken && second == null || choice == second) return $"{Profile.NameOf(_chosen)} is a {choice.Name}.";
            if (_profile.CanChoose(_chosen, choice)) return "Free. The first press only asks. It gives the hero new abilities.";
            if (taken == null) return $"Opens at level {HeroLevels.PrestigeLevel}. It gives the hero new abilities.";
            return $"Changing costs {Profile.PrestigeChangeCost(_chosen):N0} gold, and more each time. You are asked before anything is paid.";
        }

        private static string TellOutfit => $"Every hero has {Profile.OutfitCount} outfits: gear, runes and trinkets for different dungeons. Press to change to the next one. A new outfit starts as a copy.";
    }
}
