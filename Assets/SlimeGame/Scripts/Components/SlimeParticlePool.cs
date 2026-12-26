using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>
    /// Fixed-size ring of sprite particles for dust and drips. All objects are created in Awake;
    /// when full, the oldest particle is reused. Update is O(capacity).
    /// </summary>
    public sealed class SlimeParticlePool : MonoBehaviour
    {
        private struct Particle
        {
            public Vector2 position;
            public Vector2 velocity;
            public float age;
            public float lifetime;
        }

        [SerializeField] private Sprite sprite;
        [SerializeField] private Color color = new Color(0.075f, 0.063f, 0.063f, 1f);
        [SerializeField, Range(4, 128)] private int capacity = 32;
        [SerializeField] private float size = 0.08f;
        [SerializeField] private float gravity = 12f;
        [SerializeField] private int sortingOrder = 5;

        private Particle[] _particles;
        private SpriteRenderer[] _renderers;
        private int _cursor;

        /// <summary>Call while the object is inactive; Awake builds the pool from these values.</summary>
        public void Configure(Sprite value, Color tint, float worldSize, float fallAcceleration, int count, int order)
        {
            sprite = value;
            color = tint;
            size = worldSize;
            gravity = fallAcceleration;
            capacity = count;
            sortingOrder = order;
        }

        public void Clear()
        {
            for (int i = 0; i < _renderers.Length; i++) _renderers[i].enabled = false;
        }

        private void Awake()
        {
            _particles = new Particle[capacity];
            _renderers = new SpriteRenderer[capacity];
            for (int i = 0; i < capacity; i++)
            {
                var item = new GameObject("SlimeParticle");
                item.transform.SetParent(transform, false);
                item.transform.localScale = new Vector3(size, size, 1f);
                SpriteRenderer itemRenderer = item.AddComponent<SpriteRenderer>();
                itemRenderer.sprite = sprite;
                itemRenderer.sortingOrder = sortingOrder;
                itemRenderer.enabled = false;
                _renderers[i] = itemRenderer;
            }
        }

        public void Emit(Vector2 position, Vector2 velocity, float lifetime)
        {
            _particles[_cursor] = new Particle
            {
                position = position,
                velocity = velocity,
                lifetime = lifetime
            };
            _renderers[_cursor].transform.position = position;
            _renderers[_cursor].color = color;
            _renderers[_cursor].enabled = true;
            _cursor = (_cursor + 1) % _particles.Length;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < _particles.Length; i++)
            {
                if (!_renderers[i].enabled) continue;

                Particle particle = _particles[i];
                particle.age += dt;
                if (particle.age >= particle.lifetime)
                {
                    _renderers[i].enabled = false;
                    continue;
                }

                particle.velocity.y -= gravity * dt;
                particle.position += particle.velocity * dt;
                _particles[i] = particle;

                Color faded = color;
                faded.a *= 1f - particle.age / particle.lifetime;
                _renderers[i].color = faded;
                _renderers[i].transform.position = particle.position;
            }
        }
    }
}
