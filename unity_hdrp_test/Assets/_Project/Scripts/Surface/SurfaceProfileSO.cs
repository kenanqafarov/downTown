using System;
using UnityEngine;

namespace DistopiaGames.Stillness.Surface
{
    public enum SurfaceType
    {
        SnowFresh,
        SnowPacked,
        Ice,
        DirtMud,
        Gravel
    }

    [Serializable]
    public struct SurfaceEntry
    {
        public SurfaceType surfaceType;
        public PhysicsMaterial physicsMaterial;
        [Range(0.4f, 1.2f)] public float playerSpeedMultiplier;
        [Range(0f, 1f)] public float slipChancePerSec;
        [Range(0.1f, 1.5f)] public float tireForwardStiffness;
        [Range(0.1f, 1.5f)] public float tireSidewaysStiffness;
        [Range(0f, 1f)] public float vibrationIntensity;
        [Range(0.1f, 1.5f)] public float footstepVolume;
        [Range(80f, 1200f)] public float footstepBaseFreq;
    }

    [CreateAssetMenu(fileName = "SurfaceProfile", menuName = "Stillness/Surface Profile")]
    public class SurfaceProfileSO : ScriptableObject
    {
        public SurfaceEntry[] entries = new SurfaceEntry[]
        {
            new SurfaceEntry
            {
                surfaceType = SurfaceType.SnowFresh,
                playerSpeedMultiplier = 0.85f,
                slipChancePerSec = 0.0f,
                tireForwardStiffness = 0.62f,
                tireSidewaysStiffness = 0.50f,
                vibrationIntensity = 0.25f,
                footstepVolume = 0.65f,
                footstepBaseFreq = 320f
            },
            new SurfaceEntry
            {
                surfaceType = SurfaceType.SnowPacked,
                playerSpeedMultiplier = 1.0f,
                slipChancePerSec = 0.04f,
                tireForwardStiffness = 0.82f,
                tireSidewaysStiffness = 0.72f,
                vibrationIntensity = 0.18f,
                footstepVolume = 0.42f,
                footstepBaseFreq = 180f
            },
            new SurfaceEntry
            {
                surfaceType = SurfaceType.Ice,
                playerSpeedMultiplier = 0.92f,
                slipChancePerSec = 0.40f,
                tireForwardStiffness = 0.26f,
                tireSidewaysStiffness = 0.20f,
                vibrationIntensity = 0.45f,
                footstepVolume = 0.72f,
                footstepBaseFreq = 780f
            },
            new SurfaceEntry
            {
                surfaceType = SurfaceType.DirtMud,
                playerSpeedMultiplier = 0.88f,
                slipChancePerSec = 0.05f,
                tireForwardStiffness = 0.76f,
                tireSidewaysStiffness = 0.70f,
                vibrationIntensity = 0.35f,
                footstepVolume = 0.55f,
                footstepBaseFreq = 140f
            },
            new SurfaceEntry
            {
                surfaceType = SurfaceType.Gravel,
                playerSpeedMultiplier = 1.0f,
                slipChancePerSec = 0.0f,
                tireForwardStiffness = 1.02f,
                tireSidewaysStiffness = 0.96f,
                vibrationIntensity = 0.55f,
                footstepVolume = 0.68f,
                footstepBaseFreq = 520f
            }
        };

        public SurfaceEntry GetEntry(SurfaceType type)
        {
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].surfaceType == type)
                        return entries[i];
                }
            }
            return new SurfaceEntry
            {
                surfaceType = type,
                playerSpeedMultiplier = 1f,
                tireForwardStiffness = 0.8f,
                tireSidewaysStiffness = 0.75f,
                footstepVolume = 0.5f,
                footstepBaseFreq = 260f
            };
        }
    }
}
