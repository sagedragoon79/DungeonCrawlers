using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>Stats for one hero class. Distances are world units, times are seconds.</summary>
    public sealed class HeroStats
    {
        public AttackStyle Attack;
        public Signature Signature;
        public ShotStyle Shot;

        /// <summary>What automatic attacks leave on enemies.</summary>
        public Ailments OnHit;

        public float MaxHealth;
        public float Damage;

        /// <summary>How good the hero is at noticing secret passages and traps, and at disarming them.</summary>
        public int Scouting;

        /// <summary>How much level, skills and gear add to everything the hero does. Team techniques use it.</summary>
        public float Power = 1f;
        public float Cooldown;

        /// <summary>How far away an enemy can be for this hero to start an attack.</summary>
        public float Range;

        /// <summary>
        /// Size of a pulse, a patch of thorns or a projectile. For lightning, how far
        /// it can jump.
        /// </summary>
        public float Radius;

        public float ProjectileSpeed;

        /// <summary>How many enemies one projectile can hit before it disappears.</summary>
        public int Pierce = 1;

        /// <summary>Above zero, a projectile explodes on its first hit and shares its damage around.</summary>
        public float BlastRadius;

        /// <summary>
        /// Above zero, a hero with a sweep attacks enemies between the two ranges with a projectile, or with
        /// thorns if they have any.
        /// </summary>
        public float ThrowRange;

        /// <summary>How many more enemies lightning reaches after the first.</summary>
        public int Jumps;

        /// <summary>How long a patch of thorns lasts.</summary>
        public float PatchSeconds;

        /// <summary>Damage of each tick in a patch of thorns, as a share of this hero's damage.</summary>
        public float PatchDamage = 1f;

        /// <summary>Full width of a sweep, in degrees.</summary>
        public float ArcDegrees;

        public float Knockback;

        /// <summary>Health restored to each hero inside a pulse.</summary>
        public float Heal;

        /// <summary>Projectiles per shot, fanned out around the target.</summary>
        public int Shots = 1;

        /// <summary>Health the most wounded hero gains each time this hero's lightning strikes an enemy.</summary>
        public float LightningHeal;

        /// <summary>What this hero does without being asked, and the seconds between two of those.</summary>
        public AutoAbility Auto;
        public float AutoCooldown;
        public float AutoDamage;
        public float AutoRadius;

        /// <summary>How long it freezes or stops enemies, or protects heroes.</summary>
        public float AutoSeconds;

        /// <summary>Health for whoever it helps, or for each enemy it hits.</summary>
        public float AutoHeal;
        public Ailments AutoAilments;
        public float AutoPush;

        /// <summary>Null when the ability goes by its usual name.</summary>
        public string AutoName;

        /// <summary>How many more times a Leap or an automatic ability strikes all around the hero, one after another.</summary>
        public int SignatureSpins;
        public int AutoSpins;

        /// <summary>Above zero, a Leap ends with a shout that draws and weakens enemies for this many seconds.</summary>
        public float ShoutSeconds;

        /// <summary>Damage multiplier against undead enemies.</summary>
        public float HolyDamage = 1f;

        /// <summary>Damage multiplier against brutes and the boss.</summary>
        public float BigEnemyDamage = 1f;

        public float CritChance;
        public float CritDamage = 2f;

        /// <summary>Extra damage as health runs out: 0.6 is up to 60% more.</summary>
        public float Rage;

        /// <summary>Share of dealt damage that comes back as health.</summary>
        public float LifeSteal;

        /// <summary>Share of incoming damage this hero takes.</summary>
        public float DamageTaken = 1f;

        /// <summary>Share of this hero's damage dealt back to enemies that bite them.</summary>
        public float Thorns;

        public float BurnPower = 1f;

        /// <summary>Multiplies the experience this hero keeps.</summary>
        public float Learning = 1f;
        public float CurseDamage;
        public float CurseRadius;

        /// <summary>Bursting curses pass the curse on.</summary>
        public bool CurseSpreads;

        // Benefits for the whole party while this hero stands. Only the best of each kind counts.
        public float PartyDamage = 1f;
        public float PartyDamageTaken = 1f;

        /// <summary>How much faster every hero attacks: 0.1 is 10% faster. Adds to a Rally.</summary>
        public float PartyHaste;

        /// <summary>How fast fallen heroes are revived. A fallen healer does not help.</summary>
        public float PartyReviveSpeed = 1f;

        /// <summary>Health every hero regains per second.</summary>
        public float PartyRegeneration;

        /// <summary>Animals or servants that fight beside this hero.</summary>
        public int Companions;
        public CompanionType Companion;

        /// <summary>Damage of a companion's bite, as a share of this hero's damage.</summary>
        public float CompanionDamage;

        public float SignatureCooldown;

        /// <summary>How far away the signature ability can land.</summary>
        public float SignatureReach;
        public float SignatureRadius;
        public float SignatureDuration;

        /// <summary>Damage of one hit, or of each tick for abilities that last.</summary>
        public float SignatureDamage;

        /// <summary>What a prestige class's button leaves on enemies, and how far it throws them. Below zero it pulls.</summary>
        public Ailments SignatureAilments;
        public float SignaturePush;

        /// <summary>Null when the ability goes by its usual name.</summary>
        public string SignatureName;

        /// <summary>How many skeletons Raise the Dead calls.</summary>
        public int Raised;

        /// <summary>Health per second in a Sanctuary, per enemy hit by a Leap, for every hero from an Encore, or for a roaring bear.</summary>
        public float SignatureHeal;

        /// <summary>Number of hits in a Shadow Strike. Its radius is the furthest it can go from one hit to the next.</summary>
        public int Strikes;

        /// <summary>What a Spirit Totem leaves on the enemies around it.</summary>
        public Ailments TotemAilments = Ailments.Slow;

        /// <summary>How much faster the party attacks during a Rally: 0.4 is 40% faster.</summary>
        public float RallyHaste;

        /// <summary>How many seconds sooner an Encore brings back the other heroes' signature abilities.</summary>
        public float EncoreSeconds;

        /// <summary>Share of incoming damage heroes take inside a Sanctuary.</summary>
        public float SanctuaryDamageTaken = 1f;

        /// <summary>Share of a Soul Drain's damage that each hero gains as health.</summary>
        public float DrainShare;

        /// <summary>
        /// How this hero helps with a locked chest, in seconds of extra work: per second for most kinds of help,
        /// but all at once for a Knock.
        /// </summary>
        public ChestHelp ChestHelp;
        public float ChestPower;

        /// <summary>Seconds of extra work per second while an altar charges.</summary>
        public float Prayer;

        /// <summary>Share of full health this hero regains per second.</summary>
        public float Renewal;

        /// <summary>Share of each kind of damage that does not get through. Armor is the one for physical damage.</summary>
        public ByKind Resistance;

        /// <summary>Extra damage of the hero's weapons for each element, as a share of what the hero does.</summary>
        public ByKind ElementDamage;

        /// <summary>Chance that a hit does nothing at all.</summary>
        public float BlockChance;

        // Boots. For the speed of the party and for sure footing, only the best in the party counts.
        public float PartySpeed;
        public float TrapSense;
        public float SureFooting;
        public float LightStep;
        public float Momentum;

        // Belts. How much stronger a trinket is, what is left of it in the wrong place, and what the others get of it.
        public float TrinketPower;
        public float TrinketReach;
        public float TrinketShare;

        // Necks, for the whole party. Only the best of each counts, on top of the benefits above.
        public float NeckPower;
        public float NeckGuard;
        public float NeckRenewal;
        public float NeckRecharge;

        // Charms. What they do is in CombatSim.Charms.cs.
        public float LoadedDie;
        public float GhostSeconds;
        public float FrogsPerMinute;
        public float TameMimic;
        public float GreedyCoin;
        public float RedString;
        public float Copycat;
        public float CursedDoll;
        public float TornMap;
        public float PopperSeconds;

        /// <summary>Changes how long both abilities take to come back, the one on the button and the automatic one.</summary>
        public void ScaleRecharge(float factor)
        {
            SignatureCooldown *= factor;
            AutoCooldown *= factor;
        }

        /// <summary>Everything the hero does to enemies or allies gets this much stronger.</summary>
        public void ScalePower(float factor)
        {
            Power *= factor;
            Damage *= factor;
            Heal *= factor;
            AutoHeal *= factor;
            LightningHeal *= factor;
            SignatureDamage *= factor;
            AutoDamage *= factor;
            SignatureHeal *= factor;
            CurseDamage *= factor;
            BurnPower *= factor;
            PartyRegeneration *= factor;
        }

        public void ScaleHealth(float factor) => MaxHealth *= factor;

        /// <summary>The ability on the button and the automatic one, without the attack.</summary>
        public void ScaleAbilities(float factor)
        {
            SignatureDamage *= factor;
            SignatureHeal *= factor;
            AutoDamage *= factor;
            AutoHeal *= factor;
        }

        public void ScaleHealing(float factor)
        {
            Heal *= factor;
            AutoHeal *= factor;
            LightningHeal *= factor;
            SignatureHeal *= factor;
            PartyRegeneration *= factor;
        }

        /// <summary>Upgrades change one hero's own copy, never the shared starting numbers.</summary>
        public HeroStats Clone() => (HeroStats)MemberwiseClone();
    }

    public sealed class EnemyStats
    {
        public float Health;
        public float Speed;
        public float Damage;
        public float Radius;
        public float AttackCooldown = 1f;

        /// <summary>What its bites, shots and blasts are made of.</summary>
        public DamageKind Kind;

        /// <summary>Above zero, the enemy stops at this distance and shoots instead of biting.</summary>
        public float ShootRange;

        /// <summary>Share of any push the enemy feels.</summary>
        public float KnockbackTaken = 1f;

        /// <summary>Share of damage taken from arrows, daggers and other plain shots.</summary>
        public float ShotDamageTaken = 1f;

        /// <summary>Shots are webs that slow the party for this long.</summary>
        public float WebSeconds;

        /// <summary>Instead of shooting, throws something that lands with a blast this big after a warning.</summary>
        public float LobRadius;

        /// <summary>Above zero, the enemy blows itself up beside a hero, with a blast this big.</summary>
        public float BlastRadius;

        /// <summary>Above zero, the enemy dashes at heroes from this distance.</summary>
        public float DashRange;

        /// <summary>Damage of each tick in the pool the enemy leaves when it dies, or 0 for no pool.</summary>
        public float PoolDamage;
        public DamageKind PoolKind = DamageKind.Poison;

        /// <summary>With each shot, other enemies this close regain health.</summary>
        public float HealRadius;

        /// <summary>Raises this many skeletons instead of shooting.</summary>
        public int Raises;

        /// <summary>How many shots it fires at once, side by side.</summary>
        public int Shots = 1;

        /// <summary>Radians per second in which its shots turn after heroes.</summary>
        public float ShotTurn;

        /// <summary>What it spits leaves a pool with <see cref="PoolDamage"/>, and its death does not.</summary>
        public bool SpitsPools;

        /// <summary>Faster in every way once it has less than this share of its health.</summary>
        public float FrenzyBelow;

        /// <summary>Above zero, the enemy stops beside heroes and hurts everybody this close after a warning.</summary>
        public float WailRadius;

        /// <summary>Above zero, the enemy jumps at heroes from this distance and lands with a blow this wide.</summary>
        public float LeapRange;
        public float LeapRadius;

        /// <summary>Turns to stone for this long after a dash.</summary>
        public float StoneSeconds;

        /// <summary>Shields other enemies this close.</summary>
        public float WardRadius;

        /// <summary>This many of these come out when it dies.</summary>
        public int Litter;
        public EnemyType Young;

        /// <summary>Pillars do not stop it.</summary>
        public bool Flies;

        /// <summary>Not even walls stop it.</summary>
        public bool PassesWalls;

        /// <summary>Never moves and never attacks.</summary>
        public bool IsRooted;

        public int Experience;
        public bool IsUndead;
    }

    public readonly struct SpawnRule
    {
        public readonly EnemyType Type;
        public readonly int FromWave;
        public readonly float Weight;

        /// <summary>How many appear together.</summary>
        public readonly int Pack;

        public SpawnRule(EnemyType type, int fromWave, float weight, int pack = 1)
        {
            Pack = pack;
            Type = type;
            FromWave = fromWave;
            Weight = weight;
        }
    }

    /// <summary>Every tunable number in the game's combat, except the upgrades in <see cref="Upgrade"/>
    /// and the team techniques in <see cref="Technique"/>.</summary>
    public sealed class SimConfig
    {
        /// <summary>
        /// Where the run takes place. <see cref="Sim.Dungeon.ApplyTo"/> also changes the room, enemies and boss below.
        /// </summary>
        public Dungeon Dungeon = Dungeon.Crypt;

        /// <summary>Which of the dungeon's bosses waits at the end. 0 is the first. Counts from the next time a dungeon is applied.</summary>
        public int BossIndex;

        public DungeonBoss BossHere => Dungeon.Bosses[Math.Min(BossIndex, Dungeon.Bosses.Count - 1)];

        /// <summary>The room is centred on the origin.</summary>
        public Vector2 RoomHalfSize = new Vector2(20f, 13f);

        /// <summary>
        /// What the hallways and rooms of the dungeon look like. Null for one open room of the size above. With a map,
        /// that size becomes the size of the whole map.
        /// </summary>
        public MapPlan Map;

        /// <summary>One open room, whatever the dungeon says. The demo shows most things there, because nothing can hide behind a wall.</summary>
        public bool IsOneRoom;

        /// <summary>From how far away a party notices traps, and how much each point of scouting adds.</summary>
        public float NoticeRadius = 2.6f;
        public float NoticePerScouting = 2f;
        public int MaxScouting = 3;

        /// <summary>How close to the wall the party has to be to find a secret passage. Only a hero with scouting finds one at all.</summary>
        public float SecretReach = 1.6f;

        /// <summary>Seconds between the first crack and the moment the wall gives way.</summary>
        public float SecretOpenSeconds = 0.8f;

        /// <summary>Seconds a gate stays down behind the party, and seconds until it can fall again.</summary>
        public float GateSeconds = 6f;
        public float GateRestSeconds = 12f;

        /// <summary>How many enemies have to follow the party for a gate to fall.</summary>
        public int GateCrowd = 3;

        /// <summary>Share of its health each hero gets from a spring, and how hurt the party has to be before it drinks.</summary>
        public float SpringHeal = 0.45f;
        public float SpringThirst = 0.75f;
        public float SpringReach = 2.2f;

        /// <summary>What comes up when a puzzle is solved.</summary>
        public ChestStats PuzzleChest = new ChestStats { LockSeconds = 2f, Coins = 8, Boosts = 2, IsGolden = true };

        /// <summary>How many monsters come for a mistake, and how close.</summary>
        public int PuzzleAmbush = 8;
        public float PuzzleAmbushDistance = 5f;

        /// <summary>How much faster it goes with a hero who knows about such things.</summary>
        public float PuzzleHelp = 2f;

        /// <summary>A puzzle that waits for the party starts over when they are this far away.</summary>
        public float PuzzleLeaveDistance = 8f;

        public float PlateReach = 0.6f;
        public float PlateSeconds = 0.8f;

        /// <summary>Half the size of the ring of singing stones.</summary>
        public Vector2 StoneRing = new Vector2(3.4f, 2.3f);
        public float StoneReach = 0.8f;
        public float NoteSeconds = 0.6f;
        public int ShortTune = 4;
        public int LongTune = 5;
        public int LongTuneDepth = 6;

        /// <summary>The third wrong step is the last.</summary>
        public int StoneMistakes = 3;

        /// <summary>How long the party waits on the slab to hear the tune again, and until a scout sees the next stone.</summary>
        public float TuneAgainSeconds = 1.5f;
        public float StoneHintSeconds = 3f;

        public float MirrorReach = 1f;
        public float MirrorSeconds = 0.8f;

        /// <summary>How many mirrors the light has to meet on its way to the crystal, and how many more only lead it astray.</summary>
        public int MirrorsToCrystal = 6;
        public int FalseMirrors = 2;

        /// <summary>At the start at least this many mirrors stand wrong.</summary>
        public int FewestMirrorTurns = 4;

        /// <summary>The way of the light from the lamp to the crystal, and the least between two mirrors, all in cells.</summary>
        public int ShortestLight = 45;
        public int LongestLight = 80;
        public int MirrorsApart = 4;

        public float RiddleReach = 1.9f;

        /// <summary>The riddles and kinds of puzzles the player has met in earlier runs, the latest last. These come up again as late as possible.</summary>
        public string[] RiddlesHeard = System.Array.Empty<string>();
        public string[] PuzzlesMet = System.Array.Empty<string>();

        /// <summary>How many wrong answers a learned party can rule out. One wrong answer always stays.</summary>
        public int MostRuledOut = 2;

        /// <summary>How close the party gets to sleeping monsters before they wake up.</summary>
        public float WakeDistance = 4.5f;

        /// <summary>The time between first seeing them and waking them.</summary>
        public float WakeSeconds = 0.4f;

        /// <summary>How far the party still has to walk to the key when the sleepers lie down around it. Further than anyone can see.</summary>
        public float SleepersAppear = 24f;

        // Maps drawn by hand

        /// <summary>The last depth of every stage has a map drawn by hand. Without this, all maps are random.</summary>
        public bool HasDesignedMaps = true;

        /// <summary>Seconds to open a tomb with nobody who can help, how many wake up in it, and how many a boss calls from one.</summary>
        public float TombLockSeconds = 3f;
        public int TombDead = 5;
        public int TombCalled = 3;
        public float TombRiseSeconds = 0.8f;
        public float TombCallSeconds = 12f;

        /// <summary>Tombs with an item, at most.</summary>
        public int RichTombs = 4;

        public float WebCutSeconds = 1.6f;
        public float WebReach = 1.5f;

        /// <summary>Seconds from one fire to the next in the same hall. The halls take turns.</summary>
        public float FireBeat = 12f;
        public float FireWarning = 1.8f;

        /// <summary>Units in a second, which is faster than anyone runs.</summary>
        public float FireSpeed = 16f;
        public float FireDepth = 1.6f;
        public float FireDamage = 26f;
        public float FireEnemyShare = 0.6f;
        public float FireBossShare = 0.02f;

        /// <summary>Seconds until the water takes the first causeway, from one to the next, and between the first sign and the end.</summary>
        public float FirstSinking = 30f;
        public float SecondsBetweenSinkings = 9f;
        public float SinkingWarning = 7f;

        /// <summary>Boulders, waves and cannons run at their own speed, and take their own share of an enemy's health.</summary>
        public float BoulderSpeed = 11f;
        public float BoulderEnemyShare = 0.9f;
        public float WaveSpeed = 10f;
        public float WaveEnemyShare = 0.25f;
        public float CannonSpeed = 34f;
        public float CannonWarning = 1f;
        public float CannonEnemyShare = 0.75f;
        public float CannonBossShare = 0.035f;

        /// <summary>Share of its health a boss loses for each seal, and how many dead each of them wakes.</summary>
        public float SealSeconds = 4f;
        public float SealShare = 0.08f;
        public int SealDead = 7;

        /// <summary>Seconds to break a clutch, until the first and between two of them hatch, and how many come out.</summary>
        public float ClutchSeconds = 1.8f;
        public float FirstHatching = 45f;
        public float SecondsBetweenHatchings = 13f;
        public int ClutchSize = 9;

        public float CrystalSeconds = 0.4f;
        public float CrystalRest = 16f;
        public float CrystalReach = 9f;
        public float CrystalHold = 3f;

        public float LeverSeconds = 0.4f;
        public float LeverRest = 9f;
        public float SluiceSeconds = 3f;

        /// <summary>Seconds until a brazier on a dark map burns again.</summary>
        public float BrazierRest = 20f;

        /// <summary>Units in a second that a belt or river carries everyone. A party walks a little faster than that.</summary>
        public float FlowSpeed = 2.4f;

        /// <summary>How quickly the party gets its way on ice. Lower is more slippery.</summary>
        public float IceGrip = 1.7f;

        /// <summary>Seconds each of two paths is gone, and both are there.</summary>
        public float TideGone = 13f;
        public float TideBoth = 6f;
        public float TideWarning = 5f;

        public float PortalReach = 1.1f;
        public float PortalRest = 4f;

        /// <summary>Seconds the great lamp takes for one turn, and what its light does in a second, as shares of all health.</summary>
        public float BeamTurn = 15f;
        public float BeamReach = 46f;
        public float BeamDegrees = 16f;
        public float BeamEnemyShare = 0.9f;
        public float BeamBossShare = 0.015f;
        public float BeamHeal = 0.05f;

        /// <summary>Share of its health a boss loses when the great puzzle is solved.</summary>
        public float WeakenedShare = 0.3f;

        public float TrapRadius = 1.6f;
        public float TrapWarningSeconds = 0.55f;
        public float TrapRestSeconds = 3f;
        public float TrapDamage = 34f;

        /// <summary>Seconds that webs and frost hold enemies and slow the party.</summary>
        public float TrapHoldSeconds = 2.5f;

        /// <summary>Share of its health an enemy loses in a trap.</summary>
        public float TrapEnemyShare = 0.4f;
        public float TrapBossShare = 0.03f;

        /// <summary>Seconds to disarm a trap without a scout, and how much faster each point of scouting is.</summary>
        public float DisarmSeconds = 6f;
        public float DisarmPerScouting = 2f;
        public float DisarmReach = 4.4f;

        /// <summary>Times a trap rebuilt by a scout goes off, and how many enemies it waits for.</summary>
        public int TrapCharges = 6;
        public int TrapCrowd = 3;

        /// <summary>Enemies this many steps away from the party come back from somewhere closer.</summary>
        public float LostDistance = 30f;

        /// <summary>On a map, enemies arrive at most this much further away than the nearest they can.</summary>
        public float SpawnDepth = 7f;

        /// <summary>On a map, the gate and the hoard are at most this many steps away.</summary>
        public float EscapeDistance = 45f;

        /// <summary>Pillars stand in different places every run.</summary>
        public int PillarCount;
        public float MinPillarRadius = 0.7f;
        public float MaxPillarRadius = 1.3f;

        /// <summary>Time between eruptions near the party, or 0 for a floor that stays quiet.</summary>
        public float EruptionSeconds;
        public float EruptionSpread = 5f;
        public float EruptionRadius = 1.6f;
        public float EruptionDamage = 27f;
        public float EruptionWarningSeconds = 1.3f;

        public float PoolRadius = 1.3f;
        public float PoolSeconds = 4f;

        /// <summary>On a map, the least distance between the pools of dead enemies, compared with their size.</summary>
        public float PoolGap = 2.6f;
        public float PoolWarningSeconds = 0.6f;

        /// <summary>How fast a webbed party walks, compared with normal.</summary>
        public float WebbedSpeed = 0.65f;

        /// <summary>The quest cards that can turn up on level-ups. All other cards always can.</summary>
        public readonly HashSet<Upgrade> UnlockedCards = new HashSet<Upgrade>();

        /// <summary>What the player chose for this run. Add to it with <see cref="Follow"/>.</summary>
        public readonly List<RunRule> Rules = new List<RunRule>();

        /// <summary>What all oaths together add to the gold, in percent.</summary>
        public int OathReward { get; private set; }

        /// <summary>Every time the oaths reach this much, each boss leaves one more rune stone.</summary>
        public const int RewardPerRuneStone = 100;

        /// <summary>Share of any healing that is left under the Oath of Fasting.</summary>
        public float FastingHeal = 0.5f;

        /// <summary>
        /// Makes this run follow a rule. Call it after the dungeon is known and before the run begins.
        /// </summary>
        public void Follow(RunRule rule)
        {
            if (Rules.Contains(rule)) return;
            Rules.Add(rule);
            rule.ApplyTo(this);
            // Rewards add up instead of multiplying, so the total is what the player was promised.
            int before = OathReward;
            OathReward += rule.Reward;
            GoldScale *= (100f + OathReward) / (100f + before);
            RuneStones += OathReward / RewardPerRuneStone - before / RewardPerRuneStone;
        }

        public float PartySpeed = 4.2f;

        /// <summary>Single file moves faster, in exchange for leaving everyone exposed.</summary>
        public float SnakeSpeedBonus = 1.15f;

        /// <summary>How long a scoot lasts, and how much faster the party runs meanwhile.</summary>
        public float ScootSeconds = 1.5f;
        public float ScootSpeed = 1.8f;

        /// <summary>From one scoot to the next.</summary>
        public float ScootCooldown = 15f;

        /// <summary>How long a press waits for a party that stands still to start walking.</summary>
        public float ScootPatience = 0.5f;

        /// <summary>For a party with the Wild trait.</summary>
        public float WildSpeed = 1.08f;
        public float HeroSpeed = 6.5f;
        public float HeroRadius = 0.35f;

        /// <summary>How far a hero with a Firewalker's Anklet runs ahead of their place while the ground under it is dangerous.</summary>
        public float SprintLead = 2.4f;

        /// <summary>How much faster they are meanwhile.</summary>
        public float SprintSpeed = 1.4f;

        /// <summary>No trinket makes the ground harmless.</summary>
        public float LeastGroundDamage = 0.2f;

        /// <summary>
        /// Slot offsets with the party facing +X, indexed by place: front, left, right, back. The last hero stands opposite the first.
        /// </summary>
        public Vector2[] DiamondSlots =
        {
            new Vector2(0.95f, 0f),
            new Vector2(0f, 0.85f),
            new Vector2(0f, -0.85f),
            new Vector2(-0.95f, 0f)
        };

        public Vector2[] SquareSlots =
        {
            new Vector2(0.65f, 0.65f),
            new Vector2(-0.65f, 0.65f),
            new Vector2(-0.65f, -0.65f),
            new Vector2(0.65f, -0.65f)
        };

        /// <summary>Distance along the path between heroes walking in single file.</summary>
        public float SnakeSpacing = 0.95f;

        /// <summary>Enemies inside this distance decide which way the formation faces.</summary>
        public float ThreatRadius = 5f;

        /// <summary>How fast the formation turns, in radians per second.</summary>
        public float TurnSpeed = 5f;

        public float ReviveRadius = 2f;
        public float ReviveSeconds = 3f;
        public float ReviveHealthFraction = 0.5f;

        public int MaxEnemies = 200;

        /// <summary>Multiplies every enemy's health. 1 is the intended difficulty.</summary>
        public float EnemyHealthScale = 1f;

        /// <summary>Multiplies the health of bosses and the Gravewarden, on top of <see cref="EnemyHealthScale"/>.</summary>
        public float BossHealthScale = 1f;

        /// <summary>Multiplies all damage heroes take. 1 is the intended difficulty.</summary>
        public float EnemyDamageScale = 1f;

        /// <summary>
        /// Multiplies, on top of <see cref="EnemyDamageScale"/>, what heroes could have stepped out of: areas on the floor,
        /// dashes, charges and boss shots. One of them takes about half the health of a hero who is no tank.
        /// </summary>
        public float MarkedDamageScale = 1f;

        /// <summary>Enemies never appear closer to the party than this.</summary>
        public float MinSpawnDistance = 9f;

        public float WaveSeconds = 20f;
        public float FirstWaveSpawnsPerSecond = 1.6f;
        public float SpawnsPerSecondPerWave = 0.55f;
        public float EnemyHealthGrowthPerWave = 0.08f;
        public float EnemyDamageGrowthPerWave = 0.05f;
        public float EnemySpeedGrowthPerWave = 0.03f;

        /// <summary>Enemies never get faster than this, so the party can always outrun them.</summary>
        public float MaxEnemySpeed = 3.8f;

        /// <summary>The boss arrives at this time. Defeating it wins the run.</summary>
        public float BossSeconds = 180f;

        /// <summary>Other enemies keep coming during the boss fight, at this share of the usual rate.</summary>
        public float SpawnShareDuringBoss = 0.4f;

        /// <summary>No monster cares about less than this. See <see cref="CombatSim.Haul"/>.</summary>
        public float SmallHaul = 400f;

        /// <summary>Each time the haul has grown by this much more, more enemies come.</summary>
        public float HaulPerLevel = 400f;

        /// <summary>The share of enemies that each level brings on top, for the rest of the run.</summary>
        public float CrowdPerHaulLevel = 0.05f;
        public int MaxHaulLevel = 20;

        /// <summary>What an item adds to the haul, by <see cref="Rarity"/>.</summary>
        public float[] ItemWorth = { 5f, 10f, 25f, 50f, 50f };

        public float BossActionSeconds = 2.5f;
        public float BossWarningSeconds = 1.1f;
        public float BossChargeSpeed = 10f;
        public float BossChargeSeconds = 0.7f;
        public float BossChargeDamage = 66f;
        public int BossBurstShots = 16;
        public float BossShotDamage = 24f;
        public int BossSummons = 8;
        public EnemyType BossSummon = EnemyType.Skeleton;

        /// <summary>The boss goes through these in order, then starts over.</summary>
        public BossMove[] BossMoves = { BossMove.Charge, BossMove.Burst, BossMove.Charge, BossMove.Summon };

        /// <summary>Above zero, boss shots are webs that slow the party for this long.</summary>
        public float BossShotSlow;
        public int BossFanShots = 9;
        public float BossFanDegrees = 80f;

        /// <summary>How far the warning cone is drawn. The shots fly on.</summary>
        public float BossFanLength = 6f;
        public float BossBlinkDistance = 5f;
        public float BossSpiralSeconds = 2.4f;
        public float BossSpiralShotsPerSecond = 14f;

        /// <summary>How far the stream of shots turns each second, in radians.</summary>
        public float BossSpiralTurn = 3.4f;
        public float BossEruptionDamage = 45f;

        /// <summary>One breaks out under every hero, so the last of the party has further to go than from other attacks.</summary>
        public float BossEruptionWarningSeconds = 1.4f;
        public int BossPools = 7;
        public float BossPoolDamage = 7f;

        /// <summary>Below this share of its health a boss changes to <see cref="BossLastMoves"/>.</summary>
        public float BossChangesBelow = 0.6f;

        /// <summary>Starts with the move that only this boss has.</summary>
        public BossMove[] BossLastMoves = { BossMove.Rings, BossMove.Charge, BossMove.Burst, BossMove.Rings, BossMove.Charge, BossMove.Summon };

        /// <summary>One more move from the start, which only bosses in deep dungeons know.</summary>
        public BossMove BossDeepMove = BossMove.Spiral;
        public bool BossKnowsDeepMove;

        /// <summary>After a charge that ends at a wall or a pillar.</summary>
        public float BossDazedSeconds = 2.2f;
        public float BossDazedDamage = 1.5f;

        /// <summary>Share of damage that reaches a boss under the floor.</summary>
        public float BossDiveDamage = 0.25f;

        /// <summary>Share of damage that reaches a boss behind its lanterns.</summary>
        public float BossLanternDamage = 0.4f;
        public int BossRings = 3;
        public float BossRingSpacing = 2.7f;
        public float BossRingWait = 0.55f;
        public float BossRingRadius = 0.95f;
        public float BossRingDamage = 45f;
        public int BossEggs = 4;
        public float EggSeconds = 6f;
        public int EggPack = 5;
        public int FireLineLength = 5;
        public float FireLineRadius = 1f;
        public float FireLineWait = 0.13f;
        public float FireLineDamage = 45f;

        /// <summary>Between the cross and the lines in between.</summary>
        public float FireLineTurnSeconds = 1.3f;

        /// <summary>A boss under the floor surfaces after this long at the latest.</summary>
        public float BossDiveSeconds = 2.4f;
        public float BossDiveSpeed = 5f;
        public float BossSurfaceRadius = 2.3f;
        public float BossSurfaceDamage = 55f;
        public int BossLanterns = 3;
        public float BossLanternDistance = 3.5f;

        public int GallopRides = 3;

        /// <summary>Warning before the second and the third ride. The first gets the usual one.</summary>
        public float GallopTurnSeconds = 0.75f;
        public float GallopFireRadius = 1f;
        public float GallopFireDamage = 40f;

        /// <summary>How long after the ride the fire breaks out.</summary>
        public float GallopFireSeconds = 1f;
        public int ShriekWaves = 3;
        public int ShriekShots = 32;
        public float ShriekGapDegrees = 70f;
        public float ShriekTurnDegrees = 35f;
        public float ShriekWarningSeconds = 1.4f;
        public float ShriekWaveSeconds = 0.9f;
        public int BreathSteps = 11;
        public int BreathLength = 5;
        public float BreathDegrees = 170f;
        public float BreathRadius = 1f;
        public float BreathWait = 0.17f;
        public float BreathDamage = 45f;
        public float GulpSeconds = 3f;
        public float GulpRadius = 3f;
        public float GulpDamage = 66f;

        /// <summary>The party walks <see cref="PartySpeed"/> against this.</summary>
        public float GulpPull = 2.4f;
        public float GulpReach = 11f;
        public int JudgementWaves = 3;
        public float JudgementSeconds = 1.2f;
        public float JudgementRadius = 1.3f;
        public float JudgementDamage = 45f;

        /// <summary>Squares to each side of the one the party stands on.</summary>
        public int JudgementColumns = 3;
        public int JudgementRows = 2;

        /// <summary>Lanterns burn out by themselves, so a party that cannot reach them is not stuck.</summary>
        public float LanternSeconds = 10f;

        /// <summary>Below this share of its health a boss attacks more often. 0 for a boss that stays calm.</summary>
        public float BossRageBelow;

        /// <summary>Time between attacks of an enraged boss, compared with normal.</summary>
        public float BossRageWait = 0.6f;

        /// <summary>Chance that an enemy arrives as a champion.</summary>
        public float ChampionChance;
        public float ChampionHealth = 2.5f;

        /// <summary>Matches their health, so champions do not change how fast heroes level.</summary>
        public int ChampionExperience = 3;
        public float ChampionBlastRadius = 1.8f;

        /// <summary>The blast, compared with a bite of the same enemy.</summary>
        public float ChampionBlastDamage = 3f;
        public float WindUpSeconds = 0.7f;
        public float DashSpeed = 9f;
        public float DashSeconds = 0.65f;

        /// <summary>Share of their health that enemies regain near a Witch Doctor.</summary>
        public float WitchDoctorHeal = 0.2f;

        public float EnemyShotSpeed = 5f;

        /// <summary>Radians between shots that are fired together.</summary>
        public float ShotSpread = 0.35f;

        /// <summary>How much faster a frenzied enemy runs and strikes.</summary>
        public float Frenzy = 1.6f;
        public float WailWarning = 1f;
        public float LeapSeconds = 0.55f;

        /// <summary>Share of damage that an enemy of stone takes, and one that a song shields.</summary>
        public float StoneDamageTaken = 0.25f;
        public float WardDamageTaken = 0.5f;

        /// <summary>Until a heap of armor stands up again.</summary>
        public float HeapSeconds = 4f;

        /// <summary>Which enemies appear, from which wave, and how often relative to each other.</summary>
        public SpawnRule[] Spawns =
        {
            new SpawnRule(EnemyType.Skeleton, 1, 10f),
            new SpawnRule(EnemyType.Bat, 2, 4f),
            new SpawnRule(EnemyType.Archer, 3, 2f),
            new SpawnRule(EnemyType.Slime, 4, 3f),
            new SpawnRule(EnemyType.Brute, 5, 1.5f)
        };

        public EnemyStats Skeleton = new EnemyStats { Health = 20f, Speed = 1.9f, Damage = 7f, Radius = 0.32f, Experience = 1, IsUndead = true };
        public EnemyStats Bat = new EnemyStats { Health = 9f, Speed = 3.1f, Damage = 5f, Radius = 0.25f, Experience = 1, Flies = true };
        public EnemyStats Archer = new EnemyStats { Health = 16f, Speed = 1.7f, Damage = 10f, Radius = 0.32f, Experience = 2, IsUndead = true, ShootRange = 6f, AttackCooldown = 2.4f };
        public EnemyStats Slime = new EnemyStats { Health = 36f, Speed = 1.4f, Damage = 8.5f, Radius = 0.42f, Experience = 1, Litter = 2, Young = EnemyType.Slimelet };
        public EnemyStats Slimelet = new EnemyStats { Health = 12f, Speed = 2.2f, Damage = 5f, Radius = 0.24f, Experience = 1 };
        public EnemyStats Brute = new EnemyStats { Health = 120f, Speed = 1.3f, Damage = 20f, Radius = 0.55f, Experience = 5, KnockbackTaken = 0.25f, AttackCooldown = 1.4f };
        public EnemyStats Spiderling = new EnemyStats { Health = 8f, Speed = 2.7f, Damage = 5f, Radius = 0.22f, Experience = 1 };
        public EnemyStats Webspinner = new EnemyStats { Health = 30f, Speed = 1.6f, Damage = 10f, Radius = 0.4f, Experience = 2, ShootRange = 6f, AttackCooldown = 3f, WebSeconds = 1.2f, Kind = DamageKind.Poison };
        public EnemyStats Imp = new EnemyStats { Health = 18f, Speed = 2f, Damage = 24f, Radius = 0.3f, Experience = 2, ShootRange = 6.5f, AttackCooldown = 3.2f, LobRadius = 1.3f, Kind = DamageKind.Fire };
        public EnemyStats Ember = new EnemyStats { Health = 16f, Speed = 2.7f, Damage = 27f, Radius = 0.3f, Experience = 1, BlastRadius = 1.6f, Kind = DamageKind.Fire };
        public EnemyStats Boar = new EnemyStats { Health = 48f, Speed = 1.7f, Damage = 18f, Radius = 0.45f, Experience = 2, KnockbackTaken = 0.5f, AttackCooldown = 2.5f, DashRange = 4.5f };
        public EnemyStats Sporecap = new EnemyStats { Health = 22f, Speed = 1.7f, Damage = 5f, Radius = 0.35f, Experience = 1, PoolDamage = 4f, Kind = DamageKind.Poison };
        public EnemyStats WitchDoctor = new EnemyStats { Health = 40f, Speed = 1.6f, Damage = 6f, Radius = 0.35f, Experience = 3, ShootRange = 6.5f, AttackCooldown = 3f, HealRadius = 3.5f, Kind = DamageKind.Poison };
        public EnemyStats Shieldbearer = new EnemyStats { Health = 42f, Speed = 1.6f, Damage = 11f, Radius = 0.38f, Experience = 2, IsUndead = true, KnockbackTaken = 0.5f, ShotDamageTaken = 0.4f };
        public EnemyStats Wraith = new EnemyStats { Health = 28f, Speed = 2.6f, Damage = 13f, Radius = 0.3f, Experience = 2, IsUndead = true, KnockbackTaken = 0.4f, Flies = true, PassesWalls = true, Kind = DamageKind.Shadow };
        public EnemyStats Necromancer = new EnemyStats { Health = 55f, Speed = 1.4f, Damage = 0f, Radius = 0.38f, Experience = 3, IsUndead = true, ShootRange = 7f, AttackCooldown = 5f, Raises = 2 };

        public EnemyStats Ghoul = new EnemyStats { Health = 38f, Speed = 2f, Damage = 9f, Radius = 0.34f, Experience = 2, IsUndead = true, FrenzyBelow = 0.6f };
        public EnemyStats Banshee = new EnemyStats { Health = 36f, Speed = 2.3f, Damage = 24f, Radius = 0.34f, Experience = 3, IsUndead = true, KnockbackTaken = 0.4f, AttackCooldown = 3.5f, WailRadius = 2.2f, Flies = true, Kind = DamageKind.Shadow };
        public EnemyStats BroodCarrier = new EnemyStats { Health = 46f, Speed = 1.5f, Damage = 9f, Radius = 0.45f, Experience = 1, KnockbackTaken = 0.6f, Litter = 4, Young = EnemyType.Spiderling, Kind = DamageKind.Poison };
        public EnemyStats Leaper = new EnemyStats { Health = 42f, Speed = 1.8f, Damage = 24f, Radius = 0.38f, Experience = 2, AttackCooldown = 3f, LeapRange = 5.5f, LeapRadius = 1.3f };
        public EnemyStats Salamander = new EnemyStats { Health = 36f, Speed = 1.8f, Damage = 7f, Radius = 0.38f, Experience = 2, ShootRange = 5f, AttackCooldown = 2.8f, Shots = 3, Kind = DamageKind.Fire };
        public EnemyStats HollowArmor = new EnemyStats { Health = 58f, Speed = 1.5f, Damage = 12f, Radius = 0.42f, Experience = 2, IsUndead = true, KnockbackTaken = 0.4f, AttackCooldown = 1.2f };
        public EnemyStats ArmorHeap = new EnemyStats { Health = 34f, Radius = 0.4f, Experience = 1, IsUndead = true, KnockbackTaken = 0f, IsRooted = true };
        public EnemyStats BileToad = new EnemyStats { Health = 40f, Speed = 1.5f, Damage = 4f, Radius = 0.4f, Experience = 2, ShootRange = 6f, AttackCooldown = 5f, PoolDamage = 3f, SpitsPools = true, Kind = DamageKind.Poison };
        public EnemyStats Wisp = new EnemyStats { Health = 24f, Speed = 1.9f, Damage = 10f, Radius = 0.3f, Experience = 2, ShootRange = 6.5f, AttackCooldown = 3f, ShotTurn = 1.4f, Flies = true, Kind = DamageKind.Shadow };
        public EnemyStats Gargoyle = new EnemyStats { Health = 48f, Speed = 2f, Damage = 16f, Radius = 0.42f, Experience = 2, KnockbackTaken = 0.3f, AttackCooldown = 2f, DashRange = 4.5f, StoneSeconds = 2f, Flies = true };
        public EnemyStats Cantor = new EnemyStats { Health = 46f, Speed = 1.5f, Damage = 10f, Radius = 0.36f, Experience = 3, IsUndead = true, ShootRange = 6.5f, AttackCooldown = 3f, WardRadius = 3.5f, Kind = DamageKind.Holy };

        public EnemyStats Goblin = new EnemyStats { Health = 260f, Speed = 3.6f, Radius = 0.35f, Experience = 3, KnockbackTaken = 0.3f };

        public EnemyStats Mimic = new EnemyStats { Health = 230f, Speed = 2.4f, Damage = 24f, Radius = 0.45f, Experience = 6, KnockbackTaken = 0.3f, AttackCooldown = 1.6f, DashRange = 4.5f };

        public EnemyStats Gravewarden = new EnemyStats { Health = 5500f, Speed = 3.4f, Damage = 32f, Radius = 0.8f, IsUndead = true, KnockbackTaken = 0f, Flies = true, PassesWalls = true, Kind = DamageKind.Shadow };

        public EnemyStats Egg = new EnemyStats { Health = 90f, Radius = 0.4f, Experience = 1, KnockbackTaken = 0f, IsRooted = true };
        public EnemyStats SoulLantern = new EnemyStats { Health = 70f, Radius = 0.4f, Experience = 1, KnockbackTaken = 0f, IsRooted = true };

        /// <summary>The boss of this dungeon. These numbers are the Bone King's.</summary>
        public EnemyStats Boss = new EnemyStats { Health = 5000f, Speed = 1.7f, Damage = 22f, Radius = 1.1f, IsUndead = true, KnockbackTaken = 0f };

        /// <summary>What the boss shoots, and what its pools and eruptions are made of. Its bites and charges are <see cref="Boss"/>'s own.</summary>
        public DamageKind BossKind = DamageKind.Shadow;

        /// <summary>Freezing the boss works, but only for this share of the usual time.</summary>
        public float BossFreezeShare = 0.35f;

        /// <summary>Which dungeon this is. <see cref="Depths"/> sets the scales that go with it.</summary>
        public int Depth = 1;

        /// <summary>Multiplies the gold enemies drop.</summary>
        public float GoldScale = 1f;

        /// <summary>Multiplies the experience heroes keep. It does not make upgrade cards come faster.</summary>
        public float HeroExperienceScale = 1f;

        public int BossGold = 100;

        /// <summary>Share of full health every standing hero regains when a boss falls.</summary>
        public float BossDefeatHeal = 0.3f;

        /// <summary>After the boss, the time to grab its hoard and reach the gate before the Gravewarden comes.</summary>
        public float EscapeSeconds = 25f;
        public EscapeDanger EscapeDanger = EscapeDanger.FallingStones;
        public float EscapeDangerSeconds = 1.1f;
        public float GateReach = 1.3f;

        /// <summary>Gold in one pile of the hoard, before <see cref="GoldScale"/>. It only counts once the party is out.</summary>
        public int HoardGold = 25;
        public int HoardPiles = 8;
        public float HoardSpacing = 4.5f;
        public float HoardReach = 1.6f;

        /// <summary>How many rune stones a boss leaves behind.</summary>
        public int RuneStones = 1;

        // What runes do. Damage grows with the hero's level, skills and gear.
        public float RuneRadius = 1.8f;
        public float RuneBoneDamage = 22f;
        public float RuneEmberDamage = 14f;
        public float RuneWebSeconds = 1.5f;

        /// <summary>Share of full health.</summary>
        public float RuneLeechHeal = 0.03f;
        public float RuneReapDamage = 45f;

        /// <summary>Reaping hurts enemies with less than this share of their health this much more.</summary>
        public float RuneReapBelow = 0.35f;
        public float RuneReapWeak = 3f;

        /// <summary>A hero the Gravewarden touches falls at once, whatever their health. If not, it bites like other enemies.</summary>
        public bool WardenTouchKills = true;

        /// <summary>It raises its scythe once a hero is this close, and hits everyone in the half circle in front of it.</summary>
        public float WardenCleaveRange = 2.6f;
        public float WardenCleaveReach = 5.2f;
        public float WardenCleaveDegrees = 180f;
        public float WardenCleaveDamage = 80f;

        /// <summary>Enough for the hero right in front of it to walk out, but not to stay and strike once more.</summary>
        public float WardenCleaveWarning = 1.1f;

        /// <summary>It stands still for this long afterwards, which is the time to hurt it.</summary>
        public float WardenSpentSeconds = 1.2f;
        public float WardenCleaveWait = 1.6f;

        /// <summary>What the Gravewarden carries, before <see cref="GoldScale"/>.</summary>
        public int WardenGold = 200;

        /// <summary>How many dungeons one run can lead through.</summary>
        public int MaxFloors = 4;

        /// <summary>The boss of a lower floor comes sooner, because the party is already strong.</summary>
        public float LowerFloorSeconds = 60f;
        public float LowerChestSeconds = 10f;

        /// <summary>Enemies on each lower floor have this much more health and do this much more damage.</summary>
        public float FloorHealth = 1.5f;
        public float FloorDamage = 1.25f;

        /// <summary>Every hero has at least this share of their health when a lower floor begins, even fallen ones.</summary>
        public float StairsHealth = 0.6f;

        /// <summary>Experience every standing hero keeps for beating the boss.</summary>
        public int BossHeroExperience = 150;

        public float PickupRadius = 2.6f;
        public int MaxGems = 200;
        public int FirstLevelExperience = 8;
        public int ExtraExperiencePerLevel = 7;
        public int ChoicesPerLevel = 3;

        /// <summary>How many times the cards of one level can be swapped for others. Doing it this often costs all gold of the run.</summary>
        public int RerollsPerOffer = 3;

        /// <summary>Upgrade cards to choose before the run begins.</summary>
        public int FreeCards;

        /// <summary>How often a party that has fallen rises again.</summary>
        public int SecondChances;

        /// <summary>In the order they appear. All of them come before the boss.</summary>
        public ChestStats[] Chests =
        {
            new ChestStats { AppearsAt = 25f, LockSeconds = 6f, Coins = 3, Boosts = 2 },
            new ChestStats { AppearsAt = 65f, LockSeconds = 6f, Coins = 3, Boosts = 2 },
            new ChestStats { AppearsAt = 105f, LockSeconds = 6f, Coins = 3, Boosts = 2 },
            new ChestStats { AppearsAt = 145f, LockSeconds = 9f, Coins = 5, Boosts = 3, IsGolden = true }
        };

        /// <summary>The hero locked in a cage somewhere in this dungeon, or null.</summary>
        public Captive Captive;

        /// <summary>When the cage appears. Chests come at other times, so the party can deal with one lock at a time.</summary>
        public float CaptiveAppearsAt = 85f;
        public float CageLockSeconds = 6f;

        /// <summary>The party works on a chest or cage while it is this close, which leaves some room to dodge.</summary>
        public float ChestRadius = 3f;
        public float MinChestDistance = 7f;

        /// <summary>Chance that a chest is a mimic. Never the golden one, which the party has worked for.</summary>
        public float MimicChance = 0.2f;

        /// <summary>Chance that a chest that is no mimic has a trap.</summary>
        public float ChestTrapChance = 0.35f;

        /// <summary>How far open the lock of a mimic is when it attacks.</summary>
        public float MimicWakesAt = 0.5f;

        /// <summary>Coins a dead mimic leaves on top of what the chest would have held.</summary>
        public int MimicCoins = 3;

        /// <summary>Seconds a trapped chest has to be in sight before the party notices the trap, and the same with a scout.</summary>
        public float ChestTrapSeconds = 5f;
        public float ChestTrapScoutSeconds = 2.5f;

        /// <summary>Seconds to disarm it without a scout. Scouts are faster, as with traps in the floor.</summary>
        public float ChestDisarmSeconds = 4f;

        /// <summary>What happens when the lock opens before that. The warning leaves time to run from the edge of the ring.</summary>
        public float ChestBlastRadius = 3f;
        public float ChestBlastDamage = 40f;
        public float ChestBlastWarning = 0.8f;

        /// <summary>
        /// In the order they appear, between the chests and the cage. They charge at the same distance as chests open.
        /// </summary>
        public ShrineStats[] Shrines =
        {
            new ShrineStats { Kind = ShrineKind.Altar, AppearsAt = 45f, ChargeSeconds = 7f },
            new ShrineStats { Kind = ShrineKind.Idol, AppearsAt = 125f, ChargeSeconds = 4f }
        };

        public int BlessingsPerAltar = 3;

        /// <summary>What an idol offers, from modest to greedy. Leaving it alone is always possible.</summary>
        public Bargain[] Bargains =
        {
            new Bargain { Name = "A handful of gold", Gold = 250, Curses = 1 },
            new Bargain { Name = "The whole hoard", Gold = 900, Curses = 3 }
        };

        /// <summary>How much one curse adds to every enemy.</summary>
        public float CurseEnemyHealth = 0.1f;
        public float CurseEnemyDamage = 0.08f;

        /// <summary>
        /// What is out of the ordinary in this run, at the times below. While this is null, <see cref="Profile"/> draws
        /// one or two for the player's run. A run without a profile then has none.
        /// </summary>
        public SurpriseKind[] Surprises;

        /// <summary>When each of the surprises begins.</summary>
        public float[] SurprisesAt = { 50f, 110f };

        /// <summary>Coins the goblin drops besides the chest.</summary>
        public int GoblinCoins = 8;

        /// <summary>How long the party has to catch it once it has the chest.</summary>
        public float GoblinSeconds = 16f;
        public float GoblinThinkSeconds = 1.2f;

        /// <summary>How long the dead leave souls, and how long one takes to rise.</summary>
        public float SoulSeconds = 40f;
        public float SoulRiseSeconds = 8f;
        public float SoulChance = 0.5f;
        public int MaxSouls = 24;
        public float SoulReach = 1.6f;
        public float HolySoulReach = 2.6f;
        public int SoulsPerBoost = 12;

        /// <summary>Seconds one hero needs to break a cracked wall. Two of them need half as long. See <see cref="Hero.BreaksWalls"/>.</summary>
        public float CrackedWallSeconds = 8f;

        /// <summary>How much harder a Barbarian hits a wall than a chest.</summary>
        public float WallSmash = 3f;
        public float VaultHalfWidth = 3f;
        public float VaultDepth = 6f;
        public ChestStats VaultChest = new ChestStats { LockSeconds = 3f, Coins = 15, Boosts = 3, IsGolden = true };

        /// <summary>How long a party can stay in the vault before the ceiling comes down, and time between the stones.</summary>
        public float VaultCalmSeconds = 7f;
        public float VaultRubbleSeconds = 0.8f;

        /// <summary>How much more the stones hurt with every second.</summary>
        public float VaultRubbleGrowth = 0.4f;

        public float DarkSeconds = 45f;

        /// <summary>How far a fresh torch and one that has burnt down reach, and how long that takes.</summary>
        public float TorchLight = 6.5f;
        public float TorchGlow = 2.5f;
        public float TorchSeconds = 15f;

        /// <summary>The same on a map that is always dark.</summary>
        public float LongTorchSeconds = 40f;
        public float LongDarkDamageTaken = 0.85f;
        public int Braziers = 4;
        public float BrazierReach = 1.6f;

        // What the dark does to an enemy: its speed and damage, the damage it takes, and what it leaves behind.
        public float DarkSpeed = 1.2f;
        public float DarkDamage = 1.25f;
        public float DarkDamageTaken = 0.7f;
        public float DarkTreasure = 3f;

        /// <summary>Kills to wake the dungeon the first time, and how many more it takes each time after that.</summary>
        public int KillsToWake = 70;
        public int MoreKillsToWake = 30;
        public float UnrestFadePerSecond = 0.015f;
        public int MaxWoken = 2;
        public int WokenCoins = 4;
        public int WokenBoosts = 1;

        /// <summary>Gold in one pile of coins, before <see cref="GoldScale"/>.</summary>
        public int CoinGold = 10;

        /// <summary>How much more often rare and legendary items come up. 1 is normal.</summary>
        public float Luck = 1f;

        /// <summary>Nobody has the Uno Loop, so it can drop.</summary>
        public bool IsUnoLoopLost;

        /// <summary>How often it takes the place of another item.</summary>
        public float UnoLoopChance = 0.025f;

        /// <summary>What the heroes of the party miss most. Drops look at it.</summary>
        public readonly List<GearWish> Wishes = new List<GearWish>();

        /// <summary>Chance of an item for each point of experience an enemy is worth, and from a champion.</summary>
        public float ItemChancePerExperience = 0.004f;
        public float ChampionItemChance = 0.15f;
        public int BossItems = 4;

        /// <summary>
        /// Chance that a boss or the Gravewarden leaves a set piece. The level is that of the items there: the depth, and
        /// one more for each floor after the first.
        /// </summary>
        public float SetPieceChanceAt(int level) =>
            level < SetPieceLevel ? 0f : System.Math.Min(MostSetPieceChance, SetPieceChance + SetPieceChanceGrowth * (level - SetPieceLevel));

        public int SetPieceLevel = 10;
        public float SetPieceChance = 0.55f;
        public float SetPieceChanceGrowth = 0.04f;
        public float MostSetPieceChance = 0.95f;

        /// <summary>An item shows itself for this long before it can fly to the party.</summary>
        public float ItemRestSeconds = 0.8f;
        public float ItemReach = 2.5f;

        /// <summary>However much armor or resistance a hero wears, this much is the most that counts.</summary>
        public float MostResistance = 0.5f;
        public float MostBlockChance = 0.35f;

        // Elements of weapons. In places that are weak or tough, their extra damage changes by this share.
        public float ElementAffinity = 0.25f;

        /// <summary>Chance that a hit does what its element is known for.</summary>
        public float ElementChance = 0.25f;
        public float ElementBurnSeconds = 3f;
        public float ElementWeakenSeconds = 3f;

        /// <summary>For each drop of poison. The drops of all hits add up, to a limit.</summary>
        public float PoisonDamagePerSecond = 2.5f;
        public float PoisonSeconds = 4f;
        public int MostPoison = 8;

        /// <summary>Extra damage of a holy weapon to the undead, compared with that to anyone else.</summary>
        public float HolyAgainstUndead = 2f;

        /// <summary>Share of full health that the most hurt hero gets.</summary>
        public float HolyHeal = 0.004f;

        // Charms. The size of what they do comes from the item.
        public float DieCritShare = 0.6f;
        public float DieGuardShare = 0.6f;
        public float FrogSeconds = 8f;
        public float FrogReach = 5f;
        public float TameMimicSeconds = 25f;

        /// <summary>Of each bite, as a share of the wearer's own attack.</summary>
        public float TameMimicDamage = 1.5f;

        /// <summary>Gold on one floor, before <see cref="GoldScale"/>, that gives a Greedy Coin all its strength.</summary>
        public float GreedyGold = 150f;
        public float CopycatSeconds = 20f;
        public float CursedHealing = 0.5f;
        public int PopperKills = 60;
        public float PopperRadius = 4f;

        // Legendary powers. What they do is described in LegendaryPower.
        public float AnsweringDamage = 3f;
        public float GrudgePerHit = 0.06f;
        public int MostGrudge = 10;
        public float TaleHaste = 0.4f;
        public float TaleSeconds = 5f;
        public float EchoStrength = 0.5f;
        public float CrowdedPerEnemy = 0.05f;
        public float MostCrowded = 0.6f;
        public float CrowdedReach = 5f;
        public float VisorHeal = 0.15f;
        public float LastLegsBelow = 0.33f;
        public float LastLegsRecovery = 0.02f;
        public float LongRoadPerSecond = 0.001f;
        public float MostLongRoad = 0.25f;
        public float StandFastDamageTaken = 0.7f;

        /// <summary>Legendary gloves do something with every fifth attack.</summary>
        public int GloveAttacks = 5;
        public float BrawlerDamage = 0.8f;
        public float BrawlerRadius = 1.5f;
        public float BrawlerPush = 2f;
        public float ReaperDamage = 0.6f;
        public float ReaperRadius = 2.2f;
        public float ChannelerDamage = 0.3f;
        public float ChannelerRadius = 2.5f;

        public float CinderEvery = 0.5f;
        public float CinderSeconds = 3f;
        public float CinderRadius = 0.9f;
        public float CinderDamage = 5f;
        public float RunningStartSeconds = 3f;
        public float RunningStartDamage = 2.5f;
        public float ColdFeetBelow = 0.3f;
        public float ColdFeetSpeed = 0.3f;
        public float ColdFeetSeconds = 4f;
        public float ColdFeetDamageTaken = 0.75f;
        public float ColdFeetEvery = 15f;

        public float UntouchedSeconds = 5f;
        public float ChameleonDamageTaken = 0.7f;
        public float ChameleonSeconds = 6f;
        public float SharedShelter = 0.33f;
        public float AnyWayTrinket = 1.25f;
        public float CornerstoneDamage = 1.2f;

        public float NeckSeconds = 40f;
        public float DawnstoneDamageTaken = 0.5f;
        public float DawnstoneSeconds = 5f;
        public float WarHornHaste = 0.4f;
        public float WarHornSeconds = 5f;
        public float HeartHeal = 0.2f;

        public float WidowmakerBelow = 0.33f;
        public float WidowmakerDamage = 1.6f;
        public int SkybreakerAttacks = 8;
        public float SkybreakerRadius = 1.8f;

        /// <summary>Compared with the damage of one attack.</summary>
        public float SkybreakerDamage = 1.5f;
        public float TwinfangChance = 0.2f;
        public float KingsbaneDamage = 1.5f;
        public float GravecheaterHealth = 0.4f;
        public float StubbornBelow = 0.4f;
        public float StubbornDamageTaken = 0.7f;
        public float MartyrDamageTaken = 0.92f;
        public float WinterhideFreeze = 0.4f;
        public float WinterhideSeconds = 1.5f;
        public float BorrowedSeconds = 1.5f;
        public int RedThirstKills = 10;
        public float RedThirstHeal = 0.015f;
        public float SecondWishChance = 0.35f;
        public float FallenStarSeconds = 12f;
        public float FallenStarReach = 6f;
        public float FallenStarRadius = 2f;

        /// <summary>For a hero of level 1 without any gear.</summary>
        public float FallenStarDamage = 45f;

        // Full sets. What they do is described in ItemSet. Damage is compared with one attack.
        public float DawnSeconds = 4f;
        public float DawnDamageTaken = 0.65f;
        public int QuillAttacks = 4;
        public int Quills = 10;
        public float QuillDamage = 1f;
        public int ThreefoldAttacks = 3;
        public float ThreefoldDegrees = 9f;
        public float ThreefoldDamage = 2f;
        public float GraceSeconds = 1f;
        public float GraceRadius = 3.2f;

        /// <summary>For each point of healing that nobody needed.</summary>
        public float GraceDamage = 3f;
        public float NightSeconds = 0.9f;
        public int WildheartAttacks = 4;
        public float WildheartRadius = 2.2f;
        public float WildheartHold = 2f;
        public float WildheartHeal = 0.02f;
        public int SoulsForServant = 6;
        public int MostServants = 3;
        public float ServantSeconds = 8f;
        public float ServantDamage = 0.6f;
        public float HarvestDamage = 0.03f;
        public int HarvestKills = 25;
        public float HarvestSeconds = 4f;
        public float HarvestReach = 5f;
        public int LineAttacks = 3;
        public float LineReach = 0.8f;
        public float LineDamage = 1.5f;
        public float LinePush = 1f;
        public float FinaleSeconds = 5f;
        public float FinaleHaste = 0.15f;
        public int StormAttacks = 4;
        public int StormBolts = 5;
        public float StormReach = 7f;
        public float StormDamage = 1f;

        // Sets for roles.
        public float ShepherdReach = 3f;
        public float ShepherdAbove = 0.35f;
        public float ShepherdDamageTaken = 0.25f;
        public float TallyDamage = 0.12f;
        public int TallyKills = 15;
        public float OpenHandShield = 0.07f;
        public float OpenHandSeconds = 1f;

        // Sets for prestige classes, in the order of their classes. Damage is compared with one attack, or with the ability they belong to.
        public float PyreStrength = 1.25f;
        public float AegisSeconds = 1f;
        public int AegisHeroes = 2;
        public float MemoryDamage = 0.8f;
        public float MemorySeconds = 1f;
        public float MemoryBlows = 10f;
        public float HuntReach = 5f;
        public float HuntDamage = 1.3f;
        public float PackDamage = 0.05f;
        public float PackKills = 20f;
        public float PackSeconds = 5f;
        public float ThunderArrows = 1f;
        public float ThunderRadius = 1.6f;
        public float ThunderDamage = 0.7f;
        public float EmberRadius = 1.7f;
        public float EmberDamage = 0.4f;
        public float GlassRadius = 1.8f;
        public float GlassDamage = 0.6f;
        public float HeldBreathReach = 8f;
        public float HeldBreathDamage = 2.5f;
        public float MostMissiles = 40f;

        /// <summary>The most that healing can put on top of full health, as a share of that.</summary>
        public float SecondSkin = 0.35f;
        public int BellPulses = 3;
        public float BellRadius = 2f;
        public float BellDamage = 3.5f;
        public float ListSeconds = 7.5f;
        public float PartnerRadius = 1.2f;
        public float PartnerDamage = 1f;
        public int GiftDaggers = 24;
        public float GiftDamage = 4f;
        public float HugeSeconds = 7f;
        public float HugeReach = 1.35f;
        public float HugeDamage = 1.3f;
        public float HugeDamageTaken = 0.8f;
        public float TwinReach = 7f;
        public float TwinSeconds = 3f;
        public float BlossomSeconds = 8f;
        public float BlossomHeal = 0.03f;
        public float BonesRadius = 2f;
        public float BonesDamage = 4f;
        public float DemonSeconds = 6f;
        public float DemonDamage = 0.3f;
        public int Letters = 3;
        public float LetterReach = 5f;
        public float FrenzyHeal = 0.03f;
        public float FrenzyPerKill = 0.8f;
        public float MostFrenzy = 10f;
        public float DamRadius = 3.2f;
        public float DamDamage = 5f;
        public float DamReturned = 10f;
        public float DamHeal = 1f;
        public float DamPush = 2f;
        public float MoreLeaps = 2f;
        public int SecondLeapCrowd = 3;
        public int ChorusSpins = 4;
        public float ChorusRadius = 1.3f;
        public float ChorusDamage = 5f;
        public int GardenTicks = 8;
        public float GardenDamage = 0.8f;
        public float WallSeconds = 1f;
        public float MirrorRadius = 3.5f;
        public float MirrorReturned = 7f;
        public float SongHaste = 0.15f;
        public float MostSongs = 5f;
        public float DaCapoDamage = 0.6f;
        public int QuarrelTicks = 6;
        public float QuarrelDamage = 0.4f;
        public float ForkedSeconds = 4f;
        public float ForkedDamageTaken = 0.6f;
        public float VolcanoSeconds = 2f;
        public float VolcanoRadius = 1.2f;
        public float VolcanoDamage = 10f;
        public float RootedDamage = 1.75f;

        /// <summary>Chance that an enemy drops a pickup, for each point of experience it is worth.</summary>
        public float DropChancePerExperience = 0.01f;
        public float SecondsBetweenDrops = 20f;
        public float CoinShareOfDrops = 0.3f;

        /// <summary>For a party with the Partners in Crime trait.</summary>
        public float PartnersCoinValue = 1.5f;

        /// <summary>How long pickups stay on the floor.</summary>
        public float PickupSeconds = 25f;

        /// <summary>
        /// Boosts have to be walked over, unlike gems and coins, so the player decides when to use one.
        /// </summary>
        public float BoostReach = 1f;

        /// <summary>How long Might, Haste and Shield last.</summary>
        public float BoostSeconds = 8f;
        public float MightDamage = 1.4f;
        public float HasteAttack = 1.4f;
        public float HasteWalk = 1.2f;
        public float ShieldDamageTaken = 0.5f;

        /// <summary>Share of full health restored to every standing hero.</summary>
        public float PotionHeal = 0.25f;

        /// <summary>Damage taken by enemies marked by a Volley.</summary>
        public float MarkedDamage = 1.3f;

        /// <summary>A Paladin lays on hands, like others who help one hero, when someone has less than this share of their health.</summary>
        public float HeroHurtBelow = 0.7f;

        /// <summary>Help for the whole party comes when the standing heroes together have less than this share of their health.</summary>
        public float PartyHurtBelow = 0.85f;

        /// <summary>An ability that saves its own hero goes off below this share of their health.</summary>
        public float SelfHurtBelow = 0.5f;

        /// <summary>A Guardian Angel comes to a hero with less than this share of their health.</summary>
        public float AngelBelow = 0.25f;

        /// <summary>Share of damage heroes take after an Oracle's Foresight, or behind a Knight who Holds the Line, or while Unstoppable.</summary>
        public float ForesightDamageTaken = 0.6f;
        public float HoldTheLineDamageTaken = 0.4f;

        /// <summary>How many enemies one blow of an Assassin can kill at most, and how far apart they can be.</summary>
        public int ExecutionBlows = 10;
        public float ExecutionReach = 3f;

        /// <summary>How far above or below the party an ability can be aimed, so that it stays on the screen.</summary>
        public float SightHeight = 4.5f;
        public float UnstoppableDamageTaken = 0.5f;

        /// <summary>Seconds between the swings of a hero who spins.</summary>
        public float SpinSeconds = 0.3f;

        /// <summary>How much faster a Frenzy makes attacks: 1 is twice as fast.</summary>
        public float FrenzyHaste = 1f;

        /// <summary>How close to a dummy enemies have to be to run after it.</summary>
        public float DecoySight = 6f;

        public float MarkSeconds = 4f;

        public float BurnSeconds = 3f;
        public float BurnDamagePerSecond = 8f;

        /// <summary>Health each living hero gains when a burning enemy dies inside a Sanctuary.</summary>
        public float HolyFireHeal = 3f;

        /// <summary>How fast slowed enemies walk, compared with normal.</summary>
        public float SlowedSpeed = 0.55f;
        public float ChilledSpeed = 0.75f;
        public float SlowSeconds = 2f;
        public float CurseSeconds = 5f;

        public float CompanionSpeed = 6f;
        public float CompanionCooldown = 0.7f;

        /// <summary>Companions chase enemies this close to them and stay this close to their hero.</summary>
        public float CompanionLeash = 6.5f;

        public float ShatterDamage = 18f;
        public float ShatterRadius = 1.4f;

        /// <summary>Share of damage the others still take behind a Shield Wall.</summary>
        public float ShieldWallDamageTaken = 0.7f;

        public float WeakenedDamage = 0.7f;
        public float WeakenSeconds = 5f;

        /// <summary>How far away a Juggernaut's shout is heard.</summary>
        public float ShoutRadius = 6f;

        /// <summary>Enemies that have to stand around a hero before the hero strikes back.</summary>
        public int AutoCrowd = 3;

        /// <summary>How wide a Flame Wave spreads.</summary>
        public float FlameWaveDegrees = 110f;

        /// <summary>How quickly missiles turn, in radians per second, and how far they look for someone to hit.</summary>
        public float MissileTurn = 7f;
        public float MissileSight = 5f;

        /// <summary>Share of damage a taunting hero still takes.</summary>
        public float TauntDamageTaken = 0.25f;

        /// <summary>Share of damage the party still takes during a Dawn Aegis.</summary>
        public float AegisDamageTaken = 0.3f;

        /// <summary>How much faster enemies run at a taunting hero.</summary>
        public float TauntRush = 2.5f;

        public HeroStats Paladin = new HeroStats
        {
            Attack = AttackStyle.Sweep, Signature = Signature.Taunt,
            MaxHealth = 165f, Damage = 17f, Cooldown = 0.8f, Range = 2.4f, ArcDegrees = 130f, Knockback = 0.7f,
            HolyDamage = 1.3f, DamageTaken = 0.92f, Auto = AutoAbility.LayOnHands, AutoHeal = 18f, AutoCooldown = 13f, PartyReviveSpeed = 1.25f, Prayer = 0.75f,
            SignatureCooldown = 12f, SignatureRadius = 7f, SignatureDuration = 3.5f
        };

        public HeroStats Ranger = new HeroStats
        {
            Attack = AttackStyle.Shoot, Signature = Signature.Volley, Shot = ShotStyle.Arrow,
            MaxHealth = 95f, Damage = 12.5f, Cooldown = 0.55f, Range = 8f, ProjectileSpeed = 14f, Pierce = 3, Radius = 0.12f,
            Auto = AutoAbility.Caltrops, AutoCooldown = 8f, AutoRadius = 2.4f, AutoDamage = 10f, AutoAilments = Ailments.Chill,
            SignatureCooldown = 12f, SignatureReach = 8f, SignatureRadius = 2.4f, SignatureDuration = 1.5f, SignatureDamage = 10f,
            Scouting = 1
        };

        public HeroStats Wizard = new HeroStats
        {
            Attack = AttackStyle.Shoot, Signature = Signature.IceStorm, Shot = ShotStyle.Firebolt, OnHit = Ailments.Burn,
            MaxHealth = 90f, Damage = 42f, Cooldown = 1f, Range = 7.5f, ProjectileSpeed = 12f, Radius = 0.2f,
            Auto = AutoAbility.ArcaneNova, AutoCooldown = 5f, AutoRadius = 2.6f, AutoDamage = 30f,
            ChestHelp = ChestHelp.Knock, ChestPower = 3f,
            SignatureCooldown = 12f, SignatureReach = 7.5f, SignatureRadius = 3f, SignatureDuration = 4f, SignatureDamage = 12f
        };

        public HeroStats Cleric = new HeroStats
        {
            Attack = AttackStyle.Pulse, Signature = Signature.Sanctuary,
            MaxHealth = 110f, Damage = 15f, Cooldown = 1.4f, Range = 2.9f, Radius = 2.9f, Heal = 2.6f, HolyDamage = 1.5f, PartyReviveSpeed = 1.5f, Prayer = 0.75f,
            Auto = AutoAbility.Prayer, AutoCooldown = 12f, AutoHeal = 12f,
            SignatureCooldown = 16f, SignatureRadius = 2.6f, SignatureDuration = 5f, SignatureHeal = 6f
        };

        public HeroStats Rogue = new HeroStats
        {
            Attack = AttackStyle.Shoot, Signature = Signature.ShadowStrike, Shot = ShotStyle.Dagger,
            MaxHealth = 90f, Damage = 15f, Cooldown = 0.4f, Range = 6f, ProjectileSpeed = 16f, Pierce = 1, Radius = 0.12f,
            Auto = AutoAbility.SmokeBomb, AutoCooldown = 7f, AutoRadius = 2.4f, AutoDamage = 15f, AutoAilments = Ailments.Slow | Ailments.Weaken,
            CritChance = 0.25f, CritDamage = 2.5f, ChestHelp = ChestHelp.Lockpick, ChestPower = 1f,
            SignatureCooldown = 11f, SignatureReach = 7f, SignatureRadius = 2.2f, SignatureDamage = 60f, Strikes = 6,
            Scouting = 1
        };

        public HeroStats Druid = new HeroStats
        {
            Attack = AttackStyle.Thorns, Signature = Signature.Entangle, OnHit = Ailments.Slow,
            MaxHealth = 105f, Damage = 7f, Cooldown = 1.3f, Range = 7f, Radius = 1.5f, PatchSeconds = 3f,
            Auto = AutoAbility.HealingBloom, AutoHeal = 12f, AutoCooldown = 8f,
            ChestHelp = ChestHelp.Roots, ChestPower = 0.4f,
            SignatureCooldown = 13f, SignatureReach = 8f, SignatureRadius = 3f, SignatureDuration = 3.5f, SignatureDamage = 10f
        };

        public HeroStats Warlock = new HeroStats
        {
            Attack = AttackStyle.Shoot, Signature = Signature.SoulDrain, Shot = ShotStyle.ShadowBolt, OnHit = Ailments.Curse,
            MaxHealth = 90f, Damage = 20f, Cooldown = 0.9f, Range = 7.5f, ProjectileSpeed = 11f, Pierce = 2, Radius = 0.2f,
            Auto = AutoAbility.Dread, AutoCooldown = 7f, AutoRadius = 2.6f, AutoDamage = 15f, AutoAilments = Ailments.Slow | Ailments.Weaken,
            CurseDamage = 20f, CurseRadius = 1.7f, BigEnemyDamage = 1.4f, ChestHelp = ChestHelp.Imp, ChestPower = 0.4f,
            SignatureCooldown = 14f, SignatureReach = 7.5f, SignatureRadius = 2.7f, SignatureDuration = 3f,
            SignatureDamage = 13f, DrainShare = 0.02f
        };

        public HeroStats Barbarian = new HeroStats
        {
            Attack = AttackStyle.Sweep, Signature = Signature.Leap,
            MaxHealth = 150f, Damage = 31f, Cooldown = 1.1f, Range = 2.5f, ArcDegrees = 360f, Knockback = 0.5f, Rage = 0.6f,
            Auto = AutoAbility.GroundStomp, AutoCooldown = 6f, AutoRadius = 2.8f, AutoDamage = 25f, AutoAilments = Ailments.Slow,
            ChestHelp = ChestHelp.Smash, ChestPower = 1f,
            SignatureCooldown = 11f, SignatureReach = 7f, SignatureRadius = 2.7f, SignatureDuration = 0.35f,
            SignatureDamage = 60f, SignatureHeal = 1.5f
        };

        public HeroStats Fighter = new HeroStats
        {
            Attack = AttackStyle.Sweep, Signature = Signature.Rally, Shot = ShotStyle.Spear,
            MaxHealth = 165f, Damage = 22.5f, Cooldown = 0.65f, Range = 2.4f, ArcDegrees = 140f, Knockback = 0.4f,
            Auto = AutoAbility.Parry, AutoCooldown = 5f, AutoRadius = 2.2f, AutoDamage = 25f, AutoPush = 1f,
            ThrowRange = 6.5f, ProjectileSpeed = 13f, Pierce = 2, Radius = 0.15f,
            ChestHelp = ChestHelp.Pry, ChestPower = 0.4f,
            SignatureCooldown = 14f, SignatureRadius = 8f, SignatureDuration = 5f, RallyHaste = 0.45f
        };

        public HeroStats Bard = new HeroStats
        {
            Attack = AttackStyle.Lightning, Signature = Signature.Encore,
            MaxHealth = 100f, Damage = 18f, Cooldown = 0.75f, Range = 7f, Radius = 2.5f, Jumps = 2, PartyHaste = 0.1f,
            Auto = AutoAbility.SoothingSong, AutoCooldown = 12f, AutoHeal = 20f,
            ChestHelp = ChestHelp.Lockpick, ChestPower = 0.75f,
            SignatureCooldown = 16f, EncoreSeconds = 5f, SignatureHeal = 8f,
            Scouting = 1
        };

        public HeroStats Shaman = new HeroStats
        {
            Attack = AttackStyle.Lightning, Signature = Signature.SpiritTotem,
            MaxHealth = 115f, Damage = 21f, Cooldown = 0.95f, Range = 7f, Radius = 2.5f, Jumps = 2, PartyReviveSpeed = 1.25f,
            Auto = AutoAbility.ThunderWard, AutoCooldown = 7f, AutoRadius = 2.6f, AutoDamage = 12f,
            ChestHelp = ChestHelp.Spirits, ChestPower = 0.4f,
            SignatureCooldown = 15f, SignatureRadius = 3.2f, SignatureDuration = 7f, SignatureDamage = 7f, SignatureHeal = 4.3f
        };

        public HeroStats StatsFor(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Paladin: return Paladin;
                case HeroClass.Ranger: return Ranger;
                case HeroClass.Wizard: return Wizard;
                case HeroClass.Cleric: return Cleric;
                case HeroClass.Rogue: return Rogue;
                case HeroClass.Druid: return Druid;
                case HeroClass.Warlock: return Warlock;
                case HeroClass.Barbarian: return Barbarian;
                case HeroClass.Fighter: return Fighter;
                case HeroClass.Bard: return Bard;
                default: return Shaman;
            }
        }

        public EnemyStats StatsFor(EnemyType type)
        {
            switch (type)
            {
                case EnemyType.Skeleton: return Skeleton;
                case EnemyType.Bat: return Bat;
                case EnemyType.Archer: return Archer;
                case EnemyType.Slime: return Slime;
                case EnemyType.Slimelet: return Slimelet;
                case EnemyType.Brute: return Brute;
                case EnemyType.Spiderling: return Spiderling;
                case EnemyType.Webspinner: return Webspinner;
                case EnemyType.Imp: return Imp;
                case EnemyType.Ember: return Ember;
                case EnemyType.Boar: return Boar;
                case EnemyType.Sporecap: return Sporecap;
                case EnemyType.WitchDoctor: return WitchDoctor;
                case EnemyType.Shieldbearer: return Shieldbearer;
                case EnemyType.Wraith: return Wraith;
                case EnemyType.Necromancer: return Necromancer;
                case EnemyType.Ghoul: return Ghoul;
                case EnemyType.Banshee: return Banshee;
                case EnemyType.BroodCarrier: return BroodCarrier;
                case EnemyType.Leaper: return Leaper;
                case EnemyType.Salamander: return Salamander;
                case EnemyType.HollowArmor: return HollowArmor;
                case EnemyType.ArmorHeap: return ArmorHeap;
                case EnemyType.BileToad: return BileToad;
                case EnemyType.Wisp: return Wisp;
                case EnemyType.Gargoyle: return Gargoyle;
                case EnemyType.Cantor: return Cantor;
                case EnemyType.Gravewarden: return Gravewarden;
                case EnemyType.Goblin: return Goblin;
                case EnemyType.Mimic: return Mimic;
                case EnemyType.Egg: return Egg;
                case EnemyType.SoulLantern: return SoulLantern;
                default: return Boss;
            }
        }
    }
}
