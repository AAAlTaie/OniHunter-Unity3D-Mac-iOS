using UnityEngine;

namespace BBWitch
{
    public enum HitDirection { Front, Back, Left, Right }
    public enum MoveDirection { None, Forward, Back, Left, Right }
    public enum AttackKind { Combo, Heavy, Cast, Area }

    public struct ActionDirection
    {
        public readonly Vector3 World;
        public readonly MoveDirection Local;

        public ActionDirection(Vector3 world, MoveDirection local)
        {
            World = world;
            Local = local;
        }

        public bool HasInput => Local != MoveDirection.None;

        public static ActionDirection None => new ActionDirection(Vector3.zero, MoveDirection.None);

        public static ActionDirection From(Vector3 world, Transform facing)
        {
            world.y = 0f;
            if (world.sqrMagnitude < 0.01f) return None;
            var local = facing.InverseTransformDirection(world);
            var dir = Mathf.Abs(local.z) >= Mathf.Abs(local.x)
                ? (local.z >= 0f ? MoveDirection.Forward : MoveDirection.Back)
                : (local.x >= 0f ? MoveDirection.Right : MoveDirection.Left);
            return new ActionDirection(world.normalized, dir);
        }
    }

    public struct AttackInfo
    {
        public string clip;
        public AttackKind kind;
        public int index;
        public ActionDirection direction;
        public float charge;
    }

    public struct ClipSplit
    {
        public string source, name;
        public float from, to;
        public bool loop;

        public ClipSplit(string source, string name, float from, float to, bool loop)
        {
            this.source = source;
            this.name = name;
            this.from = from;
            this.to = to;
            this.loop = loop;
        }
    }

    public static class BBWitchAnim
    {
        public const string SpeedParam = "Speed";
        public const string ActionSpeedParam = "ActionSpeed";
        public const string Locomotion = "Locomotion";
        public const int MaxSlots = 8;

        public const string Idle = "standing idle";
        public const string Walk = "Standing Walk Forward";
        public const string Run = "Standing Run Forward";
        public const string Sprint = "Standing Sprint Forward";

        public const float WalkSpeed = 1.5f;
        public const float RunSpeed = 3.5f;
        public const float SprintSpeed = 5f;

        public const string BlockStart = "Standing Block Start";
        public const string BlockIdle = "Standing Block Idle";
        public const string BlockEnd = "Standing Block End";
        public const string BlockHit = "Standing Block React Large";

        public const string ChargeStart = "Charge Start";
        public const string ChargeLoop = "Charge Loop";

        public const float AttackSpeed = 1.3f;
        public const float DashAnimSpeed = 1.6f;

        public static readonly string[] Combo = { "Standing 1H Magic Attack 01", "Standing 1H Magic Attack 02", "Standing 1H Magic Attack 03" };
        public static readonly string[] Heavy = { "Standing 2H Magic Attack 01", "Standing 2H Magic Attack 02", "Standing 2H Magic Attack 03", "Standing 2H Magic Attack 04", "Standing 2H Magic Attack 05" };
        public static readonly string[] Area = { "Standing 2H Magic Area Attack 01", "Standing 2H Magic Area Attack 02" };
        public static readonly string[] Cast = { "Standing 2H Cast Spell 01", "standing 1H cast spell 01" };

        public static readonly MoveDirection[] DashDirections = { MoveDirection.Forward, MoveDirection.Back, MoveDirection.Left, MoveDirection.Right };
        public static readonly string[] DashClips = { Sprint, "Standing Run Back", "Standing Run Left", "Standing Run Right" };

        public static readonly ClipSplit[] Splits =
        {
            new ClipSplit("standing 1H cast spell 01", ChargeStart, 0.15f, 0.32f, false),
            new ClipSplit("standing 1H cast spell 01", ChargeLoop, 0.32f, 0.45f, true),
        };

        public static readonly AttackKind[] Kinds = { AttackKind.Combo, AttackKind.Heavy, AttackKind.Cast, AttackKind.Area };

        public static string[] BuiltIn(AttackKind kind)
        {
            switch (kind)
            {
                case AttackKind.Combo: return Combo;
                case AttackKind.Heavy: return Heavy;
                case AttackKind.Cast: return Cast;
                default: return Area;
            }
        }

        public static string SlotState(AttackKind kind, int index) => $"{kind} {index + 1}";

        public static string SlotClip(AttackKind kind, int index)
        {
            var builtIn = BuiltIn(kind);
            return index < builtIn.Length ? builtIn[index] : $"BB Slot {kind} {index + 1}";
        }

        public static string DashState(MoveDirection local) => $"Dash {(local == MoveDirection.None ? MoveDirection.Back : local)}";

        public static string DashClip(MoveDirection local) => DashClips[System.Array.IndexOf(DashDirections, local == MoveDirection.None ? MoveDirection.Back : local)];

        public static string Reaction(HitDirection from, bool large) => $"Standing React {(large ? "Large" : "Small")} From {from}";

        public static string Death(HitDirection from)
        {
            switch (from)
            {
                case HitDirection.Front: return "Standing React Death Backward";
                case HitDirection.Back: return "Standing React Death Forward";
                case HitDirection.Left: return "Standing React Death Right";
                default: return "Standing React Death Left";
            }
        }
    }
}
