using UnityEngine;

namespace BBWitch
{
    public class BBSpringCollider : MonoBehaviour
    {
        public Transform end;
        public float radius = 0.1f;
        public float endRadius = -1f;

        internal Vector3 prevA, prevB, curA, curB;
        internal float worldRadius, worldEndRadius;

        internal void Capture(bool first)
        {
            prevA = first ? transform.position : curA;
            prevB = first ? EndPosition : curB;
            curA = transform.position;
            curB = EndPosition;
            worldRadius = radius * transform.lossyScale.x;
            worldEndRadius = (endRadius >= 0f ? endRadius : radius) * transform.lossyScale.x;
        }

        Vector3 EndPosition => end ? end.position : transform.position;

        internal Vector3 Push(Vector3 p, float particleRadius, float t)
        {
            var a = Vector3.LerpUnclamped(prevA, curA, t);
            var b = Vector3.LerpUnclamped(prevB, curB, t);
            var ab = b - a;
            var s = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-9f));
            var q = a + ab * s;
            var d = p - q;
            var len = d.magnitude;
            var r = worldRadius + (worldEndRadius - worldRadius) * s + particleRadius;
            if (len >= r) return p;
            return q + (len > 1e-6f ? d / len : -transform.forward) * r;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.6f);
            var a = transform.position;
            var b = EndPosition;
            var r = radius * transform.lossyScale.x;
            var r1 = (endRadius >= 0f ? endRadius : radius) * transform.lossyScale.x;
            Gizmos.DrawWireSphere(a, r);
            Gizmos.DrawWireSphere(b, r1);
            Gizmos.DrawLine(a, b);
        }
    }
}
