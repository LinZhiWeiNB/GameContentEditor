using RebornFrame.Spell;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 跟着一颗弹道走。各表现轨道挂在它下面自己的变换上。
    /// </summary>
    public sealed class ProjectileFollower : MonoBehaviour
    {
        public Transform SpineLane;
        public Transform VfxLane;
        public Transform AudioLane;

        ulong _shotId;
        bool _hasPrevious;
        Vector3 _previous;
        Vector3 _current;
        Quaternion _previousFacing = Quaternion.identity;
        Quaternion _currentFacing = Quaternion.identity;
        float _sampledAt;
        float _step = 1f / 30f;
        float _speedPerTick;

        public void Snap(Vector3 position, Vector3 forward)
        {
            _shotId = 0;
            transform.SetPositionAndRotation(position, Facing(forward));
        }

        public void Watch(ulong shotId)
        {
            _shotId = shotId;
            _hasPrevious = false;
        }

        void LateUpdate()
        {
            if (_shotId == 0 || !ProjectileRuntime.TryGetPose(_shotId, out var pose))
                return;

            var position = new Vector3(pose.X, pose.Y, pose.Z);
            var facing = Facing(new Vector3(pose.ForwardX, pose.ForwardY, pose.ForwardZ));
            var step = pose.StepSeconds > 0.0001f ? pose.StepSeconds : 1f / 30f;
            if (!_hasPrevious || (position - _current).sqrMagnitude > 0.0000001f || Quaternion.Angle(facing, _currentFacing) > 0.1f)
            {
                _previous = _hasPrevious ? _current : position;
                _previousFacing = _hasPrevious ? _currentFacing : facing;
                _current = position;
                _currentFacing = facing;
                _sampledAt = Time.unscaledTime;
                _step = step;
                _speedPerTick = pose.SpeedPerTick;
                _hasPrevious = true;
            }

            var since = Time.unscaledTime - _sampledAt;
            if (since <= _step)
            {
                var weight = _step <= 0.0001f ? 1f : since / _step;
                transform.SetPositionAndRotation(
                    Vector3.Lerp(_previous, _current, weight),
                    Quaternion.Slerp(_previousFacing, _currentFacing, weight));
                return;
            }

            var extra = since - _step;
            var velocity = _currentFacing * Vector3.forward * (_speedPerTick / _step);
            transform.SetPositionAndRotation(_current + velocity * extra, _currentFacing);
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
