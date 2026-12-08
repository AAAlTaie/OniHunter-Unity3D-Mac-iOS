using System.Collections;
using UnityEngine;

namespace MagicPrototype
{
    public class RainStorm : MonoBehaviour
    {
        public RainDrop dropPrefab;
        public float radius = 4f;
        public float height = 12f;
        public float duration = 3f;
        public int dropsPerSecond = 200;

        public void Begin() => StartCoroutine(Pour());

        IEnumerator Pour()
        {
            var elapsed = 0f;
            var dropsOwed = 0f;
            while (elapsed < duration)
            {
                dropsOwed += dropsPerSecond * Time.deltaTime;
                while (dropsOwed >= 1f)
                {
                    dropsOwed -= 1f;
                    SpawnDrop();
                }
                elapsed += Time.deltaTime;
                yield return null;
            }
            Destroy(gameObject);
        }

        void SpawnDrop()
        {
            if (!dropPrefab) return;
            var offset = Random.insideUnitCircle * radius;
            var position = transform.position + new Vector3(offset.x, height, offset.y);
            Instantiate(dropPrefab, position, Quaternion.identity).Fall();
        }
    }
}
