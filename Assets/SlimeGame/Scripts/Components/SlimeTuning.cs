using UnityEngine;

namespace SlimeMechanics
{
    [CreateAssetMenu(menuName = "Slime/Tuning", fileName = "SlimeTuning")]
    public sealed class SlimeTuning : ScriptableObject
    {
        public MotorSettings motor = MotorSettings.Default;
        public DeformSettings deform = DeformSettings.Default;
    }
}
