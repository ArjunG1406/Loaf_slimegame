using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Settings and progress, kept in PlayerPrefs.</summary>
    public sealed class SaveStore
    {
        public float Music;
        public float Sfx;
        public bool Fullscreen;
        public bool Shake;
        public bool ShowTips;
        public int Skin;
        public int SeenTips;
        public Progress Progress { get; private set; }

        public static SaveStore Load()
        {
            var store = new SaveStore
            {
                Music = PlayerPrefs.GetFloat("loaf.music", 0.45f),
                Sfx = PlayerPrefs.GetFloat("loaf.sfx", 0.8f),
                Fullscreen = PlayerPrefs.GetInt("loaf.fullscreen", 0) == 1,
                Shake = PlayerPrefs.GetInt("loaf.shake", 1) == 1,
                ShowTips = PlayerPrefs.GetInt("loaf.tips", 1) == 1,
                Skin = PlayerPrefs.GetInt("loaf.skin", 0),
                SeenTips = PlayerPrefs.GetInt("loaf.seen", 0),
                Progress = new Progress(Levels.All.Length, PlayerPrefs.GetInt("loaf.unlocked", 1))
            };
            for (int i = 0; i < Levels.All.Length; i++)
                store.Progress.BestCoins[i] = PlayerPrefs.GetInt("loaf.best" + i, -1);
            return store;
        }

        public void Save()
        {
            PlayerPrefs.SetFloat("loaf.music", Music);
            PlayerPrefs.SetFloat("loaf.sfx", Sfx);
            PlayerPrefs.SetInt("loaf.fullscreen", Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt("loaf.shake", Shake ? 1 : 0);
            PlayerPrefs.SetInt("loaf.tips", ShowTips ? 1 : 0);
            PlayerPrefs.SetInt("loaf.skin", Skin);
            PlayerPrefs.SetInt("loaf.seen", SeenTips);
            PlayerPrefs.SetInt("loaf.unlocked", Progress.Unlocked);
            for (int i = 0; i < Progress.BestCoins.Length; i++)
                PlayerPrefs.SetInt("loaf.best" + i, Progress.BestCoins[i]);
            PlayerPrefs.Save();
        }

        public void ResetProgress()
        {
            Progress = new Progress(Levels.All.Length);
            SeenTips = 0;
            Save();
        }
    }
}
