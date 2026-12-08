using UnityEngine;

namespace MagicPrototype
{
    [RequireComponent(typeof(BoxCollider))]
    public class EnemySpawnZone : MonoBehaviour
    {
        public Enemy enemyPrefab;
        public int minEnemies = 3;
        public int maxEnemies = 5;

        void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.tag != "Player" || !enemyPrefab) return;
            var count = Random.Range(minEnemies, maxEnemies + 1);
            for (var i = 0; i < count; i++)
                Instantiate(enemyPrefab, RandomPointInZone(), Quaternion.identity);
        }

        Vector3 RandomPointInZone()
        {
            var box = GetComponent<BoxCollider>();
            var local = box.center + Vector3.Scale(box.size, new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f));
            var point = transform.TransformPoint(local);
            var terrain = Terrain.activeTerrain;
            if (terrain) point.y = terrain.SampleHeight(point) + terrain.GetPosition().y + enemyPrefab.groundOffset;
            return point;
        }

        void OnDrawGizmos()
        {
            var box = GetComponent<BoxCollider>();
            if (!box) return;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}
