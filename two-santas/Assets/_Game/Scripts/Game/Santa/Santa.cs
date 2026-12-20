using System;
using System.Collections.Generic;
using TwoSantas.Core;
using UnityEngine;

namespace TwoSantas.Game
{
    // 두 산타가 모두 입력과 방향을 확정한 다음에 펀치와 잡기를 판정한다.
    [DefaultExecutionOrder(-100)]
    public sealed class Santa : MonoBehaviour
    {
        private static readonly Vector3 CenterOffset = Vector3.up * (MassStats.Height * .5f);
        private static readonly List<Santa> Active = new List<Santa>();

        public SantaId Id { get; private set; }
        public MassPool Pool { get; private set; }
        public int Mass => Pool.Get(Id);
        public SantaState State { get; private set; }
        public Rigidbody Body { get; private set; }
        public CapsuleCollider Capsule { get; private set; }
        public Vector3 Feet => Center - CenterOffset;
        public Vector3 Center => Body.position;
        public Vector3 Facing { get; private set; } = Vector3.right;
        public InputFrame FixedInput { get; private set; }
        public bool RollingEnabled { get; set; }
        internal bool CanRoll => RollingEnabled && !BellyDown && Mass >= 5 && State == SantaState.Normal && Time.fixedTime >= assistedUntil;
        public float RollSpeed => CanRoll ? Vector3.ProjectOnPlane(Body.linearVelocity, Vector3.up).magnitude : 0f;
        public bool IsRolling => RollSpeed > .25f;
        // Sample before the solver cancels the component normal to a breakable wall.
        public Vector3 RollVelocity { get; private set; }
        internal bool BellyDown { get; private set; }
        internal float BellyHeight => Mathf.Clamp(.38f + .006f * Pool.Kg(Id), .79f, 1.24f);
        internal Santa Partner { get; private set; }
        internal SantaPunch Punch { get; private set; }
        public event Action<SantaState> StateChanged;

        private ISantaInput input;
        private InputFrame pending;
        private SantaMotor motor;
        private PhysicsMaterial material;
        internal Vector3 LookHeading;
        private float assistedUntil, bracedAt;
        private Vector3 reboundKick;
        private bool UseGravity => !Body.isKinematic && (Pool.IsSurvival || Mass != 0 || State == SantaState.Starved);

        internal void Assist(Vector3 velocity, float duration = .48f)
        {
            CancelPose();
            Body.linearVelocity = velocity;
            assistedUntil = Time.fixedTime + duration;
        }

        internal bool PrepareBelly()
        {
            if (!Pool.IsCity || State != SantaState.Normal || Time.fixedTime < assistedUntil ||
                Mathf.Abs(Body.linearVelocity.y) > .6f || !motor.Grounded(this, out var normal) || normal.y < .985f)
                return false;
            CancelPose();
            BellyDown = true;
            bracedAt = Time.fixedTime;
            Body.linearVelocity = Vector3.zero;
            return true;
        }

        internal void CancelPose()
        {
            BellyDown = false;
            reboundKick = RollVelocity = Vector3.zero;
        }

        internal void Rebound(float upwards, Vector3 kick)
        {
            assistedUntil = 0;
            reboundKick = kick;
            Body.linearVelocity = Vector3.up * upwards;
        }

        public static Santa Create(SantaId id, MassPool pool, ISantaInput input, Vector3 feet, bool faceLeft = false)
        {
            var go = new GameObject(id + " Santa");
            go.SetActive(false);
            go.transform.position = feet + CenterOffset;
            var santa = go.AddComponent<Santa>();
            santa.Id = id;
            santa.Pool = pool;
            santa.input = input;
            santa.Facing = faceLeft ? Vector3.left : Vector3.right;
            santa.Capsule = go.AddComponent<CapsuleCollider>();
            santa.Capsule.height = MassStats.Height;
            santa.Capsule.radius = PhysicsTuning.Current.Radius(santa.Mass);
            santa.material = new PhysicsMaterial("Santa")
            {
                dynamicFriction = 0,
                staticFriction = 0,
                frictionCombine = PhysicsMaterialCombine.Minimum
            };
            santa.Capsule.sharedMaterial = santa.material;
            santa.Body = go.AddComponent<Rigidbody>();
            santa.Body.mass = 1;
            // 짧은 경직 중에 강하게 밀리는 설정에서도 벽을 건너뛰지 않게 한다.
            santa.Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            santa.Body.freezeRotation = true;
            santa.Body.useGravity = santa.UseGravity;
            santa.motor = go.AddComponent<SantaMotor>();
            santa.Punch = go.AddComponent<SantaPunch>();

            go.SetActive(true);
            return santa;
        }

        private void OnEnable()
        {
            // 같은 방의 두 산타만 서로 통과할 수 있게 한다.
            foreach (var other in Active)
                if (other.Pool == Pool)
                {
                    Partner = other;
                    other.Partner = this;
                    Physics.IgnoreCollision(Capsule, other.Capsule);
                }
            Active.Add(this);
        }

        private void OnDisable()
        {
            if (Partner) Partner.Partner = null;
            Partner = null;
            Active.Remove(this);
            pending = FixedInput = default;
        }

        private void OnDestroy()
        {
            if (material) Destroy(material);
        }

        private void Update()
        {
            InputFrame frame = input.Read();
            pending.Move = frame.Move;
            pending.Jump |= frame.Jump;
            pending.Punch |= frame.Punch;
            pending.Grab |= frame.Grab;
        }

        private void FixedUpdate()
        {
            FixedInput = pending;
            pending.Jump = pending.Punch = pending.Grab = false;
            Body.useGravity = UseGravity;
            Punch.AdvanceRagdoll();
            motor.Resize(this);
            RollVelocity = Vector3.zero;
            if (State != SantaState.Normal) return;

            Vector3 movement = new Vector3(FixedInput.Move.x, 0, FixedInput.Move.y);
            if (BellyDown)
            {
                if (FixedInput.Jump || FixedInput.Punch || (movement.sqrMagnitude > .02f && Time.fixedTime > bracedAt + .2f)
                    || !motor.Grounded(this, out _))
                    CancelPose();
                else
                {
                    Body.linearVelocity = Vector3.up * Body.linearVelocity.y;
                    return;
                }
            }
            if (LookHeading.sqrMagnitude > 0) Facing = LookHeading;
            else if (movement.sqrMagnitude > 0) Facing = movement.normalized;
            if (Time.fixedTime < assistedUntil) return;
            motor.Move(this, movement);
            if (reboundKick.sqrMagnitude > 0)
            {
                if (!CanRoll) Body.linearVelocity += reboundKick;
                reboundKick = Vector3.MoveTowards(reboundKick, Vector3.zero, 13 * Time.fixedDeltaTime);
            }
            if (CanRoll) RollVelocity = Body.linearVelocity;
        }

        public void SetState(SantaState next)
        {
            if (State == next) return;
            CancelPose();

            bool kinematic = next != SantaState.Normal && next != SantaState.Ragdoll && next != SantaState.Starved;
            bool standUp = State == SantaState.Ragdoll;
            if (!Body.isKinematic)
            {
                if (kinematic || next == SantaState.Starved) Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            Body.isKinematic = kinematic;
            Body.freezeRotation = next != SantaState.Ragdoll;
            if (standUp)
            {
                Body.rotation = Quaternion.identity;
                motor.ResolveOverlaps(this);
            }
            State = next;
            Body.useGravity = UseGravity;
            StateChanged?.Invoke(next);
        }

        internal void Face(Vector3 direction) => Facing = direction;

        public void Teleport(Vector3 feet)
        {
            CancelPose();
            pending = FixedInput = default;
            if (!Body.isKinematic)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            assistedUntil = 0;
            Body.position = feet + CenterOffset;
        }
    }
}
