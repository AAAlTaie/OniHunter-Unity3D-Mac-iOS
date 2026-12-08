using BBWitch;
using UnityEngine;

namespace MagicPrototype
{
    [RequireComponent(typeof(BBPlayerController))]
    public class SpellCaster : MonoBehaviour
    {
        [Header("Spells (Heavy = Triangle / Right Click, Cast = R1 / Q, Area = R2 / E)")]
        public Fireball fireballPrefab;
        public LightningBeam lightningBeamPrefab;
        public RainStorm rainStormPrefab;

        [Header("Casting")]
        public Vector3 castOffset = new Vector3(0f, 1.3f, 0.6f);
        public float rainCastDistance = 6f;

        BBPlayerController player;

        void Awake() => player = GetComponent<BBPlayerController>();

        void OnEnable() => player.AttackImpact += OnAttackImpact;

        void OnDisable() => player.AttackImpact -= OnAttackImpact;

        void OnAttackImpact(AttackInfo attack)
        {
            var direction = attack.direction.HasInput ? attack.direction.World : transform.forward;
            var aim = Quaternion.LookRotation(direction);
            var castPoint = transform.position + aim * castOffset;

            switch (attack.kind)
            {
                case AttackKind.Heavy:
                    if (fireballPrefab) Instantiate(fireballPrefab, castPoint, aim).Launch(gameObject, attack.charge);
                    break;
                case AttackKind.Cast:
                    if (lightningBeamPrefab) Instantiate(lightningBeamPrefab, castPoint, aim).Fire(gameObject);
                    break;
                case AttackKind.Area:
                    if (rainStormPrefab) Instantiate(rainStormPrefab, transform.position + direction * rainCastDistance, Quaternion.identity).Begin();
                    break;
            }
        }
    }
}
