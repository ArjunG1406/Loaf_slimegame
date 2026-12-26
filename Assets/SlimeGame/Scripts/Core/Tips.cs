using System.Collections.Generic;

namespace SlimeMechanics
{
    public enum TipId { Move, Coin, Gap, Enemy, Checkpoint, Spikes, Ice, Lava, Spring, Saw, StickyWall, Door }

    public struct TipSpot
    {
        public TipId Id;
        public int X;
        public int Y;
    }

    /// <summary>First-encounter tutorials: what they say and when each one is due.</summary>
    public static class Tips
    {
        public static readonly string[] Titles =
        {
            "Moving", "Coins", "Pits", "Fire slimes", "Checkpoint flags", "Spikes",
            "Ice", "Lava", "Springs", "Saws", "Sticky walls", "The exit"
        };

        public static readonly string[] Bodies =
        {
            "Move with A and D or the arrow keys.\nPress Space to hop. Hold it longer to hop higher.",
            "Touch coins to collect them.\nThey are optional. Your best count per level is saved.",
            "A fall into a pit costs a life.\nRun toward the edge and hold Space for a long jump.",
            "Jump onto a fire slime from above to squash it.\nTouching its side hurts.",
            "Touch the flag. If you die, you restart from here.",
            "Spikes are deadly. Jump over them.",
            "Ice is slippery: you speed up and stop slowly.\nLet go early.",
            "Lava is deadly. Jump clear across.",
            "Walk or drop onto a spring to fly high.",
            "Saws move side to side. Wait, then jump past.",
            "To climb a purple wall:\n1. Jump at the wall.\n2. Keep holding the arrow toward it.\n3. Tap Space again while touching it.\nRepeat until you are over the top.",
            "Reach the door to finish the level."
        };

        public static readonly string[] Icons =
        {
            "eyes", "coin_gold", "grass_block_top", "slime_fire_walk_a", "flag_green_a", "spikes",
            "snow_block_top", "lava_top", "spring_out", "saw_a", "purple_block_top", "door_closed"
        };

        public static TipSpot[] Find(Level level)
        {
            var spots = new List<TipSpot>();
            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
            {
                char c = level[x, y];
                if (y == 0 && c == '.') Add(spots, TipId.Gap, x, 2);
                switch (c)
                {
                    case 'o': Add(spots, TipId.Coin, x, y); break;
                    case 'e': Add(spots, TipId.Enemy, x, y); break;
                    case 'C': Add(spots, TipId.Checkpoint, x, y); break;
                    case '^': Add(spots, TipId.Spikes, x, y); break;
                    case 'I': Add(spots, TipId.Ice, x, y); break;
                    case '~': Add(spots, TipId.Lava, x, y); break;
                    case 'J': Add(spots, TipId.Spring, x, y); break;
                    case 'W': Add(spots, TipId.Saw, x, y); break;
                    case 'S': Add(spots, TipId.StickyWall, x, y); break;
                    case 'E': Add(spots, TipId.Door, x, y); break;
                }
            }
            return spots.ToArray();
        }

        /// <summary>The nearest unseen tip just ahead of the player, or -1. Allocates nothing.</summary>
        public static int Due(TipSpot[] spots, float playerX, float playerY, int seenMask)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < spots.Length; i++)
            {
                if ((seenMask & (1 << (int)spots[i].Id)) != 0) continue;
                float ahead = spots[i].X + 0.5f - playerX;
                float above = spots[i].Y - playerY;
                if (ahead < -1.5f || ahead > 3.5f || above < -3f || above > 4f) continue;
                float distance = ahead < 0f ? -ahead : ahead;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = (int)spots[i].Id;
            }
            return best;
        }

        private static void Add(List<TipSpot> spots, TipId id, int x, int y) =>
            spots.Add(new TipSpot { Id = id, X = x, Y = y });
    }
}
