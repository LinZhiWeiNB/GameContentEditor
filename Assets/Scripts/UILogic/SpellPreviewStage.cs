using System;
using System.Collections.Generic;
using FairyGUI;
using RebornFrame.Spell.Spine;
using GameContentEditor;
using Spine.Unity;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 技能预览场地。Awake 记下主相机当时的位置、角度和视野，重置时回到这一帧。
    /// </summary>
    public class SpellPreviewStage : MonoBehaviour
    {
        struct Pose
        {
            public Vector3 Position;
            public Quaternion Rotation;
            public bool Orthographic;
            public float FieldOfView;
            public float OrthographicSize;
        }

        const int GestureNone = 0;
        const int GestureUnit = 1;
        const int GesturePan = 2;
        const int GestureOrbit = 3;

        static SpellPreviewStage _stage;

        Pose _home;
        bool _homeReady;
        Camera _camera;
        GObject _hit;
        Action<PreviewActor> _onSelect;
        PreviewActor _selected;
        ISpineSpellObject _casterView;
        ulong _casterId;
        string _casterKey = "";
        string _casterLook = "";
        int _gesture;
        bool _movedUnit;
        Vector2 _lastScreen;
        Vector3 _grab;
        Vector3 _pivot;
        Material _outline;
        Material _scanSphereMaterial;
        Material _scanRingMaterial;
        readonly List<Transform> _scanSpheres = new List<Transform>();
        readonly List<LineRenderer> _scanRings = new List<LineRenderer>();
        static readonly Color ScanSphereColor = new Color(0.95f, 0.75f, 0.25f, 0.22f);
        static readonly Color ScanRingColor = new Color(1f, 0.86f, 0.28f, 1f);
        const int ScanRingSteps = 48;
        const float CameraMinY = 1f;
        const float FramePad = 0.08f;
        bool _focusScan;
        readonly Vector3[] _frameCorners = new Vector3[8];

        public readonly struct SpineClipChoice
        {
            public readonly string Id;
            public readonly string Label;
            public readonly float Seconds;

            public SpineClipChoice(string id, string label, float seconds)
            {
                Id = id ?? "";
                Label = string.IsNullOrEmpty(label) ? Id : label;
                Seconds = seconds;
            }
        }

        public static PreviewActor Selected
        {
            get { return _stage == null ? null : _stage._selected; }
        }

        public static void CopyCasterAnimations(List<SpineClipChoice> into)
        {
            into.Clear();
            var data = CasterSkeleton();
            if (data == null || data.Animations == null) return;
            var animations = data.Animations;
            for (var i = 0; i < animations.Count; i++)
            {
                var item = animations.Items[i];
                if (item == null || string.IsNullOrEmpty(item.Name)) continue;
                into.Add(new SpineClipChoice(item.Name, item.Name, item.Duration));
            }
        }

        public static void CopyCasterTriggers(List<SpineClipChoice> into)
        {
            into.Clear();
            if (_stage == null || string.IsNullOrEmpty(_stage._casterKey)) return;
            var asset = FindSpine(_stage._casterKey);
            if (asset == null || !ResourceLibrary.TryReadSpineSetup(asset, out var text, out _) || string.IsNullOrEmpty(text))
                return;

            var setup = new SpinePreviewSetup();
            setup.Read(text);
            var seconds = new Dictionary<string, float>();
            var data = CasterSkeleton();
            if (data != null && data.Animations != null)
            {
                var animations = data.Animations;
                for (var i = 0; i < animations.Count; i++)
                {
                    var item = animations.Items[i];
                    if (item == null || string.IsNullOrEmpty(item.Name)) continue;
                    seconds[item.Name] = item.Duration;
                }
            }

            for (var i = 0; i < setup.Triggers.Count; i++)
            {
                var trigger = setup.Triggers[i];
                var clip = setup.Clip(trigger.Id, setup.GroupId);
                var length = 0f;
                if (!string.IsNullOrEmpty(clip))
                    seconds.TryGetValue(clip, out length);
                var label = string.IsNullOrEmpty(trigger.Name) ? trigger.Id : trigger.Name;
                into.Add(new SpineClipChoice(trigger.Id, label, length));
            }
        }

        public static bool TryCasterTriggerAnimation(string triggerId, out string animationName)
        {
            animationName = "";
            if (_stage == null || string.IsNullOrEmpty(triggerId) || string.IsNullOrEmpty(_stage._casterKey))
                return false;
            var asset = FindSpine(_stage._casterKey);
            if (asset == null || !ResourceLibrary.TryReadSpineSetup(asset, out var text, out _) || string.IsNullOrEmpty(text))
                return false;

            var setup = new SpinePreviewSetup();
            setup.Read(text);
            animationName = setup.Clip(triggerId, setup.GroupId) ?? "";
            return animationName.Length > 0;
        }

        public static bool TryBindCaster(ulong stableId)
        {
            if (stableId == 0 || _stage == null || _stage._casterView == null) return false;
            var body = _stage._casterView.GameObject;
            if (body == null) return false;
            var animation = body.GetComponent<SkeletonAnimation>();
            if (animation == null || animation.AnimationState == null || animation.Skeleton == null) return false;
            SpineSpellTracks.Bind(stableId, new SpineUnitySkeleton(animation, _stage._casterView));
            return true;
        }

        static Spine.SkeletonData CasterSkeleton()
        {
            if (_stage == null || _stage._casterView == null) return null;
            var body = _stage._casterView.GameObject;
            if (body == null) return null;
            var animation = body.GetComponent<SkeletonAnimation>();
            if (animation == null || animation.Skeleton == null) return null;
            return animation.Skeleton.Data;
        }

        void Awake()
        {
            _stage = this;
            CaptureHome();
            AdoptActors();
        }

        void OnDestroy()
        {
            _onSelect = null;
            if (_stage == this)
                _stage = null;
            ReleaseCaster();
            if (_scanSphereMaterial != null)
            {
                Destroy(_scanSphereMaterial);
                _scanSphereMaterial = null;
            }

            if (_scanRingMaterial != null)
            {
                Destroy(_scanRingMaterial);
                _scanRingMaterial = null;
            }
        }

        public static void Open(GObject hit, Action<PreviewActor> onSelect)
        {
            var camera = Camera.main;
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (camera == null || hit == null || _stage == null)
                return;
            _stage.Show(camera, hit, onSelect);
        }

        public static void Close()
        {
            if (_stage == null)
                return;
            _stage._onSelect = null;
            _stage.Hide();
        }

        public static void ResetCamera()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            if (!_stage._homeReady)
                _stage.CaptureHome();
            _stage.ApplyHome();
        }

        public static event Action Changed;
        public static bool AllowDrag { get; private set; } = true;

        public static Camera ViewCamera
        {
            get
            {
                if (_stage != null && _stage._camera != null)
                    return _stage._camera;
                return Camera.main;
            }
        }

        public static void SetPlacement(bool allowDrag)
        {
            AllowDrag = allowDrag;
            if (_stage == null || allowDrag)
                return;
            _stage._movedUnit = false;
            _stage._gesture = GestureNone;
        }

        public static void RestoreDefaults()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            var actors = _stage.GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (actor == null)
                    continue;
                actor.transform.position = actor.HomePosition;
                actor.Tags.Clear();
                actor.Tags.AddRange(actor.DefaultTags);
                actor.Buffs.Clear();
                actor.Sampled.Clear();
                actor.Previous.Clear();
                actor.HasSample = false;
                actor.ShowFrameMarks(false);
                actor.SetPick(0);
            }
        }

        public static void AddDummy()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            var index = _stage.NextDummyIndex();
            var position = ProjectSession.SquareGrid
                ? new Vector3(index + 0.5f, 0f, 0.5f)
                : new Vector3(1.5f * index, 0f, 0f);
            _stage.SpawnDummy(0, position, true);
        }

        /// <summary>
        /// 四边形战棋把水平位置收到所在 1×1 格子的中心。格子边界落在整数上，中心是 n+0.5。
        /// </summary>
        public static Vector3 Cell(Vector3 position)
        {
            if (!ProjectSession.SquareGrid)
                return position;
            return new Vector3(Mathf.Floor(position.x) + 0.5f, position.y, Mathf.Floor(position.z) + 0.5f);
        }

        public static void ApplyGameKind()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            _stage.UseGround();
            if (!ProjectSession.SquareGrid)
                return;
            var actors = _stage.GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (actor == null)
                    continue;
                actor.transform.position = Cell(actor.transform.position);
                actor.RememberHome();
            }
        }

        public static void ClearDummies()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            _stage.RemoveDummies();
        }

        public static PreviewActor SpawnDummy(ulong stableId, Vector3 position)
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return null;
            return _stage.SpawnDummy(stableId, position, false);
        }

        public static void CopySeeds(List<SpellPreviewSim.Seed> into)
        {
            into.Clear();
            if (_stage == null)
                return;
            var actors = _stage.GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < actors.Length; i++)
            {
                AddSeed(actors[i], into);
            }

            var caster = CasterActor();
            if (caster != null && !Listed(into, caster.StableId))
                AddSeed(caster, into);
        }

        public static PreviewActor CasterActor()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null || _stage._casterView == null)
                return null;
            var body = _stage._casterView.GameObject;
            if (body == null)
                return null;
            return body.GetComponent<PreviewActor>();
        }

        static bool Listed(List<SpellPreviewSim.Seed> seeds, ulong stableId)
        {
            if (stableId == 0)
                return true;
            for (var i = 0; i < seeds.Count; i++)
            {
                if (seeds[i].StableId == stableId)
                    return true;
            }

            return false;
        }

        static void AddSeed(PreviewActor actor, List<SpellPreviewSim.Seed> into)
        {
            if (actor == null || actor.StableId == 0)
                return;
            var seed = new SpellPreviewSim.Seed
            {
                StableId = actor.StableId,
                Position = actor.HomePosition,
                Facing = actor.transform.forward,
                Radius = actor.BodyRadius(),
            };
            seed.PresetId = actor.Unit == null ? actor.PresetId : 0UL;
            seed.HiddenAttributes.AddRange(actor.HiddenAttributes);
            seed.TrackedAttributes.AddRange(actor.TrackedAttributes);
            seed.Tags.AddRange(actor.DefaultTags);
            seed.CastTags.AddRange(actor.CastTags);
            if (actor.InitialValues.Count > 0)
            {
                for (var v = 0; v < actor.InitialValues.Count; v++)
                {
                    seed.Values.Add(CopyValue(actor.InitialValues[v]));
                    seed.PreviewValues.Add(CopyValue(actor.InitialValues[v]));
                }
            }
            else if (actor.Unit != null)
            {
                CopyUnitValues(actor.Unit, seed.Values);
            }

            into.Add(seed);
        }

        static void CopyUnitValues(EditorUnit unit, List<EditorUnitValue> into)
        {
            if (unit.PresetId == 0)
            {
                for (var i = 0; i < unit.Values.Count; i++)
                    into.Add(CopyValue(unit.Values[i]));
                return;
            }

            var attributes = new List<ulong>();
            UnitCatalogs.CollectPresetAttributes(unit.PresetId, attributes);
            for (var i = 0; i < attributes.Count; i++)
            {
                var id = attributes[i];
                EditorUnitValue stored = null;
                for (var v = 0; v < unit.Values.Count; v++)
                {
                    if (unit.Values[v].AttributeId != id)
                        continue;
                    stored = unit.Values[v];
                    break;
                }

                into.Add(stored == null ? new EditorUnitValue { AttributeId = id } : CopyValue(stored));
            }
        }

        static EditorUnitValue CopyValue(EditorUnitValue value)
        {
            return value.Copy();
        }

        readonly Dictionary<ulong, Transform> _shots = new Dictionary<ulong, Transform>();

        public static Transform PreviewRoot
        {
            get
            {
                if (_stage == null)
                    _stage = FindAnyObjectByType<SpellPreviewStage>();
                return _stage == null ? null : _stage.transform;
            }
        }

        public static void ClearProjectiles()
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            _stage.ClearShots();
        }

        public static void ApplyFrame(SpellPreviewSim.Frame frame, SpellPreviewSim.Frame previous)
        {
            if (_stage == null || frame == null)
                return;
            _stage.ClearShots();
            var actors = _stage.GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < frame.Units.Count; i++)
            {
                var unit = frame.Units[i];
                PreviewActor actor = null;
                for (var a = 0; a < actors.Length; a++)
                {
                    if (actors[a] != null && actors[a].StableId == unit.StableId)
                    {
                        actor = actors[a];
                        break;
                    }
                }

                if (actor == null)
                    continue;
                actor.ShowFrameMarks(true);
                actor.SetPick(PickOf(frame, unit.StableId));
                actor.transform.position = unit.Position;
                if (unit.Facing.sqrMagnitude > 0.0001f)
                    actor.transform.rotation = Quaternion.LookRotation(unit.Facing, Vector3.up);
                actor.Tags.Clear();
                actor.Tags.AddRange(unit.Tags);
                actor.Buffs.Clear();
                actor.Buffs.AddRange(unit.Buffs);
                actor.Slots.Clear();
                actor.Slots.AddRange(unit.Slots);
                actor.Sampled.Clear();
                actor.Sampled.AddRange(unit.Attributes);
                actor.Previous.Clear();
                var prior = PreviousUnit(previous, unit.StableId);
                if (prior != null)
                    actor.Previous.AddRange(prior.Attributes);
                actor.HasSample = true;
            }

            for (var a = 0; a < actors.Length; a++)
            {
                var actor = actors[a];
                if (actor == null)
                    continue;
                var listed = false;
                for (var i = 0; i < frame.Units.Count; i++)
                {
                    if (frame.Units[i].StableId == actor.StableId)
                    {
                        listed = true;
                        break;
                    }
                }

                if (listed)
                    continue;
                actor.ShowFrameMarks(true);
                actor.SetPick(PickOf(frame, actor.StableId));
            }
        }

        void ClearShots()
        {
            foreach (var pair in _shots)
            {
                if (pair.Value != null)
                    Destroy(pair.Value.gameObject);
            }

            _shots.Clear();
        }

        static SpellPreviewSim.Unit PreviousUnit(SpellPreviewSim.Frame frame, ulong stableId)
        {
            if (frame == null)
                return null;
            for (var i = 0; i < frame.Units.Count; i++)
            {
                if (frame.Units[i].StableId == stableId)
                    return frame.Units[i];
            }

            return null;
        }

        static int PickOf(SpellPreviewSim.Frame frame, ulong stableId)
        {
            for (var i = 0; i < frame.Picks.Count; i++)
            {
                var pick = frame.Picks[i];
                if (pick.StableId != stableId)
                    continue;
                return pick.Passed ? 1 : 2;
            }

            return 0;
        }

        public static void SetCaster(EditorUnit unit)
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null)
                return;
            _stage.ApplyCaster(unit);
        }

        void CaptureHome()
        {
            var camera = Camera.main;
            if (camera == null)
                camera = FindAnyObjectByType<Camera>();
            if (camera == null)
                return;
            _home = new Pose
            {
                Position = camera.transform.position,
                Rotation = camera.transform.rotation,
                Orthographic = camera.orthographic,
                FieldOfView = camera.fieldOfView,
                OrthographicSize = camera.orthographicSize,
            };
            _homeReady = true;
        }

        void ApplyHome()
        {
            var camera = _camera != null ? _camera : Camera.main;
            if (camera == null || !_homeReady)
                return;
            camera.orthographic = _home.Orthographic;
            if (_home.Orthographic)
                camera.orthographicSize = _home.OrthographicSize;
            else
                camera.fieldOfView = _home.FieldOfView;
            camera.transform.SetPositionAndRotation(_home.Position, _home.Rotation);
        }

        void Show(Camera camera, GObject hit, Action<PreviewActor> onSelect)
        {
            _camera = camera;
            _onSelect = onSelect;
            if (!_homeReady)
                CaptureHome();
            ApplyHome();
            Bind(hit);
            AdoptActors();
            UseGround();
        }

        void Hide()
        {
            Unbind();
            ClearShots();
            _gesture = GestureNone;
            Select(null, false);
            ReleaseCaster();
            RemoveDummies();
            _camera = null;
            HideScanSpheres();
            PreviewOutline.Clear();
            PreviewUnitInfo.Clear();
        }

        void LateUpdate()
        {
            PreviewOutline.Clear();
            if (_camera == null)
            {
                HideScanSpheres();
                PreviewUnitInfo.Clear();
                return;
            }

            var actors = GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < actors.Length; i++)
            {
                if (actors[i] != null)
                    actors[i].CollectOutline();
            }

            PreviewUnitInfo.Follow(actors, _hit, _camera, AllowDrag);
            DrawScanRange();
        }

        static bool _scanOn;
        static float _scanRadius;
        static float _scanAngle;
        static float _scanDistance;
        static string _scanCenter = "";

        public static void ShowScanRange(float radius, float angle, float distance, string centerSlot)
        {
            _scanOn = true;
            _scanRadius = radius;
            _scanAngle = angle;
            _scanDistance = distance;
            _scanCenter = centerSlot ?? "";
            if (_stage != null)
                _stage._focusScan = true;
        }

        public static void ClearScanRange()
        {
            _scanOn = false;
            if (_stage != null)
                _stage._focusScan = false;
        }

        /// <summary>按当前扫描参数把范围球放到预览场地上。扫描按三维距离计算，包含高度。</summary>
        void DrawScanRange()
        {
            if (!_scanOn || _scanRadius <= 0f)
            {
                HideScanSpheres();
                return;
            }

            var used = 0;
            if (!string.IsNullOrEmpty(_scanCenter))
            {
                var actors = GetComponentsInChildren<PreviewActor>(true);
                for (var i = 0; i < actors.Length; i++)
                {
                    var actor = actors[i];
                    if (actor == null || !actor.Slots.Contains(_scanCenter))
                        continue;
                    PlaceScanSphere(actor.transform.position, used);
                    used++;
                }

                HideScanSpheresFrom(used);
                return;
            }

            var caster = CasterActor();
            if (caster == null)
            {
                HideScanSpheres();
                return;
            }

            var facing = caster.transform.forward;
            facing.y = 0f;
            if (facing.sqrMagnitude < 0.0001f)
                facing = Vector3.forward;
            facing.Normalize();
            var turned = Quaternion.AngleAxis(_scanAngle, Vector3.up) * facing;
            PlaceScanSphere(caster.transform.position + turned * _scanDistance, 0);
            HideScanSpheresFrom(1);
        }

        /// <summary>把一颗扫描范围球放到指定球心，直径等于扫描直径。</summary>
        /// <param name="center">球心。</param>
        /// <param name="index">这一帧第几颗球。</param>
        void PlaceScanSphere(Vector3 center, int index)
        {
            var sphere = ScanSphere(index);
            sphere.gameObject.SetActive(true);
            sphere.position = center;
            var diameter = _scanRadius * 2f;
            sphere.localScale = new Vector3(diameter, diameter, diameter);
            PlaceScanRing(center, index);
        }

        /// <summary>球和地面相交时，在交线上画一圈描边。</summary>
        /// <param name="center">球心。</param>
        /// <param name="index">这一帧第几圈。</param>
        void PlaceScanRing(Vector3 center, int index)
        {
            var ring = ScanRing(index);
            var height = center.y;
            var radiusSq = _scanRadius * _scanRadius - height * height;
            if (radiusSq <= 0.0001f)
            {
                ring.enabled = false;
                return;
            }

            var radius = Mathf.Sqrt(radiusSq);
            ring.enabled = true;
            ring.positionCount = ScanRingSteps;
            for (var i = 0; i < ScanRingSteps; i++)
            {
                var rad = i * Mathf.PI * 2f / ScanRingSteps;
                ring.SetPosition(
                    i,
                    new Vector3(center.x + Mathf.Cos(rad) * radius, 0.03f, center.z + Mathf.Sin(rad) * radius));
            }
        }

        /// <summary>取出或补一圈地面描边。</summary>
        /// <param name="index">圈的序号。</param>
        /// <returns>可改顶点的折线。</returns>
        LineRenderer ScanRing(int index)
        {
            while (_scanRings.Count <= index)
                _scanRings.Add(CreateScanRing());
            return _scanRings[index];
        }

        /// <summary>创建一圈只在预览里用的地面描边。</summary>
        /// <returns>新建的折线。</returns>
        LineRenderer CreateScanRing()
        {
            var go = new GameObject("ScanRing");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = ScanRingMaterial();
            line.useWorldSpace = true;
            line.loop = true;
            line.widthMultiplier = 0.08f;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startColor = ScanRingColor;
            line.endColor = ScanRingColor;
            line.positionCount = ScanRingSteps;
            return line;
        }

        /// <summary>地面描边共用的无光材质。</summary>
        /// <returns>预览用材质。</returns>
        Material ScanRingMaterial()
        {
            if (_scanRingMaterial != null)
                return _scanRingMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            _scanRingMaterial = new Material(shader);
            _scanRingMaterial.color = ScanRingColor;
            if (_scanRingMaterial.HasProperty("_BaseColor"))
                _scanRingMaterial.SetColor("_BaseColor", ScanRingColor);
            if (_scanRingMaterial.HasProperty("_Cull"))
                _scanRingMaterial.SetFloat("_Cull", 0f);
            return _scanRingMaterial;
        }

        /// <summary>取出或补一颗扫描范围球。</summary>
        /// <param name="index">球的序号。</param>
        /// <returns>可改位置和大小的球体。</returns>
        Transform ScanSphere(int index)
        {
            while (_scanSpheres.Count <= index)
                _scanSpheres.Add(CreateScanSphere());
            return _scanSpheres[index];
        }

        /// <summary>创建一颗只在预览里用的半透明扫描球。去掉碰撞，避免挡住点选。</summary>
        /// <returns>新建的球体。</returns>
        Transform CreateScanSphere()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ScanRange";
            go.transform.SetParent(transform, false);
            var collider = go.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = ScanSphereMaterial();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return go.transform;
        }

        /// <summary>扫描范围球共用的半透明材质。</summary>
        /// <returns>预览用材质。</returns>
        Material ScanSphereMaterial()
        {
            if (_scanSphereMaterial != null)
                return _scanSphereMaterial;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            _scanSphereMaterial = new Material(shader);
            _scanSphereMaterial.color = ScanSphereColor;
            if (_scanSphereMaterial.HasProperty("_BaseColor"))
                _scanSphereMaterial.SetColor("_BaseColor", ScanSphereColor);
            if (_scanSphereMaterial.HasProperty("_Surface"))
                _scanSphereMaterial.SetFloat("_Surface", 1f);
            if (_scanSphereMaterial.HasProperty("_Cull"))
                _scanSphereMaterial.SetFloat("_Cull", 0f);
            _scanSphereMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _scanSphereMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _scanSphereMaterial.SetInt("_ZWrite", 0);
            _scanSphereMaterial.renderQueue = 3000;
            _scanSphereMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _scanSphereMaterial.SetOverrideTag("RenderType", "Transparent");
            return _scanSphereMaterial;
        }

        /// <summary>藏起全部扫描范围球。</summary>
        void HideScanSpheres()
        {
            HideScanSpheresFrom(0);
        }

        /// <summary>藏起从指定序号开始的扫描范围球。</summary>
        /// <param name="start">第一颗要藏起的球。</param>
        void HideScanSpheresFrom(int start)
        {
            for (var i = start; i < _scanSpheres.Count; i++)
            {
                if (_scanSpheres[i] != null)
                    _scanSpheres[i].gameObject.SetActive(false);
            }

            for (var i = start; i < _scanRings.Count; i++)
            {
                if (_scanRings[i] != null)
                    _scanRings[i].enabled = false;
            }
        }

        void Bind(GObject hit)
        {
            Unbind();
            _hit = hit;
            if (_hit == null)
                return;
            _hit.onTouchBegin.Add(OnTouchBegin);
            _hit.onTouchMove.Add(OnTouchMove);
            _hit.onTouchEnd.Add(OnTouchEnd);
            if (_hit.displayObject != null)
                _hit.displayObject.onMouseWheel.Add(OnMouseWheel);
            if (Stage.inst != null)
                Stage.inst.onKeyDown.Add(OnPreviewKey);
        }

        void Unbind()
        {
            if (Stage.inst != null)
                Stage.inst.onKeyDown.Remove(OnPreviewKey);
            if (_hit == null || _hit.isDisposed)
            {
                _hit = null;
                return;
            }

            _hit.onTouchBegin.Remove(OnTouchBegin);
            _hit.onTouchMove.Remove(OnTouchMove);
            _hit.onTouchEnd.Remove(OnTouchEnd);
            if (_hit.displayObject != null)
                _hit.displayObject.onMouseWheel.Remove(OnMouseWheel);
            _hit = null;
        }

        void OnTouchBegin(EventContext context)
        {
            var input = context.inputEvent;
            var screen = ScreenOf(new Vector2(input.x, input.y));
            _lastScreen = screen;
            _movedUnit = false;
            if (input.button == 2)
            {
                _gesture = GesturePan;
                context.CaptureTouch();
                return;
            }

            if (input.button == 1)
            {
                _pivot = OrbitPivot();
                _gesture = GestureOrbit;
                context.CaptureTouch();
                return;
            }

            if (input.button != 0)
                return;
            var actor = Pick(screen);
            Select(actor, true);
            if (actor == null || actor.Locked || !AllowDrag)
            {
                _gesture = GestureNone;
                return;
            }

            _gesture = GestureUnit;
            var ray = _camera.ScreenPointToRay(screen);
            if (GroundAt(ray, actor.transform.position.y, out var point))
                _grab = actor.transform.position - point;
            else
                _grab = Vector3.zero;
            context.CaptureTouch();
        }

        void OnTouchMove(EventContext context)
        {
            if (_gesture == GestureNone || _camera == null)
                return;
            var screen = ScreenOf(new Vector2(context.inputEvent.x, context.inputEvent.y));
            var delta = screen - _lastScreen;
            _lastScreen = screen;
            if (_gesture == GesturePan)
                Pan(delta);
            else if (_gesture == GestureOrbit)
                Orbit(delta);
            else if (_gesture == GestureUnit && _selected != null && !_selected.Locked)
                DragUnit(screen);
        }

        void OnTouchEnd(EventContext context)
        {
            var dragged = _movedUnit;
            _movedUnit = false;
            _gesture = GestureNone;
            if (dragged && _selected != null)
                _selected.RememberHome();
            if (dragged && Changed != null)
                Changed();
        }

        /// <summary>预览窗口里滚轮沿摄像机本地 Z 轴推拉，高度不低于 1。</summary>
        /// <param name="context">滚轮事件。</param>
        void OnMouseWheel(EventContext context)
        {
            if (_camera == null || context.inputEvent == null)
                return;
            var delta = context.inputEvent.mouseWheelDelta;
            if (Mathf.Abs(delta) < 0.01f)
                return;

            var distance = Vector3.Distance(_camera.transform.position, OrbitPivot());
            if (distance < 0.5f)
                distance = 8f;
            var step = -Mathf.Clamp(delta, -2f, 2f) * Mathf.Max(0.4f, distance * 0.1f);
            _camera.transform.Translate(0f, 0f, step, Space.Self);
            var position = _camera.transform.position;
            if (position.y < CameraMinY)
            {
                position.y = CameraMinY;
                _camera.transform.position = position;
            }

            context.StopPropagation();
        }

        /// <summary>按下 F 时，扫描帧框住整段范围，否则框住当前选中的单位。</summary>
        /// <param name="context">按键事件。</param>
        void OnPreviewKey(EventContext context)
        {
            if (_camera == null || context.inputEvent == null)
                return;
            if (context.inputEvent.keyCode != KeyCode.F)
                return;
            var focus = Stage.inst == null ? null : Stage.inst.focus;
            if (focus != null && focus.gOwner is GTextInput)
                return;
            if (!FocusSelection())
                return;
            context.StopPropagation();
        }

        /// <summary>按当前选中内容调整摄像机位置，让目标完整落在预览窗口里。</summary>
        /// <returns>已经框住目标时为 true。</returns>
        bool FocusSelection()
        {
            if (_focusScan && _scanOn && TryScanBounds(out var scan))
                return FrameBounds(scan);
            if (_selected != null && TryActorBounds(_selected, out var body))
                return FrameBounds(body);
            return false;
        }

        /// <summary>收齐当前画出的扫描球包围盒。</summary>
        /// <param name="bounds">扫描范围包围盒。</param>
        /// <returns>至少有一颗球时为 true。</returns>
        bool TryScanBounds(out Bounds bounds)
        {
            bounds = new Bounds();
            var has = false;
            for (var i = 0; i < _scanSpheres.Count; i++)
            {
                var sphere = _scanSpheres[i];
                if (sphere == null || !sphere.gameObject.activeSelf)
                    continue;
                var radius = sphere.localScale.x * 0.5f;
                var piece = new Bounds(sphere.position, Vector3.one * (radius * 2f));
                if (!has)
                {
                    bounds = piece;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(piece);
                }
            }

            return has;
        }

        /// <summary>用单位可见网格收包围盒，没有网格时退回碰撞盒。</summary>
        /// <param name="actor">预览单位。</param>
        /// <param name="bounds">单位包围盒。</param>
        /// <returns>收到有效包围盒时为 true。</returns>
        bool TryActorBounds(PreviewActor actor, out Bounds bounds)
        {
            bounds = new Bounds(actor.transform.position, Vector3.zero);
            var has = false;
            var renderers = actor.GetComponentsInChildren<Renderer>(true);
            for (var i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy)
                    continue;
                if (renderer.gameObject.name == "Outline" || renderer.GetComponent<TextMesh>() != null)
                    continue;
                var dummy = renderer.GetComponentInParent<PreviewDummy>();
                if (dummy != null && dummy.IsPlate(renderer))
                    continue;
                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            if (has)
                return true;
            var box = actor.GetComponent<BoxCollider>();
            if (box == null)
                return false;
            bounds = box.bounds;
            return true;
        }

        /// <summary>保持当前朝向，把包围盒完整放进预览窗口，而不是整个 Game 窗口。</summary>
        /// <param name="bounds">要框住的世界包围盒。</param>
        /// <returns>预览窗口有效并完成摆放时为 true。</returns>
        bool FrameBounds(Bounds bounds)
        {
            if (_hit == null || _hit.isDisposed || Screen.width < 2 || Screen.height < 2)
                return false;
            var hole = ScreenRect(_hit);
            if (hole.width < 2f || hole.height < 2f)
                return false;

            var padX = hole.width * FramePad;
            var padY = hole.height * FramePad;
            var left = (hole.xMin + padX) / Screen.width * 2f - 1f;
            var right = (hole.xMax - padX) / Screen.width * 2f - 1f;
            var bottom = (hole.yMin + padY) / Screen.height * 2f - 1f;
            var top = (hole.yMax - padY) / Screen.height * 2f - 1f;
            var centerX = (left + right) * 0.5f;
            var centerY = (bottom + top) * 0.5f;
            FillBoundsCorners(bounds, _frameCorners);
            var corners = _frameCorners;
            var rotation = _camera.transform.rotation;
            var forward = rotation * Vector3.forward;
            var up = rotation * Vector3.up;
            var rightAxis = rotation * Vector3.right;
            var near = _camera.nearClipPlane + 0.05f;

            if (_camera.orthographic)
            {
                PlaceOrtho(bounds.center, corners, forward, up, rightAxis, left, right, bottom, top, centerX, centerY);
                return true;
            }

            var tanV = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            var tanH = tanV * _camera.aspect;
            var lo = near;
            var hi = 8f;
            while (hi < 4000f && !FitsPerspective(
                       bounds.center, corners, hi, forward, up, rightAxis, tanH, tanV, left, right, bottom, top, centerX, centerY, near))
                hi *= 2f;

            for (var i = 0; i < 24; i++)
            {
                var mid = (lo + hi) * 0.5f;
                if (FitsPerspective(
                        bounds.center, corners, mid, forward, up, rightAxis, tanH, tanV, left, right, bottom, top, centerX, centerY, near))
                    hi = mid;
                else
                    lo = mid;
            }

            _camera.transform.position = CameraAt(
                bounds.center, hi, forward, up, rightAxis, tanH, tanV, centerX, centerY);
            return true;
        }

        /// <summary>正交相机按预览窗口比例改视野大小，再把目标放到窗口中心。</summary>
        /// <param name="center">目标中心。</param>
        /// <param name="corners">包围盒八角。</param>
        /// <param name="forward">摄像机前方。</param>
        /// <param name="up">摄像机上方。</param>
        /// <param name="rightAxis">摄像机右方。</param>
        /// <param name="left">窗口左边界 NDC。</param>
        /// <param name="right">窗口右边界 NDC。</param>
        /// <param name="bottom">窗口下边界 NDC。</param>
        /// <param name="top">窗口上边界 NDC。</param>
        /// <param name="centerX">窗口中心 NDC X。</param>
        /// <param name="centerY">窗口中心 NDC Y。</param>
        void PlaceOrtho(
            Vector3 center,
            Vector3[] corners,
            Vector3 forward,
            Vector3 up,
            Vector3 rightAxis,
            float left,
            float right,
            float bottom,
            float top,
            float centerX,
            float centerY)
        {
            var maxX = 0.01f;
            var maxY = 0.01f;
            for (var i = 0; i < corners.Length; i++)
            {
                var offset = corners[i] - center;
                maxX = Mathf.Max(maxX, Mathf.Abs(Vector3.Dot(offset, rightAxis)));
                maxY = Mathf.Max(maxY, Mathf.Abs(Vector3.Dot(offset, up)));
            }

            var holeHalfW = Mathf.Max(0.01f, (right - left) * 0.5f);
            var holeHalfH = Mathf.Max(0.01f, (top - bottom) * 0.5f);
            var sizeY = maxY / holeHalfH;
            var sizeX = maxX / (holeHalfW * Mathf.Max(0.01f, _camera.aspect));
            _camera.orthographicSize = Mathf.Max(sizeY, sizeX);
            var depth = Mathf.Max(_camera.nearClipPlane + 1f, Vector3.Dot(center - _camera.transform.position, forward));
            var camX = centerX * _camera.orthographicSize * _camera.aspect;
            var camY = centerY * _camera.orthographicSize;
            _camera.transform.position = center - rightAxis * camX - up * camY - forward * depth;
        }

        /// <summary>给定目标深度时，包围盒八角是否都落在预览窗口内。</summary>
        /// <param name="center">目标中心。</param>
        /// <param name="corners">包围盒八角。</param>
        /// <param name="depth">目标中心到摄像机的深度。</param>
        /// <param name="forward">摄像机前方。</param>
        /// <param name="up">摄像机上方。</param>
        /// <param name="rightAxis">摄像机右方。</param>
        /// <param name="tanH">水平半视角正切。</param>
        /// <param name="tanV">垂直半视角正切。</param>
        /// <param name="left">窗口左边界 NDC。</param>
        /// <param name="right">窗口右边界 NDC。</param>
        /// <param name="bottom">窗口下边界 NDC。</param>
        /// <param name="top">窗口上边界 NDC。</param>
        /// <param name="centerX">窗口中心 NDC X。</param>
        /// <param name="centerY">窗口中心 NDC Y。</param>
        /// <param name="near">近裁剪距离。</param>
        /// <returns>全部角落都在窗口内时为 true。</returns>
        bool FitsPerspective(
            Vector3 center,
            Vector3[] corners,
            float depth,
            Vector3 forward,
            Vector3 up,
            Vector3 rightAxis,
            float tanH,
            float tanV,
            float left,
            float right,
            float bottom,
            float top,
            float centerX,
            float centerY,
            float near)
        {
            var position = CameraAt(center, depth, forward, up, rightAxis, tanH, tanV, centerX, centerY);
            for (var i = 0; i < corners.Length; i++)
            {
                var local = corners[i] - position;
                var z = Vector3.Dot(local, forward);
                if (z <= near)
                    return false;
                var ndcX = Vector3.Dot(local, rightAxis) / (z * tanH);
                var ndcY = Vector3.Dot(local, up) / (z * tanV);
                if (ndcX < left || ndcX > right || ndcY < bottom || ndcY > top)
                    return false;
            }

            return true;
        }

        /// <summary>让目标中心落在预览窗口中心时的摄像机位置。</summary>
        /// <param name="center">目标中心。</param>
        /// <param name="depth">目标中心到摄像机的深度。</param>
        /// <param name="forward">摄像机前方。</param>
        /// <param name="up">摄像机上方。</param>
        /// <param name="rightAxis">摄像机右方。</param>
        /// <param name="tanH">水平半视角正切。</param>
        /// <param name="tanV">垂直半视角正切。</param>
        /// <param name="centerX">窗口中心 NDC X。</param>
        /// <param name="centerY">窗口中心 NDC Y。</param>
        /// <returns>摄像机世界坐标。</returns>
        static Vector3 CameraAt(
            Vector3 center,
            float depth,
            Vector3 forward,
            Vector3 up,
            Vector3 rightAxis,
            float tanH,
            float tanV,
            float centerX,
            float centerY)
        {
            var camX = centerX * depth * tanH;
            var camY = centerY * depth * tanV;
            return center - rightAxis * camX - up * camY - forward * depth;
        }

        /// <summary>把包围盒的八个角写入已有数组。</summary>
        /// <param name="bounds">世界包围盒。</param>
        /// <param name="corners">长度为 8 的角点缓冲。</param>
        static void FillBoundsCorners(Bounds bounds, Vector3[] corners)
        {
            var min = bounds.min;
            var max = bounds.max;
            corners[0] = new Vector3(min.x, min.y, min.z);
            corners[1] = new Vector3(min.x, min.y, max.z);
            corners[2] = new Vector3(min.x, max.y, min.z);
            corners[3] = new Vector3(min.x, max.y, max.z);
            corners[4] = new Vector3(max.x, min.y, min.z);
            corners[5] = new Vector3(max.x, min.y, max.z);
            corners[6] = new Vector3(max.x, max.y, min.z);
            corners[7] = new Vector3(max.x, max.y, max.z);
        }

        void Pan(Vector2 delta)
        {
            var distance = Vector3.Distance(_camera.transform.position, Vector3.zero);
            if (distance < 0.5f)
                distance = 8f;
            var span = _camera.orthographic
                ? _camera.orthographicSize * 2f
                : distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f;
            var scale = span / Mathf.Max(1, Screen.height);
            var move = _camera.transform.right * delta.x * scale + _camera.transform.up * delta.y * scale;
            _camera.transform.position -= move;
        }

        void Orbit(Vector2 delta)
        {
            if (delta.sqrMagnitude < 0.01f)
                return;
            var yaw = Quaternion.AngleAxis(-delta.x * 0.25f, Vector3.up);
            var pitchedRight = yaw * _camera.transform.right;
            var pitch = Quaternion.AngleAxis(delta.y * 0.2f, pitchedRight);
            var turn = pitch * yaw;
            var offset = _camera.transform.position - _pivot;
            var next = turn * offset;
            if (next.y < 0.15f)
                turn = yaw;
            next = turn * offset;
            if (next.y < 0.15f)
                return;
            _camera.transform.position = _pivot + next;
            _camera.transform.rotation = turn * _camera.transform.rotation;
        }

        Vector3 OrbitPivot()
        {
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (_hit != null && !_hit.isDisposed)
            {
                var rect = ScreenRect(_hit);
                center = rect.center;
            }

            var ray = _camera.ScreenPointToRay(center);
            if (GroundAt(ray, 0f, out var point))
                return point;
            return Vector3.zero;
        }

        void DragUnit(Vector2 screen)
        {
            var actor = _selected;
            var ray = _camera.ScreenPointToRay(screen);
            if (!GroundAt(ray, actor.transform.position.y, out var point))
                return;
            var next = Cell(point + _grab);
            var position = actor.transform.position;
            actor.transform.position = new Vector3(next.x, position.y, next.z);
            _movedUnit = true;
        }

        PreviewActor Pick(Vector2 screen)
        {
            var ray = _camera.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, 500f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            PreviewActor best = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < hits.Length; i++)
            {
                var actor = hits[i].collider.GetComponentInParent<PreviewActor>();
                if (actor == null || hits[i].distance >= bestDistance)
                    continue;
                best = actor;
                bestDistance = hits[i].distance;
            }

            return best;
        }

        void Select(PreviewActor actor, bool notify)
        {
            if (_selected == actor)
            {
                if (actor != null)
                    _focusScan = false;
                if (notify && actor != null && _onSelect != null)
                    _onSelect(actor);
                return;
            }

            if (_selected != null)
                _selected.SetSelected(false);
            _selected = actor;
            if (_selected != null)
                _selected.SetSelected(true);
            if (actor != null)
                _focusScan = false;
            else if (_scanOn)
                _focusScan = true;
            if (notify && _onSelect != null)
                _onSelect(actor);
        }

        int NextDummyIndex()
        {
            var index = 1;
            var actors = GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < actors.Length; i++)
            {
                var actor = actors[i];
                if (actor != null && !actor.Locked && actor.Unit == null)
                    index++;
            }

            return index;
        }

        ulong NextDummyId()
        {
            var max = 0xE100000000000000UL;
            var actors = GetComponentsInChildren<PreviewActor>(true);
            for (var i = 0; i < actors.Length; i++)
            {
                var id = actors[i] == null ? 0UL : actors[i].StableId;
                if (id > max)
                    max = id;
            }

            return max + 1;
        }

        public static bool RemoveDummy(PreviewActor actor)
        {
            if (_stage == null)
                _stage = FindAnyObjectByType<SpellPreviewStage>();
            if (_stage == null || actor == null || actor.Unit != null || actor.Locked)
                return false;
            _stage.DestroyDummy(actor);
            return true;
        }

        void DestroyDummy(PreviewActor actor)
        {
            if (_selected == actor)
                Select(null, true);
            DestroyImmediate(actor.gameObject);
            if (Changed != null)
                Changed();
        }

        void RemoveDummies()
        {
            var actors = GetComponentsInChildren<PreviewActor>(true);
            for (var i = actors.Length - 1; i >= 0; i--)
            {
                var actor = actors[i];
                if (actor == null || actor.Unit != null || actor.Locked)
                    continue;
                if (_selected == actor)
                    Select(null, false);
                DestroyImmediate(actor.gameObject);
            }
        }

        PreviewActor SpawnDummy(ulong stableId, Vector3 position, bool notify)
        {
            var prefab = Resources.Load<GameObject>("Prefabs/TrainingDummy");
            if (prefab == null)
            {
                Debug.LogWarning("没有木桩预制体。");
                return null;
            }

            var index = NextDummyIndex();
            var body = Instantiate(prefab, transform);
            body.name = index == 1 ? "木桩" : "木桩 " + index;
            body.transform.position = Cell(position);
            var spawned = body.GetComponent<PreviewActor>();
            if (spawned == null)
                spawned = body.AddComponent<PreviewActor>();
            spawned.Locked = false;
            spawned.StableId = stableId == 0 ? NextDummyId() : stableId;
            spawned.RememberHome();
            spawned.ScheduleFit();
            Select(spawned, true);
            if (notify && Changed != null)
                Changed();
            return spawned;
        }

        void AdoptActors()
        {
            var bodies = GetComponentsInChildren<PreviewDummy>(true);
            for (var i = 0; i < bodies.Length; i++)
            {
                if (bodies[i].GetComponent<PreviewActor>() == null)
                    bodies[i].gameObject.AddComponent<PreviewActor>();
            }
        }

        void ApplyCaster(EditorUnit unit)
        {
            var key = unit == null ? "" : unit.SpineKey ?? "";
            var id = unit == null ? 0UL : unit.Id;
            if (_casterView != null && id == _casterId && key == _casterKey)
            {
                var current = _casterView.GameObject;
                if (current != null)
                {
                    var actor = current.GetComponent<PreviewActor>();
                    if (actor != null)
                        actor.Unit = unit;
                }

                ApplyLook(unit, key);
                return;
            }

            ReleaseCaster();
            _casterId = id;
            _casterKey = key;
            if (unit == null || string.IsNullOrEmpty(key))
                return;

            var asset = FindSpine(key);
            if (asset == null)
                return;
            if (!ResourceLibrary.TryOpenSpine(asset, out var document, out var error))
            {
                if (!string.IsNullOrEmpty(error))
                    Debug.LogWarning(error);
                return;
            }

            var setup = CasterSetupText(unit, key);
            _casterLook = setup;
            if (!SpineSpellLoading.TryCreate(SourceOf(document), new SpineLoadSettings(), setup, out var view, out error) || view == null)
            {
                if (!string.IsNullOrEmpty(error))
                    Debug.LogWarning(error);
                return;
            }

            var body = view.GameObject;
            if (body == null)
            {
                view.Dispose();
                return;
            }

            body.name = "PreviewCaster";
            body.transform.SetParent(transform, false);
            body.transform.position = ProjectSession.SquareGrid
                ? new Vector3(0.5f, 0f, 0.5f)
                : Vector3.zero;
            body.transform.rotation = Quaternion.identity;
            var spawned = body.AddComponent<PreviewActor>();
            spawned.Locked = true;
            spawned.StableId = unit.Id;
            spawned.Unit = unit;
            spawned.RememberHome();
            spawned.BindOutline(OutlineMaterial());
            spawned.ScheduleFit();
            _casterView = view;
        }

        void ReleaseCaster()
        {
            if (_selected != null && _casterView != null && _selected.gameObject == _casterView.GameObject)
                Select(null, true);
            if (_casterView != null)
            {
                _casterView.Dispose();
                _casterView = null;
            }

            _casterId = 0;
            _casterKey = "";
            _casterLook = "";
        }

        public static void RefreshCasterLook(EditorUnit unit)
        {
            if (_stage == null || unit == null || _stage._casterView == null || _stage._casterId != unit.Id)
                return;
            _stage.ApplyLook(unit, _stage._casterKey);
        }

        void ApplyLook(EditorUnit unit, string key)
        {
            if (_casterView == null || string.IsNullOrEmpty(key))
                return;
            var text = CasterSetupText(unit, key);
            if (text.Length == 0 || string.Equals(text, _casterLook, StringComparison.Ordinal))
                return;
            _casterLook = text;
            _casterView.LoadSetup(text);
        }

        static string CasterSetupText(EditorUnit unit, string key)
        {
            var asset = FindSpine(key);
            if (asset == null || !ResourceLibrary.TryReadSpineSetup(asset, out var saved, out _))
                return "";
            return AppearanceText(unit, saved ?? "");
        }

        internal static bool TryCasterSetup(EditorUnit unit, out SpinePreviewSetup setup)
        {
            setup = null;
            if (unit == null || string.IsNullOrEmpty(unit.SpineKey))
                return false;
            var asset = FindSpine(unit.SpineKey);
            if (asset == null || !ResourceLibrary.TryReadSpineSetup(asset, out var saved, out _) || string.IsNullOrEmpty(saved))
                return false;
            setup = new SpinePreviewSetup();
            setup.Read(saved);
            return true;
        }

        static string AppearanceText(EditorUnit unit, string saved)
        {
            if (string.IsNullOrEmpty(saved) || unit == null)
                return saved ?? "";
            if (string.IsNullOrEmpty(unit.SpineGroup) && unit.SpineSkins.Count == 0)
                return saved;
            var setup = new SpinePreviewSetup();
            setup.Read(saved);
            var group = MatchNamed(setup.Groups, unit.SpineGroup);
            if (group.Length > 0)
                setup.GroupId = group;
            for (var i = 0; i < setup.Slots.Count; i++)
            {
                var slot = setup.Slots[i];
                var savedSkin = unit.SkinOf(slot.Id);
                if (savedSkin.Length == 0)
                    savedSkin = unit.SkinOf(slot.Name);
                var skin = MatchNamed(slot.Skins, savedSkin);
                if (skin.Length > 0)
                    slot.Chosen = skin;
            }

            return setup.Write();
        }

        static string MatchNamed(List<SpineNamed> items, string saved)
        {
            if (string.IsNullOrEmpty(saved) || items == null)
                return "";
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Id == saved)
                    return items[i].Id ?? "";
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].Name == saved)
                    return items[i].Id ?? "";
            }

            return "";
        }

        void UseGround()
        {
            var ground = transform.Find("Ground");
            if (ground == null)
                return;
            var renderer = ground.GetComponent<MeshRenderer>();
            if (renderer == null)
                return;
            var material = LoadGround(ProjectSession.SquareGrid);
            if (material != null)
                renderer.sharedMaterial = material;
        }

        static Material LoadGround(bool grid)
        {
#if UNITY_EDITOR
            var path = grid
                ? "Assets/Materials/PreviewGroundGrid.mat"
                : "Assets/Materials/PreviewGround.mat";
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
#else
            return null;
#endif
        }

        Material OutlineMaterial()
        {
            if (_outline != null)
                return _outline;
#if UNITY_EDITOR
            _outline = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/PreviewOutline.mat");
#endif
            return _outline;
        }

        static ResourceAsset FindSpine(string key)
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

        static bool GroundAt(Ray ray, float y, out Vector3 point)
        {
            point = Vector3.zero;
            if (Mathf.Abs(ray.direction.y) < 0.0001f)
                return false;
            var distance = (y - ray.origin.y) / ray.direction.y;
            if (distance < 0f)
                return false;
            point = ray.origin + ray.direction * distance;
            return true;
        }

        static Vector2 ScreenOf(Vector2 stagePoint)
        {
            var stage = Stage.inst;
            var cam = StageCamera.main;
            if (stage == null || cam == null)
                return stagePoint;
            var world = stage.cachedTransform.TransformPoint(stagePoint.x, -stagePoint.y, 0f);
            var screen = cam.WorldToScreenPoint(world);
            return new Vector2(screen.x, screen.y);
        }

        static Rect ScreenRect(GObject hole)
        {
            var topLeft = ScreenOf(hole.LocalToGlobal(Vector2.zero));
            var bottomRight = ScreenOf(hole.LocalToGlobal(new Vector2(hole.width, hole.height)));
            var x = Mathf.Min(topLeft.x, bottomRight.x);
            var y = Mathf.Min(topLeft.y, bottomRight.y);
            return new Rect(x, y, Mathf.Abs(bottomRight.x - topLeft.x), Mathf.Abs(bottomRight.y - topLeft.y));
        }

    }
}
