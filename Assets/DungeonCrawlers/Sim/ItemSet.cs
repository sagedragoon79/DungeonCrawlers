using System.Collections.Generic;
using System.Linq;

namespace DungeonCrawlers.Sim
{
    public enum SetGroup
    {
        Class,
        Prestige,
        Role
    }

    /// <summary>
    /// Items that do more together. Two of them give a small bonus, and all three change how a hero fights. The numbers are in
    /// <see cref="SimConfig"/>, and what happens in a fight is in CombatSim.Sets.cs and CombatSim.PrestigeSets.cs.
    /// </summary>
    public sealed class ItemSet
    {
        /// <summary>How many worn pieces bring the small bonus, and the one that changes the hero.</summary>
        public const int SmallCount = 2;
        public const int FullCount = 3;

        /// <summary>Where the pieces for a class or a prestige class go, and those for a role.</summary>
        public static readonly IReadOnlyList<ItemSlot> Suit = new[] { ItemSlot.Helm, ItemSlot.Chest, ItemSlot.Legs };
        public static readonly IReadOnlyList<ItemSlot> Jewelry = new[] { ItemSlot.Neck, ItemSlot.Charm, ItemSlot.SecondCharm };

        /// <summary>
        /// What the bonuses are worth when items are compared, in percent of damage. A full set is worth about as much as
        /// what three legendary items have on top of it: their powers and better numbers.
        /// </summary>
        private const float SmallWorth = 10f;
        private const float FullWorth = 110f;
        private const float RoleWorth = 110f;

        /// <summary>For a role that is not the hero's own.</summary>
        private const float OddRoleWorth = 55f;

        /// <summary>Written to save files, so it must never change.</summary>
        public readonly string Id;
        public readonly SetGroup Group;
        public readonly string Name;

        /// <summary>Whom it is for. Means nothing for a role.</summary>
        public readonly HeroClass Class;

        /// <summary>Null unless it is made for one.</summary>
        public readonly PrestigeClass Prestige;

        /// <summary>Means nothing for other sets.</summary>
        public readonly HeroRole Role;

        /// <summary>What all three pieces do together.</summary>
        public readonly string Description;

        private readonly (Affix Affix, int Value)[] _small;

        /// <summary>The kind and the name of each piece, in the order of <see cref="Places"/>.</summary>
        private readonly (string Base, string Name)[] _pieces;

        private ItemSet(string id, SetGroup group, HeroClass heroClass, PrestigeClass prestige, HeroRole role, string name,
            (Affix, int)[] small, string description, (string, string)[] pieces)
        {
            Id = id;
            Group = group;
            Class = heroClass;
            Prestige = prestige;
            Role = role;
            Name = name;
            Description = description;
            _small = small;
            _pieces = pieces;
        }

        private static ItemSet ForClass(string id, HeroClass heroClass, string name, Affix small, int value, string description,
            params (string, string)[] pieces) =>
            new ItemSet(id, SetGroup.Class, heroClass, null, default, name, new[] { (small, value) }, description, pieces);

        private static ItemSet ForPrestige(string id, string prestige, string name, Affix small, int value, string description,
            params (string, string)[] pieces) =>
            new ItemSet(id, SetGroup.Prestige, PrestigeClass.Find(prestige).Class, PrestigeClass.Find(prestige), default, name,
                new[] { (small, value) }, description, pieces);

        private static ItemSet ForRole(string id, HeroRole role, string name, (Affix, int)[] small, string description,
            params (string, string)[] pieces) =>
            new ItemSet(id, SetGroup.Role, default, null, role, name, small, description, pieces);

        /// <summary>Where its pieces go.</summary>
        public IReadOnlyList<ItemSlot> Places => Group == SetGroup.Role ? Jewelry : Suit;

        /// <summary>"Paladin", "Crusader" or "Tank".</summary>
        public string Owner => Group == SetGroup.Role ? Role.ToString() : Prestige?.Name ?? Class.ToString();

        /// <summary>What two pieces do, such as "Health +12%".</summary>
        public string SmallDescription => string.Join(", ", _small.Select(s => s.Affix.Describe(s.Value)));

        public string PieceName(ItemSlot place) => _pieces[IndexOf(place)].Name;

        public ItemBase PieceKind(ItemSlot place) => ItemBase.Find(_pieces[IndexOf(place)].Base);

        private int IndexOf(ItemSlot place) => place - Places[0];

        /// <summary>Whether a hero of a class can put its pieces on. The bonus of a prestige class needs the hero to have that.</summary>
        public bool IsFor(HeroClass heroClass) => Group == SetGroup.Role || Class == heroClass;

        /// <param name="worn">How many pieces the hero wears.</param>
        /// <param name="role">What the hero is good at.</param>
        public float WorthOf(int worn, HeroRole role) => worn < SmallCount ? 0f : worn < FullCount ? SmallWorth
            : Group != SetGroup.Role ? FullWorth : Role == role ? RoleWorth : OddRoleWorth;

        internal void ApplySmallTo(HeroStats stats)
        {
            foreach ((Affix affix, int value) in _small) affix.ApplyTo(stats, value);
        }

        /// <summary>One for each class in the order of <see cref="HeroClass"/>, one for each prestige class, and one for each role.</summary>
        public static readonly IReadOnlyList<ItemSet> All = new[]
        {
            ForClass("dawnguard", HeroClass.Paladin, "Dawnguard", Affix.Health, 12,
                "The button ability also shields the whole party, which takes 35% less damage for 4 seconds.",
                ("greathelm", "Crown of Daybreak"), ("plate", "Dawnguard Plate"), ("greaves", "Dawnguard Greaves")),
            ForClass("thousand-quills", HeroClass.Ranger, "Thousand Quills", Affix.Haste, 8,
                "Every fourth attack also shoots in all directions.",
                ("hood", "Fletcher's Hood"), ("leather", "Quillhide"), ("breeches", "Quillstep Breeches")),
            ForClass("threefold", HeroClass.Wizard, "Threefold Star", Affix.AbilityPower, 15,
                "Every third attack splits into three, and the two new shots hit twice as hard.",
                ("circlet", "Triune Circlet"), ("robe", "Robe of Three Skies"), ("skirts", "Skirts of Three Winds")),
            ForClass("overflowing-grace", HeroClass.Cleric, "Overflowing Grace", Affix.Healing, 15,
                "Healing that nobody needs becomes holy fire around the Cleric.",
                ("circlet", "Brimming Halo"), ("robe", "Vestment of Plenty"), ("skirts", "Skirts of Plenty")),
            ForClass("nights-edge", HeroClass.Rogue, "Night's Edge", Affix.CritDamage, 30,
                "Every critical hit brings the button ability back 0.9 seconds sooner.",
                ("hood", "New Moon Cowl"), ("leather", "Shroud of Dusk"), ("breeches", "Dusk Breeches")),
            ForClass("wildheart", HeroClass.Druid, "Wildheart", Affix.Recharge, 12,
                "Every fourth attack roots everyone around its target and heals the party by 2%.",
                ("hood", "Antlers of the First Tree"), ("leather", "Mossmantle"), ("breeches", "Rootwalkers")),
            ForClass("soulbinder", HeroClass.Warlock, "Soulbinder", Affix.Power, 8,
                "Every sixth cursed enemy that dies rises and fights for the Warlock for 8 seconds.",
                ("circlet", "The Hungry Circlet"), ("robe", "Gravecloth"), ("skirts", "Gravewalker Skirts")),
            ForClass("red-harvest", HeroClass.Barbarian, "Red Harvest", Affix.LifeSteal, 5,
                "Every kill makes the Barbarian hit 3% harder, up to 75%. It lasts until 4 seconds pass without one.",
                ("hood", "Tally of Skulls"), ("leather", "Bloodstained Pelt"), ("breeches", "Reaper's Breeches")),
            ForClass("unbroken-line", HeroClass.Fighter, "Unbroken Line", Affix.Protection, 14,
                "Every third attack also strikes everyone around the Fighter and throws them back.",
                ("greathelm", "Helm of the Shieldwall"), ("plate", "Bulwark of the Line"), ("greaves", "Linebreaker Greaves")),
            ForClass("grand-finale", HeroClass.Bard, "Grand Finale", Affix.Recharge, 12,
                "The button ability also readies everyone's automatic ability, and the party attacks 15% faster for 5 seconds.",
                ("hood", "Encore Hat"), ("leather", "Showstopper"), ("breeches", "Dancing Breeches")),
            ForClass("storm-circle", HeroClass.Shaman, "Storm Circle", Affix.Power, 8,
                "Every fourth attack calls lightning down on five enemies around the party.",
                ("hood", "Eye of the Storm"), ("leather", "Rainwalker"), ("breeches", "Thunderstep Breeches")),

            ForPrestige("walking-pyre", "crusader", "Walking Pyre", Affix.Power, 8,
                "Consecration walks along with the Crusader, and is a quarter stronger.",
                ("greathelm", "Helm of the Pyre"), ("plate", "Plate of the Pyre"), ("greaves", "Ashwalkers")),
            ForPrestige("twin-aegis", "guardian", "Twin Aegis", Affix.Protection, 14,
                "Divine Shield lasts 1 second longer and also covers the two heroes who are hurt most.",
                ("greathelm", "Watcher's Helm"), ("plate", "Plate of Two Shields"), ("greaves", "Unmoved Greaves")),
            ForPrestige("long-memory", "avenger", "Long Memory", Affix.Health, 12,
                "Day of Wrath lasts 1 second longer, and every blow taken makes the next swing 80% harder, up to 800%.",
                ("greathelm", "Helm of Old Wounds"), ("plate", "Plate of Old Wounds"), ("greaves", "Greaves of Return")),
            ForPrestige("endless-hunt", "monster-hunter", "Endless Hunt", Affix.BigEnemies, 15,
                "A marked enemy that dies passes its mark to the strongest one near, along with an arrow.",
                ("hood", "Trophy Hood"), ("leather", "Coat of Trophies"), ("breeches", "Tracker's Breeches")),
            ForPrestige("third-wolf", "beastmaster", "The Third Wolf", Affix.Haste, 8,
                "A third wolf joins. Every kill makes all of them 5% stronger, up to 100%, until 5 seconds pass without one.",
                ("hood", "Wolfhead Hood"), ("leather", "Packleader's Pelt"), ("breeches", "Breeches of the Chase")),
            ForPrestige("second-thunder", "arcane-archer", "Second Thunder", Affix.AbilityArea, 15,
                "Every arrow that explodes sets off a second, wider explosion with 70% of its strength.",
                ("hood", "Hood of Echoes"), ("leather", "Leather of Echoes"), ("breeches", "Stormrunner Breeches")),
            ForPrestige("chain-of-embers", "pyromancer", "Chain of Embers", Affix.AbilityPower, 15,
                "Burning enemies explode when they die, and set fire to those around them.",
                ("circlet", "Crown of Embers"), ("robe", "Robe of Embers"), ("skirts", "Skirts of Embers")),
            ForPrestige("glass-winter", "cryomancer", "Glass Winter", Affix.Recharge, 12,
                "Frozen enemies shatter when they die. The splinters hurt and chill everyone around them.",
                ("circlet", "Icicle Circlet"), ("robe", "Robe of Glass"), ("skirts", "Skirts of First Snow")),
            ForPrestige("held-breath", "archmage", "Held Breath", Affix.Recharge, 12,
                "Every Magic Missile sent out while time stands still strikes a second time when it goes on.",
                ("circlet", "Clockwork Circlet"), ("robe", "Robe of the Stopped Hour"), ("skirts", "Skirts of the Last Second")),
            ForPrestige("second-skin", "high-priest", "Second Skin", Affix.Healing, 15,
                "Healing beyond full health becomes a shield, up to 35% of the hero's health.",
                ("circlet", "Halo of Mercy"), ("robe", "Vestment of Mercy"), ("skirts", "Skirts of Mercy")),
            ForPrestige("third-bell", "war-priest", "The Third Bell", Affix.Power, 8,
                "Every third Hammer Pulse calls a pillar of light down on the nearest enemy.",
                ("circlet", "Bellringer's Halo"), ("robe", "Vestment of Thunder"), ("skirts", "Skirts of the March")),
            ForPrestige("wandering-shrine", "oracle", "Wandering Shrine", Affix.Healing, 15,
                "Hallowed Ground moves along with the party.",
                ("circlet", "Halo of the Pilgrim"), ("robe", "Vestment of the Pilgrim"), ("skirts", "Skirts of the Pilgrim")),
            ForPrestige("unfinished-list", "assassin", "Unfinished List", Affix.CritDamage, 30,
                "A kill with Assassinate brings it back 7.5 seconds sooner.",
                ("hood", "Hood of Names"), ("leather", "Coat of Names"), ("breeches", "Breeches of the Last Step")),
            ForPrestige("dance-partner", "shadowdancer", "Dance Partner", Affix.CritChance, 10,
                "Every strike of Shadow Dance leaves a shadow, which strikes once more a moment later.",
                ("hood", "Masquerade Hood"), ("leather", "Leather of the Second Dancer"), ("breeches", "Breeches of the Second Step")),
            ForPrestige("parting-gift", "trickster", "Parting Gift", Affix.Haste, 8,
                "The decoy bursts into 24 slowing daggers.",
                ("hood", "Jester's Hood"), ("leather", "Coat of Many Pockets"), ("breeches", "Vanishing Breeches")),
            ForPrestige("mountain-bear", "shapeshifter", "Mountain Bear", Affix.Health, 12,
                "Roar makes the bear huge for 7 seconds. It reaches farther, hits 30% harder and takes 20% less damage.",
                ("hood", "Bearskull Hood"), ("leather", "Hide of the Mountain"), ("breeches", "Breeches of the Den")),
            ForPrestige("twin-tempest", "stormcaller", "Twin Tempest", Affix.AbilityPower, 15,
                "The Tempest splits in two when it kills, and the new storm goes to the next crowd.",
                ("hood", "Hood of Dark Skies"), ("leather", "Leather of Dark Skies"), ("breeches", "Rainstep Breeches")),
            ForPrestige("last-blossom", "grove-keeper", "Last Blossom", Affix.Healing, 15,
                "When the Ancient Grove ends, flowers bloom around the party and heal everyone by 3% each second, for 8 seconds.",
                ("hood", "Blossom Crown"), ("leather", "Leather of Living Bark"), ("breeches", "Rootbound Breeches")),
            ForPrestige("restless-bones", "necromancer", "Restless Bones", Affix.Power, 8,
                "Raised skeletons burst into bone spikes when their time is up. They hurt and hold enemies.",
                ("circlet", "Bone Circlet"), ("robe", "Robe of the Boneyard"), ("skirts", "Skirts of the Boneyard")),
            ForPrestige("open-contract", "demonologist", "Open Contract", Affix.AbilityPower, 15,
                "The demon stays for 6 seconds, and strikes the biggest crowd again each second.",
                ("circlet", "Horned Circlet"), ("robe", "Robe of the Contract"), ("skirts", "Skirts of the Seventh Circle")),
            ForPrestige("chain-letter", "hexer", "Chain Letter", Affix.Recharge, 12,
                "A cursed enemy that dies passes its curse on to three others.",
                ("circlet", "Circlet of Ill Omen"), ("robe", "Robe of Ill Omen"), ("skirts", "Skirts of Ill Omen")),
            ForPrestige("endless-rage", "berserker", "Endless Rage", Affix.Haste, 8,
                "Every kill makes a Frenzy last 0.8 seconds longer, up to 10 seconds, and heals 3% of full health.",
                ("hood", "Hood of Rage"), ("leather", "Pelt of Rage"), ("breeches", "Breeches of Rage")),
            ForPrestige("the-dam", "juggernaut", "The Dam", Affix.Protection, 14,
                "Damage held back by Unstoppable heals the Juggernaut when it ends, and bursts out to weaken enemies.",
                ("hood", "Hood of the Dam"), ("leather", "Pelt of the Dam"), ("breeches", "Breeches of the Dam")),
            ForPrestige("second-leap", "blood-reaver", "Second Leap", Affix.LifeSteal, 5,
                "A Crimson Leap into three or more enemies can be followed by another one at once, up to twice.",
                ("hood", "Crimson Hood"), ("leather", "Crimson Pelt"), ("breeches", "Crimson Breeches")),
            ForPrestige("steel-chorus", "blademaster", "Steel Chorus", Affix.Haste, 8,
                "Every Rally sets off a long Blade Storm too, five times as strong and wider.",
                ("greathelm", "Swordsinger's Helm"), ("plate", "Swordsinger's Plate"), ("greaves", "Swordsinger's Greaves")),
            ForPrestige("spear-garden", "dragoon", "Spear Garden", Affix.AbilityPower, 15,
                "Dragon Leap leaves spears in the ground for 4 seconds, which hurt enemies and hold them in place.",
                ("greathelm", "Dragonwing Helm"), ("plate", "Dragonscale Plate"), ("greaves", "Skyfall Greaves")),
            ForPrestige("mirror-wall", "knight", "Mirror Wall", Affix.Protection, 14,
                "Shield Wall lasts 1 second longer, and throws the damage it blocks back at everyone around.",
                ("greathelm", "Mirrored Helm"), ("plate", "Mirrored Plate"), ("greaves", "Mirrored Greaves")),
            ForPrestige("unbroken-song", "skald", "Unbroken Song", Affix.Recharge, 12,
                "Each War Song is 15% faster than the last, up to 75%, until a hero falls.",
                ("hood", "Hood of the Saga"), ("leather", "Coat of the Saga"), ("breeches", "Breeches of the Saga")),
            ForPrestige("da-capo", "virtuoso", "Da Capo", Affix.Haste, 8,
                "Music that has reached its last target starts over once, at 60% strength.",
                ("hood", "Maestro's Hat"), ("leather", "Maestro's Coat"), ("breeches", "Maestro's Breeches")),
            ForPrestige("quarrel-song", "siren", "Quarrel Song", Affix.AbilityPower, 15,
                "Enemies pulled together by Siren's Call fight each other for 3 seconds.",
                ("hood", "Shell Crown"), ("leather", "Coat of Scales"), ("breeches", "Tidewalker Breeches")),
            ForPrestige("forked-link", "spiritwalker", "Forked Link", Affix.Healing, 15,
                "Spirit Link reaches a second hero, and both take 40% less damage for 4 seconds.",
                ("hood", "Hood of Two Spirits"), ("leather", "Coat of Two Spirits"), ("breeches", "Breeches of Two Spirits")),
            ForPrestige("volcano-heart", "elementalist", "Volcano Heart", Affix.AbilityPower, 15,
                "The Fire Totem erupts every 2 seconds and once more when it ends. Lava hits everyone around it.",
                ("hood", "Hood of Cinders"), ("leather", "Coat of Cinders"), ("breeches", "Lavastride Breeches")),
            ForPrestige("deep-roots", "earthbinder", "Deep Roots", Affix.AbilityArea, 15,
                "Enemies in reach of the Earth Totem take 75% more damage from everyone.",
                ("hood", "Hood of Clay"), ("leather", "Coat of Stone"), ("breeches", "Breeches of Bedrock")),

            ForRole("shepherd", HeroRole.Tank, "The Shepherd", new[] { (Affix.Health, 12) },
                "Hits on heroes close by land on the wearer instead and hurt 75% less, while the wearer has over 35% health.",
                ("amulet", "Shepherd's Bell"), ("ring", "Ring of the Fold"), ("ring", "Ring of the Crook")),
            ForRole("tally", HeroRole.Damage, "The Tally", new[] { (Affix.CritChance, 12) },
                "Every kill close by makes the next attack 12% stronger, up to 180%.",
                ("torc", "Torc of the Count"), ("ring", "Ring of the First Mark"), ("ring", "Ring of the Last Mark")),
            ForRole("open-hand", HeroRole.Support, "The Open Hand", new[] { (Affix.Healing, 12), (Affix.Recharge, 8) },
                "The button ability also gives everyone a shield of 7% of their health, and brings their button back 1 second sooner.",
                ("locket", "Locket of the Open Hand"), ("ring", "Ring of Giving"), ("ring", "Ring of Thanks"))
        };

        private static readonly Dictionary<string, ItemSet> ById = All.ToDictionary(s => s.Id);

        /// <returns>Null for an empty or unknown id.</returns>
        public static ItemSet Find(string id) => id != null && ById.TryGetValue(id, out ItemSet set) ? set : null;

        public static ItemSet For(HeroClass heroClass) => All[(int)heroClass];

        public static ItemSet For(PrestigeClass prestige) => All.First(s => s.Prestige == prestige);

        public static ItemSet For(HeroRole role) => All.First(s => s.Group == SetGroup.Role && s.Role == role);
    }
}
