using Unity.Profiling;
using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>
    /// Logs managed allocation per frame once, after a warmup. The counter covers the whole player
    /// loop, so editor runs include editor noise. Judge with a Development Build on device.
    /// </summary>
    public sealed class SlimeGcProbe : MonoBehaviour
    {
        [SerializeField] private int warmupFrames = 300;
        [SerializeField] private int sampleFrames = 900;

        private ProfilerRecorder _recorder;
        private int _frame;
        private int _allocatingFrames;
        private long _maxBytes;

        private void OnEnable()
        {
            _recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _frame = _allocatingFrames = 0;
            _maxBytes = 0;
        }

        private void OnDisable() => _recorder.Dispose();

        private void Update()
        {
            _frame++;
            if (_frame <= warmupFrames || !_recorder.Valid) return;

            long bytes = _recorder.LastValue;
            if (bytes > 0) _allocatingFrames++;
            if (bytes > _maxBytes) _maxBytes = bytes;

            if (_frame < warmupFrames + sampleFrames) return;
            Debug.Log($"[SlimeGcProbe] {sampleFrames} frames: {_allocatingFrames} allocated, max {_maxBytes} B.");
            enabled = false;
        }
    }
}
