using System.Collections.Generic;
using GameContentEditor;
using RebornFrame.Spell.Spine;
using Spine.Unity;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 挂在骨架的挂点上。勾选面向摄像头时，骨架正面背对摄像机，画出的脸才朝向镜头。
    /// 自动群组按单位和摄像机在水平面上的朝向选。
    /// </summary>
    public sealed class SpineFacingAdapt : MonoBehaviour
    {
        readonly List<Watched> _watched = new List<Watched>();

        sealed class Watched
        {
            public Transform Skeleton;
            public ISpineSpellObject View;
            public string Group = "";
            public bool Mirrored;
            public bool ScaleReady;
            public float BaseScaleX = 1f;
            public bool Turned;
            public Quaternion Facing = Quaternion.identity;
            public Quaternion Applied = Quaternion.identity;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            SpineSpellTracks.PrepareClip = OnClip;
        }

        public static void OnClip(ISpineSpellSkeleton skeleton)
        {
            if (!(skeleton is SpineUnitySkeleton unity) || unity.Animation == null)
                return;
            Ensure(unity.Animation.transform, unity.View);
        }

        public static void Ensure(Transform skeleton, ISpineSpellObject view)
        {
            if (skeleton == null)
                return;
            var host = HostOf(skeleton);
            var adapt = host.GetComponent<SpineFacingAdapt>();
            if (adapt == null)
                adapt = host.gameObject.AddComponent<SpineFacingAdapt>();
            adapt.Watch(skeleton, view);
        }

        /// <summary>骨架放回对象池前摘掉群组和镜像记录。镜像比例先还原，避免下一发把翻转当成原始比例。</summary>
        public static void Release(Transform skeleton)
        {
            if (skeleton == null)
                return;
            ReleaseFrom(skeleton.GetComponent<SpineFacingAdapt>(), skeleton);
            var parent = skeleton.parent;
            if (parent != null)
                ReleaseFrom(parent.GetComponent<SpineFacingAdapt>(), skeleton);
        }

        static void ReleaseFrom(SpineFacingAdapt adapt, Transform skeleton)
        {
            if (adapt == null)
                return;
            var watched = adapt._watched;
            for (var i = watched.Count - 1; i >= 0; i--)
            {
                if (watched[i].Skeleton != skeleton)
                    continue;
                RestoreScale(watched[i]);
                watched.RemoveAt(i);
            }
        }

        static Transform HostOf(Transform skeleton)
        {
            var parent = skeleton.parent;
            if (parent == null || parent.GetComponent<SkeletonAnimation>() != null || parent.GetComponent<PreviewActor>() != null)
                return skeleton;
            if (parent.GetComponent<SpineFacingAdapt>() != null)
                return parent;
            for (var i = 0; i < parent.childCount; i++)
            {
                var child = parent.GetChild(i);
                if (child == skeleton)
                    continue;
                if (child.GetComponent<SkeletonAnimation>() != null || child.GetComponent<PreviewActor>() != null)
                    return skeleton;
            }

            return parent;
        }

        void Watch(Transform skeleton, ISpineSpellObject view)
        {
            for (var i = 0; i < _watched.Count; i++)
            {
                if (_watched[i].Skeleton != skeleton)
                    continue;
                _watched[i].View = view;
                return;
            }

            _watched.Add(new Watched { Skeleton = skeleton, View = view, Facing = skeleton.rotation });
        }

        void LateUpdate()
        {
            var settings = ProjectSession.CurrentSpineLook();
            var camera = Camera.main;
            for (var i = _watched.Count - 1; i >= 0; i--)
            {
                var item = _watched[i];
                if (item.Skeleton == null || (!ReferenceEquals(item.Skeleton, transform) && item.Skeleton.parent != transform))
                {
                    _watched.RemoveAt(i);
                    continue;
                }

                var facing = FacingOf(item);
                if (settings != null && settings.AutoGroup && camera != null)
                    ApplyGroup(item, settings, facing, camera.transform.forward);
                else
                    ApplyMirror(item, false);
                if (settings != null && settings.FaceCamera && camera != null)
                    FaceCamera(item, settings, camera);
                else if (item.Turned)
                    Restore(item);
            }
        }

        Vector3 FacingOf(Watched item)
        {
            var follower = item.Skeleton.GetComponentInParent<ProjectileFollower>();
            if (follower != null)
                return follower.transform.forward;
            if (!ReferenceEquals(item.Skeleton, transform))
                return transform.forward;
            var current = item.Skeleton.rotation;
            if (!item.Turned || Quaternion.Angle(current, item.Applied) > 0.5f)
                item.Facing = current;
            return item.Facing * Vector3.forward;
        }

        void FaceCamera(Watched item, SpineLookSettings settings, Camera camera)
        {
            var skeleton = item.Skeleton;
            var animation = skeleton.GetComponent<SkeletonAnimation>();
            var root = animation != null && animation.Skeleton != null ? animation.Skeleton.RootBone : null;
            var pivot = root != null ? root.GetWorldPosition(skeleton) : skeleton.position;
            var toCamera = camera.transform.position - pivot;
            if (toCamera.sqrMagnitude <= 0.0001f)
                return;
            var away = -toCamera;
            var look = Quaternion.LookRotation(away.normalized, Vector3.up);
            var euler = look.eulerAngles;
            if (settings.IgnoreX)
                euler.x = 0f;
            if (settings.IgnoreY)
                euler.y = 0f;
            if (settings.IgnoreZ)
                euler.z = 0f;
            var rotation = Quaternion.Euler(euler);
            skeleton.rotation = rotation;
            if (root != null)
            {
                var moved = root.GetWorldPosition(skeleton);
                skeleton.position += pivot - moved;
            }

            item.Applied = skeleton.rotation;
            item.Turned = true;
        }

        static void Restore(Watched item)
        {
            item.Turned = false;
            if (item.Skeleton == null)
                return;
            var adapt = item.Skeleton.GetComponent<SpineFacingAdapt>();
            if (adapt != null && ReferenceEquals(adapt.transform, item.Skeleton))
            {
                item.Skeleton.rotation = item.Facing;
                return;
            }

            item.Skeleton.localRotation = Quaternion.identity;
            item.Skeleton.localPosition = Vector3.zero;
        }

        static void ApplyGroup(Watched item, SpineLookSettings settings, Vector3 forward, Vector3 cameraForward)
        {
            var count = settings.Groups.Count;
            if (count <= 0)
                return;
            var flatForward = Flat(forward);
            var flatCamera = Flat(cameraForward);
            if (flatForward.sqrMagnitude <= 0.0001f || flatCamera.sqrMagnitude <= 0.0001f)
                return;
            var angle = Vector3.SignedAngle(flatCamera, flatForward, Vector3.up);
            if (angle < 0f)
                angle += 360f;
            angle -= settings.GroupOffsetDegrees;
            angle %= 360f;
            if (angle < 0f)
                angle += 360f;
            var sector = 360f / count;
            var index = Mathf.FloorToInt((angle + sector * 0.5f) / sector) % count;
            var name = settings.Groups[index] ?? "";
            var mirror = index < settings.Mirrors.Count && settings.Mirrors[index];
            if (name.Length > 0 && item.View != null && !string.Equals(name, item.Group, System.StringComparison.Ordinal))
            {
                item.Group = name;
                item.View.SetGroup(name);
            }

            ApplyMirror(item, mirror);
        }

        static void ApplyMirror(Watched item, bool mirror)
        {
            if (item.Skeleton == null)
                return;
            var animation = item.Skeleton.GetComponent<SkeletonAnimation>();
            if (animation == null || animation.Skeleton == null)
                return;
            if (!item.ScaleReady)
            {
                var scale = animation.Skeleton.ScaleX;
                item.BaseScaleX = Mathf.Abs(scale) < 0.0001f ? 1f : scale;
                item.ScaleReady = true;
            }

            var sign = item.BaseScaleX < 0f ? -1f : 1f;
            animation.Skeleton.ScaleX = Mathf.Abs(item.BaseScaleX) * (mirror ? -sign : sign);
            animation.Skeleton.UpdateWorldTransform(Spine.Physics.Pose);
            item.Mirrored = mirror;
        }

        static void RestoreScale(Watched item)
        {
            if (item.ScaleReady && item.Skeleton != null)
            {
                var animation = item.Skeleton.GetComponent<SkeletonAnimation>();
                if (animation != null && animation.Skeleton != null)
                {
                    var sign = item.BaseScaleX < 0f ? -1f : 1f;
                    animation.Skeleton.ScaleX = Mathf.Abs(item.BaseScaleX) * sign;
                    animation.Skeleton.UpdateWorldTransform(Spine.Physics.Pose);
                }
            }

            item.ScaleReady = false;
            item.Mirrored = false;
            item.Group = "";
            item.Turned = false;
        }

        static Vector3 Flat(Vector3 value)
        {
            value.y = 0f;
            return value.sqrMagnitude <= 0.0001f ? Vector3.zero : value.normalized;
        }
    }
}
