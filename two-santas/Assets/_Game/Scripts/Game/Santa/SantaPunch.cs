using System;
using TwoSantas.Core;
using UnityEngine;

namespace TwoSantas.Game
{
    public sealed class SantaPunch : MonoBehaviour
    {
        public event Action<bool> Landed;
        internal event Action Swung;
        internal event Action Hit;

        private Santa santa;
        private double lastPunch = double.NegativeInfinity;
        private double recovery;
        private Vector3 push;

        private void Awake() => santa = GetComponent<Santa>();

        private void FixedUpdate()
        {
            var other = santa.Partner;
            // 한 쌍의 입력을 한 번만 처리한다. 두 판정이 끝날 때까지 질량이나 상태를 바꾸지 않는다.
            if (other && santa.Id == SantaId.Green) return;
            var first = Aim(other);
            var second = other ? other.Punch.Aim(santa) : default;

            // 양쪽이 동시에 1씩 주고받으면 중간 질량을 외부에 알리지 않는다.
            if (first.Transfer && second.Transfer && santa.Pool.Weight != null)
            {
                var weights = santa.Pool.Weight;
                int a = weights.Release(santa.Id), b = weights.Release(other.Id);
                weights.Collect(a, other.Id);
                weights.Collect(b, santa.Id);
            }
            else if (first.Transfer != second.Transfer)
                santa.Pool.TryPunch(first.Transfer ? santa.Id : other.Id);

            Strike(first);
            if (other) other.Punch.Strike(second);
        }

        private readonly struct Swing
        {
            public readonly bool Started, Transfer;
            public readonly Santa Friend;
            public readonly IPunchable Prop;

            public Swing(Santa friend, IPunchable prop)
            {
                Started = true;
                Friend = friend;
                Prop = prop;
                Transfer = friend && friend.Pool.PunchTransfers && friend.Mass > 0;
            }
        }

        private Swing Aim(Santa other)
        {
            var tuning = PhysicsTuning.Current;
            if (!santa.FixedInput.Punch || Time.fixedTimeAsDouble - lastPunch + 1e-6 < tuning.cooldown)
                return default;
            if (santa.State != SantaState.Normal && santa.State != SantaState.Hanging) return default;
            lastPunch = Time.fixedTimeAsDouble;

            var from = santa.Center;
            if (other && other.State != SantaState.Parked && other.State != SantaState.Launched && other.State != SantaState.Starved &&
                PunchTargeting.CanHit(from, santa.Facing, other.Center, other.State == SantaState.Stuck,
                    tuning.reach, tuning.angle))
                return new Swing(other, null);

            // 친구가 없으면 가장 가까운 상자의 표면을 기준으로 고른다.
            IPunchable nearest = null;
            float best = float.PositiveInfinity;
            foreach (var collider in Physics.OverlapSphere(from, tuning.reach))
            {
                var target = collider.GetComponentInParent<IPunchable>();
                if (target == null) continue;
                var point = target.ClosestPoint(from);
                float distance = (point - from).sqrMagnitude;
                if (distance < best && PunchTargeting.CanHit(from, santa.Facing, point, false,
                    tuning.reach, tuning.angle))
                {
                    nearest = target;
                    best = distance;
                }
            }
            return new Swing(null, nearest);
        }

        private void Strike(Swing swing)
        {
            if (!swing.Started) return;
            Swung?.Invoke();
            if (swing.Friend)
                swing.Friend.Punch.Receive(santa);
            else if (swing.Prop != null)
                swing.Prop.OnPunched(santa);
            else return;
            Landed?.Invoke(swing.Transfer);
        }

        private void Receive(Santa attacker)
        {
            Hit?.Invoke();
            if (santa.Body.isKinematic) return;
            var tuning = PhysicsTuning.Current;
            Vector3 direction = santa.Center - attacker.Center;
            direction.y = 0;
            direction = direction.sqrMagnitude < .0001f ? attacker.Facing : direction.normalized;
            recovery = Time.fixedTimeAsDouble + tuning.stun;
            push = direction * (tuning.push / tuning.stun);
            santa.SetState(SantaState.Ragdoll);
            santa.Body.angularVelocity = Vector3.Cross(Vector3.up, direction) * 6;
            AdvanceRagdoll();
        }

        internal void AdvanceRagdoll()
        {
            if (santa.State != SantaState.Ragdoll) return;
            if (Time.fixedTimeAsDouble + 1e-6 >= recovery)
            {
                santa.SetState(SantaState.Normal);
                return;
            }

            // 충돌에 의한 수직 이동은 유지하고, 마지막 틱은 남은 시간만큼만 민다.
            var body = santa.Body;
            var fraction = Mathf.Min(1, (float)(recovery - Time.fixedTimeAsDouble) / Time.fixedDeltaTime);
            body.linearVelocity = push * fraction + Vector3.up * body.linearVelocity.y;
        }
    }
}
