using System.Collections;
using BBWitch;
using UnityEngine;

namespace MagicPrototype
{
    public class Enemy : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float moveSpeed = 2f;
        public float stopDistance = 1.8f;
        public float groundOffset = 1f;
        public Color hitColor = Color.white;
        public float hitFlashTime = 0.1f;
        public SparkBurst deathEffectPrefab;

        float health;
        Color baseColor;

        public float Health => health;

        void Start()
        {
            health = maxHealth;
            baseColor = GetComponentInChildren<Renderer>().material.color;
        }

        void Update()
        {
            var player = FindFirstObjectByType<BBPlayerController>();
            if (!player) return;

            var target = player.transform.position;
            target.y = transform.position.y;
            var position = transform.position;
            if (Vector3.Distance(position, target) > stopDistance)
                position = Vector3.MoveTowards(position, target, moveSpeed * Time.deltaTime);

            var terrain = Terrain.activeTerrain;
            if (terrain) position.y = terrain.SampleHeight(position) + terrain.GetPosition().y + groundOffset;

            transform.position = position;
            transform.LookAt(new Vector3(target.x, position.y, target.z));
        }

        public void TakeDamage(float amount, Vector3 source)
        {
            if (health <= 0f) return;
            health -= amount;
            Debug.Log(name + " took " + amount + " damage. Health left: " + health);
            StartCoroutine(FlashHit());
            if (health <= 0f) Die();
        }

        IEnumerator FlashHit()
        {
            var bodyRenderer = GetComponentInChildren<Renderer>();
            bodyRenderer.material.color = hitColor;
            yield return new WaitForSeconds(hitFlashTime);
            bodyRenderer.material.color = baseColor;
        }

        void Die()
        {
            if (deathEffectPrefab) Instantiate(deathEffectPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }
    }
}
