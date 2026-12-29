using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    /// <summary>An item on the floor. It waits as long as it has to.</summary>
    public sealed class ItemDrop
    {
        public readonly Item Item;
        public Vector2 Position { get; internal set; }
        public Vector2 PreviousPosition { get; internal set; }

        /// <summary>Seconds since it fell.</summary>
        public float Age { get; internal set; }
        internal bool IsPulled;

        internal ItemDrop(Item item, Vector2 position)
        {
            Item = item;
            Position = PreviousPosition = position;
        }
    }

    // Items that enemies and chests drop, and what legendary items do in a fight.
    public sealed partial class CombatSim
    {
        private readonly List<ItemDrop> _itemDrops = new List<ItemDrop>();
        private readonly List<Item> _foundItems = new List<Item>();
        private readonly List<HeroClass> _wearers = new List<HeroClass>();

        /// <summary>Separate, so loot does not change which enemies come.</summary>
        private readonly SimRandom _lootRandom;
        private int _thirst;

        public IReadOnlyList<ItemDrop> ItemDrops => _itemDrops;

        /// <summary>In the order they were picked up. The party keeps them whether it wins or loses.</summary>
        public IReadOnlyList<Item> FoundItems => _foundItems;

        private int LootLevel => Math.Clamp(Config.Depth + Floor - 1, 1, Item.MaxLevel);

        private void DropItem(Vector2 position, Rarity atLeast = Rarity.Common) =>
            Place(ItemRoller.Drop(_lootRandom, LootLevel, Wearers, atLeast, Config.Luck), position);

        /// <summary>Set pieces have a chance of their own, so luck and the odds of other items do not change it.</summary>
        private void MaybeDropSetPiece(Vector2 position)
        {
            if (_lootRandom.Next() < Config.SetPieceChanceAt(LootLevel)) Place(ItemRoller.DropSetPiece(_lootRandom, LootLevel, Wearers), position);
        }

        private IReadOnlyList<HeroClass> Wearers
        {
            get
            {
                if (_wearers.Count == 0) _wearers.AddRange(Heroes.Select(h => h.Class));
                return _wearers;
            }
        }

        private void Place(Item item, Vector2 position)
        {
            float angle = _lootRandom.Angle();
            position = ClampToRoom(position + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 0.7f, 0.5f);
            _itemDrops.Add(new ItemDrop(item, position));
            Emit(SimEventType.ItemDropped, position, Vector2.Zero, 1f, (int)item.Quality);
        }

        private void DropLootOf(in Enemy dead, int experience)
        {
            if (dead.Trait != ChampionTrait.None)
            {
                if (_lootRandom.Next() < Config.ChampionItemChance) DropItem(dead.Position, Rarity.Magic);
            }
            else if (_lootRandom.Next() < experience * Config.ItemChancePerExperience) DropItem(dead.Position);
        }

        private void CollectItems()
        {
            for (int i = _itemDrops.Count - 1; i >= 0; i--)
            {
                ItemDrop drop = _itemDrops[i];
                drop.PreviousPosition = drop.Position;
                drop.Age += StepSeconds;
                if (drop.Age < Config.ItemRestSeconds) continue;
                float distance = Vector2.Distance(drop.Position, PartyPosition);
                drop.IsPulled |= distance <= Config.ItemReach;
                if (!drop.IsPulled) continue;
                drop.Position = MoveTowards(drop.Position, PartyPosition, GemSpeed * StepSeconds);
                if (distance > GemCollectDistance) continue;
                _itemDrops.RemoveAt(i);
                _foundItems.Add(drop.Item);
                Emit(SimEventType.ItemTaken, PartyPosition, Vector2.Zero, 1.2f, _foundItems.Count - 1);
            }
        }

        /// <summary>Nobody leaves treasure behind when they walk out of the gate.</summary>
        private void GatherItems()
        {
            _foundItems.AddRange(_itemDrops.Select(d => d.Item));
            _itemDrops.Clear();
        }

        // Legendary powers

        /// <summary>How much more damage a hero's items do to an enemy.</summary>
        private float LegendaryDamage(Hero hero, in Enemy enemy)
        {
            float factor = 1f;
            if (hero.Has(PowerKind.Widowmaker) && enemy.Health < enemy.MaxHealth * Config.WidowmakerBelow) factor *= Config.WidowmakerDamage;
            if (hero.Has(PowerKind.Kingsbane) && (enemy.IsBoss || enemy.Trait != ChampionTrait.None)) factor *= Config.KingsbaneDamage;
            return factor;
        }

        /// <summary>Right after an automatic attack.</summary>
        /// <param name="at">Where its target was.</param>
        private void ReleaseWeaponPower(int heroIndex, Vector2 at)
        {
            Hero hero = Heroes[heroIndex];
            hero.Attacks++;
            if (hero.Has(PowerKind.Twinfang) && _lootRandom.Next() < Config.TwinfangChance) hero.Cooldown = MathF.Min(hero.Cooldown, EchoSeconds);
            if (!hero.Has(PowerKind.Skybreaker) || hero.Attacks % Config.SkybreakerAttacks != 0) return;
            DamageArea(at, Config.SkybreakerRadius, hero.Stats.Damage * Config.SkybreakerDamage, heroIndex);
            Emit(SimEventType.PowerReleased, at, Vector2.Zero, Config.SkybreakerRadius, (int)PowerKind.Skybreaker);
        }

        private float ShieldFromItems(int heroIndex, float damage)
        {
            Hero hero = Heroes[heroIndex];
            if (hero.Has(PowerKind.StubbornHeart) && hero.Health < hero.Stats.MaxHealth * Config.StubbornBelow)
                damage = Block(hero, damage, Config.StubbornDamageTaken);
            foreach (Hero martyr in Heroes)
                if (martyr != hero && !martyr.IsDown && martyr.Has(PowerKind.MartyrsVow)) return Block(martyr, damage, Config.MartyrDamageTaken);
            return damage;
        }

        private void ChillBiter(Hero bitten, int biter)
        {
            if (!bitten.Has(PowerKind.Winterhide)) return;
            ref Enemy enemy = ref _enemies[biter];
            enemy.SlowTime = MathF.Max(enemy.SlowTime, Config.SlowSeconds);
            if (enemy.IsBoss || _lootRandom.Next() >= Config.WinterhideFreeze) return;
            enemy.FreezeTime = MathF.Max(enemy.FreezeTime, Config.WinterhideSeconds);
            bitten.EnemiesFrozen++;
        }

        /// <returns>True if the hero stays on their feet after a deadly blow.</returns>
        private bool CheatsGrave(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            if (!hero.Has(PowerKind.Gravecheater) || hero.CheatedOnFloor == Floor) return false;
            hero.CheatedOnFloor = Floor;
            hero.Health = hero.Stats.MaxHealth * Config.GravecheaterHealth;
            Emit(SimEventType.DeathCheated, hero.Position, Vector2.Zero, 1.5f, heroIndex);
            return true;
        }

        /// <summary>Right after a hero has used the ability on their button.</summary>
        private void ReleaseCharmPower(Hero hero)
        {
            if (hero.Has(PowerKind.SecondWish) && _lootRandom.Next() < Config.SecondWishChance)
            {
                hero.SignatureWait = 0f;
                Emit(SimEventType.PowerReleased, hero.Position, Vector2.Zero, 1f, (int)PowerKind.SecondWish);
            }

            if (!hero.Has(PowerKind.BorrowedTime)) return;
            foreach (Hero ally in Heroes)
                if (ally != hero) ally.SignatureWait = MathF.Max(0f, ally.SignatureWait - Config.BorrowedSeconds);
            Emit(SimEventType.PowerReleased, hero.Position, Vector2.Zero, 1f, (int)PowerKind.BorrowedTime);
        }

        private void QuenchThirst()
        {
            Hero wearer = Array.Find(Heroes, h => !h.IsDown && h.Has(PowerKind.RedThirst));
            if (wearer == null || ++_thirst < Config.RedThirstKills) return;
            _thirst = 0;
            foreach (Hero hero in Heroes) Heal(hero, hero.Stats.MaxHealth * Config.RedThirstHeal, wearer);
        }

        private void DropStars()
        {
            for (int i = 0; i < PartySize; i++)
            {
                Hero hero = Heroes[i];
                if (hero.IsDown || !hero.Has(PowerKind.FallenStar)) continue;
                hero.StarWait -= StepSeconds;
                if (hero.StarWait > 0f || FindCrowd(hero.Position, Config.FallenStarReach, Config.FallenStarRadius, out Vector2 target) == 0) continue;
                hero.StarWait = Config.FallenStarSeconds;
                DamageArea(target, Config.FallenStarRadius, Config.FallenStarDamage * hero.Stats.Power, i, Ailments.Burn);
                Emit(SimEventType.PowerReleased, target, Vector2.Zero, Config.FallenStarRadius, (int)PowerKind.FallenStar);
            }
        }
    }
}
