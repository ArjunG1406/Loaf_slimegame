using System;
using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Squash-and-stretch tuning. Scale values are multipliers on the rest pose.</summary>
    [Serializable]
    public struct DeformSettings
    {
        public float stiffness;
        public float damping;
        [Tooltip("x: speed / referenceSpeed, y: fraction of maxStretch")]
        public AnimationCurve stretchByVelocity;
        public float referenceSpeed;
        public float maxStretch;
        public float takeoffStretch;
        public float wallStretch;
        public float minImpactSpeed;
        public float maxImpactSpeed;
        public float maxLandSquash;
        public float minScaleY;
        public float maxScaleY;

        public static DeformSettings Default => new DeformSettings
        {
            stiffness = 320f,
            damping = 16f,
            stretchByVelocity = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f),
            referenceSpeed = 14f,
            maxStretch = 0.3f,
            takeoffStretch = 0.3f,
            wallStretch = 0.15f,
            minImpactSpeed = 2f,
            maxImpactSpeed = 16f,
            maxLandSquash = 0.45f,
            minScaleY = 0.5f,
            maxScaleY = 1.45f
        };
    }
}
