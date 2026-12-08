using System;
using System.Collections.Generic;
using UnityEngine;

namespace BBWitch
{
    [Serializable]
    public class CustomAttack
    {
        public AnimationClip clip;
        [Min(0.05f)] public float speed = 1f;
        [Range(0f, 1f)] public float impact = 0.4f;
        [Range(0f, 1f)] public float recover = 0.82f;
    }

    [Serializable]
    public class CustomClip
    {
        public AnimationClip clip;
        [Min(0.05f)] public float speed = 1f;
    }

    [Serializable]
    public class BBCustomAnimations
    {
        [Tooltip("Leave a list empty to use the built-in clips. Up to 8 entries per list.")]
        public List<CustomAttack> combo = new List<CustomAttack>();
        public List<CustomAttack> heavy = new List<CustomAttack>();
        public List<CustomAttack> cast = new List<CustomAttack>();
        public List<CustomAttack> area = new List<CustomAttack>();

        [Header("Charge (hold heavy)")]
        public CustomClip chargeStart = new CustomClip();
        public CustomClip chargeLoop = new CustomClip();

        [Header("Dash")]
        public CustomClip dashForward = new CustomClip();
        public CustomClip dashBack = new CustomClip();
        public CustomClip dashLeft = new CustomClip();
        public CustomClip dashRight = new CustomClip();

        public List<CustomAttack> Attacks(AttackKind kind)
        {
            switch (kind)
            {
                case AttackKind.Combo: return combo;
                case AttackKind.Heavy: return heavy;
                case AttackKind.Cast: return cast;
                default: return area;
            }
        }

        public CustomClip Dash(MoveDirection direction)
        {
            switch (direction)
            {
                case MoveDirection.Forward: return dashForward;
                case MoveDirection.Left: return dashLeft;
                case MoveDirection.Right: return dashRight;
                default: return dashBack;
            }
        }
    }
}
