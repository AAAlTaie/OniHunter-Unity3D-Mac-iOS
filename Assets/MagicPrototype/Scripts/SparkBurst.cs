using UnityEngine;

namespace MagicPrototype
{
    public class SparkBurst : MonoBehaviour
    {
        public Rigidbody sparkPrefab;
        public int sparkCount = 30;
        public float sparkSpeed = 6f;
        public float sparkLifetime = 1f;
        public float spawnRadius = 0.2f;
        public Color colorA = Color.yellow;
        public Color colorB = Color.red;
        public float lifetime = 0.15f;

        void Start()
        {
            for (var i = 0; i < sparkCount; i++)
            {
                var spark = Instantiate(sparkPrefab, transform.position + Random.insideUnitSphere * spawnRadius, Random.rotation);
                spark.linearVelocity = (Random.onUnitSphere + Vector3.up * 0.5f) * sparkSpeed;
                spark.GetComponentInChildren<Renderer>().material.color = Color.Lerp(colorA, colorB, Random.value);
                Destroy(spark.gameObject, sparkLifetime);
            }
            Destroy(gameObject, lifetime);
        }
    }
}
