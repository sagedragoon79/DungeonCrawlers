using System;
using System.Collections.Generic;
using System.Numerics;

namespace DungeonCrawlers.Sim
{
    // What the sets for prestige classes and for roles do. The rules are described in ItemSet.
    public sealed partial class CombatSim
    {
        /// <summary>Something that a set does a moment later, when nobody is in the middle of counting enemies.</summary>
        private struct Aftershock
        {
            public int HeroIndex;
            public Vector2 Position;
            public float Radius;
            public float Damage;
            public Ailments Ailments;
            public float Wait;
            public bool IsShown;
        }

        private readonly List<Aftershock> _aftershocks = new List<Aftershock>();
        private readonly List<Zone> _newZones = new List<Zone>();
        private readonly List<int> _targets = new List<int>();

        /// <summary>Enemies killed by heroes in this run, to tell whether something has just killed.</summary>
        private int _slain;
        private bool _isCovering;

        /// <param name="prestige">Id of the <see cref="PrestigeClass"/>.</param>
        private static bool Wears(Hero hero, string prestige) => hero.Set?.Prestige?.Id == prestige;

        private static bool Wears(Hero hero, HeroRole role) => hero.RoleSet != null && hero.RoleSet.Role == role;

        /// <summary>Changes that last for the whole run.</summary>
        private void PutOnSets()
        {
            foreach (Hero hero in Heroes)
                if (Wears(hero, "beastmaster")) hero.Stats.Companions++;
        }

        private void After(float wait, int heroIndex, Vector2 position, float radius, float damage, Ailments ailments = Ailments.None, bool isShown = true) =>
            _aftershocks.Add(new Aftershock
            {
                HeroIndex = heroIndex, Position = position, Radius = radius, Damage = damage, Ailments = ailments, Wait = wait, IsShown = isShown
            });

        private void UpdateAftershocks()
        {
            // Those that come out of these wait for the next step.
            for (int i = _aftershocks.Count - 1; i >= 0; i--)
            {
                Aftershock shock = _aftershocks[i];
                shock.Wait -= StepSeconds;
                _aftershocks[i] = shock;
                if (shock.Wait > 0f) continue;
                _aftershocks.RemoveAt(i);
                if (shock.IsShown) ShowSet(shock.HeroIndex, shock.Position, shock.Radius);
                DamageArea(shock.Position, shock.Radius, shock.Damage, shock.HeroIndex, shock.Ailments);
            }
        }

        private void UpdatePrestigeSet(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            hero.SetWait -= StepSeconds;
            bool wasOn = hero.SetTime > 0f;
            hero.SetTime = MathF.Max(0f, hero.SetTime - StepSeconds);
            if (hero.HugeTime > 0f && ((hero.HugeTime -= StepSeconds) <= 0f || hero.IsDown))
            {
                hero.HugeTime = 0f;
                stats.Range /= Config.HugeReach;
            }

            if (hero.IsDown) return;
            switch (hero.Set.Prestige.Id)
            {
                case "beastmaster" when wasOn && hero.SetTime <= 0f:
                    hero.SetCount = 0f;
                    break;

                case "grove-keeper" when wasOn && hero.SetWait <= 0f:
                    hero.SetWait = 1f;
                    foreach (Hero ally in Heroes) Heal(ally, ally.Stats.MaxHealth * Config.BlossomHeal, hero);
                    Emit(SimEventType.Bloom, hero.Position, Vector2.Zero, 0f, heroIndex);
                    break;

                case "demonologist" when wasOn && hero.SetWait <= 0f:
                    hero.SetWait = 1f;
                    if (FindCrowd(hero, out Vector2 crowd) > 0) Strike(heroIndex, crowd, Config.DemonDamage);
                    break;

                case "elementalist" when hero.SetWait <= 0f:
                    foreach (Zone zone in Zones)
                    {
                        if (zone.HeroIndex != heroIndex || zone.Type != ZoneType.SpiritTotem) continue;
                        hero.SetWait = Config.VolcanoSeconds;
                        Erupt(zone);
                    }

                    break;

                case "juggernaut" when hero.SetCount > 0f && hero.GuardTime <= 0f:
                    ShowSet(heroIndex, hero.Position, Config.DamRadius);
                    DamageArea(hero.Position, Config.DamRadius, stats.Damage * Config.DamDamage + hero.SetCount * Config.DamReturned, heroIndex,
                        Ailments.Weaken, Config.DamPush);
                    Heal(hero, hero.SetCount * Config.DamHeal, hero);
                    hero.SetCount = 0f;
                    break;

                case "knight" when hero.SetCount > 0f && hero.SetWait <= 0f:
                    hero.SetWait = 0.5f;
                    ShowSet(heroIndex, hero.Position, Config.MirrorRadius);
                    DamageArea(hero.Position, Config.MirrorRadius, hero.SetCount * Config.MirrorReturned, heroIndex);
                    hero.SetCount = 0f;
                    break;
            }
        }

        // Attacks

        /// <summary>How much stronger the attack is that a hero is about to make.</summary>
        private float NextSetAttack(Hero hero)
        {
            float factor = 1f;
            if (hero.TallyKills > 0)
            {
                factor += Config.TallyDamage * hero.TallyKills;
                hero.TallyKills = 0;
            }

            if (hero.SetCount <= 0f || !Wears(hero, "avenger")) return factor;
            factor *= 1f + Config.MemoryDamage * hero.SetCount;
            hero.SetCount = 0f;
            return factor;
        }

        private float SetDamage(Hero hero, in Enemy enemy) =>
            (hero.HugeTime > 0f ? Config.HugeDamage : 1f) * (enemy.RootedTime > 0f ? Config.RootedDamage : 1f);

        private float PackStrength(Hero hero) => Wears(hero, "beastmaster") ? 1f + Config.PackDamage * hero.SetCount : 1f;

        private float SongStrength(Hero singer) => Wears(singer, "skald") ? Config.SongHaste * singer.SetCount : 0f;

        /// <summary>An arrow or a missile has exploded.</summary>
        private void ExplodeAgain(int heroIndex, Vector2 at, float damage)
        {
            Hero hero = Heroes[heroIndex];
            if (!Wears(hero, "arcane-archer") || ++hero.SetCount < Config.ThunderArrows) return;
            hero.SetCount = 0f;
            After(0.15f, heroIndex, at, hero.Stats.BlastRadius * Config.ThunderRadius, damage * Config.ThunderDamage);
        }

        // Button abilities

        private void ReleasePrestigeAbility(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            switch (hero.Set.Prestige.Id)
            {
                case "guardian":
                    hero.TauntTime += Config.AegisSeconds;
                    Hero first = null;
                    for (int covered = 0; covered < Config.AegisHeroes; covered++)
                    {
                        Hero wounded = MostWounded(hero, hero, first);
                        if (wounded == null) break;
                        first = wounded;
                        Guard(wounded, hero, stats.SignatureDuration + Config.AegisSeconds, 0f);
                        ShowSet(heroIndex, wounded.Position, 1f);
                    }

                    break;

                case "archmage":
                case "berserker":
                    hero.SetCount = 0f;
                    break;

                case "avenger":
                    hero.TauntTime += Config.MemorySeconds;
                    break;

                case "knight":
                    hero.TauntTime += Config.WallSeconds;
                    break;

                case "assassin" when hero.SetCount > 0f:
                    hero.SetCount = 0f;
                    hero.SignatureWait = MathF.Max(0f, hero.SignatureWait - Config.ListSeconds);
                    ShowSet(heroIndex, hero.Position, 0.8f);
                    break;

                case "shapeshifter":
                    if (hero.HugeTime <= 0f) stats.Range *= Config.HugeReach;
                    hero.HugeTime = Config.HugeSeconds;
                    ShowSet(heroIndex, hero.Position, 1.5f);
                    break;

                case "demonologist":
                    hero.SetTime = Config.DemonSeconds;
                    hero.SetWait = 1f;
                    break;

                case "blademaster":
                    ShowSet(heroIndex, hero.Position, stats.AutoRadius * Config.ChorusRadius);
                    Spin(hero, Config.ChorusSpins + stats.AutoSpins, stats.AutoRadius * Config.ChorusRadius, stats.AutoDamage * Config.ChorusDamage, false);
                    break;

                case "skald":
                    hero.SetCount = MathF.Min(Config.MostSongs, hero.SetCount + 1f);
                    ShowSet(heroIndex, hero.Position, 1f + 0.3f * hero.SetCount);
                    break;
            }
        }

        /// <summary>The hero's button ability has just run out.</summary>
        private void EndSetAbility(int heroIndex)
        {
            Hero hero = Heroes[heroIndex];
            if (!Wears(hero, "archmage") || hero.SetCount <= 0f) return;
            _targets.Clear();
            _grid.Query(hero.Position, Config.HeldBreathReach + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
                if (_enemies[i].Health > 0f && Touches(_enemies[i], hero.Position, Config.HeldBreathReach)) _targets.Add(i);
            for (int missile = 0; missile < hero.SetCount && _targets.Count > 0; missile++)
            {
                int target = _targets[missile % _targets.Count];
                if (missile < 12) ShowSet(heroIndex, _enemies[target].Position, 0.5f);
                DamageEnemy(target, hero.Stats.Damage * Config.HeldBreathDamage, heroIndex);
            }

            hero.SetCount = 0f;
        }

        /// <summary>An area on the floor is gone.</summary>
        private void EndSetZone(in Zone zone)
        {
            Hero hero = Heroes[zone.HeroIndex];
            HeroStats stats = hero.Stats;
            switch (zone.Type)
            {
                case ZoneType.Decoy when Wears(hero, "trickster"):
                    ShowSet(zone.HeroIndex, zone.Position, 1.5f);
                    for (int dagger = 0; dagger < Config.GiftDaggers; dagger++)
                        AddShot(zone.HeroIndex, Rotate(Vector2.UnitX, dagger * MathF.PI * 2f / Config.GiftDaggers), Config.GiftDamage, zone.Position);
                    break;

                case ZoneType.Field when stats.Signature == Signature.AncientGrove && Wears(hero, "grove-keeper"):
                    hero.SetTime = Config.BlossomSeconds;
                    hero.SetWait = 0f;
                    break;

                case ZoneType.SpiritTotem when Wears(hero, "elementalist"):
                    Erupt(zone);
                    break;
            }
        }

        private void Erupt(in Zone totem) =>
            After(0f, totem.HeroIndex, totem.Position, totem.Radius * Config.VolcanoRadius,
                Heroes[totem.HeroIndex].Stats.SignatureDamage * totem.Strength * Config.VolcanoDamage, Ailments.Burn);

        /// <summary>A Tempest that has killed sends another one to the next crowd.</summary>
        private void SplitStorm(ref Zone zone, int slainBefore)
        {
            if (_slain == slainBefore || zone.HasSplit || zone.Type != ZoneType.Field || !Wears(Heroes[zone.HeroIndex], "stormcaller")) return;
            zone.HasSplit = true;
            Zone storm = zone;
            int most = 0;
            _grid.Query(zone.Position, Config.TwinReach + MaxEnemyRadius, _nearby);
            foreach (int i in _nearby)
            {
                Vector2 at = _enemies[i].Position;
                if (_enemies[i].Health <= 0f || Vector2.Distance(at, zone.Position) < zone.Radius || !Touches(_enemies[i], zone.Position, Config.TwinReach)) continue;
                int crowd = CrowdAt(at, zone.Radius);
                if (crowd > most) (most, storm.Position) = (crowd, at);
            }

            // Nobody else is around, so the storm only gets stronger where it is.
            storm.Life += Config.TwinSeconds;
            storm.NextTick = ZoneTickSeconds;
            _newZones.Add(storm);
            ShowSet(zone.HeroIndex, storm.Position, zone.Radius);
        }

        private void LandWithSet(int heroIndex, int hit)
        {
            Hero hero = Heroes[heroIndex];
            HeroStats stats = hero.Stats;
            if (Wears(hero, "dragoon"))
                for (int tick = 1; tick <= Config.GardenTicks; tick++)
                    After(tick * ZoneTickSeconds, heroIndex, hero.Position, stats.SignatureRadius, stats.SignatureDamage * Config.GardenDamage,
                        Ailments.Hold, tick % 2 == 1);
            if (!Wears(hero, "blood-reaver")) return;
            bool again = hero.SetCount < Config.MoreLeaps && hit >= Config.SecondLeapCrowd;
            hero.SetCount = again ? hero.SetCount + 1f : 0f;
            if (!again) return;
            hero.SignatureWait = MathF.Min(hero.SignatureWait, 0.25f);
            ShowSet(heroIndex, hero.Position, 1f);
        }

        // Kills

        /// <summary>Runs while the dead are taken away, so whatever hurts others has to wait.</summary>
        private void CountSetKill(int heroIndex, in Enemy dead)
        {
            Hero hero = Heroes[heroIndex];
            bool isClose = Vector2.Distance(dead.Position, hero.Position) <= Config.HarvestReach;
            if (isClose && Wears(hero, HeroRole.Damage)) hero.TallyKills = Math.Min(Config.TallyKills, hero.TallyKills + 1);
            if (hero.Set?.Prestige == null) return;
            HeroStats stats = hero.Stats;
            switch (hero.Set.Prestige.Id)
            {
                case "monster-hunter" when dead.MarkTime > 0f:
                    _hunts.Add((heroIndex, dead.Position));
                    break;

                case "beastmaster" when isClose:
                    hero.SetCount = MathF.Min(Config.PackKills, hero.SetCount + 1f);
                    hero.SetTime = Config.PackSeconds;
                    break;

                case "pyromancer" when dead.BurnTime > 0f && dead.BurnedBy == heroIndex:
                    After(0.1f, heroIndex, dead.Position, Config.EmberRadius, stats.Damage * Config.EmberDamage, Ailments.Burn);
                    break;

                case "cryomancer" when dead.FreezeTime > 0f:
                    Emit(SimEventType.Shatter, dead.Position, Vector2.Zero, Config.GlassRadius, 0);
                    After(0.05f, heroIndex, dead.Position, Config.GlassRadius, stats.Damage * Config.GlassDamage, Ailments.Chill, false);
                    break;

                case "berserker" when isClose && hero.FrenzyTime > 0f && hero.SetCount < Config.MostFrenzy:
                    hero.SetCount += Config.FrenzyPerKill;
                    hero.FrenzyTime += Config.FrenzyPerKill;
                    Heal(hero, stats.MaxHealth * Config.FrenzyHeal, hero);
                    break;
            }
        }

        private readonly List<(int Hero, Vector2 From)> _hunts = new List<(int, Vector2)>();

        private void PassMarks()
        {
            foreach ((int heroIndex, Vector2 from) in _hunts)
            {
                int prey = Strongest(from, Config.HuntReach);
                if (prey < 0) continue;
                ShowSet(heroIndex, _enemies[prey].Position, 0.6f);
                Afflict(ref _enemies[prey], Ailments.Mark, heroIndex);
                DamageEnemy(prey, Heroes[heroIndex].Stats.Damage * Config.HuntDamage, heroIndex);
            }

            _hunts.Clear();
        }

        /// <summary>A Chain Letter goes to the nearest enemies who have no curse yet.</summary>
        private void PassCurse(int heroIndex, Vector2 from)
        {
            if (!Wears(Heroes[heroIndex], "hexer")) return;
            _targets.Clear();
            for (int letter = 0; letter < Config.Letters; letter++)
            {
                int next;
                while ((next = NearestEnemy(from, Config.LetterReach, _targets)) >= 0 && _enemies[next].CurseTime > 0f) _targets.Add(next);
                if (next < 0) return;
                _targets.Add(next);
                Afflict(ref _enemies[next], Ailments.Curse, heroIndex);
            }
        }

        // Protection

        /// <summary>A Shepherd close by steps in front of a blow.</summary>
        /// <returns>True if the hero is spared.</returns>
        private bool IsCovered(int heroIndex, float damage, HurtBy source, DamageKind kind, int biter)
        {
            if (_isCovering) return false;
            for (int i = 0; i < PartySize; i++)
            {
                Hero shepherd = Heroes[i];
                if (i == heroIndex || shepherd.IsDown || shepherd.LeapTime > 0f || !Wears(shepherd, HeroRole.Tank)) continue;
                if (Wears(Heroes[heroIndex], HeroRole.Tank) || shepherd.Health < shepherd.Stats.MaxHealth * Config.ShepherdAbove) continue;
                if (Vector2.Distance(shepherd.Position, Heroes[heroIndex].Position) > Config.ShepherdReach) continue;
                _isCovering = true;
                shepherd.DamageBlocked += damage * (1f - Config.ShepherdDamageTaken);
                HurtHero(i, damage * Config.ShepherdDamageTaken, source, kind, biter);
                _isCovering = false;
                return true;
            }

            return false;
        }

        /// <summary>What a shield takes off a blow.</summary>
        private static float Absorb(Hero hero, float damage)
        {
            float taken = Math.Clamp(damage, 0f, hero.Barrier);
            hero.Barrier -= taken;
            hero.DamageBlocked += taken;
            return damage - taken;
        }

        private static void AddBarrier(Hero hero, float amount, float most)
        {
            if (!hero.IsDown) hero.Barrier = MathF.Max(hero.Barrier, MathF.Min(hero.Stats.MaxHealth * most, hero.Barrier + amount));
        }

        /// <summary>The songs of a Skald start over when somebody falls.</summary>
        private void BreakSong()
        {
            foreach (Hero hero in Heroes)
                if (Wears(hero, "skald")) hero.SetCount = 0f;
        }
    }
}
