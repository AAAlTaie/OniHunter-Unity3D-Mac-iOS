using UnityEngine;

namespace MagicPrototype
{
    public class Explosion : MonoBehaviour
    {
        public void Detonate(float damage, float radius)
        {
            foreach (var hit in Physics.OverlapSphere(transform.position, radius))
            {
                var enemy = hit.GetComponent<Enemy>();
                if (enemy) enemy.TakeDamage(damage, transform.position);
            }
        }
    }
}
