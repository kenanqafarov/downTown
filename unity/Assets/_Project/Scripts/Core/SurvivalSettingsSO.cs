using UnityEngine;

namespace DistopiaGames.Stillness.Core
{
    /// <summary>
    /// Centralized tuning parameters for player survival, physics, and stalker AI.
    /// </summary>
    [CreateAssetMenu(fileName = "SurvivalSettings", menuName = "Distopia Games/Survival Settings")]
    public class SurvivalSettingsSO : ScriptableObject
    {
        [Header("Player Movement & Surface Friction")]
        public float walkSpeed = 3.8f;
        public float sprintSpeed = 6.5f;
        public float crouchSpeed = 2.1f;
        public float deepSnowMultiplier = 0.72f;
        public float iceSlideDamping = 1.6f;
        public float normalAcceleration = 14f;
        public float normalDeceleration = 11f;

        [Header("Cold Survival")]
        public float maxBodyTemp = 37.0f;
        public float minBodyTemp = 32.0f;
        public float coldDrainPerSec = 0.06f;
        public float shelterWarmPerSec = 0.25f;
        public float shiverThresholdTemp = 35.0f;

        [Header("Physics Interaction")]
        public float interactDistance = 2.6f;
        public float holdDistance = 1.8f;
        public float holdSpringForce = 28f;
        public float maxCarryWeightKg = 25f;

        [Header("Stalker AI")]
        public float patrolSpeed = 2.0f;
        public float chaseSpeed = 4.6f;
        public float visionRangeFog = 22f;
        public float visionAngleDeg = 85f;
        public float hearingRange = 16f;
        public float loseTrackTime = 8f;
    }
}
