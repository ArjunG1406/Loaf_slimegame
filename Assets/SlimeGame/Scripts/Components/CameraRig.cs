using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Smooth follow, clamped to the level, with a decaying shake.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        private Camera _camera;
        private Transform _target;
        private Vector2 _focus;
        private float _width;
        private float _height;
        private float _shake;

        public void Configure(Camera view, Transform target)
        {
            _camera = view;
            _target = target;
        }

        public void SetBounds(float width, float height)
        {
            _width = width;
            _height = height;
            _focus = Clamp(_target.position);
        }

        public void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        private void LateUpdate()
        {
            float blend = 1f - Mathf.Exp(-8f * Time.deltaTime);
            _focus = Vector2.Lerp(_focus, Clamp(_target.position), blend);
            // Unscaled, so a shake still dies out if the game is paused during it.
            _shake = Mathf.Max(0f, _shake - Time.unscaledDeltaTime);
            Vector2 offset = _shake > 0f ? Random.insideUnitCircle * _shake * 0.6f : Vector2.zero;
            transform.position = new Vector3(_focus.x + offset.x, _focus.y + offset.y, -10f);
        }

        private Vector2 Clamp(Vector2 position)
        {
            float halfHeight = _camera.orthographicSize;
            float halfWidth = halfHeight * _camera.aspect;
            float x = _width <= halfWidth * 2f ? _width * 0.5f : Mathf.Clamp(position.x, halfWidth, _width - halfWidth);
            float y = Mathf.Clamp(position.y + 1f, halfHeight - 1f, Mathf.Max(halfHeight - 1f, _height - halfHeight));
            return new Vector2(x, y);
        }
    }
}
