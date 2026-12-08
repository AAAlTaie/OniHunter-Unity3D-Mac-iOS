using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace BBWitch
{
    [RequireComponent(typeof(Animator))]
    public class BBClipPlayer : MonoBehaviour
    {
        public string[] clips;
        public int index;
        public float crossFade = 0.25f;

        Animator animator;
        Vector3 startPos;
        Quaternion startRot;

        void Start()
        {
            animator = GetComponent<Animator>();
            startPos = transform.position;
            startRot = transform.rotation;
            Play();
        }

        void Update()
        {
            if (clips == null || clips.Length == 0) return;
            if (NextPressed()) { index = (index + 1) % clips.Length; Play(); }
            if (PreviousPressed()) { index = (index - 1 + clips.Length) % clips.Length; Play(); }
            if (ResetPressed())
            {
                transform.SetPositionAndRotation(startPos, startRot);
                var springs = GetComponent<BBSpringBoneSystem>();
                if (springs) springs.ResetPhysics();
            }
        }

#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static bool NextPressed() => Keyboard.current != null && Keyboard.current.rightArrowKey.wasPressedThisFrame;
        static bool PreviousPressed() => Keyboard.current != null && Keyboard.current.leftArrowKey.wasPressedThisFrame;
        static bool ResetPressed() => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        static bool NextPressed() => Input.GetKeyDown(KeyCode.RightArrow);
        static bool PreviousPressed() => Input.GetKeyDown(KeyCode.LeftArrow);
        static bool ResetPressed() => Input.GetKeyDown(KeyCode.R);
#endif

        void Play()
        {
            if (clips != null && clips.Length > 0) animator.CrossFadeInFixedTime(clips[index], crossFade);
        }

        void OnGUI()
        {
            if (clips == null || clips.Length == 0) return;
            GUI.Label(new Rect(12, 10, 700, 24), $"[{index + 1}/{clips.Length}] {clips[index]}    ←/→ change clip   R reset position");
        }
    }
}
