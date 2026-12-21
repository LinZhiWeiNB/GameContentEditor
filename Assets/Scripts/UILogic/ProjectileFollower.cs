using RebornFrame.Spell;
using Unity.Entities;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 跟着一颗弹道实体走。各表现轨道挂在它下面自己的变换上。
    /// </summary>
    public sealed class ProjectileFollower : MonoBehaviour
    {
        public Transform SpineLane;
        public Transform VfxLane;
        public Transform AudioLane;

        Entity _mount;

        public void Snap(Vector3 position, Vector3 forward)
        {
            _mount = Entity.Null;
            ResetLane(SpineLane);
            ResetLane(VfxLane);
            ResetLane(AudioLane);
            transform.SetPositionAndRotation(position, Facing(forward));
        }

        static void ResetLane(Transform lane)
        {
            if (lane == null)
                return;
            lane.localPosition = Vector3.zero;
            lane.localRotation = Quaternion.identity;
        }

        public void Watch(Entity mount)
        {
            _mount = mount;
        }

        void LateUpdate()
        {
            if (_mount == Entity.Null)
                return;
            ProjectileRuntime.Present(Time.unscaledTime);
            if (!ProjectileRuntime.TryReadMount(_mount, out var position, out var rotation))
                return;
            transform.SetPositionAndRotation(position, rotation);
        }

        static Quaternion Facing(Vector3 forward)
        {
            if (forward.sqrMagnitude <= 0.0001f)
                return Quaternion.identity;
            var direction = forward.normalized;
            var up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.999f ? Vector3.forward : Vector3.up;
            return Quaternion.LookRotation(direction, up);
        }
    }
}
