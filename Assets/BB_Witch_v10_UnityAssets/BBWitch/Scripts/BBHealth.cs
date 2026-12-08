using UnityEngine;
using UnityEngine.Events;

namespace BBWitch
{
    [RequireComponent(typeof(BBPlayerController))]
    public class BBHealth : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float largeHitThreshold = 25f;
        [Range(0f, 180f)] public float blockAngle = 70f;

        public UnityEvent<float> onDamaged;
        public UnityEvent onBlocked;
        public UnityEvent onDied;

        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        BBPlayerController player;

        void Awake()
        {
            player = GetComponent<BBPlayerController>();
            Current = maxHealth;
        }

        public void TakeDamage(float amount, Vector3 sourcePosition)
        {
            if (IsDead || amount <= 0f || player.IsInvulnerable) return;
            if (player.IsBlocking && InFront(sourcePosition))
            {
                player.PlayBlockHit();
                onBlocked?.Invoke();
                return;
            }
            Current = Mathf.Max(0f, Current - amount);
            onDamaged?.Invoke(Current);
            var from = player.DirectionFrom(sourcePosition);
            if (IsDead)
            {
                player.Die(from);
                onDied?.Invoke();
            }
            else player.React(from, amount >= largeHitThreshold);
        }

        public void Revive()
        {
            Current = maxHealth;
            player.Revive();
        }

        bool InFront(Vector3 sourcePosition)
        {
            var to = sourcePosition - transform.position;
            to.y = 0f;
            return to.sqrMagnitude < 1e-4f || Vector3.Angle(transform.forward, to) <= blockAngle;
        }

        Vector3 Around(float angle) => transform.position + Quaternion.Euler(0f, angle, 0f) * transform.forward * 2f;

        [ContextMenu("Test/Small Hit From Front")] void TestFront() => TakeDamage(10f, Around(0f));
        [ContextMenu("Test/Small Hit From Back")] void TestBack() => TakeDamage(10f, Around(180f));
        [ContextMenu("Test/Large Hit From Left")] void TestLeft() => TakeDamage(30f, Around(-90f));
        [ContextMenu("Test/Large Hit From Right")] void TestRight() => TakeDamage(30f, Around(90f));
        [ContextMenu("Test/Kill")] void TestKill() => TakeDamage(maxHealth, Around(0f));
        [ContextMenu("Test/Revive")] void TestRevive() => Revive();
    }
}
