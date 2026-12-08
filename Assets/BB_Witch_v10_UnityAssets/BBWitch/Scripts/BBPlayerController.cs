using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BBWitch
{
    [RequireComponent(typeof(CharacterController))]
    public class BBPlayerController : MonoBehaviour
    {
        enum State { Move, Attack, Charge, Block, Busy, Dash, Dead }
        public enum ModelFacing { Auto, Forward, Backward }

        struct Slot
        {
            public string state, clip;
            public float length, speed, impact, recover;
            public float Duration => speed > 0f ? length / speed : length;
        }

        public Transform cameraTransform;
        public ModelFacing modelFacing = ModelFacing.Auto;

        [Header("Movement")]
        public float walkSpeed = BBWitchAnim.WalkSpeed;
        public float runSpeed = BBWitchAnim.RunSpeed;
        public float acceleration = 14f;
        public float turnSpeed = 720f;
        public float gravity = 22f;

        [Header("Dash")]
        public float dashDistance = 3f;
        public float dashDuration = 0.3f;
        public float dashCooldown = 0.35f;
        public float dashInvulnerability = 0.25f;

        [Header("Combat")]
        public float attackMoveSpeed = BBWitchAnim.WalkSpeed;
        [Range(0f, 1f)] public float comboOpen = 0.3f;
        [Range(0f, 1f)] public float comboChain = 0.5f;
        [Range(0f, 1f)] public float attackImpact = 0.4f;
        [Range(0f, 1f)] public float attackRecover = 0.82f;
        [Range(0f, 1f)] public float reactRecover = 0.7f;
        public float chargeThreshold = 0.22f;
        public float chargeFullTime = 1.2f;

        [Header("Custom Animations (empty = built-in)")]
        public BBCustomAnimations customAnimations = new BBCustomAnimations();

        public event Action<AttackInfo> AttackStarted;
        public event Action<AttackInfo> AttackImpact;
        public event Action<ActionDirection> Dashed;

        public bool IsBlocking => state == State.Block;
        public bool IsDead => state == State.Dead;
        public bool IsDashing => state == State.Dash;
        public bool IsAttacking => state == State.Attack;
        public bool IsCharging => state == State.Charge;
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public bool IsGrounded { get; private set; }
        public float ChargeLevel => IsCharging ? Mathf.Clamp01((Time.time - chargeStart) / chargeFullTime) : 0f;
        public Vector3 Velocity => planarVelocity + Vector3.up * verticalVelocity;
        public ActionDirection CurrentDirection { get; private set; }

        CharacterController controller;
        Animator animator;
        Transform model;
        BBThirdPersonCamera orbitCamera;
        bool modelAligned;
        readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();
        readonly Dictionary<AttackKind, List<Slot>> attackSlots = new Dictionary<AttackKind, List<Slot>>();
        readonly Dictionary<MoveDirection, Slot> dashSlots = new Dictionary<MoveDirection, Slot>();
        readonly Dictionary<AttackKind, int> nextIndex = new Dictionary<AttackKind, int>();
        Slot chargeStartSlot, chargeLoopSlot;
        readonly int speedHash = Animator.StringToHash(BBWitchAnim.SpeedParam);
        readonly int actionSpeedHash = Animator.StringToHash(BBWitchAnim.ActionSpeedParam);

        State state;
        Vector3 planarVelocity, actionFacing, dashDirection;
        float verticalVelocity;

        string currentState;
        float stateStart, busyDuration, busyExit;
        bool busyCancelOnMove;

        Slot attackSlot;
        AttackInfo attackInfo;
        bool impactSent, comboQueued;
        int comboIndex;

        float dashStart, dashReadyTime, invulnerableUntil;
        bool heavyTracking, chargeLooping;
        float heavyPressTime, chargeStart;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            animator = GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            model = animator.transform;
            foreach (var clip in animator.runtimeAnimatorController.animationClips)
                clipLengths[clip.name] = clip.length;
            BuildSlots();
            if (model == transform && modelFacing != ModelFacing.Forward)
                Debug.LogWarning("BB Witch: the Animator is on the same object as BBPlayerController, so the model cannot be re-oriented. Rebuild with Tools > BB Witch > Build Playable Character.", this);
        }

        void Start()
        {
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
            if (cameraTransform) orbitCamera = cameraTransform.GetComponent<BBThirdPersonCamera>();
        }

        void Update()
        {
            BBInput.Poll();
            var dt = Time.deltaTime;
            if (dt <= 0f) return;

            IsGrounded = controller.isGrounded;
            CurrentDirection = ActionDirection.From(CameraRelativeInput(), transform);

            if (state != State.Dead)
            {
                if (BBInput.DashPressed) Dash(CurrentDirection);
                HandleHeavy(CurrentDirection);
                HandleQuickAttacks(CurrentDirection);
            }

            switch (state)
            {
                case State.Move: UpdateMove(dt); break;
                case State.Attack: UpdateAttack(dt); break;
                case State.Charge: UpdateCharge(dt); break;
                case State.Block: UpdateBlock(dt); break;
                case State.Busy: UpdateBusy(dt); break;
                case State.Dash: UpdateDash(); break;
                case State.Dead: Decelerate(dt); break;
            }

            verticalVelocity = IsGrounded && verticalVelocity <= 0f ? -2f : verticalVelocity - gravity * dt;
            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * dt);
            animator.SetFloat(speedHash, new Vector3(planarVelocity.x, 0f, planarVelocity.z).magnitude, 0.1f, dt);
        }

        void LateUpdate()
        {
            if (!modelAligned) AlignModel();
        }

        public bool Dash(ActionDirection direction)
        {
            if (!CanDash()) return false;
            var local = direction.HasInput ? direction.Local : MoveDirection.Back;
            dashDirection = direction.HasInput ? direction.World : -transform.forward;
            dashStart = Time.time;
            dashReadyTime = dashStart + dashDuration + dashCooldown;
            invulnerableUntil = dashStart + dashInvulnerability;
            heavyTracking = false;
            state = State.Dash;
            PlaySlot(dashSlots[local], 0.05f);
            Dashed?.Invoke(direction);
            return true;
        }

        public bool Attack(AttackKind kind, ActionDirection direction)
        {
            if (!CanStartAttack()) return false;
            if (kind == AttackKind.Combo) comboIndex = 0;
            StartAttack(kind, kind == AttackKind.Combo ? 0 : NextIndex(kind), direction, 0f);
            return true;
        }

        public bool BeginCharge()
        {
            if (state != State.Move) return false;
            chargeStart = Time.time;
            chargeLooping = false;
            state = State.Charge;
            PlaySlot(chargeStartSlot, 0.12f);
            return true;
        }

        public bool ReleaseCharge(ActionDirection direction)
        {
            if (state != State.Charge) return false;
            StartAttack(AttackKind.Heavy, NextIndex(AttackKind.Heavy), direction, ChargeLevel);
            return true;
        }

        void BuildSlots()
        {
            var overrides = new List<KeyValuePair<string, AnimationClip>>();
            foreach (var kind in BBWitchAnim.Kinds)
            {
                var custom = customAnimations.Attacks(kind).Where(c => c != null && c.clip).Take(BBWitchAnim.MaxSlots).ToList();
                var list = new List<Slot>();
                if (custom.Count > 0)
                {
                    for (var i = 0; i < custom.Count; i++)
                    {
                        overrides.Add(new KeyValuePair<string, AnimationClip>(BBWitchAnim.SlotClip(kind, i), custom[i].clip));
                        list.Add(new Slot { state = BBWitchAnim.SlotState(kind, i), clip = custom[i].clip.name, length = custom[i].clip.length, speed = custom[i].speed, impact = custom[i].impact, recover = custom[i].recover });
                    }
                }
                else
                {
                    var builtIn = BBWitchAnim.BuiltIn(kind);
                    for (var i = 0; i < builtIn.Length; i++)
                        list.Add(new Slot { state = BBWitchAnim.SlotState(kind, i), clip = builtIn[i], length = ClipLength(builtIn[i]), speed = BBWitchAnim.AttackSpeed, impact = attackImpact, recover = attackRecover });
                }
                attackSlots[kind] = list;
            }

            chargeStartSlot = ClipSlot(BBWitchAnim.ChargeStart, BBWitchAnim.ChargeStart, customAnimations.chargeStart, 1f, overrides);
            chargeLoopSlot = ClipSlot(BBWitchAnim.ChargeLoop, BBWitchAnim.ChargeLoop, customAnimations.chargeLoop, 1f, overrides);
            foreach (var dir in BBWitchAnim.DashDirections)
                dashSlots[dir] = ClipSlot(BBWitchAnim.DashState(dir), BBWitchAnim.DashClip(dir), customAnimations.Dash(dir), BBWitchAnim.DashAnimSpeed, overrides);

            if (overrides.Count == 0) return;
            var aoc = new AnimatorOverrideController(animator.runtimeAnimatorController);
            foreach (var o in overrides) aoc[o.Key] = o.Value;
            animator.runtimeAnimatorController = aoc;
        }

        Slot ClipSlot(string stateName, string builtInClip, CustomClip custom, float defaultSpeed, List<KeyValuePair<string, AnimationClip>> overrides)
        {
            if (custom == null || !custom.clip)
                return new Slot { state = stateName, clip = builtInClip, length = ClipLength(builtInClip), speed = defaultSpeed };
            overrides.Add(new KeyValuePair<string, AnimationClip>(builtInClip, custom.clip));
            return new Slot { state = stateName, clip = custom.clip.name, length = custom.clip.length, speed = custom.speed };
        }

        void HandleHeavy(ActionDirection dir)
        {
            if (BBInput.HeavyPressed)
            {
                heavyTracking = true;
                heavyPressTime = Time.time;
            }
            if (!heavyTracking) return;
            if (BBInput.HeavyHeld)
            {
                if (state == State.Move && Time.time - heavyPressTime >= chargeThreshold) BeginCharge();
                return;
            }
            heavyTracking = false;
            if (state == State.Charge) ReleaseCharge(dir);
            else if (Time.time - heavyPressTime < chargeThreshold) Attack(AttackKind.Heavy, dir);
        }

        void HandleQuickAttacks(ActionDirection dir)
        {
            if (BBInput.AttackPressed)
            {
                if (state == State.Attack && attackInfo.kind == AttackKind.Combo && AttackProgress() >= comboOpen) comboQueued = true;
                else Attack(AttackKind.Combo, dir);
            }
            if (BBInput.CastPressed) Attack(AttackKind.Cast, dir);
            if (BBInput.AreaPressed) Attack(AttackKind.Area, dir);
        }

        void UpdateMove(float dt)
        {
            if (TryBlock()) return;
            Locomote(dt, BBInput.RunHeld ? runSpeed : walkSpeed, true);
        }

        void UpdateAttack(float dt)
        {
            var t = AttackProgress();
            Locomote(dt, attackMoveSpeed, t >= 0.25f);
            if (t < 0.25f) TurnTowards(actionFacing, dt * 1.5f);

            if (!impactSent && t >= attackSlot.impact)
            {
                impactSent = true;
                AttackImpact?.Invoke(attackInfo);
            }
            var combo = attackSlots[AttackKind.Combo];
            if (comboQueued && attackInfo.kind == AttackKind.Combo && t >= comboChain && combo.Count > 1)
            {
                comboIndex = (comboIndex + 1) % combo.Count;
                StartAttack(AttackKind.Combo, comboIndex, CurrentDirection, 0f);
                return;
            }
            if (impactSent && TryBlock()) return;
            var moving = BBInput.Move.sqrMagnitude > 0.04f;
            if (t >= attackSlot.recover || (moving && t >= attackSlot.recover * 0.85f)) EnterMove();
        }

        void UpdateCharge(float dt)
        {
            Locomote(dt, attackMoveSpeed, true);
            if (chargeLooping || Time.time - stateStart < chargeStartSlot.Duration * 0.95f) return;
            chargeLooping = true;
            PlaySlot(chargeLoopSlot, 0.1f);
        }

        void UpdateBlock(float dt)
        {
            Decelerate(dt);
            if (currentState != BBWitchAnim.BlockIdle && Time.time - stateStart > ClipLength(currentState) * (currentState == BBWitchAnim.BlockHit ? 0.65f : 0.9f)) Play(BBWitchAnim.BlockIdle, 0.15f);
            if (!BBInput.BlockHeld) PlayBusy(BBWitchAnim.BlockEnd, 0.6f, true);
        }

        void UpdateBusy(float dt)
        {
            Decelerate(dt);
            var t = busyDuration > 0f ? (Time.time - stateStart) / busyDuration : 1f;
            if (t >= busyExit || (busyCancelOnMove && t >= 0.25f && BBInput.Move.sqrMagnitude > 0.04f)) EnterMove();
        }

        void UpdateDash()
        {
            var t = (Time.time - dashStart) / dashDuration;
            if (t < 1f)
            {
                planarVelocity = dashDirection * DashPeakSpeed() * (1f - t * t);
                return;
            }
            planarVelocity = CameraRelativeInput() * (BBInput.RunHeld ? runSpeed : walkSpeed);
            EnterMove();
        }

        bool TryBlock()
        {
            if (!BBInput.BlockHeld) return false;
            heavyTracking = false;
            Play(BBWitchAnim.BlockStart, 0.12f);
            state = State.Block;
            return true;
        }

        void StartAttack(AttackKind kind, int index, ActionDirection direction, float charge)
        {
            attackSlot = attackSlots[kind][index];
            attackInfo = new AttackInfo { clip = attackSlot.clip, kind = kind, index = index, direction = direction, charge = charge };
            actionFacing = direction.HasInput ? direction.World : transform.forward;
            impactSent = false;
            comboQueued = false;
            state = State.Attack;
            PlaySlot(attackSlot, 0.12f);
            AttackStarted?.Invoke(attackInfo);
        }

        bool CanStartAttack()
        {
            switch (state)
            {
                case State.Move: case State.Block: return true;
                case State.Attack: return AttackProgress() >= attackSlot.recover * 0.85f;
                case State.Busy: return busyCancelOnMove;
                default: return false;
            }
        }

        bool CanDash()
        {
            if (Time.time < dashReadyTime) return false;
            switch (state)
            {
                case State.Move: case State.Block: case State.Charge: return true;
                case State.Attack: return impactSent;
                case State.Busy: return busyCancelOnMove;
                default: return false;
            }
        }

        void EnterMove()
        {
            state = State.Move;
            Play(BBWitchAnim.Locomotion, 0.2f);
        }

        void PlayBusy(string clip, float exitFraction, bool cancelOnMove, float fade = 0.15f)
        {
            Play(clip, fade);
            state = State.Busy;
            busyDuration = ClipLength(clip);
            busyExit = exitFraction;
            busyCancelOnMove = cancelOnMove;
        }

        void PlaySlot(Slot slot, float fade)
        {
            animator.SetFloat(actionSpeedHash, slot.speed);
            Play(slot.state, fade);
        }

        void Play(string stateName, float fade)
        {
            currentState = stateName;
            stateStart = Time.time;
            animator.CrossFadeInFixedTime(stateName, fade, 0);
        }

        float AttackProgress() => attackSlot.Duration > 0f ? (Time.time - stateStart) / attackSlot.Duration : 1f;

        float ClipLength(string clip) => clipLengths.TryGetValue(clip, out var length) ? length : 0.5f;

        float DashPeakSpeed() => dashDistance / (dashDuration * (2f / 3f));

        int NextIndex(AttackKind kind)
        {
            var count = attackSlots[kind].Count;
            nextIndex.TryGetValue(kind, out var i);
            nextIndex[kind] = (i + 1) % count;
            return i % count;
        }

        void Locomote(float dt, float maxSpeed, bool turn)
        {
            var input = CameraRelativeInput();
            planarVelocity = Vector3.MoveTowards(planarVelocity, input * maxSpeed, acceleration * Mathf.Max(maxSpeed, walkSpeed) * dt);
            if (turn && input.sqrMagnitude > 0.01f) TurnTowards(input, dt);
        }

        void Decelerate(float dt) => planarVelocity = Vector3.MoveTowards(planarVelocity, Vector3.zero, acceleration * runSpeed * dt);

        void TurnTowards(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * dt);
        }

        Vector3 CameraForward()
        {
            if (orbitCamera) return orbitCamera.PlanarForward;
            if (!cameraTransform) return transform.forward;
            var f = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
            return f.sqrMagnitude > 1e-4f ? f.normalized : transform.forward;
        }

        Vector3 CameraRelativeInput()
        {
            var forward = CameraForward();
            var right = Vector3.Cross(Vector3.up, forward);
            var input = BBInput.Move;
            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        void AlignModel()
        {
            modelAligned = true;
            if (model == transform) return;
            var flip = modelFacing == ModelFacing.Backward;
            if (modelFacing == ModelFacing.Auto)
            {
                var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (!left || !right) return;
                flip = Vector3.Dot(Vector3.Cross(right.position - left.position, Vector3.up), transform.forward) < 0f;
            }
            if (!flip) return;
            model.localRotation = Quaternion.Euler(0f, 180f, 0f) * model.localRotation;
            var springs = model.GetComponent<BBSpringBoneSystem>();
            if (springs) springs.ResetPhysics();
        }

        public HitDirection DirectionFrom(Vector3 sourcePosition)
        {
            var local = transform.InverseTransformPoint(sourcePosition);
            local.y = 0f;
            if (Mathf.Abs(local.z) >= Mathf.Abs(local.x)) return local.z >= 0f ? HitDirection.Front : HitDirection.Back;
            return local.x >= 0f ? HitDirection.Right : HitDirection.Left;
        }

        public void PlayBlockHit()
        {
            if (state == State.Block) Play(BBWitchAnim.BlockHit, 0.08f);
        }

        public void React(HitDirection from, bool large)
        {
            if (state == State.Dead) return;
            heavyTracking = false;
            PlayBusy(BBWitchAnim.Reaction(from, large), reactRecover, false, 0.08f);
        }

        public void Die(HitDirection from)
        {
            if (state == State.Dead) return;
            heavyTracking = false;
            Play(BBWitchAnim.Death(from), 0.1f);
            state = State.Dead;
        }

        public void Revive()
        {
            if (state == State.Dead) EnterMove();
        }
    }
}
