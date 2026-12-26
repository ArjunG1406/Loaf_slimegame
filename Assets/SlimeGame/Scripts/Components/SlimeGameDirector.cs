using UnityEngine;
using UnityEngine.EventSystems;

namespace SlimeMechanics
{
    /// <summary>
    /// The only object in the scene. Builds the camera, slime, effects, audio and menus, then
    /// moves between them.
    /// </summary>
    public sealed class SlimeGameDirector : MonoBehaviour, IMenuHost
    {
        private const float ViewHalfHeight = 5f;
        private const float TipKeyDelay = 0.6f;
        private const float StepInterval = 0.27f;

        private KeyboardSlimeInput _input;
        private SlimeMotor _motor;
        private SlimeVisual _visual;
        private LevelView _view;
        private CameraRig _rig;
        private Menus _menus;
        private AudioDirector _audio;
        private SaveStore _save;
        private SlimeParticlePool _dust, _splat, _sparkle;
        private SpriteRenderer _body, _eyes;

        private GameWorld _world;
        private TipSpot[] _tipSpots;
        private MenuScreen _screen;
        private MenuScreen _returnTo;
        private int _levelIndex;
        private int _runCoins, _runTotal, _runDeaths;
        private float _stepTimer;
        private float _selectAt;
        private bool _wasTouchingWall;

        private void Awake()
        {
            _save = SaveStore.Load();
            _input = gameObject.AddComponent<KeyboardSlimeInput>();
            _audio = new GameObject("Audio").AddComponent<AudioDirector>();

            Sprite puff = Art.Unit("puff", Art.Center);
            _dust = Pool("Dust", puff, new Color(0.82f, 0.78f, 0.7f, 0.9f), 0.28f, 1f, 48, 9);
            _splat = Pool("Splat", puff, new Color(0.1f, 0.08f, 0.09f, 1f), 0.24f, 14f, 48, 12);
            _sparkle = Pool("Sparkle", Art.Unit("star", Art.Center), Color.white, 0.3f, 3f, 32, 13);

            BuildSlime(out Transform slime);
            _view = new GameObject("LevelView").AddComponent<LevelView>();
            BuildCamera(slime);
            _menus = new GameObject("Menus").AddComponent<Menus>();
            _menus.Build(this, _save);
            if (Debug.isDebugBuild) gameObject.AddComponent<SlimeGcProbe>();
        }

        private void Start()
        {
            ApplySettings();
            ToMainMenu();
        }

        private void OnDestroy()
        {
            _motor.Stepped -= HandleStep;
            Time.timeScale = 1f;
        }

        private static SlimeParticlePool Pool(string name, Sprite sprite, Color color, float size,
            float gravity, int count, int order)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            SlimeParticlePool pool = go.AddComponent<SlimeParticlePool>();
            pool.Configure(sprite, color, size, gravity, count, order);
            go.SetActive(true);
            return pool;
        }

        private void BuildSlime(out Transform slime)
        {
            SlimeTuning tuning = ScriptableObject.CreateInstance<SlimeTuning>();

            // Inactive while wiring, so Awake and OnEnable see complete references.
            var root = new GameObject("Slime");
            root.SetActive(false);
            slime = root.transform;

            _motor = root.AddComponent<SlimeMotor>();
            _motor.Configure(tuning, _input);

            var squash = new GameObject("Squash");
            squash.transform.SetParent(slime, false);
            squash.AddComponent<SlimeDeformer>().Configure(_motor);

            _body = Art.Spawn("Body", squash.transform, null, Vector2.zero, 10);
            Animator animator = _body.gameObject.AddComponent<Animator>();
            animator.enabled = false;
            _eyes = Art.Spawn("Eyes", _body.transform, null, Vector2.zero, 11);

            _visual = root.AddComponent<SlimeVisual>();
            _visual.Configure(_motor, _body, _eyes, animator, new[] { Skin("matte"), Skin("gloss") });
            root.AddComponent<SlimeEffects>().Configure(_motor, _dust);

            _motor.Stepped += HandleStep;
            root.SetActive(true);
        }

        private static SlimeSkin Skin(string prefix)
        {
            var pivot = new Vector2(0.5f, 4f / 112f);
            SlimeSkin skin = ScriptableObject.CreateInstance<SlimeSkin>();
            skin.idle = Strip(prefix, "idle", 1, pivot, 1f, true);
            skin.run = Strip(prefix, "run", 2, pivot, 8f, true);
            skin.rise = Strip(prefix, "rise", 1, pivot, 1f, false);
            skin.fall = Strip(prefix, "fall", 1, pivot, 1f, false);
            skin.land = Strip(prefix, "land", 2, pivot, 16f, false);
            skin.wall = Strip(prefix, "wall", 1, pivot, 1f, false);
            skin.eyes = Art.Load("eyes", 128f, pivot);
            return skin;
        }

        private static SlimeClip Strip(string prefix, string state, int count, Vector2 pivot, float fps, bool loop)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++) frames[i] = Art.Load(prefix + "_" + state + "_" + i, 128f, pivot);
            return new SlimeClip { frames = frames, framesPerSecond = fps, loop = loop };
        }

        private void BuildCamera(Transform slime)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera view = go.AddComponent<Camera>();
            view.orthographic = true;
            view.orthographicSize = ViewHalfHeight;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.white;
            go.AddComponent<AudioListener>();

            _rig = go.AddComponent<CameraRig>();
            _rig.Configure(view, slime);
        }

        private void LoadLevel(int index)
        {
            _levelIndex = index;
            _world = new GameWorld(new Level(Levels.All[index]));
            _tipSpots = Tips.Find(_world.Level);
            _motor.Load(_world);
            _view.Show(_world);
            _rig.SetBounds(_world.Level.Width, _world.Level.Height);
            _dust.Clear();
            _splat.Clear();
            _sparkle.Clear();
            ShowSlime(true);
            UpdateStatus();
        }

        private void SetScreen(MenuScreen screen, int argument = 0)
        {
            _screen = screen;
            _input.Flush();
            _selectAt = 0f;
            Time.timeScale = screen == MenuScreen.None ? 1f : 0f;

            if (screen == MenuScreen.None)
            {
                _menus.Hide();
                return;
            }

            bool results = screen == MenuScreen.LevelComplete || screen == MenuScreen.Won;
            _menus.Show(screen, argument, screen == MenuScreen.Won ? _runCoins : _world.CoinsTaken,
                screen == MenuScreen.Won ? _runTotal : _world.Coins.Length, _runDeaths);

            // Delay keyboard focus where a held jump or confirm key could dismiss the screen at once.
            if (screen == MenuScreen.Tip || results) _selectAt = Time.unscaledTime + TipKeyDelay;
            else _menus.SelectFirst();
        }

        public void NewGame()
        {
            _runCoins = _runTotal = _runDeaths = 0;
            PlayLevel(0);
        }

        public void PlayLevel(int index)
        {
            _audio.Play(Sfx.Click);
            if (index == 0) _runCoins = _runTotal = _runDeaths = 0;
            LoadLevel(index);
            _audio.PlayMusic(index + 1);
            SetScreen(MenuScreen.None);
            if (index == 0) TryTip((int)TipId.Move);
        }

        public void Resume()
        {
            _audio.Play(Sfx.Click);
            SetScreen(MenuScreen.None);
        }

        public void Restart()
        {
            _audio.Play(Sfx.Click);
            LoadLevel(_levelIndex);
            SetScreen(MenuScreen.None);
        }

        public void ToMainMenu()
        {
            LoadLevel(0);
            _audio.PlayMusic(0);
            SetScreen(MenuScreen.Main);
        }

        public void Open(MenuScreen screen)
        {
            _audio.Play(Sfx.Switch);
            _returnTo = _screen;
            SetScreen(screen);
        }

        public void Back()
        {
            _audio.Play(Sfx.Switch);
            _save.Save();
            SetScreen(_returnTo == MenuScreen.Pause ? MenuScreen.Pause : MenuScreen.Main);
        }

        public void Quit()
        {
            _save.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void SettingsChanged()
        {
            // Written to disk on Back and on quit, not on every slider movement.
            ApplySettings();
        }

        private void OnApplicationQuit() => _save.Save();

        public void ResetProgress() => _save.ResetProgress();

        private void ApplySettings()
        {
            _audio.SetVolumes(_save.Music, _save.Sfx);
            _visual.SetSkin(_save.Skin);
            if (UnityEngine.Screen.fullScreen != _save.Fullscreen) UnityEngine.Screen.fullScreen = _save.Fullscreen;
        }

        private void TryTip(int id)
        {
            if (!_save.ShowTips || id < 0 || (_save.SeenTips & (1 << id)) != 0) return;
            _save.SeenTips |= 1 << id;
            _save.Save();
            _audio.Play(Sfx.Tip, 0.8f, 0f);
            SetScreen(MenuScreen.Tip, id);
        }

        private void Update()
        {
            if (_selectAt > 0f && Time.unscaledTime >= _selectAt)
            {
                _selectAt = 0f;
                _menus.SelectFirst();
            }

            if (_input.ConsumeSwapPressed() && _screen == MenuScreen.None)
            {
                _save.Skin = 1 - _save.Skin;
                _visual.SetSkin(_save.Skin);
                _audio.Play(Sfx.Switch);
            }

            bool pause = _input.ConsumePausePressed();
            bool restart = _input.ConsumeRestartPressed();

            if (_screen != MenuScreen.None)
            {
                // A click on empty space clears the selection; give the keyboard one back.
                if (_selectAt <= 0f && EventSystem.current.currentSelectedGameObject == null) _menus.SelectFirst();
                if (!pause) return;
                if (_screen == MenuScreen.Pause || _screen == MenuScreen.Tip) Resume();
                else if (_screen == MenuScreen.Settings || _screen == MenuScreen.Guide ||
                         _screen == MenuScreen.LevelSelect) Back();
                return;
            }

            if (pause) { _audio.Play(Sfx.Switch); SetScreen(MenuScreen.Pause); return; }
            if (restart) { Restart(); return; }
            if (_world.Dead) return;

            if (_save.ShowTips) TryTip(Tips.Due(_tipSpots, _world.X, _world.Y, _save.SeenTips));
            Footsteps();
        }

        private void Footsteps()
        {
            if (_motor.State != SlimeState.Run) { _stepTimer = 0f; return; }
            _stepTimer -= Time.deltaTime;
            if (_stepTimer > 0f) return;
            _stepTimer = StepInterval;
            bool ice = _world.Level.SurfaceAt((int)_world.X, (int)(_world.Y - 0.1f)) == SurfaceKind.Slippery;
            _audio.Play(ice ? Sfx.IceStep : Sfx.Step, 0.35f, 0.15f);
        }

        private void HandleStep(WorldEvents events)
        {
            var at = new Vector2(_world.EventX, _world.EventY);

            if ((events & WorldEvents.Spring) != 0) _audio.Play(Sfx.Spring);
            else if ((events & WorldEvents.Jumped) != 0) _audio.Play(Sfx.Jump, 0.7f, 0.1f);

            if ((events & WorldEvents.Landed) != 0 && _world.ImpactSpeed > 3f)
            {
                bool hard = _world.ImpactSpeed > 16f;
                _audio.Play(hard ? Sfx.Thud : Sfx.Land, Mathf.Clamp01(_world.ImpactSpeed / 14f), 0.1f);
                if (hard) Shake(0.15f);
            }
            if ((events & WorldEvents.Coin) != 0)
            {
                _audio.Play(Sfx.Coin, 0.7f);
                Burst(_sparkle, at, 6, 2.5f, 0.4f);
                UpdateStatus();
            }
            if ((events & WorldEvents.Checkpoint) != 0)
            {
                _audio.Play(Sfx.Checkpoint);
                Burst(_sparkle, at, 14, 3f, 0.6f);
            }
            if ((events & WorldEvents.Stomped) != 0)
            {
                _audio.Play(Sfx.Stomp);
                Burst(_dust, at, 12, 3f, 0.4f);
                Shake(0.12f);
            }
            if ((events & WorldEvents.Died) != 0)
            {
                _audio.Play(Sfx.Hurt);
                _audio.Play(Sfx.Death, 0.5f);
                Burst(_splat, at, 24, 5f, 0.7f);
                Shake(0.35f);
                ShowSlime(false);
                UpdateStatus();
            }
            if ((events & WorldEvents.Respawned) != 0)
            {
                ShowSlime(true);
                Burst(_splat, new Vector2(_world.X, _world.Y + 0.3f), 10, 2f, 0.4f);
            }
            if ((events & WorldEvents.Finished) != 0) FinishLevel();
        }

        private void FinishLevel()
        {
            _runCoins += _world.CoinsTaken;
            _runTotal += _world.Coins.Length;
            _runDeaths += _world.Deaths;
            _save.Progress.Complete(_levelIndex, _world.CoinsTaken);
            _save.Save();

            bool last = _levelIndex + 1 >= Levels.All.Length;
            _audio.Play(last ? Sfx.Win : Sfx.Complete, 1f, 0f);
            SetScreen(last ? MenuScreen.Won : MenuScreen.LevelComplete, _levelIndex);
        }

        private void Shake(float amount)
        {
            if (_save.Shake) _rig.Shake(amount);
        }

        private void ShowSlime(bool visible)
        {
            _body.enabled = visible;
            _eyes.enabled = visible;
        }

        private static void Burst(SlimeParticlePool pool, Vector2 at, int count, float speed, float lifetime)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value) * Mathf.PI * 2f / count;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                pool.Emit(at, direction * (speed * (0.5f + Random.value * 0.5f)), lifetime);
            }
        }

        private void UpdateStatus() =>
            _menus.SetStatus(_levelIndex, _world.CoinsTaken, _world.Coins.Length, _world.Deaths);
    }
}
