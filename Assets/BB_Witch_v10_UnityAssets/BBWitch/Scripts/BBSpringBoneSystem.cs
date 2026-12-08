using System;
using System.Collections.Generic;
using UnityEngine;

namespace BBWitch
{
    [Serializable]
    public class BBSpringGroup
    {
        public string name;
        public float stiffness = 95f;
        public float damping = 8.5f;
        public float airDrag = 0.6f;
        public float gravity = 2.5f;
        [Range(1f, 180f)] public float maxAngle = 55f;
        public bool ringConstraint;
        public bool ringClosed = true;
        [Range(0.3f, 1f)] public float ringMin = 0.65f;
        [Range(1f, 3f)] public float ringMax = 1.45f;
        public List<BBSpringCollider> colliders = new List<BBSpringCollider>();
    }

    [Serializable]
    public class BBSpringChain
    {
        public int group;
        public Transform[] joints;
        public float[] particleRadius;

        [NonSerialized] internal Vector3[] p, v, prev, aPrev, aCur, aSub, aSubPrev;
        [NonSerialized] internal Quaternion[] restLocal;
    }

    [DefaultExecutionOrder(10000)]
    public class BBSpringBoneSystem : MonoBehaviour
    {
        public List<BBSpringGroup> groups = new List<BBSpringGroup>();
        public List<BBSpringChain> chains = new List<BBSpringChain>();
        [Range(30f, 480f)] public float substepRate = 120f;
        [Range(1, 4)] public int constraintIterations = 2;
        public float teleportDistance = 1.5f;
        [Range(0f, 1f)] public float weight = 1f;

        readonly List<List<int>> ringGroups = new List<List<int>>();
        readonly HashSet<BBSpringCollider> colliderSet = new HashSet<BBSpringCollider>();
        bool initialized;
        Vector3 lastRoot;

        void OnEnable() => initialized = false;

        void OnDisable() => RestoreRest();

        void Init()
        {
            ringGroups.Clear();
            for (var gi = 0; gi < groups.Count; gi++)
            {
                if (!groups[gi].ringConstraint) continue;
                var list = new List<int>();
                for (var c = 0; c < chains.Count; c++) if (chains[c].group == gi) list.Add(c);
                if (list.Count > 1) ringGroups.Add(list);
            }
            colliderSet.Clear();
            for (var c = 0; c < chains.Count; c++)
            {
                var ch = chains[c];
                var n = ch.joints.Length;
                ch.p = new Vector3[n];
                ch.v = new Vector3[n];
                ch.prev = new Vector3[n];
                ch.aPrev = new Vector3[n];
                ch.aCur = new Vector3[n];
                ch.aSub = new Vector3[n];
                ch.aSubPrev = new Vector3[n];
                ch.restLocal = new Quaternion[n];
                for (var i = 0; i < n; i++) ch.restLocal[i] = ch.joints[i].localRotation;
                if (ch.particleRadius == null || ch.particleRadius.Length != n) ch.particleRadius = new float[n];
            }
            foreach (var g in groups)
            foreach (var col in g.colliders)
                if (col) colliderSet.Add(col);
        }

        void RestoreRest()
        {
            foreach (var ch in chains)
            {
                if (ch.restLocal == null) continue;
                for (var i = 0; i < ch.joints.Length - 1; i++) ch.joints[i].localRotation = ch.restLocal[i];
            }
        }

        void LateUpdate()
        {
            var dt = Mathf.Min(Time.deltaTime, 1f / 20f);
            if (dt <= 0f || chains.Count == 0) return;

            var first = !initialized;
            if (first) Init();
            RestoreRest();

            if ((transform.position - lastRoot).sqrMagnitude > teleportDistance * teleportDistance) first = true;
            lastRoot = transform.position;

            foreach (var col in colliderSet) col.Capture(first);
            foreach (var ch in chains)
            {
                for (var i = 0; i < ch.joints.Length; i++)
                {
                    ch.aPrev[i] = first ? ch.joints[i].position : ch.aCur[i];
                    ch.aCur[i] = ch.joints[i].position;
                    if (!first) continue;
                    ch.p[i] = ch.aCur[i];
                    ch.v[i] = Vector3.zero;
                    ch.aSub[i] = ch.aCur[i];
                }
            }
            initialized = true;

            var steps = Mathf.Max(1, Mathf.CeilToInt(dt * substepRate - 1e-4f));
            var h = dt / steps;
            var scale = transform.lossyScale.x;

            for (var s = 0; s < steps; s++)
            {
                var t = (s + 1f) / steps;
                foreach (var ch in chains) Integrate(ch, groups[ch.group], t, h, scale);
                for (var it = 0; it < constraintIterations; it++)
                {
                    foreach (var ch in chains) Constrain(ch, groups[ch.group], t, scale);
                    RingPass();
                }
                foreach (var ch in chains)
                {
                    Constrain(ch, groups[ch.group], t, scale);
                    for (var i = 1; i < ch.p.Length; i++) ch.v[i] = (ch.p[i] - ch.prev[i]) / h;
                }
            }

            foreach (var ch in chains) Apply(ch);
        }

        static void Integrate(BBSpringChain ch, BBSpringGroup g, float t, float h, float scale)
        {
            var n = ch.p.Length;
            for (var i = 0; i < n; i++)
            {
                ch.aSubPrev[i] = ch.aSub[i];
                ch.aSub[i] = Vector3.LerpUnclamped(ch.aPrev[i], ch.aCur[i], t);
            }
            ch.p[0] = ch.aSub[0];
            ch.v[0] = (ch.aSub[0] - ch.aSubPrev[0]) / h;
            var grav = new Vector3(0f, -g.gravity * scale, 0f);
            for (var i = 1; i < n; i++)
            {
                ch.prev[i] = ch.p[i];
                var av = (ch.aSub[i] - ch.aSubPrev[i]) / h;
                var target = ch.p[i - 1] + (ch.aSub[i] - ch.aSub[i - 1]);
                var acc = g.stiffness * (target - ch.p[i]) - g.damping * (ch.v[i] - av) - g.airDrag * ch.v[i] + grav;
                ch.v[i] += acc * h;
                ch.p[i] += ch.v[i] * h;
            }
        }

        static void Constrain(BBSpringChain ch, BBSpringGroup g, float t, float scale)
        {
            var maxRad = g.maxAngle * Mathf.Deg2Rad;
            for (var i = 1; i < ch.p.Length; i++)
            {
                var animSeg = ch.aSub[i] - ch.aSub[i - 1];
                var len = animSeg.magnitude;
                if (len < 1e-7f) { ch.p[i] = ch.aSub[i]; continue; }
                ch.p[i] = ch.p[i - 1] + SafeDir(ch.p[i] - ch.p[i - 1], animSeg) * len;
                if (g.colliders.Count > 0)
                {
                    var r = ch.particleRadius[i] * scale;
                    foreach (var col in g.colliders)
                        if (col) ch.p[i] = col.Push(ch.p[i], r, t);
                    for (var k = 0; k < SegmentSamples.Length; k++)
                    {
                        var sv = SegmentSamples[k];
                        var x = ch.p[i - 1] + (ch.p[i] - ch.p[i - 1]) * sv;
                        var rx = (ch.particleRadius[i - 1] + (ch.particleRadius[i] - ch.particleRadius[i - 1]) * sv) * scale;
                        var x2 = x;
                        foreach (var col in g.colliders)
                            if (col) x2 = col.Push(x2, rx, t);
                        var push = x2 - x;
                        if (push.sqrMagnitude > 0f) ch.p[i] += push / sv;
                    }
                    ch.p[i] = ch.p[i - 1] + SafeDir(ch.p[i] - ch.p[i - 1], animSeg) * len;
                }
                var dA = animSeg / len;
                var dS = (ch.p[i] - ch.p[i - 1]) / len;
                var ang = Mathf.Acos(Mathf.Clamp(Vector3.Dot(dA, dS), -1f, 1f));
                if (ang <= maxRad) continue;
                var axis = Vector3.Cross(dA, dS);
                if (axis.sqrMagnitude < 1e-12f) continue;
                ch.p[i] = ch.p[i - 1] + Quaternion.AngleAxis(g.maxAngle, axis.normalized) * dA * len;
            }
        }

        void RingPass()
        {
            foreach (var list in ringGroups)
            {
                var count = list.Count;
                var g = groups[chains[list[0]].group];
                var pairs = g.ringClosed ? count : count - 1;
                for (var k = 0; k < pairs; k++)
                {
                    var a = chains[list[k]];
                    var b = chains[list[(k + 1) % count]];
                    var n = Mathf.Min(a.p.Length, b.p.Length);
                    for (var i = 1; i < n; i++)
                    {
                        var rest = (b.aSub[i] - a.aSub[i]).magnitude;
                        var d = b.p[i] - a.p[i];
                        var len = d.magnitude;
                        var lo = g.ringMin * rest;
                        var hi = g.ringMax * rest;
                        if (len >= lo && len <= hi) continue;
                        var target = len < lo ? lo : hi;
                        var corr = d * ((len - target) / Mathf.Max(len, 1e-9f) * 0.3f);
                        a.p[i] += corr;
                        b.p[i] -= corr;
                    }
                }
            }
        }

        static readonly float[] SegmentSamples = { 0.35f, 0.7f };

        static Vector3 SafeDir(Vector3 d, Vector3 fallback)
        {
            var m = d.magnitude;
            return m > 1e-7f ? d / m : fallback.normalized;
        }

        void Apply(BBSpringChain ch)
        {
            for (var i = 0; i < ch.joints.Length - 1; i++)
            {
                var bone = ch.joints[i];
                var from = ch.joints[i + 1].position - bone.position;
                var to = Vector3.LerpUnclamped(from, ch.p[i + 1] - ch.p[i], weight);
                if (from.sqrMagnitude < 1e-12f || to.sqrMagnitude < 1e-12f) continue;
                bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
            }
        }

        public void ResetPhysics() => initialized = false;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0.9f, 0.8f);
            foreach (var ch in chains)
            {
                if (ch.joints == null) continue;
                for (var i = 0; i < ch.joints.Length - 1; i++)
                    if (ch.joints[i] && ch.joints[i + 1]) Gizmos.DrawLine(ch.joints[i].position, ch.joints[i + 1].position);
            }
        }
    }
}
