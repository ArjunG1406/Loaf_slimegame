namespace SlimeMechanics
{
    /// <summary>Which levels are open and the best coin count in each.</summary>
    public sealed class Progress
    {
        public int Unlocked { get; private set; } = 1;
        public int[] BestCoins { get; }

        public Progress(int levelCount, int unlocked = 1)
        {
            BestCoins = new int[levelCount];
            for (int i = 0; i < levelCount; i++) BestCoins[i] = -1;
            Unlocked = unlocked < 1 ? 1 : unlocked > levelCount ? levelCount : unlocked;
        }

        public bool IsUnlocked(int level) => level >= 0 && level < Unlocked;

        public void Complete(int level, int coins)
        {
            if (coins > BestCoins[level]) BestCoins[level] = coins;
            int next = level + 2;
            if (next > Unlocked) Unlocked = next > BestCoins.Length ? BestCoins.Length : next;
        }
    }
}
