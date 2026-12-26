using System;
using System.Collections.Generic;

namespace SlimeMechanics
{
    [Flags]
    public enum WorldEvents
    {
        None = 0,
        Jumped = 1,
        Landed = 2,
        Coin = 4,
        Checkpoint = 8,
        Died = 16,
        Respawned = 32,
        Stomped = 64,
        Spring = 128,
        Finished = 256
    }

    public struct Item
    {
        public float X;
        public float Y;
        public bool Active;
    }

    public struct Mover
    {
        public float X;
        public float Y;
        public float HomeX;
        public float Direction;
        public float DeadTime;
        public bool Alive;
    }

    /// <summary>
    /// The whole game simulation: tile collision, hazards, pickups and respawn. No engine types,
    /// so it runs in tests. Tick allocates nothing. Cost per tick is O(items in the level).
    /// </summary>
    public sealed class GameWorld
    {
        public const float HalfWidth = 0.45f;
        public const float Height = 0.6f;

        private const float Skin = 0.001f;
        private const float ContactDistance = 0.04f;
        private const float SpringSpeed = 17f;
        private const float StompSpeed = 10f;
        private const float RespawnDelay = 0.8f;
        private const float EnemySpeed = 1.5f;
        private const float SawRange = 2f;

        private SlimeMotorCore _motor = new SlimeMotorCore();
        private float _checkpointX;
        private float _checkpointY;
        private float _deadLeft;
        private float _time;

        public Level Level { get; }
        public float X { get; private set; }
        public float Y { get; private set; }
        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public SlimeMotorCore Motor => _motor;
        public bool Dead => _deadLeft > 0f;
        public bool Finished { get; private set; }
        public int CoinsTaken { get; private set; }
        public int Deaths { get; private set; }
        public float ImpactSpeed => _motor.ImpactSpeed;
        public float EventX { get; private set; }
        public float EventY { get; private set; }

        /// <summary>Set by the level solver to judge the static layout only.</summary>
        public bool IgnoreMovers { get; set; }

        public Item[] Coins { get; }
        public Item[] Checkpoints { get; }
        public Item[] Springs { get; }
        public Item Exit { get; }
        public Mover[] Enemies { get; }
        public Mover[] Saws { get; }

        public GameWorld(Level level)
        {
            Level = level;
            var coins = new List<Item>();
            var checkpoints = new List<Item>();
            var springs = new List<Item>();
            var enemies = new List<Mover>();
            var saws = new List<Mover>();

            for (int y = 0; y < level.Height; y++)
            for (int x = 0; x < level.Width; x++)
            {
                var item = new Item { X = x + 0.5f, Y = y, Active = true };
                var mover = new Mover { X = x + 0.5f, Y = y, HomeX = x + 0.5f, Direction = -1f, Alive = true };
                switch (level[x, y])
                {
                    case 'P': X = _checkpointX = item.X; Y = _checkpointY = y; break;
                    case 'o': coins.Add(item); break;
                    case 'C': checkpoints.Add(item); break;
                    case 'J': springs.Add(item); break;
                    case 'E': Exit = item; break;
                    case 'e': enemies.Add(mover); break;
                    case 'W': saws.Add(mover); break;
                }
            }

            Coins = coins.ToArray();
            Checkpoints = checkpoints.ToArray();
            Springs = springs.ToArray();
            Enemies = enemies.ToArray();
            Saws = saws.ToArray();
        }

        private GameWorld(GameWorld source)
        {
            Level = source.Level;
            _motor = source._motor.Clone();
            _checkpointX = source._checkpointX;
            _checkpointY = source._checkpointY;
            _deadLeft = source._deadLeft;
            _time = source._time;
            X = source.X;
            Y = source.Y;
            VelocityX = source.VelocityX;
            VelocityY = source.VelocityY;
            Finished = source.Finished;
            Deaths = source.Deaths;
            IgnoreMovers = source.IgnoreMovers;
            Exit = source.Exit;
            Coins = (Item[])source.Coins.Clone();
            Checkpoints = (Item[])source.Checkpoints.Clone();
            Springs = source.Springs;
            Enemies = (Mover[])source.Enemies.Clone();
            Saws = (Mover[])source.Saws.Clone();
        }

        public GameWorld Clone() => new GameWorld(this);

        public WorldEvents Tick(float dt, in SlimeInputFrame input, in MotorSettings settings)
        {
            if (Finished) return WorldEvents.None;

            _time += dt;
            TickMovers(dt);

            if (_deadLeft > 0f)
            {
                _deadLeft -= dt;
                if (_deadLeft > 0f) return WorldEvents.None;
                Respawn();
                return WorldEvents.Respawned;
            }

            var events = WorldEvents.None;
            SlimeEvents motion = _motor.Step(dt, input, ProbeContacts(), VelocityX, VelocityY, settings);
            VelocityX = _motor.VelocityX;
            VelocityY = _motor.VelocityY;
            if ((motion & (SlimeEvents.Jumped | SlimeEvents.WallJumped)) != 0) events |= WorldEvents.Jumped;
            if ((motion & SlimeEvents.Landed) != 0) events |= WorldEvents.Landed;

            MoveHorizontal(VelocityX * dt);
            MoveVertical(VelocityY * dt);

            events |= TouchItems();
            if (Y < -2f || TouchesHazardTile() || (!IgnoreMovers && TouchMovers(ref events))) events |= Die();
            return events;
        }

        private SlimeContacts ProbeContacts()
        {
            float below = Y - ContactDistance;
            bool grounded = Overlaps(X - HalfWidth, below, X + HalfWidth, Y - Skin);
            SurfaceKind ground = SurfaceKind.Normal;
            if (grounded)
            {
                int row = Floor(below);
                int column = Level.Solid(Floor(X), row) ? Floor(X)
                    : Level.Solid(Floor(X - HalfWidth + Skin), row) ? Floor(X - HalfWidth + Skin)
                    : Floor(X + HalfWidth - Skin);
                ground = Level.SurfaceAt(column, row);
            }

            int wall = 0;
            float side = HalfWidth + ContactDistance;
            if (Overlaps(X + HalfWidth + Skin, Y + 0.1f, X + side, Y + Height - 0.1f)) wall = 1;
            else if (Overlaps(X - side, Y + 0.1f, X - HalfWidth - Skin, Y + Height - 0.1f)) wall = -1;

            SurfaceKind wallKind = wall == 0
                ? SurfaceKind.Normal
                : Level.SurfaceAt(Floor(X + wall * side), Floor(Y + Height * 0.5f));
            return new SlimeContacts(grounded, ground, wall, wallKind);
        }

        // One tick moves less than one tile (maxFallSpeed * dt < 1), so a single overlap test is enough.
        private void MoveHorizontal(float delta)
        {
            float x = X + delta;
            if (Overlaps(x - HalfWidth, Y + Skin, x + HalfWidth, Y + Height - Skin))
            {
                x = delta > 0f ? Floor(x + HalfWidth) - HalfWidth - Skin : Floor(x - HalfWidth) + 1 + HalfWidth + Skin;
                VelocityX = 0f;
            }
            X = x;
        }

        private void MoveVertical(float delta)
        {
            float y = Y + delta;
            if (Overlaps(X - HalfWidth + Skin, y, X + HalfWidth - Skin, y + Height))
            {
                y = delta < 0f ? Floor(y) + 1 : Floor(y + Height) - Height - Skin;
                VelocityY = 0f;
            }
            Y = y;
        }

        private bool Overlaps(float left, float bottom, float right, float top)
        {
            int x1 = Floor(right), y1 = Floor(top);
            for (int y = Floor(bottom); y <= y1; y++)
            for (int x = Floor(left); x <= x1; x++)
                if (Level.Solid(x, y)) return true;
            return false;
        }

        private bool TouchesHazardTile()
        {
            int x1 = Floor(X + HalfWidth - 0.1f), y1 = Floor(Y + Height * 0.5f);
            for (int y = Floor(Y); y <= y1; y++)
            for (int x = Floor(X - HalfWidth + 0.1f); x <= x1; x++)
            {
                char c = Level[x, y];
                // Spikes and lava fill only the lower part of their tile.
                if ((c == '^' || c == '~') && Y < y + 0.4f) return true;
            }
            return false;
        }

        private bool Near(float x, float y, float halfWidth, float height) =>
            Math.Abs(X - x) < HalfWidth + halfWidth && Y < y + height && Y + Height > y;

        private WorldEvents TouchItems()
        {
            var events = WorldEvents.None;
            for (int i = 0; i < Coins.Length; i++)
            {
                if (!Coins[i].Active || !Near(Coins[i].X, Coins[i].Y + 0.2f, 0.25f, 0.6f)) continue;
                Coins[i].Active = false;
                CoinsTaken++;
                Mark(Coins[i].X, Coins[i].Y + 0.5f);
                events |= WorldEvents.Coin;
            }

            for (int i = 0; i < Checkpoints.Length; i++)
            {
                if (!Checkpoints[i].Active || !Near(Checkpoints[i].X, Checkpoints[i].Y, 0.3f, 1f)) continue;
                Checkpoints[i].Active = false;
                _checkpointX = Checkpoints[i].X;
                _checkpointY = Checkpoints[i].Y;
                Mark(_checkpointX, _checkpointY + 0.8f);
                events |= WorldEvents.Checkpoint;
            }

            for (int i = 0; i < Springs.Length; i++)
            {
                if (VelocityY > 0f || !Near(Springs[i].X, Springs[i].Y, 0.3f, 0.4f)) continue;
                _motor.Launch(SpringSpeed);
                Mark(Springs[i].X, Springs[i].Y);
                events |= WorldEvents.Spring | WorldEvents.Jumped;
            }

            if (Near(Exit.X, Exit.Y, 0.2f, 1.2f))
            {
                Finished = true;
                events |= WorldEvents.Finished;
            }
            return events;
        }

        private void TickMovers(float dt)
        {
            if (IgnoreMovers) return;

            for (int i = 0; i < Enemies.Length; i++)
            {
                Mover enemy = Enemies[i];
                if (!enemy.Alive)
                {
                    Enemies[i].DeadTime += dt;
                    continue;
                }

                float next = enemy.X + enemy.Direction * EnemySpeed * dt;
                int ahead = Floor(next + enemy.Direction * 0.45f);
                int row = Floor(enemy.Y);
                // Turn at walls and ledges.
                if (Level.Solid(ahead, row) || !Level.Solid(ahead, row - 1)) Enemies[i].Direction = -enemy.Direction;
                else Enemies[i].X = next;
            }

            for (int i = 0; i < Saws.Length; i++)
                Saws[i].X = Saws[i].HomeX + (float)Math.Sin(_time * 1.6f + i) * SawRange;
        }

        private bool TouchMovers(ref WorldEvents events)
        {
            for (int i = 0; i < Enemies.Length; i++)
            {
                if (!Enemies[i].Alive || !Near(Enemies[i].X, Enemies[i].Y, 0.35f, 0.55f)) continue;
                if (VelocityY >= 0f || Y < Enemies[i].Y + 0.2f) return true;
                Enemies[i].Alive = false;
                _motor.Launch(StompSpeed);
                Mark(Enemies[i].X, Enemies[i].Y + 0.3f);
                events |= WorldEvents.Stomped | WorldEvents.Jumped;
            }

            for (int i = 0; i < Saws.Length; i++)
                if (Near(Saws[i].X, Saws[i].Y, 0.35f, 0.7f)) return true;
            return false;
        }

        private WorldEvents Die()
        {
            _deadLeft = RespawnDelay;
            Deaths++;
            Mark(X, Y + 0.3f);
            return WorldEvents.Died;
        }

        private void Respawn()
        {
            _deadLeft = 0f;
            _motor.Reset();
            X = _checkpointX;
            Y = _checkpointY;
            VelocityX = VelocityY = 0f;
        }

        private void Mark(float x, float y)
        {
            EventX = x;
            EventY = y;
        }

        private static int Floor(float value) => (int)Math.Floor(value);
    }
}
