using NUnit.Framework;

namespace SlimeMechanics.Tests
{
    public sealed class SlimeCoreTests
    {
        private const float Dt = 0.02f;
        private static readonly MotorSettings Settings = MotorSettings.Default;

        private static readonly SlimeContacts Ground =
            new SlimeContacts(true, SurfaceKind.Normal, 0, SurfaceKind.Normal);
        private static readonly SlimeContacts Air = default;

        private static SlimeEvents Step(SlimeMotorCore core, SlimeContacts contacts,
            bool press = false, bool held = false, float move = 0f) =>
            core.Step(Dt, new SlimeInputFrame(move, press, held), contacts,
                core.VelocityX, core.VelocityY, Settings);

        private static SlimeMotorCore Grounded()
        {
            var core = new SlimeMotorCore();
            for (int i = 0; i < 20; i++) Step(core, Ground);
            return core;
        }

        private static float Apex(bool hold)
        {
            var core = Grounded();
            Step(core, Ground, press: true, held: hold);
            float height = core.VelocityY * Dt;
            while (core.VelocityY > 0f)
            {
                Step(core, Air, held: hold);
                if (core.VelocityY > 0f) height += core.VelocityY * Dt;
            }
            return height;
        }

        [Test]
        public void HeldJumpReachesTunedHeight() =>
            Assert.AreEqual(Settings.jumpHeight, Apex(true), 0.25f);

        [Test]
        public void TapJumpIsLowerThanHalfAHeldJump() => Assert.Less(Apex(false), Apex(true) * 0.5f);

        [Test]
        public void CoyoteTimeAllowsAJumpJustAfterLeavingALedge()
        {
            var core = Grounded();
            for (int i = 0; i < 3; i++) Step(core, Air);
            Assert.IsTrue((Step(core, Air, press: true, held: true) & SlimeEvents.Jumped) != 0);
        }

        [Test]
        public void CoyoteTimeExpires()
        {
            var core = Grounded();
            for (int i = 0; i < 8; i++) Step(core, Air);
            Assert.IsTrue((Step(core, Air, press: true, held: true) & SlimeEvents.Jumped) == 0);
        }

        [Test]
        public void BufferedPressJumpsOnTheLandingStep()
        {
            var core = new SlimeMotorCore();
            for (int i = 0; i < 20; i++) Step(core, Air);
            Step(core, Air, press: true, held: true);
            Step(core, Air, held: true);
            SlimeEvents events = Step(core, Ground, held: true);
            Assert.AreEqual(SlimeEvents.Landed | SlimeEvents.Jumped,
                events & (SlimeEvents.Landed | SlimeEvents.Jumped));
        }

        [Test]
        public void SecondPressInAirDoesNotDoubleJump()
        {
            var core = Grounded();
            Step(core, Ground, press: true, held: true);
            for (int i = 0; i < 3; i++) Step(core, Air, held: true);
            Assert.IsTrue((Step(core, Air, press: true, held: true) & SlimeEvents.Jumped) == 0);
        }

        [Test]
        public void LandingReportsImpactSpeed()
        {
            var core = new SlimeMotorCore();
            for (int i = 0; i < 40; i++) Step(core, Air);
            Step(core, Ground);
            Assert.AreEqual(Settings.maxFallSpeed, core.ImpactSpeed, 0.01f);
            Assert.AreEqual(SlimeState.Landing, core.State);
        }

        [Test]
        public void StickyWallHoldsThenSlides()
        {
            var wall = new SlimeContacts(false, SurfaceKind.Normal, 1, SurfaceKind.Sticky);
            var core = new SlimeMotorCore();
            for (int i = 0; i < 5; i++) Step(core, wall, move: 1f);
            Assert.AreEqual(SlimeState.WallStick, core.State);
            Assert.AreEqual(0f, core.VelocityY);
            for (int i = 0; i < 40; i++) Step(core, wall, move: 1f);
            Assert.AreEqual(SlimeState.WallSlide, core.State);
            Assert.AreEqual(-Settings.wallSlideSpeed, core.VelocityY, 0.01f);
        }

        [Test]
        public void WallJumpPushesAwayFromTheWall()
        {
            var wall = new SlimeContacts(false, SurfaceKind.Normal, 1, SurfaceKind.Normal);
            var core = new SlimeMotorCore();
            Step(core, wall, move: 1f);
            SlimeEvents events = Step(core, wall, press: true, held: true, move: 1f);
            Assert.IsTrue((events & SlimeEvents.WallJumped) != 0);
            Assert.Less(core.VelocityX, 0f);
        }

        [Test]
        public void SlipperyGroundStopsMoreSlowly()
        {
            var ice = new SlimeContacts(true, SurfaceKind.Slippery, 0, SurfaceKind.Normal);
            var normal = Grounded();
            var slippery = new SlimeMotorCore();
            for (int i = 0; i < 100; i++)
            {
                Step(normal, Ground, move: 1f);
                Step(slippery, ice, move: 1f);
            }
            Step(normal, Ground);
            Step(slippery, ice);
            Assert.Less(normal.VelocityX, slippery.VelocityX);
        }

        [TestCase(1f / 144f)]
        [TestCase(1f / 30f)]
        [TestCase(0.5f)]
        public void SpringSettlesAtAnyFrameTime(float dt)
        {
            var spring = new DampedSpring(0.55f);
            for (int i = 0; i < 600; i++)
            {
                spring.Step(dt, 1f, 320f, 16f);
                Assert.Less(spring.Value, 1.6f);
                Assert.Greater(spring.Value, 0.4f);
            }
            Assert.AreEqual(1f, spring.Value, 0.001f);
        }
    }
}
