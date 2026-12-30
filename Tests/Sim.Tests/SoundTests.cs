using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using DungeonCrawlers.Game;
using DungeonCrawlers.Sim;
using NUnit.Framework;

namespace DungeonCrawlers.Tests
{
    [Parallelizable(ParallelScope.All)]
    public class SoundTests
    {
        private static T[] All<T>() => (T[])Enum.GetValues(typeof(T));

        private static string SoundFolder([CallerFilePath] string here = "") =>
            Path.Combine(Path.GetDirectoryName(here), "../../Assets/DungeonCrawlers/Resources/Sounds");

        [Test]
        public void EverySoundHasAFileAndEveryFileASound()
        {
            string[] files = Directory.GetFiles(SoundFolder(), "*.ogg").Select(f => Path.GetFileNameWithoutExtension(f).Split(' ')[0]).Distinct().ToArray();
            Assert.That(files, Is.EquivalentTo(All<SoundKind>().Where(k => k != SoundKind.None).Select(k => k.ToString())));
        }

        [Test]
        public void EverythingThatHappensIsHeardOrSilentOnPurpose()
        {
            var sim = new CombatSim(new SimConfig(), 1);
            // These ask a chest, a shrine, a technique or a lever what it is, and a new run has none.
            var needsMore = new[] { SimEventType.ShrineCharged, SimEventType.TechniqueHit, SimEventType.DeviceUsed };
            foreach (SimEventType type in All<SimEventType>().Except(needsMore))
            {
                bool isHeard = SoundMap.Of(sim, new SimEvent(type, Vector2.Zero, Vector2.Zero, 0.3f, 0)) != SoundKind.None;
                // The first hero is a Paladin, who has no shot of note but an automatic ability.
                Assert.That(isHeard, Is.Not.EqualTo(SoundMap.Silent.Contains(type)), type.ToString());
            }
        }

        [Test]
        public void EverythingToUseIsHeard()
        {
            foreach (DeviceKind device in All<DeviceKind>()) Assert.That(SoundMap.Of(device), Is.Not.EqualTo(SoundKind.None));
        }

        [Test]
        public void EveryAbilityIsHeard()
        {
            foreach (AutoAbility ability in All<AutoAbility>().Where(a => a != AutoAbility.None)) Assert.That(SoundMap.Of(ability), Is.Not.EqualTo(SoundKind.None));
            foreach (TechniqueKind technique in All<TechniqueKind>()) Assert.That(SoundMap.Of(technique), Is.Not.EqualTo(SoundKind.None));
            foreach (Signature signature in All<Signature>()) Assert.That(SoundMap.Of(signature), Is.Not.EqualTo(SoundKind.None));
        }

        [Test]
        public void AWarningIsAlwaysHeard()
        {
            var mixer = new SoundMixer(1);
            SoundKind[] others = All<SoundKind>().Where(k => k != SoundKind.None && SoundTraits.Of(k).Rank != SoundRank.Warning).ToArray();
            float now = 0f;
            for (int round = 0; round < 200; round++, now += 1f)
            {
                foreach (SoundKind kind in others) mixer.TryPlay(kind, now, 5f, 0f, out _);
                Assert.That(mixer.TryPlay(SoundKind.BossWarns, now, 0.4f, 100f, out SoundMixer.Order order));
                Assert.That(order.Volume, Is.EqualTo(SoundTraits.Of(SoundKind.BossWarns).Volume), "distance must not hide it");
            }
        }

        [Test]
        public void EverythingElseStepsBackForAWarning()
        {
            var mixer = new SoundMixer(1);
            Assert.That(mixer.Duck(0f), Is.EqualTo(1f));
            mixer.TryPlay(SoundKind.BossWarns, 1f, 0.4f, 0f, out _);
            Assert.That(mixer.Duck(1.1f), Is.LessThan(0.5f));
            Assert.That(mixer.Duck(3f), Is.EqualTo(1f));
        }

        [Test]
        public void ACrowdLeavesRoomForWhatMatters()
        {
            var mixer = new SoundMixer(1);
            var ends = new List<float>();
            var small = new[] { SoundKind.Hit, SoundKind.Death, SoundKind.Sweep, SoundKind.Zap, SoundKind.Arrow, SoundKind.Gem, SoundKind.Crit, SoundKind.Pulse };
            for (int step = 0; step < 600; step++)
            {
                float now = step * CombatSim.StepSeconds;
                ends.RemoveAll(end => end <= now);
                for (int i = 0; i < 200; i++)
                    if (mixer.TryPlay(small[i % small.Length], now, 0.3f, 0f, out SoundMixer.Order order)) ends.Add(now + 0.3f / order.Pitch);
                Assert.That(ends.Count, Is.InRange(1, SoundMixer.SmallVoices));
            }
        }

        [Test]
        public void TheSameSoundWaitsItsTurn()
        {
            var mixer = new SoundMixer(1);
            float gap = SoundTraits.Of(SoundKind.Hit).Gap;
            Assert.That(mixer.TryPlay(SoundKind.Hit, 0f, 0.1f, 0f, out _));
            Assert.That(mixer.TryPlay(SoundKind.Hit, gap * 0.5f, 0.1f, 0f, out _), Is.False);
            Assert.That(mixer.TryPlay(SoundKind.Hit, gap * 1.01f, 0.1f, 0f, out _));
        }

        [Test]
        public void FarAwayIsQuieterAndGemsClimb()
        {
            var mixer = new SoundMixer(1);
            mixer.TryPlay(SoundKind.Smash, 0f, 0.1f, 2f, out SoundMixer.Order near);
            mixer.TryPlay(SoundKind.Smash, 1f, 0.1f, 30f, out SoundMixer.Order far);
            Assert.That(far.Volume, Is.LessThan(near.Volume * 0.5f).And.GreaterThan(0f));

            mixer.TryPlay(SoundKind.Gem, 2f, 0.1f, 0f, out SoundMixer.Order first);
            mixer.TryPlay(SoundKind.Gem, 2.1f, 0.1f, 0f, out SoundMixer.Order second);
            mixer.TryPlay(SoundKind.Gem, 5f, 0.1f, 0f, out SoundMixer.Order later);
            Assert.That(second.Pitch, Is.GreaterThan(first.Pitch));
            Assert.That(later.Pitch, Is.EqualTo(first.Pitch));
        }

        /// <summary>Plays a boss fight and listens for the warning of every marked attack.</summary>
        [Test]
        public void BossesSoundTheirAttacks()
        {
            foreach (Dungeon dungeon in Dungeon.All)
            {
                var config = new SimConfig { IsOneRoom = true, BossSeconds = 1f, EnemyDamageScale = 0f, FirstLevelExperience = int.MaxValue };
                dungeon.ApplyTo(config);
                config.IsOneRoom = true;
                config.BossSeconds = 1f;
                config.EnemyDamageScale = 0f;
                config.EnemyHealthScale = 50f;
                var sim = new CombatSim(config, 2);
                var heard = new HashSet<SimEventType>();
                for (int step = 0; step < 60 * 60; step++)
                {
                    sim.Step(Vector2.Zero);
                    foreach (SimEvent simEvent in sim.Events) heard.Add(simEvent.Type);
                }

                Assert.That(heard, Does.Contain(SimEventType.BossArrived), dungeon.Name);
                bool warns = heard.Any(type => SoundMap.Of(sim, new SimEvent(type, Vector2.Zero, Vector2.Zero, 0f, 0)) is SoundKind.BossWarns or SoundKind.FloorWarns);
                Assert.That(warns, dungeon.Name);
            }
        }
    }
}
