using UnityEngine;

namespace MagicPrototype
{
    public class Fireball : MonoBehaviour
    {
        public float speed = 18f;
        public float maxDistance = 30f;
        public float damage = 30f;
        public float explosionRadius = 3f;
        public float fullChargeMultiplier = 2.5f;
        public Explosion explosionPrefab;

        GameObject owner;
        Vector3 launchPosition;
        float chargeMultiplier = 1f;
        bool exploded;

        public void Launch(GameObject caster, float charge)
        {
            owner = caster;
            launchPosition = transform.position;
            chargeMultiplier = Mathf.Lerp(1f, fullChargeMultiplier, charge);
            transform.localScale *= chargeMultiplier;
        }

        void Update()
        {
            transform.position += transform.forward * speed * Time.deltaTime;
            if (Vector3.Distance(launchPosition, transform.position) >= maxDistance) Explode();
        }

        void OnTriggerEnter(Collider other)
        {
            if (other.isTrigger) return;
            if (owner && other.transform.IsChildOf(owner.transform)) return;
            if (other.attachedRigidbody && !other.GetComponent<Enemy>()) return;
            Explode();
        }

        void Explode()
        {
            if (exploded) return;
            exploded = true;
            if (explosionPrefab)
                Instantiate(explosionPrefab, transform.position, Quaternion.identity).Detonate(damage * chargeMultiplier, explosionRadius * chargeMultiplier);
            Destroy(gameObject);
        }
    }
}
