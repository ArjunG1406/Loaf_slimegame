using System;
using System.Collections.Generic;

namespace SlimeMechanics.Tests
{
    /// <summary>
    /// Breadth-first search over real GameWorld ticks with left/right/jump inputs. Moving hazards
    /// are ignored, so it proves the static layout is finishable and every coin reachable.
    /// </summary>
    public static class LevelSolver
    {
        private const float Dt = 0.02f;
        private const int TicksPerAction = 5;
        private const int NodeLimit = 400000;

        public static bool Solve(Level level, out bool[] coinsReached)
        {
            var start = new GameWorld(level) { IgnoreMovers = true };
            coinsReached = new bool[start.Coins.Length];
            MotorSettings settings = MotorSettings.Default;

            var queue = new Queue<(GameWorld world, bool held)>();
            var seen = new HashSet<(int, int, int, int, bool, bool)>();
            queue.Enqueue((start, false));
            bool finished = false;
            int expanded = 0;

            while (queue.Count > 0 && expanded++ < NodeLimit)
            {
                (GameWorld world, bool held) = queue.Dequeue();
                for (int move = -1; move <= 1; move++)
                for (int jump = 0; jump <= 1; jump++)
                {
                    GameWorld next = world.Clone();
                    bool hold = jump == 1;
                    for (int t = 0; t < TicksPerAction && !next.Finished && !next.Dead; t++)
                        next.Tick(Dt, new SlimeInputFrame(move, hold && !held && t == 0, hold), settings);

                    if (next.Dead) continue;
                    for (int i = 0; i < coinsReached.Length; i++)
                        if (!next.Coins[i].Active) coinsReached[i] = true;
                    if (next.Finished)
                    {
                        finished = true;
                        continue;
                    }

                    var key = ((int)Math.Round(next.X * 4f), (int)Math.Round(next.Y * 4f),
                        (int)Math.Round(next.VelocityX / 3f), (int)Math.Round(next.VelocityY / 4f),
                        next.Motor.Grounded, hold);
                    if (seen.Add(key)) queue.Enqueue((next, hold));
                }
            }
            return finished;
        }
    }
}
