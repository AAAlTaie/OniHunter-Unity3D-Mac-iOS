using System.Linq;
using UnityEngine;

namespace MagicPrototype
{
    [RequireComponent(typeof(LineRenderer))]
    public class LightningBeam : MonoBehaviour
    {
        public float range = 25f;
        public float damage = 20f;
        public float duration = 0.25f;
        public int boltSegments = 12;
        public float boltJitter = 0.25f;

        [Header("Sparks")]
        public Rigidbody sparkPrefab;
        public int sparkCount = 30;
        public float sparkSpeed = 4f;
        public float sparkLifetime = 0.8f;
        public Color sparkColorA = Color.cyan;
        public Color sparkColorB = Color.white;

        [Header("Impact")]
        public SparkBurst impactPrefab;

        Vector3 boltStart;
        Vector3 boltEnd;

        public void Fire(GameObject owner)
        {
            boltStart = transform.position;
            boltEnd = boltStart + transform.forward * range;

            var hits = Physics.RaycastAll(boltStart, transform.forward, range).OrderBy(hit => hit.distance);
            foreach (var hit in hits)
            {
                if (hit.collider.isTrigger) continue;
                if (owner && hit.transform.IsChildOf(owner.transform)) continue;
                var enemy = hit.collider.GetComponent<Enemy>();
                if (hit.rigidbody && !enemy) continue;
                boltEnd = hit.point;
                if (enemy) enemy.TakeDamage(damage, boltStart);
                if (impactPrefab) Instantiate(impactPrefab, boltEnd, Quaternion.identity);
                break;
            }

            DrawBolt();
            SpawnSparks();
            Destroy(gameObject, duration);
        }

        void Update() => DrawBolt();

        void DrawBolt()
        {
            var points = new Vector3[boltSegments + 1];
            for (var i = 0; i <= boltSegments; i++)
            {
                var isEnd = i == 0 || i == boltSegments;
                points[i] = Vector3.Lerp(boltStart, boltEnd, (float)i / boltSegments) + (isEnd ? Vector3.zero : Random.insideUnitSphere * boltJitter);
            }
            var line = GetComponent<LineRenderer>();
            line.positionCount = points.Length;
            line.SetPositions(points);
        }

        void SpawnSparks()
        {
            if (!sparkPrefab) return;
            for (var i = 0; i < sparkCount; i++)
            {
                var spark = Instantiate(sparkPrefab, Vector3.Lerp(boltStart, boltEnd, Random.value), Random.rotation);
                spark.linearVelocity = Random.onUnitSphere * sparkSpeed;
                spark.GetComponentInChildren<Renderer>().material.color = Color.Lerp(sparkColorA, sparkColorB, Random.value);
                Destroy(spark.gameObject, sparkLifetime);
            }
        }
    }
}
