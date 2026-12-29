namespace DungeonCrawlers.Sim
{
    /// <summary>What a hero lost health to. The names are written into the run history, so never rename one.</summary>
    public enum HurtBy
    {
        BossBite,
        BossCharge,
        BossShot,

        /// <summary>Eruptions, rings, lines of fire and pools a boss made.</summary>
        BossArea,

        WardenScythe,
        WardenTouch,

        /// <summary>A bite, a blow or a dash of an ordinary enemy.</summary>
        Monster,
        MonsterShot,

        /// <summary>Everything ordinary enemies throw, blow up or leave behind.</summary>
        MonsterArea,

        Mimic,

        /// <summary>One in the floor.</summary>
        Trap,
        ChestTrap,

        /// <summary>The floor of the dungeon, falling stars and the vault.</summary>
        Dungeon,

        /// <summary>What comes down on the party after the boss is dead.</summary>
        Escape
    }

    public readonly struct HeroFall
    {
        public readonly HurtBy By;

        /// <summary>Seconds into the run.</summary>
        public readonly float At;

        public HeroFall(HurtBy by, float at)
        {
            By = by;
            At = at;
        }
    }
}
