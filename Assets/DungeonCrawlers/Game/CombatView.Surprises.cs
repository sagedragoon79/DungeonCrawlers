using System;
using System.Collections.Generic;
using DungeonCrawlers.Sim;
using UnityEngine;

namespace DungeonCrawlers.Game
{
    // The goblin's loot, souls, the cracked wall with its vault, darkness, and champions of a waking dungeon.
    public sealed partial class CombatView
    {
        /// <summary>Further than any screen reaches from the party.</summary>
        private const float DarkReach = 45f;
        private const float DuskSeconds = 1.5f;

        /// <summary>Characters stay visible, as shadows.</summary>
        private static readonly Color Darkness = new Color(0.03f, 0.03f, 0.09f, 0.68f);
        /// <summary>Yellow, so nobody takes the light for a danger zone.</summary>
        private static readonly Color TorchLight = new Color(1f, 0.9f, 0.4f);
        private static readonly Color Risen = new Color(0.6f, 0.85f, 1f);

        private readonly List<SpriteRenderer> _souls = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _soulGlows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _braziers = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _brazierRings = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _carried = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _carriedGlows = new List<SpriteRenderer>();
        private readonly SpriteRenderer[] _dark = new SpriteRenderer[5];
        private readonly SpriteRenderer[] _vaultWalls = new SpriteRenderer[3];
        private readonly SpriteRenderer[] _rubble = new SpriteRenderer[2];
        private SpriteRenderer _vaultFloor;
        private SpriteRenderer _crackedWall;
        private SpriteRenderer _torch;
        private SpriteRenderer _torchGlow;

        private void BuildSurprises()
        {
            _crackedWall = NewRenderer(_art.CrackedWall, "Cracked wall", FloorOrder + 2);
            _vaultFloor = NewRenderer(null, "Vault floor", FloorOrder + 2);
            for (int i = 0; i < _vaultWalls.Length; i++) _vaultWalls[i] = NewRenderer(null, "Vault wall", FloorOrder + 1);
            for (int i = 0; i < _rubble.Length; i++) _rubble[i] = NewRenderer(_art.Rubble, "Rubble", GroundOrder);
            _torch = NewRenderer(_art.Torch, "Torch");
            _torchGlow = NewRenderer(_art.Circle, "Torch glow", GroundOrder + 1);
            // The first has a hole for the light, and the others fill the screen around it.
            for (int i = 0; i < _dark.Length; i++) _dark[i] = NewRenderer(i == 0 ? _art.Darkness : _art.Square, "Darkness", EffectOrder - 1);
        }

        /// <returns>False if the event has nothing to do with surprises.</returns>
        private bool ReadSurpriseEvent(CombatSim sim, in SimEvent simEvent)
        {
            Vector2 position = simEvent.Position.ToUnity();
            switch (simEvent.Type)
            {
                case SimEventType.SurpriseStarted:
                    Color color = SurpriseInfo.ColorOf((SurpriseKind)simEvent.Subject);
                    if ((SurpriseKind)simEvent.Subject == SurpriseKind.CrackedWall) position = sim.CrackedWall.Position.ToUnity();
                    AddEffect(_art.Ring, position, 0f, color, 1f, 0.5f, 5f);
                    Rise(Fx.Spark(Element.Light), position, 6, 0.8f, color, 0.8f);
                    return true;
                case SimEventType.GoblinGrabbed:
                    AddEffect(_art.Ring, position, 0f, SurpriseInfo.ColorOf(SurpriseKind.TreasureGoblin), 0.6f, 2f, 0.4f);
                    return true;
                case SimEventType.GoblinCaught:
                    AddRiches(position, simEvent.Radius);
                    return true;
                case SimEventType.GoblinEscaped:
                    // It digs itself out through the floor.
                    Fill(Fx.Burst(Element.Dust), position, 0.9f, 4, 0.5f, 0.1f);
                    Spray(Fx.StoneShard, position, 7, 4f, 0.6f);
                    return true;
                case SimEventType.SoulFreed:
                    Play(_soul, position + Vector2.up * 0.5f, 0.9f, velocity: new Vector2(0f, 1.8f), order: ParticleOrder + 1);
                    Rise(Fx.Spark(Element.Frost), position, 5, 0.7f);
                    AddEffect(_art.Ring, position, 0f, SurpriseInfo.ColorOf(SurpriseKind.RestlessSouls), 0.5f, 0.2f, simEvent.Radius);
                    return true;
                case SimEventType.SoulRose:
                    Circle(Fx.ShadowFlame, position, 5, 0.6f, 0.6f);
                    Play(Fx.Burst(Element.Shadow), position, 0.45f);
                    return true;
                case SimEventType.WallHelped:
                    AddEffect(_art.Ring, position, 0f, HeroColor(sim, simEvent, 1f), 0.5f, 1.6f, 0.5f);
                    return true;
                case SimEventType.WallSmashed:
                    _shakeUntil = Time.time + 0.25f;
                    Fill(Fx.Puff(Element.Dust), position, 1f, 5, 0.4f, 0.05f);
                    Spray(Fx.StoneShard, position, 6, 4f);
                    return true;
                case SimEventType.WallBroken:
                    _shakeUntil = Time.time + ShakeSeconds;
                    Fill(Fx.Burst(Element.Dust), position, simEvent.Radius * 1.4f, 9, 0.6f, 0.2f);
                    Spray(Fx.StoneShard, position, 18, 7f, 0.8f);
                    return true;
                case SimEventType.VaultFalling:
                    _shakeUntil = Time.time + ShakeSeconds;
                    return true;
                case SimEventType.TorchLit:
                    AddEffect(_art.Ring, position, 0f, Fire, 0.7f, 0.5f, simEvent.Radius);
                    Play(Fx.Burst(Element.Fire), position + new Vector2(0f, 0.6f), 0.45f);
                    Spray(Fx.Spark(Element.Fire), position + new Vector2(0f, 0.6f), 6, 3f, 0.6f);
                    return true;
                case SimEventType.TorchPassed:
                    AddEffect(_art.Ring, position, 0f, Fire, 0.5f, 1.5f, 0.4f);
                    return true;
                case SimEventType.DungeonWoke:
                    _shakeUntil = Time.time + ShakeSeconds;
                    AddEffect(_art.Ring, position, 0f, Danger, 1.2f, 9f, simEvent.Radius);
                    return true;
                default:
                    return false;
            }
        }

        private void DrawSurprises(CombatSim sim, float blend)
        {
            DrawSouls(sim);
            DrawVault(sim);
            DrawDark(sim, blend);
            DrawCarriedTreasure(sim, blend);
        }

        /// <summary>A soul shakes harder and harder before it rises.</summary>
        private void DrawSouls(CombatSim sim)
        {
            IReadOnlyList<Soul> souls = sim.Souls;
            Match(_souls, souls.Count, _art.Soul, "Soul", GroundOrder + 5);
            Match(_soulGlows, souls.Count, _art.Circle, "Soul glow", GroundOrder + 4);
            for (int i = 0; i < souls.Count; i++)
            {
                Vector2 position = souls[i].Position.ToUnity();
                float wake = 1f - Mathf.Clamp01(souls[i].Life / sim.Config.SoulRiseSeconds);
                float shake = wake > 0.6f ? 0.05f * Mathf.Sin(sim.Time * 45f) : 0f;
                _souls[i].transform.position = position + new Vector2(shake, 0.15f + 0.08f * Mathf.Sin(sim.Time * 3f + i));
                _soulGlows[i].transform.position = position;
                _soulGlows[i].transform.localScale = Vector3.one * Mathf.Lerp(0.35f, 0.75f, wake);
                _soulGlows[i].color = Color.Lerp(Risen, Danger, wake) * new Color(1f, 1f, 1f, 0.35f);
            }
        }

        private void DrawVault(CombatSim sim)
        {
            CrackedWall wall = sim.CrackedWall;
            bool isOpen = sim.VaultIsOpen;
            // On a map the vault is one more part of it, and needs no walls of its own.
            bool isApart = isOpen && sim.Map == null;
            _crackedWall.enabled = wall != null && !isOpen;
            _vaultFloor.enabled = isApart;
            foreach (SpriteRenderer view in _vaultWalls) view.enabled = isApart;
            foreach (SpriteRenderer view in _rubble) view.enabled = isOpen;
            if (wall == null) return;

            Vector2 door = wall.Position.ToUnity();
            _crackedWall.transform.position = door;
            _crackedWall.flipX = wall.Side < 0f;
            if (!isOpen) return;

            Vector2 min = sim.VaultMin.ToUnity(), max = sim.VaultMax.ToUnity();
            for (int i = 0; i < _rubble.Length; i++)
                _rubble[i].transform.position = new Vector2(door.x + wall.Side * 0.3f, i == 0 ? min.y : max.y);
            if (!isApart) return;

            int kind = (int)sim.Config.Dungeon.Kind, look = Depths.LookOf(sim.DepthHere);
            Vector2 middle = (min + max) * 0.5f, size = max - min;
            _vaultFloor.sprite = _art.Floors[kind][look];
            _vaultFloor.color = _floor.color;
            _vaultFloor.drawMode = SpriteDrawMode.Tiled;
            _vaultFloor.size = size;
            _vaultFloor.transform.position = middle;
            // The first unit of the way in leads through the wall of the room, which is already there.
            float shift = wall.Side;
            Place(_vaultWalls[0], new Vector2(middle.x + shift, max.y + 0.5f), new Vector2(size.x, 1f));
            Place(_vaultWalls[1], new Vector2(middle.x + shift, min.y - 0.5f), new Vector2(size.x, 1f));
            Place(_vaultWalls[2], new Vector2(door.x + wall.Side * (size.x + 0.5f), middle.y), new Vector2(1f, size.y));

            void Place(SpriteRenderer view, Vector2 position, Vector2 extent)
            {
                view.sprite = _art.Walls[kind][look];
                view.color = _floor.color;
                view.drawMode = SpriteDrawMode.Tiled;
                view.size = extent;
                view.transform.position = position;
            }
        }

        private void DrawDark(CombatSim sim, float blend)
        {
            Match(_braziers, sim.Braziers.Count, _art.Brazier, "Brazier", 0);
            Match(_brazierRings, sim.Braziers.Count, _art.Ring, "Brazier reach", GroundOrder + 1);
            for (int i = 0; i < sim.Braziers.Count; i++)
            {
                Vector2 brazier = sim.Braziers[i].ToUnity();
                // Its fire shows through the dark, but not through walls nobody has looked behind.
                _braziers[i].enabled = _brazierRings[i].enabled = !IsUnseen(brazier);
                _braziers[i].transform.position = brazier + new Vector2(0f, 0.4f);
                _braziers[i].sortingOrder = EffectOrder;
                // It is above everything, so a hero right in front of it counts too.
                ShowHeroesBehind(_braziers[i], _braziers[i].color.a, sim, brazier.y - 0.7f);
                _brazierRings[i].sprite = _art.Fit(_art.Ring, sim.Config.BrazierReach);
                _brazierRings[i].transform.position = brazier;
                _brazierRings[i].transform.localScale = Vector3.one * sim.Config.BrazierReach;
                _brazierRings[i].color = Fire * new Color(1f, 1f, 1f, 0.5f);
            }

            _torch.enabled = _torchGlow.enabled = sim.IsDark;
            foreach (SpriteRenderer view in _dark) view.enabled = sim.IsDark;
            if (!sim.IsDark) return;

            Hero bearer = sim.Heroes[sim.TorchBearer];
            Vector2 light = Vector2.Lerp(bearer.PreviousPosition.ToUnity(), bearer.Position.ToUnity(), blend);
            _torch.transform.position = light + new Vector2(0.45f, 0.3f);
            _torch.sortingOrder = OrderFor(light) + 1;
            _torchGlow.sprite = _art.Fit(_art.Circle, sim.LightRadius);
            _torchGlow.transform.position = light;
            _torchGlow.transform.localScale = Vector3.one * sim.LightRadius;
            _torchGlow.color = TorchLight * new Color(1f, 1f, 1f, 0.07f + 0.01f * Mathf.Sin(sim.Time * 13f));

            // On whole pixels, or lines would show where the five parts meet.
            float radius = OnPixel(sim.LightRadius);
            var middle = new Vector2(OnPixel(light.x), OnPixel(light.y));
            float side = (DarkReach - radius) * 0.5f;
            PlaceDark(0, middle, Vector2.one * radius);
            PlaceDark(1, middle + new Vector2(0f, radius + side), new Vector2(DarkReach * 2f, side * 2f));
            PlaceDark(2, middle - new Vector2(0f, radius + side), new Vector2(DarkReach * 2f, side * 2f));
            PlaceDark(3, middle + new Vector2(radius + side, 0f), new Vector2(side * 2f, radius * 2f));
            PlaceDark(4, middle - new Vector2(radius + side, 0f), new Vector2(side * 2f, radius * 2f));
            Color color = Darkness;
            if (!sim.IsAlwaysDark) color.a *= Mathf.Clamp01(Mathf.Min(sim.DarkTime, sim.Config.DarkSeconds - sim.DarkTime) / DuskSeconds);
            foreach (SpriteRenderer view in _dark) view.color = color;
        }

        private void PlaceDark(int index, Vector2 position, Vector2 scale)
        {
            _dark[index].transform.position = position;
            _dark[index].transform.localScale = new Vector3(scale.x, scale.y, 1f);
        }

        private static float OnPixel(float value) => Mathf.Round(value * SpriteSheet.PixelsPerUnit) / SpriteSheet.PixelsPerUnit;

        /// <summary>Coins over the head of a champion that is worth chasing, and a red glow around its feet.</summary>
        private void DrawCarriedTreasure(CombatSim sim, float blend)
        {
            ReadOnlySpan<Enemy> enemies = sim.Enemies;
            int count = 0;
            foreach (Enemy enemy in enemies)
            {
                if (!enemy.CarriesTreasure) continue;
                if (count == _carried.Count)
                {
                    _carried.Add(NewRenderer(null, "Carried treasure", EffectOrder));
                    _carriedGlows.Add(NewRenderer(_art.Circle, "Carrier glow", GroundOrder + 3));
                }

                Vector2 position = Vector2.Lerp(enemy.PreviousPosition.ToUnity(), enemy.Position.ToUnity(), blend);
                _carried[count].transform.position = position + new Vector2(0f, enemy.Radius + 0.75f + 0.08f * Mathf.Sin(sim.Time * 5f));
                Color glow = SurpriseInfo.ColorOf(SurpriseKind.WakingDungeon);
                glow.a = 0.45f + 0.2f * Mathf.Sin(sim.Time * 6f);
                float size = enemy.Radius * 2.6f;
                _carriedGlows[count].sprite = _art.Fit(_art.Circle, size);
                _carriedGlows[count].color = glow;
                _carriedGlows[count].transform.position = position;
                _carriedGlows[count].transform.localScale = Vector3.one * size;
                count++;
            }

            Match(_carried, count, null, "Carried treasure", EffectOrder);
            Match(_carriedGlows, count, _art.Circle, "Carrier glow", GroundOrder + 3);
            for (int i = 0; i < count; i++) _carried[i].sprite = _art.Pickups[(int)PickupType.Coins];
        }

        /// <summary>A goblin, a brazier once the torch burns low, or a champion with treasure matters more than any chest.</summary>
        /// <returns>False if the pointer is free for something else.</returns>
        private bool PointToSurprise(CombatSim sim)
        {
            if (sim.IsOver) return false;
            if (sim.GoblinIsHere)
                foreach (Enemy enemy in sim.Enemies)
                {
                    if (enemy.Type != EnemyType.Goblin) continue;
                    return PointIfOffScreen(enemy.Position.ToUnity(), _art.Enemies[(int)EnemyType.Goblin][0]);
                }

            if (!sim.IsDark || sim.LightRadius > sim.Config.TorchLight * 0.7f || sim.Braziers.Count == 0) return PointToChampion(sim);
            Vector2 nearest = sim.Braziers[0].ToUnity();
            foreach (System.Numerics.Vector2 brazier in sim.Braziers)
                if (Vector2.Distance(brazier.ToUnity(), _party) < Vector2.Distance(nearest, _party)) nearest = brazier.ToUnity();
            return PointIfOffScreen(nearest, _art.Brazier);
        }

        private bool PointToChampion(CombatSim sim)
        {
            Vector2? nearest = null;
            foreach (Enemy enemy in sim.Enemies)
            {
                Vector2 position = enemy.Position.ToUnity();
                if (enemy.CarriesTreasure && (nearest == null || Vector2.Distance(position, _party) < Vector2.Distance(nearest.Value, _party)))
                    nearest = position;
            }

            return nearest.HasValue && PointIfOffScreen(nearest.Value, _art.WakingEye);
        }

        private bool PointIfOffScreen(Vector2 target, Sprite icon)
        {
            if (IsOnScreen(target)) return false;
            PointToLock(target, icon);
            return true;
        }

        /// <summary>How much further the camera goes on the side of an open vault, so the party can see into it.</summary>
        private static float VaultWidth(CombatSim sim, float side) => sim.VaultIsOpen && sim.CrackedWall.Side == side ? sim.Config.VaultDepth : 0f;
    }
}
