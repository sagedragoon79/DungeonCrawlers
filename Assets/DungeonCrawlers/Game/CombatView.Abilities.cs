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

        private static readonly Color MissileLight = new Color(1f, 0.55f, 1f);
        private const float TrailSeconds = 0.03f;
        private float _nextTrail;

        /// <summary>Light that falls on a hero from above.</summary>
        private void AddPillar(Vector2 foot)
        {
            AddBeam(foot + new Vector2(0f, 2.6f), new Vector2(0f, -2.8f), Faded(HolyLight, 0.75f), 0.55f, 0.8f);
            AddBeam(foot + new Vector2(0f, 2.6f), new Vector2(0f, -2.8f), Color.white, 0.4f, 0.25f);
        }

        /// <summary>Splinters of ice that fly out, unlike a Blizzard, which snows from above.</summary>
        private void AddFrostNova(Vector2 position, float radius)
        {
            AddEffect(_art.Circle, position, 0f, new Color(0.85f, 0.95f, 1f, 0.45f), 0.35f, 0.4f, radius);
            AddEffect(_art.Ring, position, 0f, Color.white, 0.5f, 0.4f, radius);
            for (int i = 0; i < 12; i++)
            {
                Vector2 way = Quaternion.Euler(0f, 0f, i * 30f) * Vector2.right;
                AddBeam(position + way * (radius * 0.45f), way * (radius * 0.55f), Color.white, 0.5f, 0.2f);
            }
        }

        private static Color Faded(Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);

        private void AddAutoAbility(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Hero hero = sim.Heroes[simEvent.Subject];
            Color color = ColorOf(hero.Stats.Auto, hero.Class);
            float radius = simEvent.Radius;
            AddEffect(_art.Circle, position, 0f, Faded(color, 0.4f), 0.4f, radius * 0.4f, radius);
            AddEffect(_art.Ring, position, 0f, color, 0.4f, radius * 0.4f, radius);
            switch (hero.Stats.Auto)
            {
                case AutoAbility.BoneSpikes:
                case AutoAbility.StoneSpikes:
                case AutoAbility.Caltrops:
                case AutoAbility.BearTrap:
                    // Points that come up out of the floor.
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 at = position + UnityEngine.Random.insideUnitCircle * radius;
                        AddBeam(at, new Vector2(0f, 0.6f), color, 0.5f, 0.16f);
                    }

                    break;

                case AutoAbility.WolfGuard:
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 at = position + (Vector2)(Quaternion.Euler(0f, 0f, i * 90f + 45f) * Vector2.right) * (radius * 0.7f);
                        AddEffect(_art.Companions[(int)CompanionType.Wolf][0], at, 0f, Color.white, 0.5f, 1f, 1f);
                    }

                    break;

                case AutoAbility.Thunderclap:
                case AutoAbility.ThunderWard:
                    for (int i = 0; i < 6; i++)
                    {
                        Vector2 way = Quaternion.Euler(0f, 0f, i * 60f + UnityEngine.Random.Range(-15f, 15f)) * Vector2.right;
                        AddBeam(position + way * 0.4f, way * (radius - 0.4f), Color.white, 0.2f, 0.1f);
                    }

                    break;

                case AutoAbility.Foresight:
                    foreach (Hero ally in sim.Heroes)
                        if (!ally.IsDown) AddPillar(ally.Position.ToUnity());
                    break;

                case AutoAbility.Unstoppable:
                    AddEffect(_art.Ring, position, 0f, HolyLight, 0.8f, radius * 1.3f, 0.7f);
                    AddPillar(position);
                    break;

                case AutoAbility.BattleShout:
                case AutoAbility.Lullaby:
                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 way = Quaternion.Euler(0f, 0f, i * 72f + 18f) * Vector2.right;
                        AddEffect(_art.Note, position + way * (radius * 0.6f), 0f, color, 0.7f, 1f, 1.6f);
                    }

                    break;
            }
        }

        private void AddPrestigeAbility(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Signature signature = sim.Heroes[simEvent.Subject].Stats.Signature;
            Color color = ColorOf(signature);
            if (signature == Signature.KillingShot || signature == Signature.Assassinate)
            {
                Vector2 way = simEvent.Direction.ToUnity();
                AddBeam(position, way, color, 0.35f, 0.3f);
                AddBeam(position, way, Color.white, 0.25f, 0.12f);
                AddEffect(_art.Ring, position + way, 0f, color, 0.4f, 0.3f, 1.3f);
                return;
            }

            // A Siren's Call draws in, everything else bursts out.
            bool pulls = signature == Signature.SirensCall;
            float radius = simEvent.Radius;
            AddEffect(_art.Circle, position, 0f, Faded(color, 0.45f), 0.45f, pulls ? radius : radius * 0.3f, pulls ? 0.3f : radius);
            AddEffect(_art.Ring, position, 0f, color, 0.5f, pulls ? radius : radius * 0.3f, pulls ? 0.3f : radius);
            if (signature == Signature.SirensCall)
                for (int i = 0; i < 8; i++)
                {
                    // Notes at the rim and lines that lead inwards.
                    Vector2 way = Quaternion.Euler(0f, 0f, i * 45f) * Vector2.right;
                    AddEffect(_art.Note, position + way * radius, 0f, color, 0.8f, 1.2f, 1.8f);
                    AddBeam(position + way * radius, way * (-radius * 0.7f), color, 0.5f, 0.14f);
                }

            if (signature == Signature.SummonDemon) AddDemon(position, radius);
            if (signature != Signature.HolyWrath) return;
            for (int i = 0; i < 7; i++)
            {
                Vector2 foot = position + UnityEngine.Random.insideUnitCircle * radius;
                AddBeam(foot + new Vector2(0f, 3f), new Vector2(0f, -3f), Faded(HolyLight, 0.9f), 0.4f + i * 0.03f, 0.3f);
            }
        }

        /// <summary>Two horns and a pair of eyes that rise out of the flames.</summary>
        private void AddDemon(Vector2 position, float radius)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                AddBeam(position + new Vector2(side * 0.5f, 0.7f), new Vector2(side * 0.5f, 0.5f), Blood, 0.9f, 0.4f);
                // Dark behind pale, so that the horns stand out from the flames.
                AddBeam(position + new Vector2(side * 0.95f, 1.05f), new Vector2(side * -0.15f, 1.25f), new Color(0.15f, 0.02f, 0.05f), 0.9f, 0.55f);
                AddBeam(position + new Vector2(side * 0.95f, 1.1f), new Vector2(side * -0.15f, 1.1f), Bone, 0.9f, 0.32f);
                AddEffect(_art.Circle, position + new Vector2(side * 0.4f, 0.3f), 0f, new Color(1f, 0.9f, 0.3f), 0.9f, 0.25f, 0.15f, isOnTop: true);
            }

            AddEffect(_art.Circle, position + new Vector2(0f, 0.2f), 0f, Blood, 0.9f, 1.1f, 0.8f);
            for (int i = 0; i < 10; i++)
            {
                Vector2 foot = position + UnityEngine.Random.insideUnitCircle * radius;
                AddBeam(foot, new Vector2(0f, 1f), Fire, 0.6f, 0.25f);
            }
        }

        /// <summary>Drawn at every tick of an ability that stays on the floor.</summary>
        private void AddFieldHit(CombatSim sim, in SimEvent simEvent, Vector2 position)
        {
            Signature signature = sim.Heroes[simEvent.Subject].Stats.Signature;
            Color color = ColorOf(signature);
            for (int i = 0; i < 6; i++)
            {
                Vector2 at = position + UnityEngine.Random.insideUnitCircle * simEvent.Radius;
                switch (signature)
                {
                    case Signature.Starfall:
                        AddEffect(_art.Arrow, at, -75f, color, 0.35f, 1.3f, 1f);
                        AddEffect(_art.Circle, at, 0f, Faded(color, 0.5f), 0.35f, 0.2f, 0.8f);
                        break;
                    case Signature.Tempest:
                        if (i < 3) AddBeam(at + new Vector2(0.3f, 2.5f), new Vector2(-0.3f, -2.5f), Color.white, 0.3f, 0.24f);
                        AddBeam(at + new Vector2(0.1f, 0.7f), new Vector2(-0.1f, -0.7f), color, 0.35f, 0.12f);
                        break;
                    case Signature.CallOfThePack:
                        AddEffect(_art.Companions[(int)CompanionType.Wolf][i % 2], at, 0f, Color.white, 0.45f, 1f, 1f);
                        break;
                    default:
                        AddBeam(at, new Vector2(0f, 0.7f), color, 0.45f, 0.18f);
                        break;
                }
            }
        }
    }
}
