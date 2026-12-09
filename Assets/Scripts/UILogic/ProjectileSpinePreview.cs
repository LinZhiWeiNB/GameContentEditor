using System.Collections.Generic;
using System.Text;
using GameContentEditor;
using Google.Protobuf;
using RebornFrame.Spell;
using RebornFrame.Spell.Audio;
using RebornFrame.Spell.Spine;
using RebornFrame.Spell.Vfx;
using Spine.Unity;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 弹道预览走技能那套轨道解释器。跟随物体贴着弹道，每条编辑器轨道一个挂点，骨架从池里取。
    /// </summary>
    public static class ProjectileSpinePreview
    {
        const ulong Owner = 0xF000000000000001UL;

        static readonly SpellId PreviewSpell = SpellId.Combine(0, 100);
        static readonly List<PooledSpine> InUse = new List<PooledSpine>();
        static readonly List<PooledSpine> Free = new List<PooledSpine>();
        static readonly HashSet<string> Needed = new HashSet<string>();
        static readonly List<ProjectileFollower> Rigs = new List<ProjectileFollower>();

        static ProjectileFollower _rig;
        static BlobAssetReference<SpellCatalogBlob> _catalog;
        static string _signature = "";
        static int _phase = -1;
        static bool _sourceReady;

        sealed class PooledSpine
        {
            public string Key;
            public ISpineSpellObject View;
            public SpineUnitySkeleton Skeleton;
        }

        public static void Show(
            Vector3 position,
            Vector3 forward,
            IReadOnlyList<SpellPresentationTrack> tracks,
            float time,
            bool play,
            int phase)
        {
            var parent = SpellPreviewStage.PreviewRoot;
            if (parent == null)
            {
                Clear();
                return;
            }

            if (phase != _phase)
            {
                SpellPresentation.StopPreview();
                _phase = phase;
            }

            var rig = AcquireRig(parent);
            rig.Snap(position, forward);
            BindLanes(rig);
            Needed.Clear();
            if (!EnsureCatalog(tracks))
            {
                ReleaseUnused();
                return;
            }

            var rate = ProjectSession.LogicFrameRate;
            if (rate == 0)
                rate = ProjectSession.DefaultLogicFrameRate;
            SpellPresentation.SetFrameDuration(1f / rate);
            SpineSpellTracks.EnsureRegistered();
            try
            {
                SpellPresentation.ShowTime(_catalog, PreviewSpell, Owner, Mathf.Max(0f, time), play);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning(error.Message);
            }

            ReleaseUnused();
        }

        public static void Clear()
        {
            SpellPresentation.StopPreview();
            _phase = -1;
            _signature = "";
            if (_catalog.IsCreated)
                _catalog.Dispose();
            _catalog = default;
            Needed.Clear();
            ReleaseUnused();
            for (var i = 0; i < InUse.Count; i++)
                Park(InUse[i]);
            InUse.Clear();
            SpineSpellTracks.BindMount(Owner, null);
            SpineSpellTracks.SetMountedSource(null);
            VfxSpellTracks.BindAnchor(Owner, null);
            AudioSpellTracks.BindAnchor(Owner, null);
            _sourceReady = false;
            if (_rig != null)
            {
                _rig.Watch(0);
                _rig.gameObject.SetActive(false);
                Rigs.Add(_rig);
                _rig = null;
            }
        }

        static void BindLanes(ProjectileFollower rig)
        {
            SpineSpellTracks.BindMount(Owner, rig.SpineLane);
            VfxSpellTracks.BindAnchor(Owner, rig.VfxLane);
            AudioSpellTracks.BindAnchor(Owner, rig.AudioLane);
            if (_sourceReady)
                return;
            SpineSpellTracks.SetMountedSource(Acquire);
            _sourceReady = true;
        }

        static bool EnsureCatalog(IReadOnlyList<SpellPresentationTrack> tracks)
        {
            var signature = Signature(tracks);
            if (_catalog.IsCreated && signature == _signature)
                return true;
            if (_catalog.IsCreated)
            {
                SpellPresentation.StopPreview();
                _catalog.Dispose();
            }
            _catalog = default;
            _signature = signature;
            var definition = new SpellDefinitionData
            {
                Id = PreviewSpell,
                Activation = SpellActivation.Active,
                DurationFrames = 1,
            };
            if (tracks != null)
            {
                for (var i = 0; i < tracks.Count; i++)
                {
                    var clip = tracks[i];
                    if (clip == null || clip.TypeId != SpineSpellTracks.TypeId.Value)
                        continue;
                    var config = Read(clip);
                    if (string.IsNullOrEmpty(config.DataKey))
                        continue;
                    definition.PresentationTracks.Add(new SpellPresentationTrackAuthoring
                    {
                        TypeId = SpineSpellTracks.TypeId,
                        StartSeconds = Mathf.Max(0f, clip.StartSeconds),
                        DurationSeconds = Mathf.Max(0f, clip.DurationSeconds),
                        Parameters = config.ToByteArray(),
                    });
                }
            }

            try
            {
                _catalog = SpellCatalog.Build(
                    new[] { definition },
                    System.Array.Empty<BuffId>(),
                    Allocator.Persistent,
                    out _);
                return true;
            }
            catch (System.Exception error)
            {
                Debug.LogWarning(error.Message);
                _signature = "";
                return false;
            }
        }

        static string Signature(IReadOnlyList<SpellPresentationTrack> tracks)
        {
            var text = new StringBuilder();
            if (tracks == null)
                return text.ToString();
            for (var i = 0; i < tracks.Count; i++)
            {
                var clip = tracks[i];
                if (clip == null)
                    continue;
                text.Append(clip.TypeId).Append(':')
                    .Append(clip.StartSeconds).Append(':')
                    .Append(clip.DurationSeconds).Append(':');
                if (clip.Parameters != null)
                {
                    for (var b = 0; b < clip.Parameters.Length; b++)
                        text.Append(clip.Parameters[b]).Append(',');
                }

                text.Append(';');
            }

            return text.ToString();
        }

        static ISpineSpellSkeleton Acquire(string dataKey, Transform mount)
        {
            if (string.IsNullOrEmpty(dataKey) || mount == null)
                return null;
            Needed.Add(dataKey);
            for (var i = 0; i < InUse.Count; i++)
            {
                var used = InUse[i];
                if (used.Key != dataKey || used.View == null || used.View.GameObject == null)
                    continue;
                var usedTransform = used.View.GameObject.transform;
                usedTransform.SetParent(mount, false);
                usedTransform.localPosition = Vector3.zero;
                usedTransform.localRotation = Quaternion.identity;
                used.View.GameObject.SetActive(true);
                return used.Skeleton;
            }

            PooledSpine body = null;
            for (var i = Free.Count - 1; i >= 0; i--)
            {
                if (Free[i].Key != dataKey)
                    continue;
                body = Free[i];
                Free.RemoveAt(i);
                break;
            }

            if (body == null)
                body = Create(dataKey);
            if (body == null || body.View == null || body.View.GameObject == null)
                return null;
            var transform = body.View.GameObject.transform;
            transform.SetParent(mount, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            body.View.GameObject.SetActive(true);
            InUse.Add(body);
            return body.Skeleton;
        }

        static PooledSpine Create(string key)
        {
            var asset = Find(key);
            if (asset == null)
                return null;
            if (!ResourceLibrary.TryOpenSpine(asset, out var document, out var error))
            {
                if (!string.IsNullOrEmpty(error))
                    Debug.LogWarning(error);
                return null;
            }

            var setup = "";
            if (ResourceLibrary.TryReadSpineSetup(asset, out var text, out _) && !string.IsNullOrEmpty(text))
                setup = text;
            if (!SpineSpellLoading.TryCreate(SourceOf(document), new SpineLoadSettings(), setup, out var view, out error) || view == null)
            {
                if (!string.IsNullOrEmpty(error))
                    Debug.LogWarning(error);
                return null;
            }

            var bodyObject = view.GameObject;
            if (bodyObject == null)
            {
                view.Dispose();
                return null;
            }

            var animation = bodyObject.GetComponent<SkeletonAnimation>();
            if (animation == null)
            {
                view.Dispose();
                return null;
            }

            bodyObject.name = "ProjectileSpine";
            return new PooledSpine
            {
                Key = key,
                View = view,
                Skeleton = new SpineUnitySkeleton(animation, view),
            };
        }

        static void ReleaseUnused()
        {
            for (var i = InUse.Count - 1; i >= 0; i--)
            {
                if (Needed.Contains(InUse[i].Key))
                    continue;
                Park(InUse[i]);
                Free.Add(InUse[i]);
                InUse.RemoveAt(i);
            }
        }

        static void Park(PooledSpine body)
        {
            if (body == null || body.View == null || body.View.GameObject == null)
                return;
            body.View.GameObject.SetActive(false);
            body.View.GameObject.transform.SetParent(null, false);
        }

        static ProjectileFollower AcquireRig(Transform parent)
        {
            if (_rig != null)
                return _rig;
            if (Rigs.Count > 0)
            {
                _rig = Rigs[Rigs.Count - 1];
                Rigs.RemoveAt(Rigs.Count - 1);
                _rig.transform.SetParent(parent, false);
                _rig.gameObject.SetActive(true);
                return _rig;
            }

            var root = new GameObject("ProjectileFollow");
            root.transform.SetParent(parent, false);
            var follower = root.AddComponent<ProjectileFollower>();
            follower.SpineLane = Lane(root.transform, "Spine");
            follower.VfxLane = Lane(root.transform, "Vfx");
            follower.AudioLane = Lane(root.transform, "Audio");
            _rig = follower;
            return follower;
        }

        static Transform Lane(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        static SpineSpellTrackConfig Read(SpellPresentationTrack clip)
        {
            try
            {
                if (clip.Parameters != null && clip.Parameters.Length > 0)
                    return SpineSpellTrackConfig.Parser.ParseFrom(clip.Parameters);
            }
            catch (System.Exception)
            {
            }

            return new SpineSpellTrackConfig { Speed = 1f };
        }

        static ResourceAsset Find(string key)
        {
            var assets = ResourceLibrary.List();
            for (var i = 0; i < assets.Count; i++)
            {
                var asset = assets[i];
                if (asset != null && asset.Key == key && ResourceLibrary.IsSpine(asset.Kind))
                    return asset;
            }

            return null;
        }

        static SpineSkeletonBytes SourceOf(ResourceLibrary.SpineDocument document)
        {
            var source = new SpineSkeletonBytes();
            source.Skeleton = document.Skeleton;
            source.Binary = document.Binary;
            source.Atlas = document.Atlas;
            for (var i = 0; i < document.Pages.Count; i++)
            {
                var page = document.Pages[i];
                source.Pages.Add(new SpineAtlasPage { Name = page.Name, Png = page.Bytes });
            }

            return source;
        }
    }
}
