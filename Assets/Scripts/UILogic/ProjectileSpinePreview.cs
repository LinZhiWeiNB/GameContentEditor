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
        const ulong OwnerBase = 0xF000000000000000UL;

        static readonly SpellId PreviewSpell = SpellId.Combine(0, 100);
        static readonly List<PooledSpine> InUse = new List<PooledSpine>();
        static readonly List<PooledSpine> Free = new List<PooledSpine>();
        static readonly List<ProjectileFollower> Rigs = new List<ProjectileFollower>();
        static readonly Dictionary<ulong, ProjectileFollower> RigsByOwner = new Dictionary<ulong, ProjectileFollower>();
        static readonly Dictionary<ulong, HeldCatalog> Catalogs = new Dictionary<ulong, HeldCatalog>();
        static readonly List<View> Batch = new List<View>();
        static readonly HashSet<ulong> Keep = new HashSet<ulong>();
        static readonly List<ulong> DropIds = new List<ulong>();

        static int _stamp;
        static bool _sourceReady;

        sealed class View
        {
            public ulong Id;
            public Vector3 Position;
            public Vector3 Forward;
            public IReadOnlyList<SpellPresentationTrack> Tracks;
            public float Time;
        }

        sealed class HeldCatalog
        {
            public BlobAssetReference<SpellCatalogBlob> Catalog;
            public string Signature = "";
        }

        sealed class PooledSpine
        {
            public string Key;
            public ISpineSpellObject View;
            public SpineUnitySkeleton Skeleton;
            public int Stamp;
        }

        public static void Show(
            Vector3 position,
            Vector3 forward,
            IReadOnlyList<SpellPresentationTrack> tracks,
            float time,
            bool play,
            int phase)
        {
            Batch.Clear();
            Batch.Add(new View
            {
                Id = 1,
                Position = position,
                Forward = forward,
                Tracks = tracks,
                Time = time,
            });
            Show(Batch, play);
        }

        public static void Show(IReadOnlyList<SpellPreviewSim.Shot> shots, bool play)
        {
            Batch.Clear();
            if (shots != null)
            {
                for (var i = 0; i < shots.Count; i++)
                {
                    var shot = shots[i];
                    if (shot == null || shot.Id == 0 || shot.ProjectileId == 0)
                        continue;
                    var record = ProjectileLibrary.Find(shot.ProjectileId);
                    if (record == null)
                        continue;
                    var forward = shot.Facing.sqrMagnitude > 0.0001f ? shot.Facing : Vector3.forward;
                    Batch.Add(new View
                    {
                        Id = shot.Id,
                        Position = shot.Position,
                        Forward = forward,
                        Tracks = record.Phase(shot.Phase),
                        Time = shot.PhaseTime,
                    });
                }
            }

            Show(Batch, play);
        }

        public static void Clear()
        {
            DropIds.Clear();
            foreach (var pair in RigsByOwner)
                DropIds.Add(pair.Key);
            for (var i = 0; i < DropIds.Count; i++)
                Forget(DropIds[i]);
            SpellPresentation.StopPreview();
            _stamp++;
            ReleaseUnused();
            for (var i = 0; i < InUse.Count; i++)
                Park(InUse[i]);
            InUse.Clear();
            SpineSpellTracks.SetMountedSource(null);
            _sourceReady = false;
        }

        static void Show(List<View> views, bool play)
        {
            SpellPreviewStage.ShowProjectiles(null);
            var parent = SpellPreviewStage.PreviewRoot;
            if (parent == null)
            {
                Clear();
                return;
            }

            var rate = ProjectSession.LogicFrameRate;
            if (rate == 0)
                rate = ProjectSession.DefaultLogicFrameRate;
            SpellPresentation.SetFrameDuration(1f / rate);
            SpineSpellTracks.EnsureRegistered();
            _stamp++;
            Keep.Clear();
            for (var i = 0; i < views.Count; i++)
            {
                var view = views[i];
                if (view == null)
                    continue;
                var owner = OwnerOf(view.Id);
                Keep.Add(owner);
                var rig = Rig(owner, parent);
                rig.Snap(view.Position, view.Forward);
                BindLanes(owner, rig);
                var catalog = EnsureCatalog(owner, view.Tracks);
                if (!catalog.IsCreated)
                    continue;
                try
                {
                    SpellPresentation.ShowTime(catalog, PreviewSpell, owner, Mathf.Max(0f, view.Time), play);
                }
                catch (System.Exception error)
                {
                    Debug.LogWarning(error.Message);
                }
            }

            DropIds.Clear();
            foreach (var pair in RigsByOwner)
            {
                if (!Keep.Contains(pair.Key))
                    DropIds.Add(pair.Key);
            }

            for (var i = 0; i < DropIds.Count; i++)
                Forget(DropIds[i]);
            StampKept();
            ReleaseUnused();
        }

        static void StampKept()
        {
            foreach (var pair in RigsByOwner)
            {
                if (!Keep.Contains(pair.Key) || pair.Value == null || pair.Value.SpineLane == null)
                    continue;
                var lane = pair.Value.SpineLane;
                for (var i = 0; i < InUse.Count; i++)
                {
                    var body = InUse[i];
                    if (body.View == null || body.View.GameObject == null)
                        continue;
                    if (body.View.GameObject.transform.parent == lane)
                        body.Stamp = _stamp;
                }
            }
        }

        static ulong OwnerOf(ulong id)
        {
            return OwnerBase + (id == 0 ? 1UL : id);
        }

        static void BindLanes(ulong owner, ProjectileFollower rig)
        {
            SpineSpellTracks.BindMount(owner, rig.SpineLane);
            VfxSpellTracks.BindAnchor(owner, rig.VfxLane);
            AudioSpellTracks.BindAnchor(owner, rig.AudioLane);
            if (_sourceReady)
                return;
            SpineSpellTracks.SetMountedSource(Acquire);
            _sourceReady = true;
        }

        static void Forget(ulong owner)
        {
            SpellPresentation.StopPreview(owner);
            if (Catalogs.TryGetValue(owner, out var held) && held.Catalog.IsCreated)
                held.Catalog.Dispose();
            Catalogs.Remove(owner);
            SpineSpellTracks.BindMount(owner, null);
            VfxSpellTracks.BindAnchor(owner, null);
            AudioSpellTracks.BindAnchor(owner, null);
            if (RigsByOwner.TryGetValue(owner, out var rig))
                ParkRig(rig);
            RigsByOwner.Remove(owner);
        }

        static BlobAssetReference<SpellCatalogBlob> EnsureCatalog(ulong owner, IReadOnlyList<SpellPresentationTrack> tracks)
        {
            var signature = Signature(tracks);
            if (!Catalogs.TryGetValue(owner, out var held))
            {
                held = new HeldCatalog();
                Catalogs[owner] = held;
            }

            if (held.Catalog.IsCreated && held.Signature == signature)
                return held.Catalog;
            if (held.Catalog.IsCreated)
            {
                SpellPresentation.StopPreview(owner);
                held.Catalog.Dispose();
                held.Catalog = default;
            }

            held.Signature = signature;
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
                held.Catalog = SpellCatalog.Build(
                    new[] { definition },
                    System.Array.Empty<BuffId>(),
                    Allocator.Persistent,
                    out _);
                return held.Catalog;
            }
            catch (System.Exception error)
            {
                Debug.LogWarning(error.Message);
                held.Signature = "";
                return default;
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
            for (var i = 0; i < InUse.Count; i++)
            {
                var used = InUse[i];
                if (used.Key != dataKey || used.View == null || used.View.GameObject == null)
                    continue;
                var usedTransform = used.View.GameObject.transform;
                if (usedTransform.parent != null && usedTransform.parent != mount)
                    continue;
                Attach(used, mount);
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
            Attach(body, mount);
            if (!InUse.Contains(body))
                InUse.Add(body);
            return body.Skeleton;
        }

        static void Attach(PooledSpine body, Transform mount)
        {
            var transform = body.View.GameObject.transform;
            SpineFacingAdapt.Release(transform);
            transform.SetParent(mount, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            body.View.GameObject.SetActive(true);
            body.Stamp = _stamp;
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
                if (InUse[i].Stamp == _stamp)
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
            var transform = body.View.GameObject.transform;
            SpineFacingAdapt.Release(transform);
            body.View.GameObject.SetActive(false);
            transform.SetParent(null, false);
        }

        static ProjectileFollower Rig(ulong owner, Transform parent)
        {
            if (RigsByOwner.TryGetValue(owner, out var rig) && rig != null)
            {
                rig.transform.SetParent(parent, false);
                rig.gameObject.SetActive(true);
                return rig;
            }

            rig = TakeRig(parent);
            RigsByOwner[owner] = rig;
            return rig;
        }

        static ProjectileFollower TakeRig(Transform parent)
        {
            ProjectileFollower rig;
            if (Rigs.Count > 0)
            {
                rig = Rigs[Rigs.Count - 1];
                Rigs.RemoveAt(Rigs.Count - 1);
            }
            else
            {
                var root = new GameObject("ProjectileFollow");
                rig = root.AddComponent<ProjectileFollower>();
                rig.SpineLane = Lane(root.transform, "Spine");
                rig.VfxLane = Lane(root.transform, "Vfx");
                rig.AudioLane = Lane(root.transform, "Audio");
            }

            rig.transform.SetParent(parent, false);
            rig.gameObject.SetActive(true);
            return rig;
        }

        static void ParkRig(ProjectileFollower rig)
        {
            if (rig == null)
                return;
            rig.Watch(Entity.Null);
            DetachLane(rig.SpineLane);
            rig.gameObject.SetActive(false);
            if (!Rigs.Contains(rig))
                Rigs.Add(rig);
        }

        static void DetachLane(Transform lane)
        {
            if (lane == null)
                return;
            for (var i = lane.childCount - 1; i >= 0; i--)
            {
                var child = lane.GetChild(i);
                SpineFacingAdapt.Release(child);
                child.SetParent(null, false);
            }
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
