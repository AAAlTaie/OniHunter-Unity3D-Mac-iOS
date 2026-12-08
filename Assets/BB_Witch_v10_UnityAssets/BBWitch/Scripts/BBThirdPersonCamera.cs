using UnityEngine;

namespace BBWitch
{
    [DefaultExecutionOrder(20000)]
    public class BBThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 pivotOffset = new Vector3(0f, 1.45f, 0f);
        public float shoulderOffset = 0.3f;

        [Header("Orbit")]
        public float mouseSensitivity = 0.12f;
        public float stickSpeed = 180f;
        public bool invertY;
        [Range(-89f, 0f)] public float minPitch = -35f;
        [Range(0f, 89f)] public float maxPitch = 70f;
        public float startPitch = 12f;

        [Header("Zoom")]
        public float distance = 3.6f;
        public float minDistance = 1.2f;
        public float maxDistance = 7f;
        public float zoomStep = 0.6f;
        public float zoomSmoothTime = 0.12f;

        [Header("Follow")]
        public float followSmoothTime = 0.05f;

        [Header("Collision")]
        public LayerMask collisionMask = ~0;
        public float collisionRadius = 0.25f;
        public float collisionPadding = 0.1f;

        float yaw, pitch, targetDistance, currentDistance, distanceVelocity;
        Vector3 pivot, pivotVelocity;
        readonly RaycastHit[] hits = new RaycastHit[16];

        public float Yaw => yaw;
        public Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;

        void OnEnable()
        {
            BBInput.ManageCursor = true;
            BBInput.SetCursorLocked(true);
        }

        void OnDisable()
        {
            BBInput.ManageCursor = false;
            BBInput.SetCursorLocked(false);
        }

        void Start()
        {
            if (!target)
            {
#if UNITY_2023_1_OR_NEWER
                var player = FindAnyObjectByType<BBPlayerController>();
#else
                var player = FindObjectOfType<BBPlayerController>();
#endif
                if (player) target = player.transform;
            }
            yaw = target ? target.eulerAngles.y : transform.eulerAngles.y;
            pitch = startPitch;
            targetDistance = currentDistance = Mathf.Clamp(distance, minDistance, maxDistance);
            if (target) pivot = DesiredPivot();
        }

        void LateUpdate()
        {
            if (!target) return;
            BBInput.Poll();
            var dt = Time.deltaTime;

            var look = BBInput.MouseLook * mouseSensitivity + BBInput.StickLook * (stickSpeed * dt);
            yaw += look.x;
            pitch = Mathf.Clamp(pitch + (invertY ? look.y : -look.y), minPitch, maxPitch);

            targetDistance = Mathf.Clamp(targetDistance - BBInput.Zoom * zoomStep, minDistance, maxDistance);
            pivot = Vector3.SmoothDamp(pivot, DesiredPivot(), ref pivotVelocity, followSmoothTime);

            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            var origin = pivot + rotation * new Vector3(shoulderOffset, 0f, 0f);
            var back = rotation * Vector3.back;
            var allowed = Mathf.Min(targetDistance, ClearDistance(origin, back, targetDistance));

            currentDistance = allowed < currentDistance
                ? allowed
                : Mathf.SmoothDamp(currentDistance, allowed, ref distanceVelocity, zoomSmoothTime);

            transform.SetPositionAndRotation(origin + back * currentDistance, rotation);
        }

        Vector3 DesiredPivot() => target.position + pivotOffset;

        float ClearDistance(Vector3 origin, Vector3 direction, float maxDist)
        {
            var count = Physics.SphereCastNonAlloc(origin, collisionRadius, direction, hits, maxDist, collisionMask, QueryTriggerInteraction.Ignore);
            var best = maxDist;
            for (var i = 0; i < count; i++)
            {
                var hit = hits[i];
                if (hit.collider.transform.IsChildOf(target)) continue;
                if (hit.distance <= 0f) continue;
                best = Mathf.Min(best, hit.distance - collisionPadding);
            }
            return Mathf.Max(best, minDistance * 0.5f);
        }
    }
}
