namespace DungeonCrawlers.Game
{
    /// <summary>Every sound of the game. Each has a file of the same name, or several that take turns: Hit 1, Hit 2 and so on.</summary>
    public enum SoundKind
    {
        None,

        // Plain attacks and blows, heard all the time
        Sweep,
        Arrow,
        Throw,
        FireShot,
        FrostShot,
        ShadowShot,
        ArcaneShot,
        Thorns,
        Pulse,
        Zap,
        Note,
        Blast,
        Hit,
        Crit,
        Death,
        Shatter,
        Gem,

        // Abilities and team techniques, by what they are made of
        Fire,
        Frost,
        Thunder,
        Holy,
        Nature,
        Shadow,
        Arcane,
        Slam,
        Blades,
        ArrowRain,
        Falling,
        Smoke,
        Bones,
        Music,
        Heal,
        Shield,
        Roar,
        Horn,
        Clock,

        // The party
        Hurt,
        Fallen,
        Revived,
        LevelUp,
        Scoot,

        // Bosses
        BossArrives,
        BossWarns,
        FloorWarns,
        ScytheWarns,
        BossCharges,
        BossShoots,
        BossRages,
        BossDazed,
        BossVanishes,
        BossFalls,
        Shriek,
        Inhale,
        Bite,
        WardenArrives,
        Scythe,
        Eruption,
        Hatch,

        // The dungeon
        Discovery,
        Chest,
        Coins,
        Pickup,
        Item,
        RareItem,
        Key,
        Door,
        Gate,
        Smash,
        Trap,
        Disarm,
        Prayer,
        Curse,
        Water,
        Goblin,
        Soul,
        Torch,
        Alarm,
        Rune,

        // Puzzles. One chime for each singing stone, from low to high
        Chime1,
        Chime2,
        Chime3,
        Chime4,
        Chime5,
        Solved,

        // Menus
        Click,
        Choose,
        Buy,
        Technique,
        Victory,
        Defeat
    }
}
