using System;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What stands on maps drawn by hand to be used, and floor that does something: belts, rivers, ice, portals and the great lamp.
    public sealed partial class CombatSim
    {
        private void FurnishDevices()
        {
            _devices.Clear();
            _slide = Vector2.Zero;
            _bossWeakness = PortalWait = 0f;
            _tide = 0;
            _braziers.Clear();
            DarkTime = 0f;
            if (Map.Design == null) return;
            int clutches = 0;
            foreach (DesignedMap.Spot spot in Map.Design.Spots)
            {
                var device = new Device(spot.Kind, Map.PlaceOf(spot.Left, spot.Top), spot.Target, SecondsFor(spot.Kind));
                if (spot.Kind == DeviceKind.Clutch) clutches++;
                _devices.Add(device);
            }

            // They hatch in another order in each run.
            int first = (int)(_mapRandom.Next() * Math.Max(1, clutches)), seen = 0;
            foreach (Device device in _devices)
                if (device.Kind == DeviceKind.Clutch) device.Wait = Config.FirstHatching + Config.SecondsBetweenHatchings * ((first + seen++ * 3) % clutches);

            if (!IsAlwaysDark) return;
            DarkTime = Config.DarkSeconds;
            LightRadius = Config.TorchLight;
            // The first floor is built before the heroes come in.
            TorchBearer = Heroes == null ? 0 : FirstInLine();
        }

        private float SecondsFor(DeviceKind kind)
        {
            switch (kind)
            {
                case DeviceKind.Seal: return Config.SealSeconds;
                case DeviceKind.Clutch: return Config.ClutchSeconds;
                case DeviceKind.Crystal: return Config.CrystalSeconds;
                case DeviceKind.Lever: return Config.LeverSeconds;
                default: return Config.SluiceSeconds;
            }
        }

        private void UpdateDevices()
        {
            for (int i = 0; i < _devices.Count; i++)
            {
                Device device = _devices[i];
                device.Wait = MathF.Max(0f, device.Wait - StepSeconds);
                switch (device.Kind)
                {
                    case DeviceKind.Brazier:
                        TendBrazier(device);
                        continue;
                    case DeviceKind.Clutch when !device.IsOpen && (device.Wait <= 0f || _bossArrived) && !IsEscaping:
                        device.IsOpen = device.HasHatched = true;
                        Emit(SimEventType.ClutchHatched, device.Position, Vector2.Zero, 2f, i);
                        Release(EnemyType.Spiderling, device.Position, Config.ClutchSize);
                        continue;
                    case DeviceKind.Crystal:
                    case DeviceKind.Lever:
                        // The party has to step back before it works again.
                        if (device.IsOpen && device.Wait <= 0f && Vector2.Distance(device.Position, PartyPosition) > Config.ChestRadius)
                        {
                            device.IsOpen = false;
                            device.Work = 0f;
                        }

                        break;
                }

                // Nobody wastes a crystal while no enemy is near.
                if (device.Kind == DeviceKind.Crystal && !device.IsOpen && CrowdAt(device.Position, Config.CrystalReach) == 0) continue;
                if (!WorkOn(device)) continue;
                device.IsOpen = true;
                DevicesUsed++;
                Emit(SimEventType.DeviceUsed, device.Position, Vector2.Zero, device.Kind == DeviceKind.Crystal ? Config.CrystalReach : 2f, i);
                Use(device);
            }
        }

        private void Use(Device device)
        {
            switch (device.Kind)
            {
                case DeviceKind.Seal:
                    WeakenBoss(Config.SealShare);
                    Scatter(0, 1, device.Position);
                    Release(EnemyType.Skeleton, device.Position, Config.SealDead);
                    break;
                case DeviceKind.Clutch:
                    Scatter(0, 1, device.Position);
                    break;
                case DeviceKind.Crystal:
                    device.Wait = Config.CrystalRest;
                    for (int i = 0; i < EnemyCount; i++)
                    {
                        ref Enemy enemy = ref _enemies[i];
                        if (Vector2.Distance(enemy.Position, device.Position) > Config.CrystalReach || !Sees(device.Position, enemy.Position)) continue;
                        enemy.FreezeTime = MathF.Max(enemy.FreezeTime, Config.CrystalHold * (enemy.IsBoss ? Config.BossFreezeShare : 1f));
                    }

                    break;
                case DeviceKind.Lever:
                    device.Wait = Config.LeverRest;
                    Map.FireHalls[device.Target].FiresAt = Time;
                    break;
                case DeviceKind.Sluice:
                    Causeway path = Map.Causeways[device.Target];
                    if (!path.IsGone) break;
                    Map.Drain(path);
                    _toParty.Lead(PartyPosition);
                    Emit(SimEventType.CausewayRose, path.Middle, Vector2.Zero, 3f, 0);
                    // The water hid something.
                    Vector2 find = ClampToRoom(path.Middle, 1f);
                    if (device.Target % 2 == 0) DropItem(find, Rarity.Magic);
                    else Scatter(0, 2, find);
                    break;
            }
        }

        /// <summary>They need a moment to climb out.</summary>
        private void Release(EnemyType type, Vector2 from, int count)
        {
            for (int i = 0; i < count && EnemyCount < _enemies.Length; i++)
            {
                float angle = i * MathF.PI * 2f / count;
                AddEnemy(type, ClampToRoom(from + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 1.4f, 0.5f));
                _enemies[EnemyCount - 1].FreezeTime = Config.TombRiseSeconds;
            }
        }

        private void TendBrazier(Device brazier)
        {
            bool burns = _braziers.Contains(brazier.Position);
            // The torch has just taken its fire.
            if (!burns && !brazier.IsOpen && brazier.Work > 0f)
            {
                brazier.IsOpen = true;
                brazier.Wait = Config.BrazierRest;
                DevicesUsed++;
            }

            if (burns || brazier.Wait > 0f) return;
            brazier.IsOpen = false;
            brazier.Work = 1f;
            _braziers.Add(brazier.Position);
        }

        /// <summary>Darkness that is part of the map hides no more than light does, or it would pay better than any other place.</summary>
        private bool HidesTreasure(Vector2 position) => !IsAlwaysDark && IsInTheDark(position);

        // Belts, rivers and ice

        private Vector2 FlowUnder(Vector2 place) => Map == null ? Vector2.Zero : Map.FlowAt(place) * Config.FlowSpeed;

        private void UpdateFlow()
        {
            for (int i = 0; i < EnemyCount; i++)
            {
                ref Enemy enemy = ref _enemies[i];
                if (enemy.IsBoss || enemy.IsAsleep) continue;
                Vector2 flow = FlowUnder(enemy.Position);
                if (flow != Vector2.Zero) enemy.Position = ClampToRoom(enemy.Position + flow * StepSeconds, enemy.Radius);
            }
        }

        /// <summary>On ice the party goes on the way it was going, and gets its will only slowly, unless it scoots.</summary>
        private Vector2 Slide(Vector2 wanted)
        {
            _slide = IsScooting || Map == null || !Map.IsIceAt(PartyPosition) ? wanted : _slide + (wanted - _slide) * MathF.Min(1f, Config.IceGrip * StepSeconds);
            return _slide;
        }

        // Portals

        private void UpdatePortals()
        {
            PortalWait = MathF.Max(0f, PortalWait - StepSeconds);
            if (PortalWait > 0f) return;
            for (int i = 0; i < Map.Portals.Count; i++)
            {
                if (Vector2.Distance(Map.Portals[i], PartyPosition) > Config.PortalReach) continue;
                if (_stepsOff) return;
                PortalWait = Config.PortalRest;
                _stepsOff = true;
                PartyPosition = PreviousPartyPosition = Map.Portals[i ^ 1];
                _slide = Vector2.Zero;
                _trail = NewTrail();
                for (int h = 0; h < PartySize; h++)
                    if (!Heroes[h].IsDown) Heroes[h].Position = Heroes[h].PreviousPosition = ClampToRoom(SlotPosition(h), Config.HeroRadius);
                for (int c = 0; c < _companions.Length; c++)
                    _companions[c].Position = _companions[c].PreviousPosition = CompanionPost(_companions[c].HeroIndex, c);
                _toParty.Lead(PartyPosition);
                Emit(SimEventType.PortalTaken, PartyPosition, Vector2.Zero, 2f, i ^ 1);
                return;
            }

            _stepsOff = false;
        }

        /// <summary>The party has come through a portal and still stands on it.</summary>
        private bool _stepsOff;

        // The great lamp

        /// <summary>Its light starts in the middle of the hall, and walls stop it.</summary>
        public bool IsInBeam(Vector2 place)
        {
            float distance = place.Length();
            if (distance > Config.BeamReach || distance < 0.5f) return false;
            float off = MathF.IEEERemainder(MathF.Atan2(place.Y, place.X) - BeamAngle, MathF.PI * 2f);
            return MathF.Abs(off) <= Config.BeamDegrees * MathF.PI / 360f && Sees(Vector2.Zero, place);
        }

        private void UpdateBeam()
        {
            if (!Map.Design.HasBeam || IsEscaping) return;
            for (int i = 0; i < EnemyCount; i++)
            {
                Enemy enemy = _enemies[i];
                if (enemy.Health <= 0f || enemy.IsAsleep || !IsInBeam(enemy.Position)) continue;
                _enemies[i].Health -= enemy.MaxHealth * (enemy.IsBoss ? Config.BeamBossShare : Config.BeamEnemyShare) * StepSeconds * BossOpenness(enemy);
            }

            foreach (Hero hero in Heroes)
                if (!hero.IsDown && IsInBeam(hero.Position)) Heal(hero, hero.Stats.MaxHealth * Config.BeamHeal * StepSeconds);
        }
    }
}
