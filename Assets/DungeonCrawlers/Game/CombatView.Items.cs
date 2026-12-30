using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // Weapons, armour and charms on the floor, and the powers of legendary ones.
    public sealed partial class CombatView
    {
        /// <summary>Items hop out of whoever dropped them.</summary>
        private const float HopSeconds = 0.4f;
        private const float BeamHeight = 2.6f;

        private static readonly Element[] Confetti = { Element.Fire, Element.Nature, Element.Frost, Element.Holy, Element.Arcane };

        private readonly List<SpriteRenderer> _items = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _itemGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _itemBeams = new List<SpriteRenderer>();

        /// <returns>False if the event is about something else.</returns>
        private bool ReadItemEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.ItemDropped:
                    var quality = (Rarity)simEvent.Subject;
                    if (quality < Rarity.Rare) return true;
                    AddEffect(_art.Ring, position, 0f, ItemInfo.ColorOf(quality), 0.7f, 0.3f, quality >= Rarity.Legendary ? 3f : 1.8f);
                    if (quality >= Rarity.Legendary) AddPillar(position);
                    return true;
                case SimEventType.ItemTaken:
                    Color color = ItemInfo.ColorOf(sim.FoundItems[simEvent.Subject].Quality);
                    AddEffect(_art.Ring, position, 0f, color, 0.4f, 0.4f, simEvent.Radius);
                    Rise(Fx.Spark(Element.Light), position, 4, 0.6f, color);
                    return true;
                case SimEventType.PowerReleased:
                    ShowPower((PowerKind)simEvent.Subject, position, simEvent.Radius);
                    return true;
                case SimEventType.SetReleased:
                    ShowSet(sim.Heroes[simEvent.Subject].Class, position, simEvent.Radius);
                    return true;
                case SimEventType.HitBlocked:
                    AddEffect(_art.Ring, position, 0f, new Color(0.85f, 0.92f, 1f), 0.25f, 0.4f, simEvent.Radius);
                    Spray(Fx.Spark(Element.Light), position + new Vector2(0f, 0.4f), 3, 2.5f, 0.3f);
                    return true;
                case SimEventType.DieRolled:
                    Play(new[] { _art.Items[Affix.LoadedDie.Id] }, position + new Vector2(0f, 1.1f), 1.2f, velocity: new Vector2(0f, 0.4f), order: ParticleOrder + 1);
                    Rise(Fx.Spark(Element.Light), position, 6, 0.8f, UiKit.Gold);
                    return true;
                case SimEventType.FrogMade:
                case SimEventType.MimicTamed:
                    Fill(Fx.Puff(Element.Smoke), position, 0.5f, 5, 0.45f, 0.08f);
                    Rise(Fx.Spark(Element.Nature), position, 5, 0.7f);
                    return true;
                case SimEventType.AbilityCopied:
                    AddEffect(_art.Ring, position + simEvent.Direction.ToUnity(), 0f, ItemInfo.ColorOf(Rarity.Rare), 0.4f, 1.2f, 0.3f);
                    Rise(Fx.Spark(Element.Arcane), position, 5, 0.7f);
                    return true;
                case SimEventType.PopperBurst:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.4f, 0.5f, simEvent.Radius);
                    foreach (Element colour in Confetti) Spray(Fx.Spark(colour), position + new Vector2(0f, 0.3f), 7, 5f, 0.7f);
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>What a full set does, in the element of the class, with a ring in the colour of sets.</summary>
        private void ShowSet(HeroClass wearer, Vector2 position, float radius)
        {
            if (wearer == HeroClass.Shaman) Strike(position);
            AddEffect(_art.Ring, position, 0f, ItemInfo.ColorOf(Rarity.Set), 0.4f, 0.3f, radius);
            Rise(Fx.Spark(ElementOf(wearer)), position, radius >= 2f ? 8 : 3, 0.6f);
            if (wearer == HeroClass.Cleric) Fill(Fx.Burst(Element.Holy), position, radius, 4, 0.4f, 0.08f);
        }

        private static Element ElementOf(HeroClass heroClass)
        {
            switch (heroClass)
            {
                case HeroClass.Paladin:
                case HeroClass.Cleric: return Element.Holy;
                case HeroClass.Druid:
                case HeroClass.Ranger: return Element.Nature;
                case HeroClass.Rogue:
                case HeroClass.Warlock: return Element.Shadow;
                case HeroClass.Barbarian: return Element.Blood;
                case HeroClass.Shaman: return Element.Storm;
                default: return Element.Arcane;
            }
        }

        private void ShowPower(PowerKind power, Vector2 position, float radius)
        {
            switch (power)
            {
                case PowerKind.Skybreaker:
                    Strike(position);
                    AddEffect(_art.Ring, position, 0f, new Color(0.6f, 0.9f, 1f), 0.3f, 0.4f, radius);
                    break;
                case PowerKind.FallenStar:
                    AddEffect(_art.FallingStar, position, 0f, Color.white, 0.2f, 1f, 1f, isOnTop: true);
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.4f, radius * 0.3f, radius);
                    Fill(Fx.Burst(Element.Holy), position, radius, 4, 0.4f, 0.08f);
                    Spray(Fx.Spark(Element.Holy), position, 6, 4f);
                    break;
                case PowerKind.CinderPath:
                    // As long as it burns.
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 spot = position + OnCircle(120f * i + Random.Range(0f, 60f)) * (radius * 0.45f);
                        Play(Fx.Flame, spot, Random.Range(2.5f, 3f), i * 0.08f, order: OrderFor(spot), framesPerSecond: 11f, scale: 0.7f, isMinor: true);
                    }

                    break;
                case PowerKind.BrawlersFists:
                    AddEffect(_art.Ring, position, 0f, Color.white, 0.25f, 0.3f, radius);
                    Fill(Fx.Puff(Element.Dust), position, radius, 4, 0.35f, 0.06f);
                    break;
                case PowerKind.ReapersGrip:
                    AddEffect(_art.Ring, position, 0f, new Color(1f, 0.35f, 0.4f), 0.25f, 0.4f, radius);
                    Spray(Fx.Spark(Element.Blood), position, 6, 4f, 0.35f);
                    break;
                case PowerKind.ChannelersTouch:
                    AddEffect(_art.Ring, position, 0f, new Color(0.75f, 0.55f, 1f), 0.35f, 0.3f, radius);
                    Fill(Fx.Spark(Element.Arcane), position, radius, 6, 0.4f, 0.1f);
                    break;
                case PowerKind.MercysVisor:
                    Rise(Fx.Plus, position, 4, 0.7f);
                    break;
                case PowerKind.Dawnstone:
                case PowerKind.WarHorn:
                case PowerKind.HeartOfTheCompany:
                    AddEffect(_art.Ring, position, 0f, UiKit.Gold, 0.6f, 0.4f, radius);
                    Rise(power == PowerKind.Dawnstone ? Fx.Shield : power == PowerKind.WarHorn ? Fx.Chevron : Fx.Plus, position, 7, 1f, width: 2f);
                    break;
                default:
                    AddEffect(_art.Ring, position, 0f, ItemInfo.ColorOf(Rarity.Legendary), 0.5f, 0.3f, radius);
                    Rise(Fx.Spark(Element.Light), position, 4, 0.6f, ItemInfo.ColorOf(Rarity.Legendary));
                    break;
            }
        }

        private void DrawItems(CombatSim sim, float blend)
        {
            IReadOnlyList<ItemDrop> drops = sim.ItemDrops;
            Match(_itemGlows, drops.Count, _art.Circle, "Item glow", GroundOrder + 4);
            Match(_itemBeams, drops.Count, _art.Square, "Item beam", BacklightOrder);
            Match(_items, drops.Count, null, "Item", 0);
            for (int i = 0; i < drops.Count; i++)
            {
                ItemDrop drop = drops[i];
                Vector2 position = Vector2.Lerp(drop.PreviousPosition.ToUnity(), drop.Position.ToUnity(), blend);
                float hop = drop.Age < HopSeconds ? Mathf.Sin(drop.Age / HopSeconds * Mathf.PI) : 0f;
                float height = 0.25f + 0.7f * hop + 0.06f * Mathf.Sin(Time.time * 3f + i);
                _items[i].sprite = _art.Items[drop.Item.Base];
                _items[i].transform.position = position + new Vector2(0f, height);
                _items[i].sortingOrder = OrderFor(position);

                Color color = ItemInfo.ColorOf(drop.Item.Quality);
                _itemGlows[i].transform.position = position;
                _itemGlows[i].transform.localScale = Vector3.one * 0.55f;
                _itemGlows[i].color = Faded(color, 0.3f + 0.1f * Mathf.Sin(Time.time * 4f));

                // Rare ones can be seen from across the room.
                bool shines = drop.Item.Quality >= Rarity.Rare && hop == 0f;
                _itemBeams[i].enabled = shines;
                if (!shines) continue;
                float width = drop.Item.Quality >= Rarity.Legendary ? 0.4f : 0.2f;
                _itemBeams[i].transform.position = position + new Vector2(0f, BeamHeight * 0.5f);
                _itemBeams[i].transform.localScale = new Vector3(width, BeamHeight, 1f);
                _itemBeams[i].color = Faded(color, 0.35f + 0.1f * Mathf.Sin(Time.time * 4f));
            }
        }
    }
}
