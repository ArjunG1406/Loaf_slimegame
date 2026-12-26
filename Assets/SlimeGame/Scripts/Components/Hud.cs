using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Camera-space text and a dimming panel. Strings are built only when a value changes.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private TextMesh _status;
        private TextMesh _message;
        private SpriteRenderer _panel;

        /// <summary>Attach to the camera object before calling.</summary>
        public void Build(float halfHeight, float halfWidth)
        {
            _status = Text("Status", new Vector3(-halfWidth + 0.3f, halfHeight - 0.2f, 10f), TextAnchor.UpperLeft);
            // Dark text for the light sky.
            _status.color = new Color(0.12f, 0.1f, 0.18f, 1f);
            _message = Text("Message", new Vector3(0f, 0f, 10f), TextAnchor.MiddleCenter);
            _panel = Art.Spawn("Panel", transform, Art.Unit("panel", Art.Center), Vector2.zero, 90);
            _panel.transform.localPosition = new Vector3(0f, 0f, 10f);
            _panel.transform.localScale = new Vector3(halfWidth * 2f, halfHeight * 2f, 1f);
            _panel.color = new Color(0.08f, 0.1f, 0.16f, 0.85f);
            _panel.enabled = false;
        }

        public void SetStatus(int level, string name, int coins, int total, int deaths) =>
            _status.text = $"Level {level}: {name}    Coins {coins}/{total}    Deaths {deaths}";

        public void ShowMessage(string value)
        {
            _message.text = value;
            _panel.enabled = true;
        }

        public void HideMessage()
        {
            _message.text = string.Empty;
            _panel.enabled = false;
        }

        private TextMesh Text(string name, Vector3 position, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            TextMesh text = go.AddComponent<TextMesh>();
#if UNITY_2022_2_OR_NEWER
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#else
            Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
#endif
            text.font = font;
            text.fontSize = 64;
            text.characterSize = 0.06f;
            text.anchor = anchor;
            text.alignment = TextAlignment.Center;
            MeshRenderer mesh = go.GetComponent<MeshRenderer>();
            mesh.sharedMaterial = font.material;
            mesh.sortingOrder = 100;
            return text;
        }
    }
}
