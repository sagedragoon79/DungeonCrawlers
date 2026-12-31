using System.Collections.Generic;
using DungeonCrawlers.Sim;

namespace DungeonCrawlers.Game
{
    /// <summary>Says which sound belongs to what happens in a fight. Has no Unity code, so the tests can run it.</summary>
    public static class SoundMap
    {
        /// <summary>Boss-sized enemies die with more than a rattle.</summary>
        private const float BigRadius = 0.5f;

        /// <summary>Left without a sound on purpose, mostly because something else is heard at the same moment.</summary>
        public static readonly IReadOnlyCollection<SimEventType> Silent = new HashSet<SimEventType>
        {
            SimEventType.SignatureEnded, SimEventType.TechniqueEnded, SimEventType.HeroLevelUp, SimEventType.ChestHelped,
            SimEventType.WallHelped, SimEventType.ShrineHelped, SimEventType.WardenTouched, SimEventType.RuneFound,
            SimEventType.SleepersFound, SimEventType.EggLaid, SimEventType.TechniqueStarted, SimEventType.PuzzleHelped,
            SimEventType.CausewayGone
        };

        public static SoundKind Of(DeviceKind kind)
        {
            switch (kind)
            {
                case DeviceKind.Seal:
                case DeviceKind.Clutch: return SoundKind.Smash;
                case DeviceKind.Crystal: return SoundKind.Frost;
                default: return SoundKind.Gate;
            }
        }

        public static SoundKind Of(CombatSim sim, in SimEvent simEvent)
        {
            switch (simEvent.Type)
            {
                case SimEventType.HeroShot: return Of(sim.Heroes[simEvent.Subject].Stats.Shot);
                case SimEventType.Lightning: return sim.Heroes[simEvent.Subject].Class == HeroClass.Bard ? SoundKind.Note : SoundKind.Zap;
                case SimEventType.Bloom: return sim.Heroes[simEvent.Subject].Class == HeroClass.Bard ? SoundKind.Music : SoundKind.Heal;
                case SimEventType.DeviceUsed: return Of(sim.Devices[simEvent.Subject].Kind);
                case SimEventType.PrestigeAbility: return Of(sim.Heroes[simEvent.Subject].Stats.Signature);
                case SimEventType.FieldHit: return OfField(sim.Heroes[simEvent.Subject].Stats.Signature);
                case SimEventType.AutoAbility: return Of(sim.Heroes[simEvent.Subject].Stats.Auto);
                case SimEventType.Taunt: return OfTaunt(sim.Heroes[simEvent.Subject].Stats.Signature);
                case SimEventType.Rally:
                    return sim.Heroes[simEvent.Subject].Stats.Signature == Signature.Frenzy ? SoundKind.Roar : SoundKind.Horn;
                case SimEventType.TechniqueHit: return Of(sim.Techniques[simEvent.Subject].Technique.Kind);
                case SimEventType.PickupTaken: return (PickupType)simEvent.Subject == PickupType.Coins ? SoundKind.Coins : SoundKind.Pickup;
                case SimEventType.ItemDropped: return (Rarity)simEvent.Subject >= Rarity.Rare ? SoundKind.RareItem : SoundKind.Item;
                case SimEventType.PowerReleased: return Of((PowerKind)simEvent.Subject);
                case SimEventType.SetReleased: return OfSet(sim.Heroes[simEvent.Subject].Class);
                case SimEventType.EnemyDied: return simEvent.Radius > BigRadius ? SoundKind.Bones : SoundKind.Death;
                case SimEventType.StoneSang:
                case SimEventType.StoneStruck: return SoundKind.Chime1 + simEvent.Subject;
                case SimEventType.ShrineCharged:
                    return sim.Shrines[simEvent.Subject].Kind == ShrineKind.Altar ? SoundKind.Prayer : SoundKind.Curse;
                case SimEventType.SurpriseStarted:
                    return (SurpriseKind)simEvent.Subject == SurpriseKind.TreasureGoblin ? SoundKind.Goblin : SoundKind.Alarm;
                default: return Of(simEvent.Type);
            }
        }

        private static SoundKind Of(PowerKind power)
        {
            switch (power)
            {
                // It would never stop.
                case PowerKind.CinderPath: return SoundKind.None;
                case PowerKind.WarHorn: return SoundKind.Horn;
                case PowerKind.Dawnstone: return SoundKind.Shield;
                case PowerKind.MercysVisor:
                case PowerKind.HeartOfTheCompany: return SoundKind.Heal;
                default: return SoundKind.Arcane;
            }
        }

        private static SoundKind OfSet(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Paladin:
                case HeroClass.Cleric: return SoundKind.Holy;
                case HeroClass.Druid: return SoundKind.Nature;
                case HeroClass.Warlock: return SoundKind.Shadow;
                case HeroClass.Bard: return SoundKind.Music;
                case HeroClass.Shaman: return SoundKind.Zap;
                default: return SoundKind.Arcane;
            }
        }

        private static SoundKind Of(SimEventType type)
        {
            switch (type)
            {
                case SimEventType.Sweep:
                case SimEventType.Spin: return SoundKind.Sweep;
                case SimEventType.ThornsGrew: return SoundKind.Thorns;
                case SimEventType.Pulse: return SoundKind.Pulse;
                case SimEventType.Explosion: return SoundKind.Blast;
                case SimEventType.EnemyHit: return SoundKind.Hit;
                case SimEventType.CriticalHit: return SoundKind.Crit;
                case SimEventType.Shatter:
                case SimEventType.LanternsBroken: return SoundKind.Shatter;
                case SimEventType.GemTaken: return SoundKind.Gem;

                case SimEventType.VolleyHit: return SoundKind.ArrowRain;
                case SimEventType.IceStorm:
                case SimEventType.Blizzard:
                case SimEventType.FrostNova: return SoundKind.Frost;
                case SimEventType.Blastnova:
                case SimEventType.FlameWave:
                case SimEventType.PhoenixRose: return SoundKind.Fire;
                case SimEventType.TimeStop: return SoundKind.Clock;
                case SimEventType.ArcaneNova:
                case SimEventType.Shout: return SoundKind.Roar;
                case SimEventType.SpiritTotem:
                case SimEventType.Entangle: return SoundKind.Nature;
                case SimEventType.Sanctuary: return SoundKind.Holy;
                case SimEventType.LayOnHands:
                case SimEventType.LightningHeal:
                case SimEventType.EnemiesHealed: return SoundKind.Heal;
                case SimEventType.ShadowStrike: return SoundKind.Blades;
                case SimEventType.SoulDrain:
                case SimEventType.CurseBurst: return SoundKind.Shadow;
                case SimEventType.LeapLanded: return SoundKind.Slam;
                case SimEventType.Encore: return SoundKind.Music;
                case SimEventType.RuneReleased:
                case SimEventType.RuleStruck:
                case SimEventType.FigureDone:
                case SimEventType.PatronHelped:
                case SimEventType.DieRolled: return SoundKind.Rune;
                case SimEventType.HitBlocked: return SoundKind.Shield;
                case SimEventType.FrogMade: return SoundKind.Smoke;
                case SimEventType.MimicTamed: return SoundKind.Goblin;
                case SimEventType.AbilityCopied: return SoundKind.Arcane;
                case SimEventType.PopperBurst: return SoundKind.Blast;

                case SimEventType.Scooted: return SoundKind.Scoot;
                case SimEventType.HeroHurt: return SoundKind.Hurt;
                case SimEventType.HeroDowned: return SoundKind.Fallen;
                case SimEventType.HeroRevived:
                case SimEventType.DeathCheated: return SoundKind.Revived;
                case SimEventType.LevelUp: return SoundKind.LevelUp;

                case SimEventType.CrowdGrew: return SoundKind.Alarm;
                case SimEventType.BossArrived: return SoundKind.BossArrives;
                case SimEventType.BossWarnBurst:
                case SimEventType.BossWarnCharge:
                case SimEventType.BossWarnShriek:
                case SimEventType.BossWarnFan: return SoundKind.BossWarns;
                case SimEventType.EnemyWailed:
                case SimEventType.BossWeakened:
                case SimEventType.BossShrieked: return SoundKind.Shriek;
                case SimEventType.BossInhaled: return SoundKind.Inhale;
                case SimEventType.BossGulped: return SoundKind.Bite;
                case SimEventType.BossWarnFloor:
                case SimEventType.VaultFalling:
                case SimEventType.FireWarned:
                case SimEventType.CausewaySinks:
                case SimEventType.TrapTriggered: return SoundKind.FloorWarns;
                case SimEventType.WardenWarned: return SoundKind.ScytheWarns;
                case SimEventType.BossCharged: return SoundKind.BossCharges;
                case SimEventType.BossShot: return SoundKind.BossShoots;
                case SimEventType.BossEnraged:
                case SimEventType.BossChanged:
                case SimEventType.BossSummoned: return SoundKind.BossRages;
                case SimEventType.BossDazed: return SoundKind.BossDazed;
                case SimEventType.BossBlinked:
                case SimEventType.BossDived:
                case SimEventType.LanternRaised: return SoundKind.BossVanishes;
                case SimEventType.BossSurfaced: return SoundKind.Slam;
                case SimEventType.EscapeStarted:
                case SimEventType.WardenBeaten: return SoundKind.BossFalls;
                case SimEventType.WardenArrived: return SoundKind.WardenArrives;
                case SimEventType.WardenCleaved: return SoundKind.Scythe;
                case SimEventType.FireStarted:
                case SimEventType.Eruption: return SoundKind.Eruption;
                case SimEventType.ClutchHatched:
                case SimEventType.EggHatched: return SoundKind.Hatch;
                case SimEventType.ArmorRose: return SoundKind.Bones;

                case SimEventType.ChestAppeared:
                case SimEventType.CageAppeared:
                case SimEventType.ShrineAppeared:
                case SimEventType.PuzzleFound:
                case SimEventType.KeyFound:
                case SimEventType.DesignedMapEntered:
                case SimEventType.RoomFound:
                case SimEventType.DoorFound:
                case SimEventType.SecretFound:
                case SimEventType.SpringFound:
                case SimEventType.ChestTrapFound:
                case SimEventType.TrapFound: return SoundKind.Discovery;
                case SimEventType.ChestOpened: return SoundKind.Chest;
                case SimEventType.HoardTaken:
                case SimEventType.GoblinCaught: return SoundKind.Coins;
                case SimEventType.ItemTaken: return SoundKind.Pickup;
                case SimEventType.KeyTaken: return SoundKind.Key;
                case SimEventType.DoorOpened:
                case SimEventType.WebCut:
                case SimEventType.CageOpened: return SoundKind.Door;
                case SimEventType.WallTooSolid:
                case SimEventType.GateFell:
                case SimEventType.MirrorTurned:
                case SimEventType.GateRose: return SoundKind.Gate;
                case SimEventType.GateBroken:
                case SimEventType.ChestSmashed:
                case SimEventType.WallSmashed:
                case SimEventType.TombOpened:
                case SimEventType.TombCalled:
                case SimEventType.WallBroken: return SoundKind.Smash;
                case SimEventType.ChestTrapSprung:
                case SimEventType.TrapSprung: return SoundKind.Trap;
                case SimEventType.ChestTrapDisarmed:
                case SimEventType.PlatePressed:
                case SimEventType.TrapDisarmed: return SoundKind.Disarm;
                case SimEventType.CausewayRose:
                case SimEventType.SpringUsed: return SoundKind.Water;
                case SimEventType.PortalTaken: return SoundKind.Arcane;
                case SimEventType.MimicWoke: return SoundKind.Roar;
                case SimEventType.GoblinGrabbed:
                case SimEventType.GoblinEscaped: return SoundKind.Goblin;
                case SimEventType.SoulFreed:
                case SimEventType.RiddleAsked:
                case SimEventType.SoulRose: return SoundKind.Soul;
                case SimEventType.TorchLit:
                case SimEventType.TorchPassed: return SoundKind.Torch;
                case SimEventType.DungeonWoke:
                case SimEventType.PuzzleFailed:
                case SimEventType.SleepersWoke: return SoundKind.Alarm;
                case SimEventType.PuzzleSolved: return SoundKind.Solved;
                default: return SoundKind.None;
            }
        }

        public static SoundKind Of(ShotStyle shot)
        {
            switch (shot)
            {
                case ShotStyle.Arrow: return SoundKind.Arrow;
                case ShotStyle.Dagger:
                case ShotStyle.Spear: return SoundKind.Throw;
                case ShotStyle.Firebolt:
                case ShotStyle.Fireball: return SoundKind.FireShot;
                case ShotStyle.Frostbolt: return SoundKind.FrostShot;
                case ShotStyle.ShadowBolt: return SoundKind.ShadowShot;
                default: return SoundKind.ArcaneShot;
            }
        }

        private static SoundKind OfTaunt(Signature signature)
        {
            switch (signature)
            {
                case Signature.Roar: return SoundKind.Roar;
                case Signature.DayOfWrath: return SoundKind.Holy;
                default: return SoundKind.Shield;
            }
        }

        /// <summary>The moment a button of a prestige class is pressed.</summary>
        public static SoundKind Of(Signature signature)
        {
            switch (signature)
            {
                case Signature.Consecration:
                case Signature.HolyWrath: return SoundKind.Holy;
                case Signature.Miracle: return SoundKind.Heal;
                case Signature.KillingShot: return SoundKind.ArrowRain;
                case Signature.Assassinate: return SoundKind.Blades;
                case Signature.CallOfThePack: return SoundKind.Roar;
                case Signature.Starfall: return SoundKind.Falling;
                case Signature.Tempest: return SoundKind.Thunder;
                case Signature.AncientGrove: return SoundKind.Nature;
                case Signature.RaiseTheDead: return SoundKind.Bones;
                case Signature.SummonDemon: return SoundKind.Fire;
                case Signature.Decoy: return SoundKind.Smoke;
                case Signature.SirensCall: return SoundKind.Music;
                default: return SoundKind.Shadow;
            }
        }

        /// <summary>Each time a lasting button hurts someone, which is often, so these are the light sounds.</summary>
        private static SoundKind OfField(Signature signature)
        {
            switch (signature)
            {
                case Signature.Tempest: return SoundKind.Zap;
                case Signature.Starfall: return SoundKind.ArcaneShot;
                case Signature.Consecration: return SoundKind.Pulse;
                case Signature.AncientGrove: return SoundKind.Thorns;
                case Signature.CallOfThePack: return SoundKind.Sweep;
                default: return SoundKind.FireShot;
            }
        }

        public static SoundKind Of(AutoAbility ability)
        {
            switch (ability)
            {
                case AutoAbility.None: return SoundKind.None;
                case AutoAbility.HolyFlare:
                case AutoAbility.Rebuke:
                case AutoAbility.Smite: return SoundKind.Holy;
                case AutoAbility.LayOnHands:
                case AutoAbility.Prayer:
                case AutoAbility.GuardianAngel:
                case AutoAbility.HealingBloom:
                case AutoAbility.Regrowth:
                case AutoAbility.SpiritLink: return SoundKind.Heal;
                case AutoAbility.Foresight:
                case AutoAbility.Unstoppable:
                case AutoAbility.Parry:
                case AutoAbility.HoldTheLine: return SoundKind.Shield;
                case AutoAbility.Caltrops:
                case AutoAbility.BearTrap: return SoundKind.Trap;
                case AutoAbility.WolfGuard:
                case AutoAbility.Bloodlust:
                case AutoAbility.BattleShout: return SoundKind.Roar;
                case AutoAbility.ArcaneBurst:
                case AutoAbility.ArcaneNova: return SoundKind.Arcane;
                case AutoAbility.FlameWave:
                case AutoAbility.Hellfire:
                case AutoAbility.LavaBurst: return SoundKind.Fire;
                case AutoAbility.FrostNova: return SoundKind.Frost;
                case AutoAbility.SmokeBomb:
                case AutoAbility.Shadowstep:
                case AutoAbility.FlashPowder: return SoundKind.Smoke;
                case AutoAbility.Backstab:
                case AutoAbility.BladeStorm:
                case AutoAbility.SpearSweep: return SoundKind.Blades;
                case AutoAbility.Thunderclap:
                case AutoAbility.ThunderWard: return SoundKind.Thunder;
                case AutoAbility.BoneSpikes: return SoundKind.Bones;
                case AutoAbility.GroundStomp:
                case AutoAbility.StoneSpikes: return SoundKind.Slam;
                case AutoAbility.SoothingSong:
                case AutoAbility.Lullaby: return SoundKind.Music;
                default: return SoundKind.Shadow;
            }
        }

        /// <summary>One beat of a team technique.</summary>
        public static SoundKind Of(TechniqueKind technique)
        {
            switch (technique)
            {
                case TechniqueKind.MeteorVolley:
                case TechniqueKind.FalconDive: return SoundKind.Falling;
                case TechniqueKind.SunfireBlade:
                case TechniqueKind.Wildfire:
                case TechniqueKind.DragonLance:
                case TechniqueKind.InfernalAxe: return SoundKind.Fire;
                case TechniqueKind.DawnAegis:
                case TechniqueKind.AncestralShield:
                case TechniqueKind.SpiritGuard:
                case TechniqueKind.RicochetShield: return SoundKind.Shield;
                case TechniqueKind.Sunlance:
                case TechniqueKind.Judgement:
                case TechniqueKind.HammersOfDawn:
                case TechniqueKind.ChoirOfLight:
                case TechniqueKind.LastRites: return SoundKind.Holy;
                case TechniqueKind.BlessedBarrage:
                case TechniqueKind.Crossfire:
                case TechniqueKind.WhistlingArrows:
                case TechniqueKind.BlackArrow:
                case TechniqueKind.SpearRain: return SoundKind.ArrowRain;
                case TechniqueKind.DaggerDance:
                case TechniqueKind.Whirlwind:
                case TechniqueKind.ThousandCuts:
                case TechniqueKind.BloodFrenzy:
                case TechniqueKind.GiantSlayer:
                case TechniqueKind.SilentVerdict: return SoundKind.Blades;
                case TechniqueKind.FuneralSong:
                case TechniqueKind.BattleHymn:
                case TechniqueKind.GrandFinale:
                case TechniqueKind.SongOfAges: return SoundKind.Music;
                case TechniqueKind.Stampede:
                case TechniqueKind.WarDrums:
                case TechniqueKind.Earthquake: return SoundKind.Slam;
                case TechniqueKind.Thornwall:
                case TechniqueKind.BlightedGrove:
                case TechniqueKind.SacredGrove:
                case TechniqueKind.ViperNest:
                case TechniqueKind.AngrySwarm: return SoundKind.Nature;
                case TechniqueKind.SpringRain:
                case TechniqueKind.SpiritSpring: return SoundKind.Water;
                case TechniqueKind.ChainLightning:
                case TechniqueKind.WrathOfHeaven:
                case TechniqueKind.StormArrow:
                case TechniqueKind.Thunderstorm:
                case TechniqueKind.BallLightning:
                case TechniqueKind.FistOfThunder:
                case TechniqueKind.Cyclone:
                case TechniqueKind.StormSpear: return SoundKind.Thunder;
                case TechniqueKind.GhostRiders:
                case TechniqueKind.RestlessDead: return SoundKind.Bones;
                default: return SoundKind.Shadow;
            }
        }
    }
}
