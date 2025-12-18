using UnityEngine;

namespace PlayableApiSample
{
    [CreateAssetMenu(
        fileName = "LocomotionSettings",
        menuName = "PlayableApiSample/Locomotion Settings",
        order = 0)]
    public class LocomotionSettings : ScriptableObject
    {
        [Header("Clips")]
        public AnimationClip IdleClip;
        public AnimationClip WalkClip;
        public AnimationClip RunClip;

        [Header("Blend Curves")]
        public AnimationCurve IdleBlendCurve;
        public AnimationCurve WalkRunBlendCurve;

        [Header("Speed Thresholds")]
        public float WalkThreshold = 0.1f;
        public float RunThreshold = 4.0f;

        [Header("Cross Fade Durations")]
        [Tooltip("Idle -> Walk / Idle -> Run")]
        public float IdleToMoveDuration = 0.5f;

        [Tooltip("Walk / Run -> Idle")]
        public float MoveToIdleDuration = 0.5f;

        [Tooltip("Walk -> Run")]
        public float WalkToRunDuration = 0.6f;

        [Tooltip("Run -> Walk")]
        public float RunToWalkDuration = 0.6f;
    }
}