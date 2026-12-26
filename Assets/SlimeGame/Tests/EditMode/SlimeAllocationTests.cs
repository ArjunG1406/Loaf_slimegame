using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace SlimeMechanics.Tests
{
    public sealed class SlimeAllocationTests
    {
        [Test]
        public void MotorAndSpringStepsDoNotAllocate()
        {
            var core = new SlimeMotorCore();
            var spring = new DampedSpring(1f);
            MotorSettings settings = MotorSettings.Default;
            var contacts = new SlimeContacts(true, SurfaceKind.Normal, 0, SurfaceKind.Normal);
            NUnit.Framework.TestDelegate run = () =>
            {
                for (int i = 0; i < 200; i++)
                {
                    var input = new SlimeInputFrame(1f, i % 50 == 0, i % 50 < 10);
                    core.Step(0.02f, input, contacts, core.VelocityX, core.VelocityY, settings);
                    spring.Step(0.02f, 1f, 320f, 16f);
                }
            };
            run(); // Warm up so JIT work is not counted.
            Assert.That(run, Is.Not.AllocatingGCMemory());
        }
    }
}
