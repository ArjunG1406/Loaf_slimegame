using System;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && SLIME_HAS_INPUTSYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace SlimeMechanics
{
    public enum MenuScreen { None, Main, LevelSelect, Settings, Pause, Tip, Guide, LevelComplete, Won }

    /// <summary>What the menus ask the game to do.</summary>
    public interface IMenuHost
    {
        void NewGame();
        void PlayLevel(int index);
        void Resume();
        void Restart();
        void ToMainMenu();
        void Open(MenuScreen screen);
        void Back();
        void Quit();
        void SettingsChanged();
        void ResetProgress();
    }

    /// <summary>All screens and the HUD. Each screen is rebuilt when opened; nothing runs per frame.</summary>
    public sealed class Menus : MonoBehaviour
    {
        private static readonly Color Dim = new Color(0.07f, 0.08f, 0.14f, 0.62f);

        private IMenuHost _host;
        private SaveStore _save;
        private UiKit _ui;
        private Transform _canvas;
        private RectTransform _screen;
        private GameObject _hud;
        private Text _levelText, _coinText, _deathText;
        private Selectable _first;

        public void Build(IMenuHost host, SaveStore save)
        {
            _host = host;
            _save = save;
            _ui = new UiKit();

            var events = new GameObject("EventSystem", typeof(EventSystem));
            events.transform.SetParent(transform, false);
#if ENABLE_INPUT_SYSTEM && SLIME_HAS_INPUTSYSTEM
            events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
#else
            events.AddComponent<StandaloneInputModule>();
#endif

            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            _canvas = canvasObject.transform;

            BuildHud();
        }

        private void BuildHud()
        {
            RectTransform root = UiKit.Stretch("Hud", _canvas);
            _hud = root.gameObject;
            RectTransform bar = _ui.Panel(root, new Vector2(12f, -12f), new Vector2(560f, 56f));
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0f, 1f);
            _levelText = _ui.Label(bar, "", new Vector2(-135f, 0f), new Vector2(250f, 40f), 20, UiKit.Ink);
            _ui.Picture(bar, Art.Unit("coin_gold", Art.Center), new Vector2(35f, 0f), new Vector2(44f, 44f));
            _coinText = _ui.Label(bar, "", new Vector2(95f, 0f), new Vector2(80f, 40f), 22, UiKit.Ink);
            _deathText = _ui.Label(bar, "", new Vector2(200f, 0f), new Vector2(140f, 40f), 20, UiKit.Ink);
        }

        public void SetStatus(int level, int coins, int total, int deaths)
        {
            _levelText.text = Levels.Names[level];
            _coinText.text = $"{coins}/{total}";
            _deathText.text = $"Deaths {deaths}";
        }

        public void Hide()
        {
            Clear();
            _hud.SetActive(true);
            EventSystem.current.SetSelectedGameObject(null);
        }

        private void Clear()
        {
            if (_screen != null) Destroy(_screen.gameObject);
            _screen = null;
            _first = null;
        }

        /// <summary>Opens a screen; returns after selecting nothing so the caller decides when keys act.</summary>
        public void Show(MenuScreen screen, int argument = 0, int coins = 0, int total = 0, int deaths = 0)
        {
            Clear();
            _hud.SetActive(screen == MenuScreen.Pause || screen == MenuScreen.Tip);
            _screen = UiKit.Stretch(screen.ToString(), _canvas);
            Image shade = _screen.gameObject.AddComponent<Image>();
            shade.color = Dim;

            switch (screen)
            {
                case MenuScreen.Main: Main(); break;
                case MenuScreen.LevelSelect: LevelSelect(); break;
                case MenuScreen.Settings: SettingsScreen(); break;
                case MenuScreen.Pause: Pause(); break;
                case MenuScreen.Tip: Tip(argument); break;
                case MenuScreen.Guide: Guide(); break;
                case MenuScreen.LevelComplete: Complete(argument, coins, total); break;
                case MenuScreen.Won: Won(coins, total, deaths); break;
            }
        }

        public void SelectFirst() =>
            EventSystem.current.SetSelectedGameObject(_first != null ? _first.gameObject : null);

        private Button Add(Transform parent, string label, float y, Action action, Sprite look = null, float width = 320f)
        {
            Button button = _ui.Button(parent, label, new Vector2(0f, y), new Vector2(width, 62f), action, look);
            if (_first == null) _first = button;
            return button;
        }

        private void Heading(Transform parent, string text, float y, int size = 40) =>
            _ui.Label(parent, text, new Vector2(0f, y), new Vector2(700f, 60f), size, UiKit.Ink);

        private void Main()
        {
            Text shadow = _ui.Label(_screen, "LOAF", new Vector2(6f, 222f), new Vector2(800f, 160f), 130, UiKit.Ink);
            _ui.Label(shadow.transform, "LOAF", new Vector2(-6f, 8f), new Vector2(800f, 160f), 130, Color.white);
            Add(_screen, "Start Game", 70f, _host.NewGame, _ui.Green);
            Add(_screen, "Load Game", -5f, () => _host.Open(MenuScreen.LevelSelect));
            Add(_screen, "Settings", -80f, () => _host.Open(MenuScreen.Settings));
            Add(_screen, "Exit Game", -155f, _host.Quit, _ui.Red);
        }

        private void LevelSelect()
        {
            RectTransform panel = _ui.Panel(_screen, Vector2.zero, new Vector2(720f, 560f));
            Heading(panel, "Load Game", 230f);
            Progress progress = _save.Progress;
            int latest = progress.Unlocked - 1;
            Add(panel, "Continue", 155f, () => _host.PlayLevel(latest), _ui.Green, 440f);

            for (int i = 0; i < Levels.All.Length; i++)
            {
                int index = i;
                bool open = progress.IsUnlocked(i);
                string label = open ? $"{i + 1}. {Levels.Names[i]}" : $"{i + 1}. Locked";
                Button button = Add(panel, label, 70f - i * 78f, () => _host.PlayLevel(index),
                    open ? null : _ui.Grey, 440f);
                button.interactable = open;
                if (progress.BestCoins[i] >= 0)
                    _ui.Label(panel, $"best\n{progress.BestCoins[i]}", new Vector2(285f, 70f - i * 78f),
                        new Vector2(110f, 60f), 18, UiKit.Ink);
            }
            Add(panel, "Back", -215f, _host.Back, _ui.Grey, 220f);
        }

        private void SettingsScreen()
        {
            RectTransform panel = _ui.Panel(_screen, Vector2.zero, new Vector2(720f, 640f));
            Heading(panel, "Settings", 270f);

            _ui.Label(panel, "Music", new Vector2(-220f, 200f), new Vector2(200f, 40f), 24, UiKit.Ink);
            Slider music = _ui.Slider(panel, new Vector2(80f, 200f), 340f, _save.Music,
                v => { _save.Music = v; _host.SettingsChanged(); });
            _first = music;
            _ui.Label(panel, "Sounds", new Vector2(-220f, 145f), new Vector2(200f, 40f), 24, UiKit.Ink);
            _ui.Slider(panel, new Vector2(80f, 145f), 340f, _save.Sfx,
                v => { _save.Sfx = v; _host.SettingsChanged(); });

            Toggle(panel, "Fullscreen", 75f, _save.Fullscreen, () => _save.Fullscreen = !_save.Fullscreen);
            Toggle(panel, "Screen shake", 5f, _save.Shake, () => _save.Shake = !_save.Shake);
            Toggle(panel, "Tutorial tips", -65f, _save.ShowTips, () => _save.ShowTips = !_save.ShowTips);
            Add(panel, _save.Skin == 0 ? "Slime: Matte" : "Slime: Gloss", -135f, () =>
            {
                _save.Skin = 1 - _save.Skin;
                Reopen();
            }, _ui.Yellow, 440f);
            Add(panel, "Reset progress", -205f, () => { _host.ResetProgress(); Reopen(); }, _ui.Red, 440f);
            Add(panel, "Back", -275f, _host.Back, _ui.Grey, 220f);
        }

        private void Toggle(Transform panel, string label, float y, bool value, Action flip)
        {
            Add(panel, label + (value ? ": On" : ": Off"), y, () => { flip(); Reopen(); },
                value ? _ui.Green : _ui.Grey, 440f);
        }

        private void Reopen()
        {
            _host.SettingsChanged();
            Show(MenuScreen.Settings);
            SelectFirst();
        }

        private void Pause()
        {
            RectTransform panel = _ui.Panel(_screen, Vector2.zero, new Vector2(480f, 540f));
            Heading(panel, "Paused", 215f);
            Add(panel, "Resume", 130f, _host.Resume, _ui.Green);
            Add(panel, "Restart level", 55f, _host.Restart);
            Add(panel, "Guide", -20f, () => _host.Open(MenuScreen.Guide));
            Add(panel, "Settings", -95f, () => _host.Open(MenuScreen.Settings));
            Add(panel, "Main menu", -170f, _host.ToMainMenu, _ui.Red);
        }

        private void Tip(int id)
        {
            RectTransform panel = _ui.Panel(_screen, new Vector2(0f, 20f), new Vector2(920f, 480f));
            Heading(panel, Tips.Titles[id], 190f);
            _ui.Picture(panel, Art.Unit(Tips.Icons[id], Art.Center), new Vector2(0f, 105f), new Vector2(96f, 96f));
            _ui.Label(panel, Tips.Bodies[id], new Vector2(0f, -40f), new Vector2(860f, 190f), 22, UiKit.Ink);
            Add(panel, "Got it  (Enter)", -185f, _host.Resume, _ui.Green);
        }

        private void Guide()
        {
            RectTransform panel = _ui.Panel(_screen, Vector2.zero, new Vector2(1000f, 690f));
            Heading(panel, "Guide", 305f, 32);
            var text = new StringBuilder();
            for (int i = 0; i < Tips.Titles.Length; i++)
            {
                // Only what the player has met, so later levels are not spoiled.
                if ((_save.SeenTips & (1 << i)) == 0) continue;
                string body = i == (int)TipId.StickyWall
                    ? "Jump at it, hold toward it, tap Space again while touching."
                    : Tips.Bodies[i].Replace('\n', ' ');
                text.Append(Tips.Titles[i].ToUpperInvariant()).Append(": ").Append(body).Append('\n');
            }
            if (text.Length == 0) text.Append("Tips appear here as you meet new things.");
            Text label = _ui.Label(panel, text.ToString(), new Vector2(0f, 0f), new Vector2(940f, 520f), 16, UiKit.Ink);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.lineSpacing = 1.3f;
            Add(panel, "Back", -295f, _host.Back, _ui.Grey, 220f);
        }

        private void Complete(int level, int coins, int total)
        {
            RectTransform panel = _ui.Panel(_screen, Vector2.zero, new Vector2(560f, 450f));
            Heading(panel, "Level complete!", 165f, 34);
            _ui.Picture(panel, Art.Unit("star", Art.Center), new Vector2(0f, 95f), new Vector2(84f, 84f));
            Heading(panel, $"Coins {coins}/{total}", 30f, 26);
            Add(panel, "Next level", -45f, () => _host.PlayLevel(level + 1), _ui.Green);
            Add(panel, "Replay", -115f, () => _host.PlayLevel(level));
            Add(panel, "Main menu", -185f, _host.ToMainMenu, _ui.Grey);
        }

        private void Won(int coins, int total, int deaths)
        {
            RectTransform panel = _ui.Panel(_screen, Vector2.zero, new Vector2(600f, 420f));
            Heading(panel, "You win!", 150f, 48);
            Heading(panel, $"Coins {coins}/{total}", 70f, 26);
            Heading(panel, $"Deaths {deaths}", 25f, 26);
            Add(panel, "Play again", -60f, _host.NewGame, _ui.Green);
            Add(panel, "Main menu", -135f, _host.ToMainMenu, _ui.Grey);
        }
    }
}
