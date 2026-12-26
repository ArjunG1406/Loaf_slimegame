using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>
    /// Draws one GameWorld. Objects are created on Show and destroyed on the next Show;
    /// the per-frame refresh allocates nothing.
    /// </summary>
    public sealed class LevelView : MonoBehaviour
    {
        private const float TilePixels = 64f;
        private static readonly Color StickyTint = new Color(0.7f, 0.45f, 1f, 1f);

        private Sprite _grassTop, _grass, _iceTop, _ice, _stickyTop, _sticky, _spikes, _lava;
        private Sprite _coin, _coinSide, _flagOff, _flagA, _flagB, _door, _doorTop;
        private Sprite _spring, _springOut, _sawA, _sawB, _enemyA, _enemyB, _enemyFlat, _background, _arrow;

        private GameWorld _world;
        private Transform _root;
        private SpriteRenderer[] _coins, _checkpoints, _springs, _enemies, _saws;

        // Lazy rather than Awake, so the editor preview can call Show outside play mode.
        private void LoadArt()
        {
            if (_grass != null) return;
            _grassTop = Tile("grass_block_top");
            _grass = Tile("grass_block_center");
            _iceTop = Tile("snow_block_top");
            _ice = Tile("snow_block_center");
            _stickyTop = Tile("purple_block_top");
            _sticky = Tile("purple_block_center");
            _spikes = Tile("spikes");
            _lava = Tile("lava_top");
            _coin = Item("coin_gold");
            _coinSide = Item("coin_gold_side");
            _flagOff = Item("flag_off");
            _flagA = Item("flag_green_a");
            _flagB = Item("flag_green_b");
            _door = Item("door_closed");
            _doorTop = Item("door_closed_top");
            _spring = Item("spring");
            _springOut = Item("spring_out");
            _sawA = Item("saw_a");
            _sawB = Item("saw_b");
            _enemyA = Item("slime_fire_walk_a");
            _enemyB = Item("slime_fire_walk_b");
            _enemyFlat = Item("slime_fire_flat");
            _background = Art.Load("background", 32f, Vector2.zero);
            _arrow = Art.Load("climb_arrow", 64f, Art.Center);
        }

        private static Sprite Tile(string name) => Art.Load(name, TilePixels, Vector2.zero);
        private static Sprite Item(string name) => Art.Load(name, TilePixels, Art.Bottom);

        public void Show(GameWorld world)
        {
            LoadArt();
            _world = world;
            if (_root != null)
            {
                if (Application.isPlaying) Destroy(_root.gameObject);
                else DestroyImmediate(_root.gameObject);
            }
            _root = new GameObject("Level").transform;
            _root.SetParent(transform, false);

            Level level = world.Level;
            const float backdrop = 8f;
            // One row of hills; the camera clear colour continues the sky above it.
            for (float x = -2f * backdrop; x < level.Width + 2f * backdrop; x += backdrop)
                Art.Spawn("Backdrop", _root, _background, new Vector2(x, 0f), -20);

            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
            {
                Sprite sprite = TileSprite(level, x, y);
                if (sprite == null) continue;
                SpriteRenderer tile = Art.Spawn("Tile", _root, sprite, new Vector2(x, y), 0);
                if (level[x, y] != 'S') continue;
                tile.color = StickyTint;
                // Climb arrows up the open face of a sticky wall.
                if (y % 2 == 0 && !level.Solid(x - 1, y)) Art.Spawn("Arrow", _root, _arrow, new Vector2(x - 0.4f, y + 0.5f), 1);
            }

            // Extend the floor downwards so the camera never shows a floating level.
            for (int x = 0; x < level.Width; x++)
                if (level[x, 0] == '#' || level[x, 0] == '~')
                    for (int y = -1; y >= -4; y--) Art.Spawn("Fill", _root, _grass, new Vector2(x, y), 0);

            Vector2 exit = new Vector2(world.Exit.X, world.Exit.Y);
            Art.Spawn("Door", _root, _door, exit, 1);
            Art.Spawn("DoorTop", _root, _doorTop, exit + Vector2.up, 1);

            _coins = Pool("Coin", world.Coins.Length, _coin, 2);
            _checkpoints = Pool("Flag", world.Checkpoints.Length, _flagOff, 1);
            _springs = Pool("Spring", world.Springs.Length, _spring, 2);
            _enemies = Pool("Enemy", world.Enemies.Length, _enemyA, 3);
            _saws = Pool("Saw", world.Saws.Length, _sawA, 3);
            Refresh();
        }

        private Sprite TileSprite(Level level, int x, int y)
        {
            char c = level[x, y];
            bool top = !Level.IsSolidTile(level[x, y + 1]);
            switch (c)
            {
                case '#': return top ? _grassTop : _grass;
                case 'I': return top ? _iceTop : _ice;
                case 'S': return top ? _stickyTop : _sticky;
                case '^': return _spikes;
                case '~': return _lava;
                default: return null;
            }
        }

        private SpriteRenderer[] Pool(string name, int count, Sprite sprite, int order)
        {
            var renderers = new SpriteRenderer[count];
            for (int i = 0; i < count; i++) renderers[i] = Art.Spawn(name, _root, sprite, Vector2.zero, order);
            return renderers;
        }

        private void Update()
        {
            if (_world != null) Refresh();
        }

        private void Refresh()
        {
            float time = Time.time;
            bool altFrame = (int)(time * 6f) % 2 == 0;

            for (int i = 0; i < _coins.Length; i++)
            {
                Item coin = _world.Coins[i];
                _coins[i].enabled = coin.Active;
                _coins[i].sprite = (int)(time * 4f + i) % 4 == 0 ? _coinSide : _coin;
                _coins[i].transform.localPosition = new Vector3(coin.X, coin.Y + Mathf.Sin(time * 3f + i) * 0.08f);
            }

            for (int i = 0; i < _checkpoints.Length; i++)
            {
                Item flag = _world.Checkpoints[i];
                _checkpoints[i].sprite = flag.Active ? _flagOff : altFrame ? _flagA : _flagB;
                _checkpoints[i].transform.localPosition = new Vector3(flag.X, flag.Y);
            }

            for (int i = 0; i < _springs.Length; i++)
            {
                Item spring = _world.Springs[i];
                bool fired = Mathf.Abs(_world.X - spring.X) < 0.8f && _world.VelocityY > 8f;
                _springs[i].sprite = fired ? _springOut : _spring;
                _springs[i].transform.localPosition = new Vector3(spring.X, spring.Y);
            }

            for (int i = 0; i < _enemies.Length; i++)
            {
                Mover enemy = _world.Enemies[i];
                _enemies[i].enabled = enemy.Alive || enemy.DeadTime < 0.5f;
                _enemies[i].sprite = !enemy.Alive ? _enemyFlat : altFrame ? _enemyA : _enemyB;
                _enemies[i].flipX = enemy.Direction > 0f;
                _enemies[i].transform.localPosition = new Vector3(enemy.X, enemy.Y);
            }

            for (int i = 0; i < _saws.Length; i++)
            {
                _saws[i].sprite = altFrame ? _sawA : _sawB;
                _saws[i].transform.localPosition = new Vector3(_world.Saws[i].X, _world.Saws[i].Y);
            }
        }
    }
}
