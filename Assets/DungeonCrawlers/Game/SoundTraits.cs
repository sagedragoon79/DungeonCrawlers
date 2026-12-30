namespace DungeonCrawlers.Game
{
    /// <summary>How much a sound matters when many want to be heard at once.</summary>
    public enum SoundRank
    {
        /// <summary>Attacks and hits. There are always more of them than anyone can hear.</summary>
        Small,
        Normal,

        /// <summary>Rare moments, such as a fallen hero or an opened chest.</summary>
        Big,

        /// <summary>The player has to react. Everything else, music included, steps back for a moment.</summary>
        Warning
    }

    /// <summary>How loud and how often a sound may play.</summary>
    public readonly struct SoundTraits
    {
        public readonly SoundRank Rank;
        public readonly float Volume;

        /// <summary>Seconds before the same sound may start again.</summary>
        public readonly float Gap;

        /// <summary>How many of the same sound may overlap.</summary>
        public readonly int Most;

        private SoundTraits(SoundRank rank, float volume, float gap, int most)
        {
            Rank = rank;
            Volume = volume;
            Gap = gap;
            Most = most;
        }

        private static SoundTraits Small(float volume, float gap, int most = 2) => new SoundTraits(SoundRank.Small, volume, gap, most);
        private static SoundTraits Normal(float volume, float gap = 0.15f, int most = 2) => new SoundTraits(SoundRank.Normal, volume, gap, most);
        private static SoundTraits Big(float volume, float gap = 0.4f, int most = 1) => new SoundTraits(SoundRank.Big, volume, gap, most);
        private static SoundTraits Warning(float volume) => new SoundTraits(SoundRank.Warning, volume, 0.25f, 2);

        public static SoundTraits Of(SoundKind kind)
        {
            switch (kind)
            {
                case SoundKind.Sweep: return Small(0.3f, 0.12f);
                case SoundKind.Arrow:
                case SoundKind.Throw: return Small(0.28f, 0.1f);
                case SoundKind.FireShot:
                case SoundKind.FrostShot:
                case SoundKind.ShadowShot:
                case SoundKind.ArcaneShot: return Small(0.26f, 0.12f);
                case SoundKind.Thorns:
                case SoundKind.Pulse:
                case SoundKind.Note: return Small(0.28f, 0.15f);
                case SoundKind.Zap: return Small(0.24f, 0.12f);
                case SoundKind.Blast: return Small(0.3f, 0.15f);
                case SoundKind.Hit: return Small(0.22f, 0.1f);
                case SoundKind.Crit: return Small(0.3f, 0.12f);
                case SoundKind.Death: return Small(0.27f, 0.11f);
                case SoundKind.Shatter: return Small(0.32f, 0.12f);
                case SoundKind.Gem: return Small(0.18f, 0.07f);

                case SoundKind.Shadow:
                case SoundKind.Blades: return Normal(0.42f, 0.2f);
                case SoundKind.Hurt: return Normal(0.38f, 0.45f, 1);
                case SoundKind.BossShoots: return Normal(0.45f, 0.14f);
                case SoundKind.Eruption: return Normal(0.42f, 0.22f);
                case SoundKind.Coins:
                case SoundKind.Item:
                case SoundKind.Soul: return Normal(0.5f, 0.1f);
                case SoundKind.Click: return Normal(0.4f, 0.03f);

                // Notes of a tune, so they come at one pitch and never skip.
                case SoundKind.Chime1:
                case SoundKind.Chime2:
                case SoundKind.Chime3:
                case SoundKind.Chime4:
                case SoundKind.Chime5: return Big(0.6f, 0.1f, 2);
                case SoundKind.Solved: return Big(0.75f);

                case SoundKind.Fallen:
                case SoundKind.Revived:
                case SoundKind.LevelUp:
                case SoundKind.RareItem:
                case SoundKind.Chest:
                case SoundKind.Alarm:
                case SoundKind.BossRages:
                case SoundKind.BossDazed:
                case SoundKind.BossCharges:
                case SoundKind.Shriek:
                case SoundKind.Bite:
                case SoundKind.Scythe: return Big(0.7f);
                case SoundKind.Choose:
                case SoundKind.Buy: return Big(0.55f, 0.05f);
                case SoundKind.BossFalls:
                case SoundKind.Technique:
                case SoundKind.Victory:
                case SoundKind.Defeat: return Big(0.8f);

                case SoundKind.BossArrives:
                case SoundKind.WardenArrives: return Warning(0.9f);
                case SoundKind.Inhale:
                case SoundKind.BossWarns:
                case SoundKind.FloorWarns:
                case SoundKind.ScytheWarns: return Warning(0.75f);
                default: return Normal(0.5f);
            }
        }
    }
}
