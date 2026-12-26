using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Loads pack art from Resources. Call during loading only; it allocates.</summary>
    public static class Art
    {
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        public static Sprite Load(string name, float pixelsPerUnit, Vector2 pivot)
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/" + name);
            if (texture == null)
            {
                Debug.LogError("Missing art: " + name);
                return null;
            }
            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), pivot,
                pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A sprite exactly one world unit wide.</summary>
        public static Sprite Unit(string name, Vector2 pivot)
        {
            Texture2D texture = Resources.Load<Texture2D>("Art/" + name);
            return Load(name, texture != null ? texture.width : 1f, pivot);
        }

        public static SpriteRenderer Spawn(string name, Transform parent, Sprite sprite, Vector2 position, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
