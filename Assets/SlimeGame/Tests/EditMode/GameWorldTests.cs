using NUnit.Framework;

namespace SlimeMechanics.Tests
{
    public sealed class GameWorldTests
    {
        private const float Dt = 0.02f;

        private static WorldEvents Run(GameWorld world, int ticks, float move = 0f)
        {
            var seen = WorldEvents.None;
            for (int i = 0; i < ticks; i++)
                seen |= world.Tick(Dt, new SlimeInputFrame(move, false, false), MotorSettings.Default);
            return seen;
        }

        private static GameWorld World(params string[] rows) => new GameWorld(new Level(rows));

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void LevelCanBeFinishedAndEveryCoinReached(int index)
        {
            Assert.IsTrue(LevelSolver.Solve(new Level(Levels.All[index]), out bool[] coins));
            for (int i = 0; i < coins.Length; i++) Assert.IsTrue(coins[i]);
        }

        [Test]
        public void SlimeRestsOnTheFloor()
        {
            GameWorld world = World("......", "P....E", "######");
            Run(world, 100);
            Assert.AreEqual(1f, world.Y, 0.01f);
            Assert.IsTrue(world.Motor.Grounded);
        }

        [Test]
        public void SpikesKillAndRespawnAtTheStart()
        {
            GameWorld world = World(".......", "P.^...E", "#######");
            WorldEvents events = Run(world, 80, 1f);
            Assert.IsTrue((events & WorldEvents.Died) != 0);
            Assert.IsTrue((events & WorldEvents.Respawned) != 0);
        }

        // A player taps rather than holds, so tapping must be enough to climb.
        [TestCase(1, 6)]
        [TestCase(8, 9)]
        [TestCase(25, 3)]
        public void StickyWallCanBeClimbedWithTaps(int holdTicks, int gapTicks)
        {
            GameWorld world = World(
                "............",
                "............",
                "......S##...",
                "......S##...",
                "......S##...",
                "......S##...",
                "......S##...",
                ".P....S##..E",
                "############");
            bool climbed = false;
            for (int t = 0; t < 600 && !climbed; t++)
            {
                int phase = t % (holdTicks + gapTicks);
                world.Tick(Dt, new SlimeInputFrame(1f, phase == 0, phase < holdTicks), MotorSettings.Default);
                climbed = world.X > 7f && world.Y >= 5.9f;
            }
            Assert.IsTrue(climbed);
        }

        [Test]
        public void TipsAreOfferedOnceAndOnlyNearTheThing()
        {
            TipSpot[] spots = Tips.Find(new Level(Levels.All[2]));
            int wall = 1 << (int)TipId.StickyWall;
            Assert.AreEqual((int)TipId.StickyWall, Tips.Due(spots, 10f, 2f, ~wall));
            Assert.AreEqual(-1, Tips.Due(spots, 2f, 2f, ~wall));
            Assert.AreEqual(-1, Tips.Due(spots, 10f, 2f, -1));
        }

        [Test]
        public void FinishingALevelUnlocksTheNext()
        {
            var progress = new Progress(3);
            Assert.IsTrue(!progress.IsUnlocked(1));
            progress.Complete(0, 4);
            progress.Complete(0, 2);
            Assert.IsTrue(progress.IsUnlocked(1));
            Assert.AreEqual(4, progress.BestCoins[0]);
            progress.Complete(2, 1);
            Assert.AreEqual(3, progress.Unlocked);
        }

        [Test]
        public void WallStopsTheSlime()
        {
            GameWorld world = World("...#..", "P..#.E", "######");
            Run(world, 100, 1f);
            Assert.Less(world.X, 3f);
        }
    }
}
