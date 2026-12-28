using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // What prestige classes' buttons and the automatic abilities look like.
    public sealed partial class CombatView
    {
        private static readonly Color HolyLight = new Color(1f, 0.9f, 0.5f);
        private static readonly Color Bone = new Color(0.9f, 0.88f, 0.75f);
        private static readonly Color Stone = new Color(0.7f, 0.6f, 0.45f);
        private static readonly Color Smoke = new Color(0.55f, 0.55f, 0.62f);
        private static readonly Color Storm = new Color(0.65f, 0.85f, 1f);
        private static readonly Color Blood = new Color(0.9f, 0.15f, 0.2f);
        private static readonly Color Leaf = new Color(0.45f, 0.85f, 0.35f);

        private static Color ColorOf(AutoAbility ability, HeroClass heroClass)
        {
            switch (ability)
            {
                case AutoAbility.HolyFlare:
                case AutoAbility.Rebuke:
                case AutoAbility.Smite:
                case AutoAbility.Foresight:
                case AutoAbility.HoldTheLine: return HolyLight;
                case AutoAbility.ArcaneBurst: return Arcane;
                case AutoAbility.Hellfire:
                case AutoAbility.LavaBurst: return Fire;
                case AutoAbility.SmokeBomb: return Smoke;
                case AutoAbility.FlashPowder: return Color.white;
                case AutoAbility.Thunderclap:
                case AutoAbility.ThunderWard: return Storm;
                case AutoAbility.BoneSpikes: return Bone;
                case AutoAbility.StoneSpikes:
                case AutoAbility.GroundStomp:
                case AutoAbility.Caltrops:
                case AutoAbility.BearTrap: return Stone;
                case AutoAbility.BloodNova:
                case AutoAbility.Bloodlust: return Blood;
                case AutoAbility.Regrowth: return Leaf;
                default: return HeroInfo.For(heroClass).Color;
            }
        }

        private static Color ColorOf(Signature signature)
        {
            switch (signature)
            {
                case Signature.Consecration:
                case Signature.SummonDemon: return Fire;
                case Signature.HolyWrath: return HolyLight;
                case Signature.KillingShot: return Color.white;
                case Signature.Assassinate: return Blood;
                case Signature.Starfall: return Arcane;
                case Signature.Tempest: return Storm;
                case Signature.AncientGrove: return Leaf;
                case Signature.CallOfThePack: return Stone;
                case Signature.Decoy: return new Color(1f, 0.75f, 0.3f);
                case Signature.RaiseTheDead: return Bone;
                case Signature.SirensCall: return HeroInfo.For(HeroClass.Bard).Color;
                default: return HeroInfo.For(HeroClass.Warlock).Color;
            }
        }

        private const float TrailSeconds = 0.05f;
        private float _nextTrail;

        /// <summary>Light that falls on a hero from above.</summary>
        private void AddPillar(Vector2 foot)
        {
            Play(Fx.Streak(Element.Holy), foot + new Vector2(0f, 1.2f), 0.45f, tint: Faded(Color.white, 0.75f), angle: 90f, order: BacklightOrder, length: 2.6f);
            Rise(Fx.Spark(Element.Holy), foot, 4, 0.7f);
        }

        /// <summary>Splinters of ice that break through the floor, unlike a Blizzard, which falls from above.</summary>
        private void AddFrostNova(Vector2 position, float radius)
        {
            AddEffect(_art.Circle, position, 0f, Faded(Frozen, 0.4f), 0.7f, radius * 0.5f, radius);
            Wave(position, Color.white, 0.4f, 0.4f, radius);
            Circle(Fx.IceSpike, position, 7, radius * 0.5f, 0.7f, 0.05f);
            Circle(Fx.IceSpike, position, 13, radius * 0.88f, 0.8f, 0.15f, 14f);
            Spray(Fx.IceShard, position, 8, radius * 1.8f, 0.5f);
        }

        private static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private void AddAutoAbility(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Hero hero = sim.Heroes[simEvent.Subject];
            Color color = ColorOf(hero.Stats.Auto, hero.Class);
            float radius = simEvent.Radius;
            Wave(position, color, 0.4f, radius * 0.4f, radius);
            switch (hero.Stats.Auto)
            {
                case AutoAbility.HolyFlare:
                case AutoAbility.Rebuke:
                    Fill(Fx.HolyFlame, position, radius, PiecesFor(radius, 0.5f), 0.55f, 0.15f, isStanding: true);
                    break;

                case AutoAbility.Smite:
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 at = position + Spot(i, 5, radius, 40f);
                        Ray(at + new Vector2(0f, 3.5f), new Vector2(0f, -3.5f), Element.Holy, 0.35f, delay: i * 0.04f);
                        Play(Fx.Burst(Element.Holy), at, 0.4f, i * 0.04f);
                    }

                    break;

                case AutoAbility.Caltrops:
                case AutoAbility.BearTrap:
                    Fill(Fx.StoneSpike, position, radius, PiecesFor(radius, 0.4f), 0.7f, 0.1f, isStanding: true);
                    break;

                case AutoAbility.StoneSpikes:
                    Fill(Fx.StoneSpike, position, radius, PiecesFor(radius, 0.7f), 0.8f, 0.25f, isStanding: true);
                    Spray(Fx.StoneShard, position, 8, 4f);
                    break;

                case AutoAbility.BoneSpikes:
                    Fill(Fx.BoneSpike, position, radius, PiecesFor(radius, 0.7f), 0.8f, 0.25f, isStanding: true);
                    break;

                case AutoAbility.GroundStomp:
                    AddSlam(position, radius, color);
                    break;

                case AutoAbility.ArcaneBurst:
                    AddArcaneNova(position, radius);
                    break;

                case AutoAbility.Hellfire:
                    Fill(Fx.Flame, position, radius, PiecesFor(radius, 0.7f), 0.6f, 0.2f, isStanding: true);
                    Play(Fx.Burst(Element.Fire), position, 0.4f);
                    break;

                case AutoAbility.LavaBurst:
                    Fill(Fx.LavaSpike, position, radius, PiecesFor(radius, 0.5f), 0.6f, 0.2f, isStanding: true);
                    Fill(Fx.Burst(Element.Fire), position, radius, 5, 0.45f, 0.2f, isStanding: true);
                    break;

                case AutoAbility.SmokeBomb:
                    // Behind whoever stands in it, so the party is never lost in its own smoke.
                    Fill(Fx.Burst(Element.Smoke), position, radius, PiecesFor(radius, 0.55f), 0.8f, 0.2f, isStanding: true);
                    break;

                case AutoAbility.FlashPowder:
                    Fill(Fx.Burst(Element.Light), position, radius, 5, 0.35f, 0.1f, isStanding: true);
                    Fill(Fx.Spark(Element.Holy), position, radius, 14, 0.5f, 0.25f);
                    break;

                case AutoAbility.Backstab:
                    Play(Fx.BloodCut, position + new Vector2(0f, 0.3f), 0.3f);
                    Play(Fx.Puff(Element.Shadow), position, 0.4f);
                    break;

                case AutoAbility.Shadowstep:
                    Fill(Fx.Burst(Element.Shadow), position, radius, 4, 0.5f, 0.1f, isStanding: true);
                    break;

                case AutoAbility.Dread:
                case AutoAbility.Hex:
                    Fill(Fx.ShadowFlame, position, radius, PiecesFor(radius, 0.4f), 0.6f, 0.2f, isStanding: true);
                    Play(Fx.Skull, position + new Vector2(0f, 1.1f), 0.8f, velocity: new Vector2(0f, 0.5f), order: ParticleOrder + 1);
                    break;

                case AutoAbility.BloodNova:
                    Fill(Fx.Burst(Element.Blood), position, radius, PiecesFor(radius, 0.35f), 0.45f, 0.2f, isStanding: true);
                    Spray(Fx.BloodDrop, position, 12, radius * 2f, 0.6f);
                    break;

                case AutoAbility.Bloodlust:
                    Stand(Fx.Burst(Element.Blood), position + Behind, 0.45f);
                    Rise(Fx.Chevron, position, 3, 0.7f, Blood);
                    break;

                case AutoAbility.WolfGuard:
                    for (int i = 0; i < 4; i++) AddWolf(position + OnCircle(i * 90f + 45f) * (radius * 0.7f), i);
                    break;

                case AutoAbility.Thunderclap:
                case AutoAbility.ThunderWard:
                    float turn = Random.Range(0f, 60f);
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 way = OnCircle(turn + i * 60f + Random.Range(-12f, 12f));
                        Bolt(position + way * 0.3f, way * (radius - 0.3f), 0.28f);
                    }

                    Play(Fx.Burst(Element.Storm), position, 0.35f);
                    break;

                case AutoAbility.Foresight:
                    foreach (Hero ally in sim.Heroes)
                        if (!ally.IsDown) AddShield(ally.Position.ToUnity());
                    break;

                case AutoAbility.HoldTheLine:
                case AutoAbility.Unstoppable:
                    Wave(position, HolyLight, 0.8f, radius * 1.3f, 0.7f);
                    AddShield(position);
                    break;

                case AutoAbility.Parry:
                case AutoAbility.SpearSweep:
                    AddWhirl(position, radius, Color.Lerp(color, Color.white, 0.4f));
                    break;

                case AutoAbility.BattleShout:
                case AutoAbility.Lullaby:
                    AddNotes(position, 6, radius, color, isInward: false);
                    break;

                default:
                    Fill(Fx.Burst(Element.Light), position, radius, 3, 0.45f, 0.1f, tint: color);
                    break;
            }
        }

        /// <summary>Notes that fly out to the edge, or in from there.</summary>
        private void AddNotes(Vector2 position, int count, float radius, Color color, bool isInward)
        {
            const float seconds = 0.6f;
            for (int i = 0; i < count; i++)
            {
                Vector2 way = OnCircle(i * 360f / count + 18f);
                float speed = (radius - 0.5f) / seconds;
                Play(_note, position + way * (isInward ? radius : 0.5f), seconds, i % 2 * 0.1f, way * (isInward ? -speed : speed), tint: color);
            }
        }

        /// <summary>A wolf that jumps in, bites and is gone.</summary>
        private void AddWolf(Vector2 at, int index)
        {
            float delay = index % 3 * 0.06f;
            Play(_art.Companions[(int)CompanionType.Wolf], at - new Vector2(0.4f, 0f), 0.4f, delay, new Vector2(2f, 1.2f), 6f, order: OrderFor(at));
            Play(Fx.Claw, at + new Vector2(0.3f, 0.1f), 0.25f, delay + 0.2f);
            Play(Fx.Puff(Element.Dust), at - new Vector2(0.4f, 0.3f), 0.3f, delay);
        }

        private void AddPrestigeAbility(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Signature signature = sim.Heroes[simEvent.Subject].Stats.Signature;
            Color color = ColorOf(signature);
            float radius = simEvent.Radius;
            Vector2 way = simEvent.Direction.ToUnity();
            switch (signature)
            {
                case Signature.KillingShot:
                    Streak(position, way, Element.Light, 0.35f);
                    Play(_arrow, position + way, 0.5f, angle: Degrees(way), order: ParticleOrder + 1);
                    Play(Fx.Burst(Element.Holy), position + way, 0.4f);
                    Spray(Fx.BloodDrop, position + way, 8, 4f);
                    return;

                case Signature.Assassinate:
                    Streak(position, way, Element.Blood, 0.3f);
                    Play(Fx.BloodCut, position + way, 0.3f);
                    Play(Fx.BloodCut, position + way, 0.3f, 0.08f, angle: 90f);
                    Play(Fx.Skull, position + way + new Vector2(0f, 0.9f), 0.8f, 0.1f, new Vector2(0f, 0.6f), order: ParticleOrder + 1);
                    Spray(Fx.BloodDrop, position + way, 10, 4f);
                    return;

                case Signature.SirensCall:
                    // This one draws in, everything else bursts out.
                    Wave(position, color, 0.5f, radius, 0.4f);
                    Wave(position, Faded(color, 0.6f), 0.8f, radius, 0.4f);
                    AddNotes(position, 10, radius, color, isInward: true);
                    return;
            }

            AddEffect(_art.Circle, position, 0f, Faded(color, 0.35f), 0.5f, radius * 0.3f, radius);
            Wave(position, color, 0.5f, radius * 0.3f, radius);
            switch (signature)
            {
                case Signature.SummonDemon:
                    Stand(Fx.Demon, position + new Vector2(0f, 0.9f), 1.1f);
                    Circle(Fx.Flame, position, 12, radius * 0.85f, 0.7f, 0.1f);
                    Fill(Fx.Burst(Element.Fire), position, radius, 6, 0.5f, 0.25f);
                    break;

                case Signature.HolyWrath:
                    for (int i = 0; i < 7; i++)
                    {
                        Vector2 foot = position + Spot(i, 7, radius, 20f);
                        Ray(foot + new Vector2(0f, 4f), new Vector2(0f, -4f), Element.Holy, 0.4f, delay: i * 0.04f);
                        Play(Fx.Burst(Element.Holy), foot, 0.4f, i * 0.04f);
                    }

                    break;

                case Signature.Doom:
                    Fill(Fx.Skull, position, radius, PiecesFor(radius, 0.18f), 0.9f, 0.3f);
                    Fill(Fx.ShadowFlame, position, radius, PiecesFor(radius, 0.3f), 0.7f, 0.3f, isStanding: true);
                    break;

                case Signature.RaiseTheDead:
                    Circle(Fx.BoneSpike, position, 7, radius * 0.8f, 0.7f);
                    Fill(Fx.Burst(Element.Dust), position, radius, 4, 0.5f, 0.1f, isStanding: true);
                    break;

                case Signature.Decoy:
                    Fill(Fx.Burst(Element.Fire), position, radius, PiecesFor(radius, 0.4f), 0.45f, 0.12f);
                    Spray(Fx.Spark(Element.Holy), position, 10, 4f);
                    break;

                default:
                    Fill(Fx.Burst(Element.Light), position, radius, 5, 0.45f, 0.15f, tint: color);
                    break;
            }
        }

        /// <summary>Drawn at every tick of an ability that stays on the floor.</summary>
        private void AddFieldHit(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            float radius = simEvent.Radius;
            float turn = Random.Range(0f, 360f);
            switch (sim.Heroes[simEvent.Subject].Stats.Signature)
            {
                case Signature.Starfall:
                    AddArrowRain(position, radius, 6, Element.Arcane, Arcane);
                    break;

                case Signature.Tempest:
                    for (int i = 0; i < 3; i++) Strike(position + Spot(i, 3, radius, turn), i * 0.08f);
                    for (int i = 0; i < 6; i++)
                        Play(Fx.Spark(Element.Frost), position + Random.insideUnitCircle * radius + new Vector2(0f, 1.5f), 0.25f, i * 0.05f, new Vector2(-1f, -7f), isMinor: true);
                    break;

                case Signature.CallOfThePack:
                    for (int i = 0; i < 4; i++) AddWolf(position + Spot(i, 4, radius, turn), i);
                    break;

                case Signature.Consecration:
                    Fill(Fx.HolyFlame, position, radius, 5, 0.6f, 0.15f, isStanding: true);
                    break;

                case Signature.AncientGrove:
                    Fill(Fx.Vine, position, radius, 5, 0.8f, 0.15f, isStanding: true);
                    break;

                default:
                    Fill(Fx.Puff(Element.Light), position, radius, 6, 0.4f, 0.1f, tint: ColorOf(sim.Heroes[simEvent.Subject].Stats.Signature));
                    break;
            }
        }

        /// <summary>Lightning from the sky.</summary>
        private void Strike(Vector2 target, float delay = 0f)
        {
            var from = new Vector2(Random.Range(-1f, 1f), 5f);
            Bolt(target + from, -from, 0.25f, delay);
            Play(Fx.Burst(Element.Storm), target, 0.35f, delay);
        }
    }
}
