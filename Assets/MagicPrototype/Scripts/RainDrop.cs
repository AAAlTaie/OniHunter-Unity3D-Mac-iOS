using UnityEngine;

namespace MagicPrototype
{
    [RequireComponent(typeof(Rigidbody))]
    public class RainDrop : MonoBehaviour
    {
        public float damage = 2f;
        public float fallSpeed = 20f;
        public float lifetime = 3f;
        public SparkBurst splashPrefab;

        public void Fall()
        {
            GetComponent<Rigidbody>().linearVelocity = Vector3.down * fallSpeed;
            Destroy(gameObject, lifetime);
        }

        void OnCollisionEnter(Collision collision)
        {
            var enemy = collision.collider.GetComponent<Enemy>();
            if (enemy) enemy.TakeDamage(damage, transform.position);
            if (splashPrefab) Instantiate(splashPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
