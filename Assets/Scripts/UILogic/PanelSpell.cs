using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using FairyGUI;
using FixedMathSharp;
using Google.Protobuf;
using PackageAtrribute;
using PackageCommon;
using PackageSpell;
using RebornFrame.GameData;
using RebornFrame.Spell;
using RebornFrame.Spell.Animation;
using RebornFrame.Spell.Particles;
using RebornFrame.Spell.Spine;
using RebornFrame.Spell.Vfx;
using GameContentEditor;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace UILogic
{
    public class PanelSpell : FguiPanelBase
    {
        enum TrackKind
        {
            Skill,
            Particles,
            Vfx,
            Spine,
            Animation,
        }

        sealed class KeyFrame
        {
            public int Frame;
            public int Match;
            public bool LinkCast = true;
            public bool Cooldown;
            public bool Projectile;
            public ulong ProjectileId;
            public int ShotMotion = 1;
            public Fixed64 ShotSpeed = (Fixed64)8;
            public Fixed64 ShotDistance = (Fixed64)12;
            public Fixed64 ShotRadius0 = (Fixed64)1 / (Fixed64)2;
            public Fixed64 ShotRadius1 = (Fixed64)1 / (Fixed64)2;
            public bool ShotDestroy;
            public bool ShotDodge;
            public Fixed64 ShotX;
            public Fixed64 ShotY;
            public Fixed64 ShotZ;
            public Fixed64 ShotPitch;
            public Fixed64 ShotYaw;
            public Fixed64 ShotRoll;
            public bool ShotAimRelative = true;
            public Fixed64 ShotTrackDistance;
            public float ShotTrackSeconds;
            public bool End;
            public bool Interrupt;
            public string StepsFormula = "1";
            public ulong ClockTag;
            public int ClockMatch = 3;
            public string Condition = "";
            public readonly List<ulong> Tags = new List<ulong>();
            public readonly List<ulong> Buffs = new List<ulong>();
            public string Anim = "";
            public string Trigger = "";
            public int ClipSource;
            public float StartSeconds;
            public float DurationSeconds;
            public float AnimStart;
            public byte[] Parameters = Array.Empty<byte>();
            public string Speed = "1";
            public int EndMode;
            public int PauseAt = 1;
            public bool Pingpong;
            public int EffectId;
            public string GroupName = "";
            public string SkinPart = "";
            public string SkinName = "";
            public bool Scan;
            public string WriteSlot = "目标";
            public string ReadSlot = "目标";
            public string CenterSlot = "";
            public int ScanMode;
            public int WriteMode;
            public bool InterruptIfEmpty;
            public Fixed64 ScanRadius = (Fixed64)4;
            public Fixed64 ScanAngle;
            public Fixed64 ScanDistance;
            public int Order;
            public string TrackSlot = "目标";
        }

        sealed class Track
        {
            public TrackKind Kind;
            public string Title;
            public readonly List<KeyFrame> Keys = new List<KeyFrame>();
        }

        struct PlacedClip
        {
            public GObject View;
            public float X;
            public float Width;
        }

        UI_PanelSpell view;
        readonly List<Track> _tracks = new List<Track>();
        readonly List<KeyFrame> _shiftPeers = new List<KeyFrame>();
        readonly List<int> _shiftLanes = new List<int>();
        readonly List<SpellPreviewStage.SpineClipChoice> _animations = new List<SpellPreviewStage.SpineClipChoice>();
        readonly List<SpellPreviewStage.SpineClipChoice> _triggers = new List<SpellPreviewStage.SpineClipChoice>();
        GComboBox _comboAnim;
        GComboBox _comboTrigger;
        readonly List<EditorUnit> _owners = new List<EditorUnit>();
        ulong _spellId;
        bool _hasPrefer;
        ulong _preferOwner;
        int _owner = -1;
        int _track = -1;
        int _key = -1;
        bool _applying;
        bool _timelineLayout;
        bool _timelineSized;
        BlobAssetReference<SpellCatalogBlob> _previewCatalog;
        bool _progressBound;
        TimelineBoard _board;
        GTweener _play;
        bool _fromTween;
        bool _transportBound;
        bool _transportNoted;
        bool _transportKeys;
        EventCallback1 _onTransportKey;
        bool _showingPreview;
        bool _entered;
        bool _editing = true;
        bool _logicDirty = true;
        ulong _shownOwner;
        readonly List<SpellEventConfig> _extraEvents = new List<SpellEventConfig>();
        readonly List<SpellPresentationTrack> _extraTracks = new List<SpellPresentationTrack>();
        readonly List<SpellPreviewSim.Frame> _samples = new List<SpellPreviewSim.Frame>();
        readonly List<SpellPreviewSim.Seed> _seeds = new List<SpellPreviewSim.Seed>();
        GComponent _func;
        GComponent _inspect;
        GComponent _inspectBody;
        GComponent _skillInspect;
        FormulaField _conditionField;
        FormulaField _cooldownField;
        GComponent _spineInspect;
        GComponent _spineEffect;
        GComponent _unitInspect;
        GComponent _unitScroll;
        string _inspectKind = InspectEmpty;
        bool _unitScrollReady;
        bool _unitDrag;
        bool _spineUiNoted;
        float _unitPointer;
        float _unitGrip;
        PreviewActor _unitActor;
        readonly List<ulong> _previewAttrs = new List<ulong>();
        bool _presetUiNoted;
        bool _buffUiNoted;
        static readonly Color32 ActiveBuff = new Color32(0xE8, 0xE6, 0xE3, 0xFF);
        static readonly Color32 ActiveBuffDetail = new Color32(0xB7, 0xB2, 0xA8, 0xFF);
        static readonly Color32 EndedBuff = new Color32(0x8D, 0x88, 0x7E, 0xFF);
        static readonly Color32 EndedBuffDetail = new Color32(0x6E, 0x6A, 0x64, 0xFF);
        PreviewActor _presetTitleActor;
        ulong _presetTitleId;
        string _presetTitle = "选择";
        GComponent _timeline;
        Controller _cSpine;
        Controller _cClipName;
        Controller _cSpineEnd;
        const string InspectEmpty = "empty";
        const string InspectScan = "scan";
        const string InspectApply = "apply";
        const string InspectLinear = "linear";
        const string InspectHoming = "homing";
        const string InspectCooldown = "cooldown";
        const string InspectSpine = "spine";
        const string InspectSpineEffect = "spineEffect";
        const string InspectUnit = "unit";
        const int SpineEffectGroup = 60;
        const int SpineEffectSkin = 61;
        static readonly SpellPresentationTrackId SpineChangeGroup = SpellPresentationTrackId.Combine(0, SpineEffectGroup);
        static readonly SpellPresentationTrackId SpineChangeSkin = SpellPresentationTrackId.Combine(0, SpineEffectSkin);
        static readonly Color EditableColor = new Color(0.91f, 0.90f, 0.89f);
        static readonly Color LockedColor = new Color(0.55f, 0.53f, 0.49f);

        void BindRegions()
        {
            _func = view.GetChild("func") as GComponent;
            _inspect = view.GetChild("inspect") as GComponent;
            _timeline = view.GetChild("timeline") as GComponent;
            _board = new TimelineBoard();
            _board.Attach(_timeline);
            _cSpine = Control(_func, "cSpine");
        }

        GComponent SkillRoot()
        {
            return _skillInspect;
        }

        GComponent SpineRoot()
        {
            return _spineInspect;
        }

        /// <summary>卸下当前挂上的检视组件，回到空状态。</summary>
        void ShowEmptyInspect()
        {
            UnmountInspect();
            _inspectKind = InspectEmpty;
            SetEmptyVisible(true);
        }

        /// <summary>按技能关键帧类型挂上对应检视组件。</summary>
        /// <param name="key">当前选中的技能关键帧。</param>
        void MountSkillInspect(KeyFrame key)
        {
            var kind = SkillInspectKind(key);
            if (_inspectKind == kind && _skillInspect != null)
                return;

            string component;
            if (kind == InspectScan) component = "ComScanInspect";
            else if (kind == InspectCooldown) component = "ComCooldownInspect";
            else if (kind == InspectHoming) component = "ComHomingShotInspect";
            else if (kind == InspectLinear) component = "ComLinearShotInspect";
            else component = "ComApplyInspect";

            var body = MountBody(kind, "PackageSpell", component, 304f, 542f);
            _skillInspect = body;
            BindSkillFrame();
            BindConditionField();
            BindCooldownField();
        }

        /// <summary>挂上 Spine 关键帧检视，并绑定片段控件。</summary>
        void MountSpineInspect()
        {
            if (_inspectKind == InspectSpine && _spineInspect != null)
                return;
            _spineInspect = MountBody(InspectSpine, "PackageSpell", "ComSpineInspect", 304f, 432f);
            BindSpineInspect();
        }

        /// <summary>挂上 Spine 群组或皮肤效果检视。</summary>
        void MountSpineEffect()
        {
            if (_inspectKind == InspectSpineEffect && _spineEffect != null)
                return;
            _spineEffect = MountBody(InspectSpineEffect, "PackageSpell", "ComSpineEffect", 304f, 220f);
            BindEffectInput("inputGroup", value =>
            {
                if (!EditingEffect(SpineEffectGroup)) return;
                Current().GroupName = value;
                RecordRender(TrackKind.Spine);
                RenderTracks();
            });
            BindEffectInput("inputPart", value =>
            {
                if (!EditingEffect(SpineEffectSkin)) return;
                Current().SkinPart = value;
                RecordRender(TrackKind.Spine);
                RenderTracks();
            });
            BindEffectInput("inputSkin", value =>
            {
                if (!EditingEffect(SpineEffectSkin)) return;
                Current().SkinName = value;
                RecordRender(TrackKind.Spine);
                RenderTracks();
            });
        }

        /// <summary>挂上单位检视和右侧滚动条。</summary>
        void MountUnitInspect()
        {
            if (_inspectKind == InspectUnit && _unitInspect != null)
                return;
            _unitInspect = MountBody(InspectUnit, "PackageSpell", "ComUnitInspect", 294f, 542f);
            if (_inspect != null)
            {
                _unitScroll = UIPackage.CreateObject("PackageSpell", "ScrollBarV") as GComponent;
                if (_unitScroll != null)
                {
                    _unitScroll.name = "unitScroll";
                    _unitScroll.SetXY(302f, 76f);
                    _unitScroll.SetSize(10f, 542f);
                    _inspect.AddChild(_unitScroll);
                }
            }

            BindUnitInspect();
        }

        /// <summary>创建检视组件并挂到外壳上。同一时刻只保留一块。</summary>
        /// <param name="kind">当前检视种类。</param>
        /// <param name="package">组件所在包。</param>
        /// <param name="component">组件名。</param>
        /// <param name="width">宽度。</param>
        /// <param name="height">高度。</param>
        /// <returns>挂上的组件。创建失败时为空。</returns>
        GComponent MountBody(string kind, string package, string component, float width, float height)
        {
            UnmountInspect();
            SetEmptyVisible(false);
            if (_inspect == null)
                return null;
            var created = UIPackage.CreateObject(package, component) as GComponent;
            if (created == null)
                return null;
            created.name = "inspectBody";
            created.SetXY(8f, 76f);
            created.SetSize(width, height);
            _inspect.AddChild(created);
            _inspectBody = created;
            _inspectKind = kind;
            return created;
        }

        /// <summary>卸下当前检视组件和单位滚动条。</summary>
        void UnmountInspect()
        {
            if (_inspectBody != null)
            {
                _inspectBody.Dispose();
                _inspectBody = null;
            }

            if (_unitScroll != null)
            {
                _unitScroll.Dispose();
                _unitScroll = null;
            }

            _skillInspect = null;
            _spineInspect = null;
            _spineEffect = null;
            _unitInspect = null;
            _conditionField = null;
            _cooldownField = null;
            _unitScrollReady = false;
            _cClipName = null;
            _cSpineEnd = null;
            _comboAnim = null;
            _comboTrigger = null;
        }

        /// <summary>显示或隐藏检视外壳上的空状态。</summary>
        /// <param name="show">是否显示空状态。</param>
        void SetEmptyVisible(bool show)
        {
            if (_inspect == null)
                return;
            var card = _inspect.GetChild("emptyCard");
            var empty = _inspect.GetChild("inspectEmpty");
            if (card != null)
                card.visible = show;
            if (empty != null)
                empty.visible = show;
        }

        /// <summary>技能关键帧对应的检视种类。</summary>
        /// <param name="key">技能关键帧。</param>
        /// <returns>检视种类。</returns>
        static string SkillInspectKind(KeyFrame key)
        {
            if (key == null)
                return InspectApply;
            if (key.Scan)
                return InspectScan;
            if (key.Cooldown)
                return InspectCooldown;
            if (key.Projectile)
                return key.ShotMotion == SpellProjectileLaunch.Homing ? InspectHoming : InspectLinear;
            return InspectApply;
        }

        /// <summary>绑定 Spine 关键帧上的结束方式、暂停和播放速度。</summary>
        void BindSpineInspect()
        {
            if (_spineInspect == null)
                return;
            _cClipName = Control(_spineInspect, "cClipName");
            _cSpineEnd = Control(_spineInspect, "cSpineEnd");
            var endPause = Radio(SpineRoot(), "endPause");
            var endLoop = Radio(SpineRoot(), "endLoop");
            var pauseFirst = Radio(SpineRoot(), "pauseFirst");
            var pauseLast = Radio(SpineRoot(), "pauseLast");
            if (endPause != null)
                endPause.onChanged.Add(() => SaveEnd(0, Radio(SpineRoot(), "endPause").selected));
            if (endLoop != null)
                endLoop.onChanged.Add(() => SaveEnd(1, Radio(SpineRoot(), "endLoop").selected));
            if (pauseFirst != null)
                pauseFirst.onChanged.Add(() => SavePause(0, Radio(SpineRoot(), "pauseFirst").selected));
            if (pauseLast != null)
                pauseLast.onChanged.Add(() => SavePause(1, Radio(SpineRoot(), "pauseLast").selected));
            var pingpong = Part(SpineRoot(), "pingpong") as UI_ButtonCheck;
            if (pingpong != null)
            {
                pingpong.onChanged.Add(() =>
                {
                    if (_applying || _key < 0) return;
                    Current().Pingpong = pingpong.selected;
                    RecordRender(TrackKind.Spine);
                });
            }

            EnsureClipBoxes();
            if (_cClipName != null)
            {
                _cClipName.onChanged.Add(() =>
                {
                    SyncClipBoxes();
                    if (_applying || _key < 0) return;
                    if (_tracks[_track].Kind != TrackKind.Spine) return;
                    Current().ClipSource = _cClipName.selectedIndex;
                    FitLength(Current());
                });
            }

            var speed = Input(SpineRoot(), "inputSpeed");
            if (speed != null)
            {
                speed.onChanged.Add(() =>
                {
                    if (_applying || _key < 0) return;
                    if (_tracks[_track].Kind != TrackKind.Spine) return;
                    Current().Speed = Input(SpineRoot(), "inputSpeed").text;
                    FitLength(Current());
                });
            }
        }

        GObject Part(GComponent part, string name)
        {
            var child = part == null ? null : part.GetChild(name);
            return child ?? view.GetChild(name);
        }

        Controller Control(GComponent part, string name)
        {
            var controller = part == null ? null : part.GetController(name);
            return controller ?? view.GetController(name);
        }

        GButton Btn(GComponent part, string name)
        {
            return Part(part, name) as GButton;
        }

        GTextField Label(GComponent part, string name)
        {
            return Part(part, name) as GTextField;
        }

        GTextInput Input(GComponent part, string name)
        {
            return Part(part, name) as GTextInput;
        }

        UI_ButtonRadio Radio(GComponent part, string name)
        {
            return Part(part, name) as UI_ButtonRadio;
        }

        GList ListOf(GComponent part, string name)
        {
            return Part(part, name) as GList;
        }

        GComponent Piece(GComponent part, string name)
        {
            return Part(part, name) as GComponent;
        }

        public override void Start(object[] data)
        {
            view = (UI_PanelSpell)FGUIComponent;
            FGUIPanelManager.Instance.LoadPackage("PackageCommon");
            FGUIPanelManager.Instance.LoadPackage("PackageShared");
            BindRegions();
            Btn(_func, "btnBack").onClick.Set(() =>
            {
                CloseDialogs();
                FGUIPanelManager.Instance.Back();
            });
            if (data != null && data.Length > 0 && data[0] is ulong spellId)
            {
                _spellId = spellId;
                ProjectSession.EnsureOwnSpell(spellId);
                Label(_func, "title").text = ProjectSession.SpellName(spellId);
            }

            if (data != null && data.Length > 1 && data[1] is ulong unitId)
            {
                _hasPrefer = true;
                _preferOwner = unitId;
            }

            Btn(_func, "btnSwitchUnit").onClick.Set(ToggleUnits);
            Label(_func, "unitName").text = "未选择";
            Btn(_func, "btnAddKey").onClick.Set(AddSkillKey);
            var addProjectile = Btn(_func, "btnAddProjectile");
            if (addProjectile != null)
                addProjectile.onClick.Set(AddProjectileKey);
            var addScan = Btn(_func, "btnAddScan");
            if (addScan != null)
                addScan.onClick.Set(AddScanKey);
            BindCooldownButton();
            BindAdmissionButton();
            Btn(_func, "btnAddDummy").onClick.Set(() => SpellPreviewStage.AddDummy());
            BindLiveStep();
            var deleteKey = Btn(_func, "btnDeleteKey");
            if (deleteKey != null)
                deleteKey.onClick.Set(DeleteSelectedKey);
            DeleteGesture.Bind(this, OnDeletePressed);
            BindTransportKeys();
            BindTransport();
            Btn(_func, "btnAddClip").onClick.Set(AddSpineClip);
            var addGroup = Btn(_func, "btnAddGroup");
            if (addGroup != null)
                addGroup.onClick.Set(() => AddSpineEffect(SpineEffectGroup));
            var addSkin = Btn(_func, "btnAddSkin");
            if (addSkin != null)
                addSkin.onClick.Set(() => AddSpineEffect(SpineEffectSkin));
            BuildTracks();
            RenderMarks();
            CollectOwners();
            ClearSelection();
            OpenPreview();
            SpellPreviewStage.Changed += OnStageChanged;
            RestoreLayout();
            _entered = true;
            if (_timeline != null && !_timelineSized)
            {
                _timelineSized = true;
                _timeline.onSizeChanged.Add(OnTimelineSize);
            }

            RecordLogic();
            PoseAll();
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, OnDeletePressed);
            BindTransportKeys();
            BindTransport();
            if (!_entered) return;
            LayoutTimeline();
            if (!SkillSelected()) return;
            ApplyInspector();
            RunPreviewSim();
        }

        public override void OnHide()
        {
            StopPlay();
            UnbindTransportKeys();
        }

        public override void OnClose()
        {
            StopPlay();
            UnbindTransportKeys();
            DeleteGesture.Unbind(this);
            CloseDialogs();
            SpellPreviewStage.Changed -= OnStageChanged;
            SaveLayout();
            if (ProjectSession.IsOpen)
                ProjectSession.Save();
            ReleasePreview();
            SpellPreviewStage.Close();
        }

        void OpenPreview()
        {
            var hit = view.GetChild("previewHit");
            if (hit != null)
            {
                hit.alpha = 0f;
                hit.visible = true;
                hit.touchable = true;
            }

            PaintPreviewBorder();
            (view.GetChild("btnResetCamera") as GButton).onClick.Set(() => SpellPreviewStage.ResetCamera());
            BindPreviewMode();
            SpellPreviewStage.SetPlacement(true);
            SpellPreviewStage.Open(hit, OnPreviewUnit);
            SpellPreviewStage.SetCaster(CurrentOwner());
        }

        void BindPreviewMode()
        {
            var mode = (view.GetChild("modeToggle") as GComponent).GetController("cMode");
            _editing = true;
            mode.selectedIndex = 0;
            mode.onChanged.Add(() => ApplyMode(mode.selectedIndex == 0));
        }

        void ApplyMode(bool editing)
        {
            if (_editing == editing)
                return;
            _editing = editing;
            SpellPreviewStage.SetPlacement(_editing);
            PaintPreviewBorder();
            if (_editing)
                SpellPreviewStage.RestoreDefaults();
            else
                SimulateIfNeeded();
            var actor = SpellPreviewStage.Selected;
            if (actor != null && _key < 0)
                ShowUnitInspect(actor);
        }

        void PaintPreviewBorder()
        {
            var border = view.GetChild("previewBorder") as GGraph;
            if (border == null) return;
            var line = _editing
                ? (Color)new Color32(0x3d, 0xb8, 0x6a, 0xff)
                : (Color)new Color32(0xf0, 0x8a, 0x2a, 0xff);
            border.touchable = false;
            border.alpha = 1f;
            border.DrawRect(border.width, border.height, 3, line, new Color(0f, 0f, 0f, 0f));
        }

        void OnPreviewUnit(PreviewActor actor)
        {
            if (view == null || view.isDisposed)
                return;
            if (actor == null)
            {
                _unitActor = null;
                if (_track >= 0 && _key >= 0 && _track < _tracks.Count)
                    ApplyInspector();
                else
                {
                    ShowEmptyInspect();
                    Label(_inspect, "inspectKind").text = "";
                    RestoreInspectEmpty();
                }

                return;
            }

            ShowUnitInspect(actor);
        }

        void ShowUnitInspect(PreviewActor actor)
        {
            _unitActor = actor;
            _applying = true;
            Label(_inspect, "inspectKind").text = actor.Unit == null
                ? actor.name
                : ProjectSession.UnitName(actor.Unit.Id);
            if (UnitInspectReady())
            {
                MountUnitInspect();
                var mode = _unitInspect.GetController("cMode");
                if (mode != null)
                    mode.selectedIndex = _editing ? 0 : 1;
                var tagsRoot = UnitRoot("tagsBlock");
                var heading = Label(tagsRoot, "labelTags");
                if (heading != null)
                    heading.text = _editing ? "起始标签" : "标签";
                var add = Btn(tagsRoot, "btnAddTag");
                if (add != null)
                    add.visible = _editing;
                PrepareUnitBlocks();
                RenderUnitTags();
                RenderUnitBuffs();
                RenderUnitValues();
                RenderUnitSpine();
                var valuesRoot = UnitRoot("valuesBlock");
                var report = Label(valuesRoot, "report");
                if (report != null)
                {
                    report.text = UnitBody(actor);
                    report.visible = ListOf(valuesRoot, "values") == null;
                }

                LayoutUnitInspect();
            }
            else
            {
                ShowEmptyInspect();
                var empty = Label(_inspect, "inspectEmpty");
                empty.singleLine = false;
                FitEmpty(empty, 496);
                empty.text = UnitReport(actor, _editing ? actor.DefaultTags : actor.Tags);
            }

            _applying = false;
        }

        bool UnitInspectReady()
        {
            return PanelLayer.Published("PackageSpell", "ComUnitInspect");
        }

        void BindUnitInspect()
        {
            if (_unitInspect == null)
                return;
            var add = Btn(UnitRoot("tagsBlock"), "btnAddTag");
            if (add != null)
                add.onClick.Set(AddUnitTag);
            var preset = Btn(UnitRoot("valuesBlock"), "btnPreset");
            if (preset != null)
                preset.onClick.Set(PickDummyPreset);
            BindUnitScroll();
        }

        void RenderUnitTags()
        {
            var actor = _unitActor;
            var root = UnitRoot("tagsBlock");
            var list = ListOf(root, "tags");
            if (actor == null || list == null)
                return;
            var tags = _editing ? actor.DefaultTags : actor.Tags;
            var empty = Label(root, "empty");
            if (empty != null)
                empty.visible = tags.Count == 0;
            list.itemRenderer = (index, obj) =>
            {
                var row = obj.asCom;
                var id = tags[index];
                const float lineH = 28f;
                var rowH = _editing ? 60f : lineH;
                var lineY = 32f;
                row.SetSize(list.width, rowH);
                var mode = row.GetController("cMode");
                if (mode != null)
                    mode.selectedIndex = _editing ? 0 : 1;
                var remove = row.GetChild("btnRemove") as GButton;
                var edit = row.GetChild("btnEdit") as GButton;
                var check = row.GetChild("castLink") as GButton;
                if (remove != null)
                {
                    remove.visible = _editing;
                    remove.SetSize(56f, lineH);
                    remove.SetXY(list.width - remove.width, _editing ? lineY : 0f);
                    remove.onClick.Set(() => RemoveUnitTag(actor, id));
                }

                if (edit != null)
                {
                    edit.visible = _editing;
                    edit.SetSize(52f, lineH);
                    var editX = list.width - 56f - 4f - edit.width;
                    edit.SetXY(editX, _editing ? lineY : 0f);
                    edit.onClick.Set(() => EditTag(id));
                }

                if (check != null)
                {
                    check.visible = _editing;
                    check.title = "与本次施法相关";
                    var checkW = list.width - 56f - 4f - 52f - 4f;
                    check.SetSize(Mathf.Max(24f, checkW), lineH);
                    check.SetXY(0f, _editing ? lineY : 0f);
                    check.onChanged.Set(() => SetUnitCast(actor, id, check.selected));
                    check.selected = actor.CastTags.Contains(id);
                }

                var title = row.GetChild("title") as GTextField;
                if (title != null)
                {
                    title.singleLine = true;
                    title.autoSize = AutoSizeType.None;
                    title.SetXY(0f, 0f);
                    title.SetSize(list.width, lineH);
                    title.text = TagPath(id);
                    if (title.textWidth > title.width)
                    {
                        title.autoSize = AutoSizeType.Shrink;
                        title.SetSize(list.width, lineH);
                    }
                }
            };
            list.numItems = tags.Count;
        }

        void RenderUnitBuffs()
        {
            var actor = _unitActor;
            var root = UnitRoot("buffsBlock");
            var list = ListOf(root, "buffs");
            var empty = Label(root, "buffEmpty");
            if (list == null)
            {
                if (!_editing && !_buffUiNoted)
                {
                    _buffUiNoted = true;
                    Debug.LogWarning("PackageSpell 里的单位检视还没有 Buff 列表，先在 FairyGUI 发布技能包。");
                }

                return;
            }

            if (actor == null || _editing || !actor.HasSample)
            {
                list.numItems = 0;
                if (empty != null)
                    empty.visible = false;
                return;
            }

            var buffs = actor.Buffs;
            if (empty != null)
            {
                empty.visible = buffs.Count == 0;
                empty.text = "这一帧没有 Buff";
            }

            list.itemRenderer = (index, obj) =>
            {
                var row = obj.asCom;
                var sample = buffs[index];
                const float rowH = 28f;
                row.SetSize(list.width, rowH);
                var detailW = Mathf.Min(120f, Mathf.Max(48f, list.width * 0.42f));
                var detail = row.GetChild("detail") as GTextField;
                if (detail != null)
                {
                    detail.singleLine = true;
                    detail.autoSize = AutoSizeType.Shrink;
                    detail.align = AlignType.Right;
                    detail.SetSize(detailW, rowH);
                    detail.SetXY(list.width - detailW, 0f);
                    detail.text = BuffRules.FrameDetail(sample.Id, sample.Stacks, sample.Remain);
                }

                var title = row.GetChild("title") as GTextField;
                if (title != null)
                {
                    title.singleLine = true;
                    title.autoSize = AutoSizeType.Shrink;
                    title.SetXY(0f, 0f);
                    title.SetSize(Mathf.Max(24f, list.width - (detail == null ? 0f : detailW + 8f)), rowH);
                    title.text = BuffRules.FrameTitle(sample.Id);
                }

                var active = sample.Alive != 0;
                if (title != null)
                    title.color = active ? ActiveBuff : EndedBuff;
                if (detail != null)
                    detail.color = active ? ActiveBuffDetail : EndedBuffDetail;
            };
            list.numItems = buffs.Count;
        }

        void RenderUnitValues()
        {
            var actor = _unitActor;
            var root = UnitRoot("valuesBlock");
            var list = ListOf(root, "values");
            var button = Btn(root, "btnPreset");
            var heading = Label(root, "labelPreset");
            var empty = Label(root, "valueEmpty");
            if (actor == null)
                return;
            if (list == null && _editing && !_presetUiNoted)
            {
                _presetUiNoted = true;
                Debug.LogWarning("PackageSpell 里的单位检视还没有单位预设，先在 FairyGUI 发布技能包。");
            }

            var dummy = actor.Unit == null;
            if (heading != null)
                heading.text = _editing ? (dummy ? "单位预设" : "初始属性") : "本帧属性";
            if (button != null)
            {
                button.visible = dummy;
                button.touchable = _editing;
                button.grayed = !_editing;
                button.title = dummy ? PresetTitle(actor) : "选择";
            }

            CollectPreviewAttributes(actor, _previewAttrs);
            if (empty != null)
            {
                empty.visible = _previewAttrs.Count == 0;
                if (!_editing)
                    empty.text = "这一帧没有属性";
                else
                    empty.text = dummy ? "选择单位预设后编辑默认值" : "这个单位没有属性";
            }

            if (list == null)
                return;
            var attrs = _previewAttrs;
            list.itemRenderer = (index, obj) =>
            {
                var row = obj.asCom;
                var id = attrs[index];
                var resource = UnitCatalogs.IsResource(id);
                row.SetSize(list.width, 64f);
                var title = row.GetChild("title") as GTextField;
                if (title != null)
                    title.text = UnitCatalogs.AttributeLabel(id);
                var input = row.GetChild("input") as GTextInput;
                var currentBg = row.GetChild("bg");
                if (!resource)
                {
                    if (currentBg != null)
                        currentBg.SetSize(248f, 24f);
                    if (input != null)
                        input.SetSize(236f, 24f);
                }
                else
                {
                    if (currentBg != null)
                        currentBg.SetSize(96f, 24f);
                    if (input != null)
                        input.SetSize(84f, 24f);
                }

                var kind = AttributeNumbers.Kind(id);
                if (input != null)
                {
                    input.singleLine = true;
                    input.restrict = AttributeNumbers.Restrict(kind);
                    input.touchable = _editing;
                    input.color = _editing ? EditableColor : LockedColor;
                    if (!Typing(input))
                        input.text = ShownNumber(actor, id, false);
                    input.onChanged.Set(() =>
                    {
                        if (_applying || !_editing)
                            return;
                        if (!AttributeNumbers.TryParse(input.text, kind, out var stored))
                            return;
                        WritePreviewValue(actor, id, stored);
                    });
                    input.onFocusOut.Set(() =>
                    {
                        if (_applying)
                            return;
                        input.text = ShownNumber(actor, id, false);
                    });
                }

                var showMax = resource;
                var maxEditable = _editing;
                var maxLabel = row.GetChild("maxLabel");
                var maxBg = row.GetChild("maxBg");
                if (maxLabel != null)
                    maxLabel.visible = showMax;
                if (maxBg != null)
                    maxBg.visible = showMax;
                var maxInput = row.GetChild("maxInput") as GTextInput;
                if (maxInput != null)
                {
                    maxInput.visible = showMax;
                    maxInput.singleLine = true;
                    maxInput.restrict = AttributeNumbers.Restrict(kind);
                    maxInput.touchable = maxEditable;
                    maxInput.color = maxEditable ? EditableColor : LockedColor;
                    if (showMax)
                    {
                        if (!Typing(maxInput))
                            maxInput.text = ShownNumber(actor, id, true);
                        maxInput.onChanged.Set(() =>
                        {
                            if (_applying || !maxEditable)
                                return;
                            if (!AttributeNumbers.TryParse(maxInput.text, kind, out var stored))
                                return;
                            WritePreviewMax(actor, id, stored);
                        });
                        maxInput.onFocusOut.Set(() =>
                        {
                            if (_applying)
                                return;
                            maxInput.text = ShownNumber(actor, id, true);
                        });
                    }
                }

                var track = row.GetChild("track") as GButton;
                if (track != null)
                {
                    track.touchable = _editing;
                    track.selected = actor.Tracks(id);
                    track.onChanged.Set(() =>
                    {
                        if (_applying || !_editing)
                            return;
                        SetTracked(actor, id, track.selected);
                    });
                }
            };
            list.numItems = attrs.Count;
        }

        void RenderUnitSpine()
        {
            var block = UnitBlock("spineBlock");
            var unit = _unitActor == null ? null : _unitActor.Unit;
            var show = _editing && unit != null && !string.IsNullOrEmpty(unit.SpineKey);
            if (block == null)
            {
                if (show && !_spineUiNoted)
                {
                    _spineUiNoted = true;
                    Debug.LogWarning("PackageSpell 里的单位检视还没有初始外观和滚动条，先在 FairyGUI 发布技能包。");
                }

                return;
            }

            var combo = block.GetChild("comboGroup") as GComboBox;
            var empty = block.GetChild("spineEmpty") as GTextField;
            var list = block.GetChild("skins") as GList;
            var label = block.GetChild("labelGroup");
            SpinePreviewSetup setup = null;
            var loaded = show && SpellPreviewStage.TryCasterSetup(unit, out setup);
            var hasGroups = loaded && setup.Groups.Count > 0;
            if (label != null)
                label.visible = hasGroups;
            if (combo != null)
                combo.visible = hasGroups;
            if (hasGroups)
            {
                var selected = MatchLook(setup.Groups, unit.SpineGroup);
                if (selected.Length == 0)
                    selected = setup.GroupId;
                FillLookCombo(combo, setup.Groups, selected, PickUnitGroup);
            }

            var slots = loaded ? setup.Slots : null;
            var bodyY = hasGroups ? 110f : 44f;
            if (empty != null)
                empty.y = bodyY;
            if (list != null)
                list.y = bodyY;
            if (!show || slots == null || slots.Count == 0)
            {
                if (list != null)
                    list.numItems = 0;
                if (empty != null)
                {
                    empty.visible = show;
                    if (!loaded)
                        empty.text = "读不到这份骨骼的群组和皮肤";
                    else if (!hasGroups)
                        empty.text = "这份骨骼还没有群组和皮肤部位";
                    else
                        empty.text = "没有皮肤部位";
                }

                return;
            }

            if (empty != null)
                empty.visible = false;
            if (list == null)
                return;
            list.itemRenderer = (index, obj) =>
            {
                var row = obj.asCom;
                var slot = slots[index];
                row.SetSize(list.width, 64f);
                var title = row.GetChild("title") as GTextField;
                if (title != null)
                {
                    title.width = list.width;
                    title.text = string.IsNullOrEmpty(slot.Name) ? "未命名" : slot.Name;
                }

                var box = row.GetChild("value") as GComboBox;
                if (box != null)
                    box.width = list.width;
                var selected = MatchLook(slot.Skins, unit.SkinOf(slot.Id));
                if (selected.Length == 0)
                    selected = MatchLook(slot.Skins, unit.SkinOf(slot.Name));
                if (selected.Length == 0)
                    selected = slot.Chosen;
                var part = slot.Id;
                FillLookCombo(box, slot.Skins, selected, skin => PickUnitSkin(part, skin));
            };
            list.numItems = slots.Count;
        }

        void PrepareUnitBlocks()
        {
            if (!NestedUnit())
                return;
            var width = _unitInspect.width;
            PrepareBlock(UnitBlock("tagsBlock"), "tags", "empty", width);
            PrepareBlock(UnitBlock("buffsBlock"), "buffs", "buffEmpty", width);
            PrepareBlock(UnitBlock("valuesBlock"), "values", "valueEmpty", width);
            PrepareBlock(UnitBlock("spineBlock"), "skins", "spineEmpty", width);
        }

        static void PrepareBlock(GComponent block, string listName, string emptyName, float width)
        {
            if (block == null)
                return;
            block.width = width;
            var inner = Mathf.Max(32f, width - 16f);
            var list = block.GetChild(listName) as GList;
            if (list != null)
            {
                list.x = 8f;
                list.width = inner;
                list.scrollItemToViewOnClick = false;
            }

            var empty = block.GetChild(emptyName);
            if (empty != null)
            {
                empty.x = 8f;
                empty.width = inner;
            }
        }

        void LayoutUnitInspect()
        {
            if (!NestedUnit())
                return;
            var tags = UnitBlock("tagsBlock");
            var buffs = UnitBlock("buffsBlock");
            var values = UnitBlock("valuesBlock");
            var spine = UnitBlock("spineBlock");
            var unit = _unitActor == null ? null : _unitActor.Unit;
            var showSpine = _editing && unit != null && !string.IsNullOrEmpty(unit.SpineKey);
            FitBlock(tags, "cardTags", "tags", "empty", _editing ? 60f : 28f);
            FitBlock(buffs, "cardBuffs", "buffs", "buffEmpty", 28f);
            FitBlock(values, "cardValues", "values", "valueEmpty", 64f);
            FitSpine(spine);
            var y = 0f;
            y = Stack(tags, y, true);
            y = Stack(buffs, y, !_editing);
            y = Stack(values, y, true);
            Stack(spine, y, showSpine);
            _unitInspect.SetBoundsChangedFlag();
            _unitInspect.EnsureBoundsCorrect();
            BindUnitScroll();
            UpdateUnitScroll();
        }

        void FitBlock(GComponent block, string cardName, string listName, string emptyName, float row)
        {
            if (block == null)
                return;
            var list = block.GetChild(listName) as GList;
            var empty = block.GetChild(emptyName);
            var useList = list != null && list.numItems > 0;
            if (list != null)
            {
                list.visible = useList;
                list.height = useList ? ContentHeight(list, row) : 0f;
            }

            if (empty != null)
                empty.visible = !useList && empty.visible;
            var body = useList ? (GObject)list : empty;
            var bottom = 48f;
            if (body != null && body.visible)
                bottom = body.y + body.height + 8f;
            var card = block.GetChild(cardName);
            if (card != null)
                card.SetSize(block.width, bottom);
            block.height = bottom;
        }

        void FitSpine(GComponent block)
        {
            if (block == null)
                return;
            var list = block.GetChild("skins") as GList;
            var empty = block.GetChild("spineEmpty");
            var combo = block.GetChild("comboGroup");
            var inner = Mathf.Max(32f, block.width - 16f);
            if (combo != null)
                combo.width = inner;
            var useList = list != null && list.numItems > 0;
            if (list != null)
            {
                list.visible = useList;
                list.height = useList ? ContentHeight(list, 64f) : 0f;
            }

            var body = useList ? (GObject)list : empty;
            var bottom = 48f;
            if (body != null && body.visible)
                bottom = body.y + body.height + 8f;
            var card = block.GetChild("cardSpine");
            if (card != null)
                card.SetSize(block.width, bottom);
            block.height = bottom;
        }

        static float ContentHeight(GList list, float row)
        {
            var count = list.numChildren;
            if (count <= 0)
                return list.numItems * row;
            var height = 0f;
            for (var i = 0; i < count; i++)
            {
                if (i > 0)
                    height += list.lineGap;
                var item = list.GetChildAt(i).height;
                height += item > 1f ? item : row;
            }

            if (count < list.numItems)
                height += (list.numItems - count) * (row + list.lineGap);
            return height;
        }

        float Stack(GComponent block, float y, bool show)
        {
            if (block == null)
                return y;
            block.visible = show;
            if (!show)
            {
                block.SetXY(0f, 0f);
                block.height = 0f;
                return y;
            }

            if (y > 0f)
                y += 8f;
            block.SetXY(0f, y);
            return y + block.height;
        }

        bool NestedUnit()
        {
            return UnitBlock("tagsBlock") != null;
        }

        GComponent UnitBlock(string name)
        {
            return _unitInspect == null ? null : _unitInspect.GetChild(name) as GComponent;
        }

        GComponent UnitRoot(string block)
        {
            return UnitBlock(block) ?? _unitInspect;
        }

        void FillLookCombo(GComboBox box, List<SpineNamed> items, string selected, Action<string> pick)
        {
            if (box == null)
                return;
            box.onChanged.Set(() => { });
            if (items == null || items.Count == 0)
            {
                box.items = new[] { "无" };
                box.values = new[] { "" };
                box.value = "";
                box.touchable = false;
                return;
            }

            var labels = new string[items.Count];
            var keys = new string[items.Count];
            var index = 0;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                labels[i] = string.IsNullOrEmpty(item.Name) ? "未命名" : item.Name;
                keys[i] = item.Id ?? "";
                if (item.Id == selected)
                    index = i;
            }

            box.items = labels;
            box.values = keys;
            box.touchable = true;
            box.selectedIndex = index;
            box.onChanged.Set(() =>
            {
                if (_applying || pick == null)
                    return;
                pick(box.value ?? "");
            });
        }

        static string MatchLook(List<SpineNamed> items, string saved)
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

        void PickUnitGroup(string groupId)
        {
            if (_applying || string.IsNullOrEmpty(groupId))
                return;
            var unit = _unitActor == null ? null : _unitActor.Unit;
            if (unit == null || string.Equals(unit.SpineGroup ?? "", groupId, StringComparison.Ordinal))
                return;
            unit.SpineGroup = groupId;
            CommitUnitLook(unit);
            SpellPreviewStage.RefreshCasterLook(unit);
        }

        void PickUnitSkin(string part, string skinId)
        {
            if (_applying || string.IsNullOrEmpty(part) || string.IsNullOrEmpty(skinId))
                return;
            var unit = _unitActor == null ? null : _unitActor.Unit;
            if (unit == null || !unit.SetSkin(part, skinId))
                return;
            CommitUnitLook(unit);
            SpellPreviewStage.RefreshCasterLook(unit);
        }

        static void CommitUnitLook(EditorUnit unit)
        {
            if (unit == null)
                return;
            var archive = ProjectSession.Archive;
            if (archive != null)
            {
                for (var i = 0; i < archive.Units.Count; i++)
                {
                    if (!ReferenceEquals(archive.Units[i], unit))
                        continue;
                    ProjectSession.Save();
                    return;
                }
            }

            UnitDiffs.Upsert(unit);
        }

        void BindUnitScroll()
        {
            if (_unitScrollReady || _inspect == null || _unitInspect == null)
                return;
            if (_unitScroll == null)
                _unitScroll = _inspect.GetChild("unitScroll") as GComponent;
            var pane = _unitInspect.scrollPane;
            if (_unitScroll == null || pane == null)
                return;
            _unitScrollReady = true;
            pane.mouseWheelEnabled = true;
            pane.bouncebackEffect = false;
            pane.onScroll.Add(UpdateUnitScroll);
            var grip = _unitScroll.GetChild("grip");
            if (grip == null)
                return;
            grip.onTouchBegin.Add(context =>
            {
                context.CaptureTouch();
                _unitDrag = true;
                _unitPointer = context.inputEvent.y;
                _unitGrip = grip.y;
            });
            grip.onTouchMove.Add(context =>
            {
                if (!_unitDrag || _unitScroll == null)
                    return;
                var dy = LocalDelta(_unitScroll, 0f, context.inputEvent.y - _unitPointer).y;
                var room = Mathf.Max(0f, _unitScroll.height - grip.height);
                grip.y = Mathf.Clamp(_unitGrip + dy, 0f, room);
                var scroll = _unitInspect == null ? null : _unitInspect.scrollPane;
                if (scroll != null)
                    scroll.percY = room <= 0f ? 0f : grip.y / room;
            });
            grip.onTouchEnd.Add(() => { _unitDrag = false; });
        }

        void UpdateUnitScroll()
        {
            var bar = _unitScroll;
            var pane = _unitInspect == null ? null : _unitInspect.scrollPane;
            if (bar == null || pane == null)
                return;
            var grip = bar.GetChild("grip");
            var viewHeight = pane.viewHeight > 1f ? pane.viewHeight : _unitInspect.height;
            var show = pane.contentHeight > viewHeight + 1f && _inspectKind == InspectUnit;
            bar.visible = show;
            if (!show || grip == null)
                return;
            var span = bar.height;
            var size = Mathf.Clamp(span * (viewHeight / Mathf.Max(pane.contentHeight, 1f)), 28f, span);
            var travel = Mathf.Max(0f, span - size);
            grip.height = size;
            if (!_unitDrag)
                grip.y = travel * pane.percY;
        }

        string PresetTitle(PreviewActor actor)
        {
            if (_editing || _presetTitleActor != actor || _presetTitleId != actor.PresetId)
            {
                _presetTitleActor = actor;
                _presetTitleId = actor.PresetId;
                _presetTitle = UnitCatalogs.PresetTitle(UnitCatalogs.FindPreset(actor.PresetId));
            }

            return _presetTitle;
        }

        void CollectPreviewAttributes(PreviewActor actor, List<ulong> into)
        {
            into.Clear();
            if (actor.Unit == null)
            {
                if (_editing && actor.PresetId != 0)
                {
                    UnitCatalogs.CollectPresetAttributes(actor.PresetId, into);
                    return;
                }

                for (var i = 0; i < actor.InitialValues.Count; i++)
                    AddPreviewAttribute(into, actor.InitialValues[i].AttributeId);
                return;
            }

            UnitCatalogs.CollectPresetAttributes(actor.Unit.PresetId, into);
        }

        static void Prune(List<ulong> ids, List<EditorUnitValue> values)
        {
            for (var i = ids.Count - 1; i >= 0; i--)
            {
                if (!Listed(values, ids[i]))
                    ids.RemoveAt(i);
            }
        }

        static bool Listed(List<EditorUnitValue> values, ulong id)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i].AttributeId == id)
                    return true;
            }

            return false;
        }

        static void AddPreviewAttribute(List<ulong> into, ulong id)
        {
            if (id == 0)
                return;
            for (var i = 0; i < into.Count; i++)
            {
                if (into[i] == id)
                    return;
            }

            into.Add(id);
        }

        static bool Typing(GTextInput input)
        {
            var focus = Stage.inst.focus;
            return focus != null && ReferenceEquals(focus.gOwner, input);
        }

        string ShownNumber(PreviewActor actor, ulong id, bool max)
        {
            var kind = AttributeNumbers.Kind(id);
            if (!_editing && actor.HasSample)
            {
                var sample = ListedValue(actor.Sampled, id);
                if (sample != null)
                    return AttributeNumbers.Format(sample, kind, max);
            }

            return AttributeNumbers.Format(DisplayedValue(actor, id), kind, max);
        }

        static EditorUnitValue ListedValue(List<EditorUnitValue> values, ulong id)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i].AttributeId == id)
                    return values[i];
            }

            return null;
        }

        static EditorUnitValue DisplayedValue(PreviewActor actor, ulong id)
        {
            var preview = ListedValue(actor.InitialValues, id);
            if (preview != null)
                return preview;
            return actor.Unit == null ? null : AttributeNumbers.Find(actor.Unit, id);
        }

        void SetTracked(PreviewActor actor, ulong id, bool tracked)
        {
            if (UnitCatalogs.IsResource(id))
            {
                if (tracked)
                    actor.HiddenAttributes.Remove(id);
                else if (!actor.HiddenAttributes.Contains(id))
                    actor.HiddenAttributes.Add(id);
            }
            else if (tracked)
            {
                if (!actor.TrackedAttributes.Contains(id))
                    actor.TrackedAttributes.Add(id);
            }
            else
            {
                actor.TrackedAttributes.Remove(id);
            }

            OnStageChanged();
        }

        void WritePreviewValue(PreviewActor actor, ulong id, AttributeNumbers.Stored stored)
        {
            EnsurePreviewValues(actor);
            for (var i = 0; i < actor.InitialValues.Count; i++)
            {
                if (actor.InitialValues[i].AttributeId != id)
                    continue;
                if (AttributeNumbers.SameCurrent(actor.InitialValues[i], stored))
                    return;
                AttributeNumbers.ApplyCurrent(actor.InitialValues[i], stored);
                OnStageChanged();
                return;
            }

            var created = SeedPreviewValue(actor, id);
            AttributeNumbers.ApplyCurrent(created, stored);
            actor.InitialValues.Add(created);
            OnStageChanged();
        }

        void WritePreviewMax(PreviewActor actor, ulong id, AttributeNumbers.Stored stored)
        {
            EnsurePreviewValues(actor);
            for (var i = 0; i < actor.InitialValues.Count; i++)
            {
                var value = actor.InitialValues[i];
                if (value.AttributeId != id)
                    continue;
                if (AttributeNumbers.SameMax(value, stored))
                    return;
                AttributeNumbers.ApplyMax(value, stored);
                OnStageChanged();
                return;
            }
        }

        static EditorUnitValue SeedPreviewValue(PreviewActor actor, ulong id)
        {
            var source = DisplayedValue(actor, id);
            var value = source == null ? new EditorUnitValue { AttributeId = id } : source.Copy();
            value.AttributeId = id;
            if (UnitCatalogs.IsResource(id) && !value.HasMax)
            {
                value.HasMax = true;
                value.Max = value.Raw;
                value.HasMaxThousandths = value.HasThousandths;
                value.MaxThousandths = value.Thousandths;
            }

            return value;
        }

        void EnsurePreviewValues(PreviewActor actor)
        {
            CollectPreviewAttributes(actor, _previewAttrs);
            for (var i = 0; i < _previewAttrs.Count; i++)
            {
                var id = _previewAttrs[i];
                var found = false;
                for (var v = 0; v < actor.InitialValues.Count; v++)
                {
                    if (actor.InitialValues[v].AttributeId != id)
                        continue;
                    found = true;
                    break;
                }

                if (!found)
                    actor.InitialValues.Add(SeedPreviewValue(actor, id));
            }
        }

        void PickDummyPreset()
        {
            var actor = _unitActor;
            if (actor == null || actor.Unit != null || !_editing)
                return;
            var presets = new List<UnitPreset>();
            UnitCatalogs.CollectPresets(presets);
            var keys = new List<string>(presets.Count);
            var titles = new List<string>(presets.Count);
            for (var i = 0; i < presets.Count; i++)
            {
                keys.Add(presets[i].Id.ToString());
                titles.Add(UnitCatalogs.PresetTitle(presets[i]));
            }

            PanelUnitPick.Show("选择单位预设", keys, titles, key =>
            {
                if (actor == null || !ulong.TryParse(key, out var id))
                    return;
                ApplyDummyPreset(actor, id);
            });
        }

        void ApplyDummyPreset(PreviewActor actor, ulong presetId)
        {
            if (actor == null || actor.Unit != null)
                return;
            var preset = UnitCatalogs.FindPreset(presetId);
            if (preset == null)
                return;
            var next = new List<EditorUnitValue>();
            for (var i = 0; i < preset.Attributes.Count; i++)
            {
                var id = preset.Attributes[i];
                if (id == 0 || Listed(next, id))
                    continue;
                EditorUnitValue found = null;
                for (var v = 0; v < actor.InitialValues.Count; v++)
                {
                    if (actor.InitialValues[v].AttributeId != id)
                        continue;
                    found = actor.InitialValues[v];
                    break;
                }

                var value = found == null ? new EditorUnitValue { AttributeId = id } : found.Copy();
                value.AttributeId = id;
                if (UnitCatalogs.IsResource(id) && !value.HasMax)
                {
                    value.HasMax = true;
                    value.Max = value.Raw;
                    value.HasMaxThousandths = value.HasThousandths;
                    value.MaxThousandths = value.Thousandths;
                }

                next.Add(value);
            }

            actor.PresetId = presetId;
            actor.InitialValues.Clear();
            actor.InitialValues.AddRange(next);
            Prune(actor.HiddenAttributes, next);
            Prune(actor.TrackedAttributes, next);
            ShowUnitInspect(actor);
            OnStageChanged();
        }

        void AddUnitTag()
        {
            var actor = _unitActor;
            if (actor == null || !_editing)
                return;
            PanelLayer.Dismiss<PanelBlank>();
            PanelTagPick.Show(id =>
            {
                if (id == 0 || actor == null || actor.DefaultTags.Contains(id))
                    return;
                actor.DefaultTags.Add(id);
                SyncStartTags(actor);
                ShowUnitInspect(actor);
                OnStageChanged();
            });
        }

        void RemoveUnitTag(PreviewActor actor, ulong id)
        {
            if (actor == null || !_editing)
                return;
            actor.DefaultTags.Remove(id);
            actor.CastTags.Remove(id);
            SyncStartTags(actor);
            ShowUnitInspect(actor);
            OnStageChanged();
        }

        void SetUnitCast(PreviewActor actor, ulong id, bool linked)
        {
            if (_applying || actor == null || !_editing)
                return;
            if (linked)
            {
                if (!actor.CastTags.Contains(id))
                    actor.CastTags.Add(id);
            }
            else
            {
                actor.CastTags.Remove(id);
            }

            OnStageChanged();
        }

        static void SyncStartTags(PreviewActor actor)
        {
            actor.Tags.Clear();
            actor.Tags.AddRange(actor.DefaultTags);
        }

        static string TagPath(ulong id)
        {
            var path = ComTagEditor.Path(id);
            return string.IsNullOrEmpty(path) ? id.ToString() : path;
        }

        void RestoreInspectEmpty()
        {
            var empty = Label(_inspect, "inspectEmpty");
            FitEmpty(empty, 40);
            empty.text = "选中技能或 Spine 的关键帧后在这里配置。";
            if (_inspectKind == InspectEmpty)
                SetEmptyVisible(true);
        }

        void FitEmpty(GTextField empty, float textHeight)
        {
            empty.SetSize(288, textHeight);
            var card = Part(_inspect, "emptyCard");
            if (card != null)
                card.SetSize(304, textHeight + 24);
        }

        static string UnitBody(PreviewActor actor)
        {
            var text = new StringBuilder();
            text.Append("属性\n");
            var any = false;
            if (actor.HasSample)
            {
                var seen = new HashSet<ulong>();
                for (var i = 0; i < actor.Sampled.Count; i++)
                {
                    var value = actor.Sampled[i];
                    if (!seen.Add(value.AttributeId)) continue;
                    var parsed = new AttributeId(value.AttributeId);
                    text.Append(ProjectSession.AttributeName(value.AttributeId, parsed.LocalId));
                    text.Append("  ");
                    text.Append(AttributeNumbers.Format(value, AttributeNumbers.Kind(value.AttributeId), false));
                    text.Append('\n');
                    any = true;
                }
            }
            else if (actor.Unit != null)
            {
                var seen = new HashSet<ulong>();
                var unit = actor.Unit;
                var attributes = new List<ulong>();
                UnitCatalogs.CollectPresetAttributes(unit.PresetId, attributes);
                for (var i = 0; i < attributes.Count; i++)
                    any |= AppendAttribute(text, unit, attributes[i], seen);
            }

            if (!any)
                text.Append("没有属性\n");
            text.Append("\nBuff\n");
            if (!actor.HasSample || actor.Buffs.Count == 0)
            {
                text.Append("没有 Buff\n");
            }
            else
            {
                for (var i = 0; i < actor.Buffs.Count; i++)
                {
                    var sample = actor.Buffs[i];
                    text.Append(BuffRules.FrameTitle(sample.Id));
                    text.Append("  ");
                    text.Append(BuffRules.FrameDetail(sample.Id, sample.Stacks, sample.Remain));
                    if (sample.Alive == 0)
                        text.Append("  已结束");
                    text.Append('\n');
                }
            }

            return text.ToString();
        }

        static string UnitReport(PreviewActor actor, List<ulong> tags)
        {
            var text = new StringBuilder();
            text.Append(UnitBody(actor));
            text.Append("\n标签\n");
            if (tags.Count == 0)
                text.Append("没有标签\n");
            for (var i = 0; i < tags.Count; i++)
            {
                text.Append(TagPath(tags[i]));
                text.Append('\n');
            }

            return text.ToString();
        }

        static bool AppendAttribute(StringBuilder text, EditorUnit unit, ulong id, HashSet<ulong> seen)
        {
            if (!seen.Add(id))
                return false;
            var parsed = new AttributeId(id);
            text.Append(ProjectSession.AttributeName(id, parsed.LocalId));
            text.Append("  ");
            text.Append(AttributeNumbers.FormatUnit(unit, id));
            text.Append('\n');
            return true;
        }

        void OnDeletePressed()
        {
            if (_inspectKind == InspectUnit)
            {
                var actor = _unitActor != null ? _unitActor : SpellPreviewStage.Selected;
                if (actor != null && actor.Unit == null && !actor.Locked)
                {
                    SpellPreviewStage.RemoveDummy(actor);
                    return;
                }
            }

            DeleteSelectedKey();
        }

        void RenderMarks()
        {
            LayoutTimeline();
        }

        void BuildTracks()
        {
            var archive = ProjectSession.Archive;
            var mask = ProjectSession.AuthorId != 0
                ? ProjectSession.GameRenderPlugins()
                : archive == null ? 0u : archive.RenderPlugins;
            _cSpine.selectedIndex = (mask & GameDataRenderPlugins.Spine) != 0 ? 1 : 0;

            _tracks.Clear();
            _tracks.Add(new Track { Kind = TrackKind.Skill, Title = "技能" });
            AddPlugin(mask, GameDataRenderPlugins.Particles, TrackKind.Particles, "粒子");
            AddPlugin(mask, GameDataRenderPlugins.Vfx, TrackKind.Vfx, "新版粒子");
            AddPlugin(mask, GameDataRenderPlugins.Spine, TrackKind.Spine, "Spine");
            AddPlugin(mask, GameDataRenderPlugins.Animation, TrackKind.Animation, "动画");
            LoadTracks();
            EnsureStartKey();
            EnsureEndKey();
            EnsureInterruptKey();
            RenderTracks();
        }

        void AddPlugin(uint mask, uint bit, TrackKind kind, string title)
        {
            if ((mask & bit) == 0) return;
            _tracks.Add(new Track { Kind = kind, Title = title });
        }

        void AddSpellKey(TrackKind kind)
        {
            var index = -1;
            for (var i = _tracks.Count - 1; i >= 0; i--)
            {
                if (_tracks[i].Kind != kind) continue;
                index = i;
                break;
            }

            if (index < 0) return;
            var keys = _tracks[index].Keys;
            var start = 0f;
            if (keys.Count > 0)
            {
                var last = keys[keys.Count - 1];
                start = last.StartSeconds + Mathf.Max(last.DurationSeconds, 1f / LogicRate());
            }

            keys.Add(new KeyFrame { StartSeconds = start, DurationSeconds = 12f / LogicRate() });
            Select(index, keys.Count - 1);
            RecordRender(_tracks[index].Kind);
        }

        void AddSkillKey()
        {
            var key = new KeyFrame { Frame = PreviewFrame(), Condition = FormulaField.DefaultCondition, Order = int.MaxValue };
            SkillTrack().Keys.Add(key);
            PackSkillTracks();
            SelectKey(key);
            RecordLogic();
        }

        void AddScanKey()
        {
            var key = new KeyFrame
            {
                Frame = PreviewFrame(),
                Condition = FormulaField.DefaultCondition,
                Scan = true,
                WriteSlot = "目标",
                ScanRadius = (Fixed64)4,
                Match = 3,
                Order = int.MaxValue,
            };
            SkillTrack().Keys.Add(key);
            PackSkillTracks();
            SelectKey(key);
            RecordLogic();
        }

        void AddProjectileKey()
        {
            var key = new KeyFrame
            {
                Frame = PreviewFrame(),
                Condition = FormulaField.DefaultCondition,
                Projectile = true,
                Match = 3,
                ShotMotion = SpellProjectileLaunch.Linear,
                Order = int.MaxValue,
            };
            SkillTrack().Keys.Add(key);
            PackSkillTracks();
            SelectKey(key);
            RecordLogic();
        }

        void AddCooldownKey()
        {
            var keys = SkillTrack().Keys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (!keys[i].Cooldown) continue;
                SelectKey(keys[i]);
                return;
            }

            var key = new KeyFrame
            {
                Frame = Mathf.Max(1, PreviewFrame()),
                Cooldown = true,
                StepsFormula = "1",
                ClockMatch = 3,
                Condition = FormulaField.DefaultCondition,
                Order = int.MaxValue,
            };
            keys.Add(key);
            PackSkillTracks();
            SelectKey(key);
            RecordLogic();
        }

        void DeleteSelectedKey()
        {
            if (_track < 0 || _key < 0 || _track >= _tracks.Count) return;
            var track = _tracks[_track];
            if (_key >= track.Keys.Count) return;
            var skill = track.Kind == TrackKind.Skill;
            var kind = track.Kind;
            track.Keys.RemoveAt(_key);
            _track = -1;
            _key = -1;
            if (skill)
            {
                PackSkillTracks();
                ClearSelection();
                RenderTracks();
                RecordLogic();
                return;
            }

            ClearSelection();
            RenderTracks();
            RecordRender(kind);
        }

        Track SkillTrack()
        {
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind == TrackKind.Skill)
                    return _tracks[i];
            }

            var track = new Track { Kind = TrackKind.Skill, Title = "技能" };
            _tracks.Insert(0, track);
            return track;
        }

        bool EnsureStartKey()
        {
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    if (IsStartKey(keys[k])) return false;
                }
            }

            SkillTrack().Keys.Insert(0, new KeyFrame { Frame = 0, Condition = FormulaField.DefaultCondition });
            return true;
        }

        bool EnsureEndKey()
        {
            var keys = SkillTrack().Keys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i].End) return false;
            }

            keys.Add(new KeyFrame { End = true, Condition = FormulaField.DefaultCondition });
            return true;
        }

        bool EnsureInterruptKey()
        {
            var keys = SkillTrack().Keys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i].Interrupt) return false;
            }

            keys.Add(new KeyFrame { Interrupt = true, Condition = FormulaField.DefaultCondition });
            return true;
        }

        void PlaceSpecialKeys()
        {
            var end = ContentFrames() + 1;
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    if (keys[k].End) keys[k].Frame = end;
                    else if (keys[k].Interrupt) keys[k].Frame = end + 1;
                }
            }
        }

        int PreviewFrame()
        {
            var host = Part(_timeline, "progress");
            var slider = host as GSlider ?? (host as GComponent)?.GetChild("progress") as GSlider;
            if (slider == null) return 0;
            return Mathf.Max(0, Mathf.FloorToInt((float)slider.value * LogicRate() + 0.0001f));
        }

        /// <summary>按当前 Order 把技能帧排回轨道。同一拍不能叠在同一条轴上，排完后 Order 写成所在轴号。</summary>
        void PackSkillTracks()
        {
            PlaceSpecialKeys();
            KeyFrame selected = null;
            if (_track >= 0 && _track < _tracks.Count && _key >= 0 && _key < _tracks[_track].Keys.Count)
                selected = _tracks[_track].Keys[_key];

            var plugins = new List<Track>();
            var events = new List<KeyFrame>();
            var tail = new List<KeyFrame>();
            var seen = new Dictionary<KeyFrame, int>();
            var order = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill)
                {
                    plugins.Add(_tracks[i]);
                    continue;
                }

                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    var key = keys[k];
                    if (key.End || key.Interrupt)
                    {
                        tail.Add(key);
                        continue;
                    }

                    events.Add(key);
                    seen[key] = order++;
                }
            }

            events.Sort((a, b) =>
            {
                var frame = a.Frame.CompareTo(b.Frame);
                if (frame != 0) return frame;
                var rank = TickRank(a).CompareTo(TickRank(b));
                if (rank != 0) return rank;
                var order = a.Order.CompareTo(b.Order);
                if (order != 0) return order;
                return seen[a].CompareTo(seen[b]);
            });

            var lanes = new List<List<KeyFrame>>();
            for (var i = 0; i < events.Count; i++)
            {
                var key = events[i];
                var minLane = MinLaneFor(lanes, key);
                var placed = key.Order;
                if (placed < 0 || placed == int.MaxValue)
                    placed = -1;
                if (placed >= minLane)
                {
                    while (lanes.Count <= placed)
                        lanes.Add(new List<KeyFrame>());
                    if (LaneHasFrame(lanes[placed], key.Frame))
                        placed = -1;
                }
                else
                {
                    placed = -1;
                }

                if (placed < 0)
                {
                    placed = minLane;
                    while (placed < lanes.Count && LaneHasFrame(lanes[placed], key.Frame))
                        placed++;
                    if (placed >= lanes.Count)
                    {
                        placed = lanes.Count;
                        lanes.Add(new List<KeyFrame>());
                    }
                }

                lanes[placed].Add(key);
            }

            if (lanes.Count == 0)
                lanes.Add(new List<KeyFrame>());
            for (var i = lanes.Count - 1; i >= 0; i--)
            {
                if (lanes[i].Count == 0 && lanes.Count > 1)
                    lanes.RemoveAt(i);
            }

            tail.Sort((a, b) => a.Frame.CompareTo(b.Frame));
            lanes[0].AddRange(tail);
            for (var i = 0; i < lanes.Count; i++)
            {
                var row = lanes[i];
                for (var k = 0; k < row.Count; k++)
                {
                    if (!row[k].End && !row[k].Interrupt)
                        row[k].Order = i;
                }
            }

            _tracks.Clear();
            for (var i = 0; i < lanes.Count; i++)
            {
                var row = new Track
                {
                    Kind = TrackKind.Skill,
                    Title = i == 0 ? "技能" : "技能 " + (i + 1),
                };
                row.Keys.AddRange(lanes[i]);
                _tracks.Add(row);
            }

            _tracks.AddRange(plugins);
            _track = -1;
            _key = -1;
            if (selected == null) return;
            for (var t = 0; t < _tracks.Count; t++)
            {
                var index = _tracks[t].Keys.IndexOf(selected);
                if (index < 0) continue;
                _track = t;
                _key = index;
                return;
            }
        }

        static bool LaneHasFrame(List<KeyFrame> lane, int frame)
        {
            for (var i = 0; i < lane.Count; i++)
            {
                if (lane[i].Frame == frame) return true;
            }

            return false;
        }

        /// <summary>同一拍里的种类顺序。开始拍是扫描、施加、冷却、弹道；之后是扫描、冷却、施加、弹道。</summary>
        /// <param name="key">技能帧。</param>
        /// <returns>越小越先执行，也越靠上。</returns>
        static int TickRank(KeyFrame key)
        {
            if (key.Scan) return 0;
            var start = key.Frame <= 0;
            if (key.Projectile) return 3;
            if (key.Cooldown) return start ? 2 : 1;
            return start ? 1 : 2;
        }

        /// <summary>这一帧能放的最上轴。必须在同拍更早种类的下面。</summary>
        /// <param name="lanes">已经排好的轴。</param>
        /// <param name="key">要放下的帧。</param>
        /// <returns>最小轴号。</returns>
        static int MinLaneFor(List<List<KeyFrame>> lanes, KeyFrame key)
        {
            var min = 0;
            var rank = TickRank(key);
            for (var i = 0; i < lanes.Count; i++)
            {
                var row = lanes[i];
                for (var k = 0; k < row.Count; k++)
                {
                    if (row[k].Frame != key.Frame) continue;
                    if (TickRank(row[k]) < rank)
                        min = i + 1;
                }
            }

            return min;
        }

        /// <summary>把关键帧的纵坐标收成技能轴号。拖到最后一条技能轴下面时落到新轴。</summary>
        /// <param name="y">关键帧当前纵坐标。</param>
        /// <returns>目标轴号。</returns>
        int LaneOfY(float y)
        {
            var lane = Mathf.RoundToInt((y - 6f) / 44f);
            var last = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind == TrackKind.Skill)
                    last = i;
            }

            if (lane < 0) return 0;
            if (lane > last + 1) return last + 1;
            return lane;
        }

        /// <summary>把技能帧插到指定轴。同拍其它帧整体上下让位，并守住种类顺序。</summary>
        /// <param name="key">被拖动的技能帧。</param>
        /// <param name="lane">目标轴号。</param>
        /// <returns>轴号有变化时为 true。</returns>
        bool ShiftSkillKeyToLane(KeyFrame key, int lane)
        {
            var from = LaneOf(key);
            if (from < 0)
                return false;

            lane = ClampLaneByRank(key, lane);
            if (from == lane)
                return false;

            EnsureSkillLane(lane);
            var occupant = OccupantAt(lane, key.Frame);
            if (occupant != null && (occupant.End || occupant.Interrupt || IsStartKey(occupant)))
                return false;

            _shiftPeers.Clear();
            _shiftLanes.Clear();
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    if (keys[k].Frame != key.Frame || keys[k].End || keys[k].Interrupt)
                        continue;
                    _shiftPeers.Add(keys[k]);
                    _shiftLanes.Add(i);
                }
            }

            var fromIndex = _shiftPeers.IndexOf(key);
            if (fromIndex < 0)
                return false;

            var toIndex = 0;
            for (var i = 0; i < _shiftPeers.Count; i++)
            {
                if (_shiftLanes[i] < lane)
                    toIndex++;
            }

            if (occupant != null)
                toIndex = _shiftPeers.IndexOf(occupant);
            if (toIndex < 0)
                toIndex = 0;
            toIndex = ClampIndexByRank(key, toIndex);
            if (toIndex == fromIndex && occupant == null)
            {
                MoveKeyToLane(key, lane);
                key.Order = lane;
                return true;
            }

            if (toIndex == fromIndex)
                return false;

            _shiftPeers.RemoveAt(fromIndex);
            if (toIndex > _shiftPeers.Count)
                toIndex = _shiftPeers.Count;
            _shiftPeers.Insert(toIndex, key);

            if (_shiftLanes.IndexOf(lane) < 0)
            {
                _shiftLanes.Add(lane);
                _shiftLanes.Sort();
                if (_shiftLanes.Count > _shiftPeers.Count)
                    _shiftLanes.RemoveAt(from < lane ? 0 : _shiftLanes.Count - 1);
            }

            for (var i = 0; i < _shiftPeers.Count; i++)
            {
                MoveKeyToLane(_shiftPeers[i], _shiftLanes[i]);
                _shiftPeers[i].Order = _shiftLanes[i];
            }

            return true;
        }

        /// <summary>按同拍种类顺序限制目标轴。</summary>
        /// <param name="key">被拖动的帧。</param>
        /// <param name="lane">想去的轴。</param>
        /// <returns>合法轴号。</returns>
        int ClampLaneByRank(KeyFrame key, int lane)
        {
            var min = 0;
            var max = Mathf.Max(0, SkillLaneCount() - 1);
            var rank = TickRank(key);
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    var other = keys[k];
                    if (other == key || other.Frame != key.Frame || other.End || other.Interrupt)
                        continue;
                    var otherRank = TickRank(other);
                    if (otherRank < rank)
                        min = Mathf.Max(min, i + 1);
                    else if (otherRank > rank)
                        max = Mathf.Min(max, i - 1);
                }
            }

            if (max < min)
                max = min;
            if (lane < min) return min;
            if (lane > max) return max;
            return lane;
        }

        /// <summary>按同拍种类顺序限制插入位置。</summary>
        /// <param name="key">被拖动的帧。</param>
        /// <param name="index">想插入的位置。</param>
        /// <returns>合法下标。</returns>
        int ClampIndexByRank(KeyFrame key, int index)
        {
            var rank = TickRank(key);
            var min = 0;
            var max = _shiftPeers.Count - 1;
            for (var i = 0; i < _shiftPeers.Count; i++)
            {
                if (_shiftPeers[i] == key) continue;
                var otherRank = TickRank(_shiftPeers[i]);
                if (otherRank < rank)
                    min = Mathf.Max(min, i + 1);
                else if (otherRank > rank)
                    max = Mathf.Min(max, i - 1);
            }

            if (max < min)
                max = min;
            if (index < min) return min;
            if (index > max) return max;
            return index;
        }

        /// <summary>保证技能轴数量足够放下目标轴。</summary>
        /// <param name="lane">目标轴号。</param>
        void EnsureSkillLane(int lane)
        {
            while (SkillLaneCount() <= lane)
            {
                var insert = SkillLaneCount();
                _tracks.Insert(insert, new Track
                {
                    Kind = TrackKind.Skill,
                    Title = insert == 0 ? "技能" : "技能 " + (insert + 1),
                });
            }
        }

        /// <summary>找出技能帧当前所在轴。</summary>
        /// <param name="key">技能帧。</param>
        /// <returns>轴号，找不到时为 -1。</returns>
        int LaneOf(KeyFrame key)
        {
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                if (_tracks[i].Keys.IndexOf(key) >= 0)
                    return i;
            }

            return -1;
        }

        /// <summary>指定轴上同一拍的技能帧。</summary>
        /// <param name="lane">轴号。</param>
        /// <param name="frame">逻辑帧。</param>
        /// <returns>占着这一拍的帧，没有则为 null。</returns>
        KeyFrame OccupantAt(int lane, int frame)
        {
            if (lane < 0 || lane >= _tracks.Count || _tracks[lane].Kind != TrackKind.Skill)
                return null;
            var keys = _tracks[lane].Keys;
            for (var i = 0; i < keys.Count; i++)
            {
                if (keys[i].Frame == frame)
                    return keys[i];
            }

            return null;
        }

        /// <summary>把技能帧挪到另一条轴，不处理让位。</summary>
        /// <param name="key">技能帧。</param>
        /// <param name="lane">目标轴号。</param>
        void MoveKeyToLane(KeyFrame key, int lane)
        {
            var from = LaneOf(key);
            if (from < 0 || from == lane)
                return;
            EnsureSkillLane(lane);
            _tracks[from].Keys.Remove(key);
            _tracks[lane].Keys.Add(key);
        }

        /// <summary>把同一拍剩下的帧按种类和原来的上下关系重新排到连续的轴上。</summary>
        /// <param name="frame">要重排的逻辑帧。</param>
        void ResortFrame(int frame)
        {
            _shiftPeers.Clear();
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    var key = keys[k];
                    if (key.Frame != frame || key.End || key.Interrupt)
                        continue;
                    key.Order = i;
                    _shiftPeers.Add(key);
                }
            }

            _shiftPeers.Sort((a, b) =>
            {
                var rank = TickRank(a).CompareTo(TickRank(b));
                if (rank != 0) return rank;
                return a.Order.CompareTo(b.Order);
            });

            for (var i = 0; i < _shiftPeers.Count; i++)
            {
                MoveKeyToLane(_shiftPeers[i], i);
                _shiftPeers[i].Order = i;
            }
        }

        /// <summary>拖动过程中按当前轴号和帧号刷新其它技能帧。</summary>
        /// <param name="dragging">正在拖的按钮，保持跟手。</param>
        /// <param name="px">每秒对应的像素。</param>
        void SyncSkillKeyButtons(GObject dragging, float px)
        {
            var keys = KeysPane();
            if (keys == null)
                return;
            for (var i = 0; i < keys.numChildren; i++)
            {
                var child = keys.GetChildAt(i);
                if (child == dragging || child.data is not KeyFrame frame)
                    continue;
                var lane = LaneOf(frame);
                if (lane < 0)
                    continue;
                child.x = ToPixels(frame.Frame / LogicRate(), px);
                child.y = lane * 44f + 6f;
                if (child is GButton keyButton)
                    keyButton.title = SkillKeyTitle(frame);
            }
        }

        /// <summary>当前技能轴数量。</summary>
        /// <returns>技能轴条数。</returns>
        int SkillLaneCount()
        {
            var count = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind == TrackKind.Skill)
                    count++;
            }

            return count;
        }

        void SelectKey(KeyFrame key)
        {
            for (var t = 0; t < _tracks.Count; t++)
            {
                var index = _tracks[t].Keys.IndexOf(key);
                if (index < 0) continue;
                Select(t, index);
                return;
            }
        }

        void RefreshDeleteKey()
        {
            var button = Btn(_func, "btnDeleteKey");
            if (button == null) return;
            var can = _track >= 0
                      && _track < _tracks.Count
                      && _key >= 0
                      && _key < _tracks[_track].Keys.Count;
            if (can)
            {
                var key = _tracks[_track].Keys[_key];
                if (key.End || key.Interrupt || IsStartKey(key))
                    can = false;
            }

            button.grayed = !can;
            button.touchable = can;
        }

        void BindKey(GButton button, KeyFrame key, float px, bool skill)
        {
            var originX = 0f;
            var originY = 0f;
            var originW = 0f;
            var originDuration = 0f;
            var originAnim = 0f;
            var earliest = 0f;
            var maxWidth = float.PositiveInfinity;
            var pointerX = 0f;
            var pointerY = 0f;
            var moved = false;
            var home = key.Frame;
            var edge = 0;
            var spine = false;
            var locked = skill && (key.End || key.Interrupt || IsStartKey(key));
            var row = new List<PlacedClip>();
            if (skill && (key.Cooldown || key.End || key.Interrupt || key.Frame <= 0))
            {
                var page = button.GetController("button");
                if (page != null)
                    page.onChanged.Add(() => PaintSkillKey(button, key));
                PaintSkillKey(button, key);
            }
            button.onTouchBegin.Add(context =>
            {
                if (locked) return;
                if (context.inputEvent != null && context.inputEvent.button != 0)
                    return;
                context.CaptureTouch();
                moved = false;
                originX = button.x;
                originY = button.y;
                originW = button.width;
                pointerX = context.inputEvent.x;
                pointerY = context.inputEvent.y;
                home = skill ? key.Frame : Mathf.RoundToInt(key.StartSeconds * LogicRate());
                edge = 0;
                row.Clear();
                spine = !skill && TrackOf(key) != null && TrackOf(key).Kind == TrackKind.Spine;
                originDuration = ToSeconds(originW, px);
                originAnim = key.AnimStart;
                earliest = 0f;
                maxWidth = float.PositiveInfinity;
                if (spine)
                {
                    var speed = ClipSpeed(key.Speed);
                    earliest = SpineClipEdit.EarliestX(originX, originAnim, speed, px);
                    maxWidth = SpineClipEdit.MaxWidth(SecondsOf(key), originAnim, speed, px);
                }

                if (skill || key.EffectId != 0) return;
                var parent = button.parent as GComponent;
                if (parent == null) return;
                var local = parent.GlobalToLocal(context.inputEvent.position);
                var grip = Mathf.Min(8f, button.width * 0.25f);
                if (local.x <= button.x + grip) edge = 1;
                else if (local.x >= button.x + button.width - grip) edge = 2;
                CaptureRow(button, row);
            });
            button.onTouchMove.Add(context =>
            {
                if (locked) return;
                var parent = button.parent as GComponent;
                if (parent == null) return;
                var delta = LocalDelta(parent, context.inputEvent.x - pointerX, context.inputEvent.y - pointerY);
                var dx = delta.x;
                if (!moved && Mathf.Abs(dx) < 4f && (!skill || Mathf.Abs(delta.y) < 4f)) return;
                moved = true;
                if (edge == 1)
                {
                    ResizeLeft(button, originX, originW, dx, px, home, key, earliest);
                    PlaceTails();
                    return;
                }

                if (edge == 2)
                {
                    ResizeRight(button, originX, originW, dx, px, row, maxWidth);
                    PlaceTails();
                    return;
                }

                var x = Mathf.Max(0f, originX + dx);
                x = SnapToProgress(x, px);
                if (!skill)
                    x = BlockedX(button, originX, x, button.width);

                button.x = x;
                if (skill)
                {
                    button.y = originY + delta.y;
                    var next = Mathf.Max(key.Cooldown ? 1 : 0, Mathf.RoundToInt(button.x / px));
                    var frameChanged = next != key.Frame;
                    var left = key.Frame;
                    key.Frame = next;
                    button.title = key.Cooldown || key.End || key.Interrupt || key.Frame <= 0
                        ? SkillKeyTitle(key)
                        : key.Frame.ToString();
                    if (frameChanged)
                    {
                        ResortFrame(left);
                        ResortFrame(next);
                    }

                    var shifted = ShiftSkillKeyToLane(key, LaneOfY(button.y));
                    if (frameChanged || shifted)
                        SyncSkillKeyButtons(button, px);
                }
                else
                    PlaceTails();
            });
            button.onTouchEnd.Add(() =>
            {
                if (!moved) return;
                if (skill)
                {
                    key.Frame = Mathf.Max(key.Cooldown ? 1 : 0, Mathf.RoundToInt(button.x / px));
                    button.title = SkillKeyTitle(key);
                    if (key.Frame != home)
                    {
                        ResortFrame(home);
                        ResortFrame(key.Frame);
                    }

                    ShiftSkillKeyToLane(key, LaneOfY(button.y));
                    RecordLogic();
                }
                else
                {
                    if (edge == 0)
                        button.x = BlockedX(button, originX, button.x, button.width);
                    var duration = Mathf.Max(ToSeconds(8f, px), ToSeconds(button.width, px));
                    if (spine)
                    {
                        SpineClipEdit.ApplyResize(
                            edge,
                            button.x,
                            button.width,
                            px,
                            originAnim,
                            originDuration,
                            SecondsOf(key),
                            ClipSpeed(key.Speed),
                            out _,
                            out duration,
                            out var animStart);
                        key.AnimStart = animStart;
                    }

                    key.StartSeconds = ToSeconds(button.x, px);
                    if (key.EffectId == 0)
                        key.DurationSeconds = duration;
                    if (edge != 0)
                    {
                        var track = TrackOf(key);
                        if (track != null)
                            PushTail(track, key);
                    }

                    RecordRender(TrackOf(key) == null ? TrackKind.Spine : TrackOf(key).Kind);
                }

                Timers.inst.CallLater(_ =>
                {
                    if (skill && edge == 0)
                        PackSkillTracks();
                    SelectKey(key);
                });
            });
            button.onClick.Set(() =>
            {
                if (moved) return;
                SelectKey(key);
            });
        }

        static bool IsStartKey(KeyFrame key)
        {
            return key != null && !key.End && !key.Interrupt && !key.Cooldown && !key.Scan && !key.Projectile && key.Frame <= 0;
        }

        static string SkillKindLabel(KeyFrame key)
        {
            if (key.End) return "结束帧";
            if (key.Interrupt) return "打断帧";
            if (key.Cooldown) return "冷却帧";
            if (key.Projectile) return "弹道帧";
            if (key.Scan) return "扫描帧";
            if (key.Frame <= 0) return "开始帧";
            return "事件帧";
        }

        static string SkillKeyTitle(KeyFrame key)
        {
            if (key.End) return "结束";
            if (key.Interrupt) return "打断";
            if (key.Cooldown) return "冷却";
            if (key.Projectile) return "弹道";
            if (key.Scan) return "扫描";
            if (key.Frame <= 0) return "开始";
            return key.Frame.ToString();
        }

        static void PaintSkillKey(GButton button, KeyFrame key)
        {
            var bg = (button as UI_ItemKey)?.m_bg;
            if (bg == null || (!key.Projectile && !key.Scan && !key.Cooldown && !key.End && !key.Interrupt && key.Frame > 0)) return;
            var page = button.GetController("button");
            var index = page == null ? 0 : page.selectedIndex;
            bg.color = key.Scan
                ? ScanColor(index)
                : key.Projectile
                ? ShotColor(index)
                : key.End
                    ? EndColor(index)
                    : key.Interrupt
                        ? InterruptColor(index)
                        : key.Cooldown
                            ? CooldownColor(index)
                            : StartColor(index);
        }

        static Color32 ScanColor(int page)
        {
            switch (page)
            {
                case 2: return new Color32(168, 132, 72, 255);
                case 1: return new Color32(124, 96, 48, 255);
                default: return new Color32(96, 72, 36, 255);
            }
        }

        static Color32 ShotColor(int page)
        {
            switch (page)
            {
                case 2: return new Color32(72, 168, 168, 255);
                case 1: return new Color32(48, 120, 124, 255);
                default: return new Color32(36, 92, 96, 255);
            }
        }

        static Color32 StartColor(int page)
        {
            switch (page)
            {
                case 2: return new Color32(206, 132, 64, 255);
                case 1: return new Color32(224, 160, 90, 255);
                case 3: return new Color32(236, 178, 112, 255);
                default: return new Color32(184, 106, 47, 255);
            }
        }

        static Color32 CooldownColor(int page)
        {
            switch (page)
            {
                case 2: return new Color32(114, 80, 148, 255);
                case 1: return new Color32(140, 102, 184, 255);
                case 3: return new Color32(158, 122, 204, 255);
                default: return new Color32(92, 61, 120, 255);
            }
        }

        static Color32 EndColor(int page)
        {
            switch (page)
            {
                case 2: return new Color32(46, 122, 92, 255);
                case 1: return new Color32(64, 150, 114, 255);
                case 3: return new Color32(92, 176, 140, 255);
                default: return new Color32(32, 96, 72, 255);
            }
        }

        static Color32 InterruptColor(int page)
        {
            switch (page)
            {
                case 2: return new Color32(168, 64, 64, 255);
                case 1: return new Color32(196, 86, 86, 255);
                case 3: return new Color32(214, 118, 118, 255);
                default: return new Color32(140, 48, 48, 255);
            }
        }

        void AddSpineClip()
        {
            AddSpellKey(TrackKind.Spine);
        }

        void AddSpineEffect(int effectId)
        {
            var index = -1;
            for (var i = _tracks.Count - 1; i >= 0; i--)
            {
                if (_tracks[i].Kind != TrackKind.Spine) continue;
                index = i;
                break;
            }

            if (index < 0) return;
            var keys = _tracks[index].Keys;
            keys.Add(new KeyFrame
            {
                StartSeconds = PreviewTime(),
                DurationSeconds = 0,
                EffectId = effectId,
            });
            Select(index, keys.Count - 1);
            RecordRender(TrackKind.Spine);
        }

        void Select(int track, int key)
        {
            _track = track;
            _key = key;
            ApplyInspector();
            RenderTracks();
            RefreshPreview();
        }

        void ClearSelection()
        {
            _track = -1;
            _key = -1;
            _applying = true;
            ShowEmptyInspect();
            Label(_inspect, "inspectKind").text = "";
            _applying = false;
            SyncClipBoxes();
            var actor = SpellPreviewStage.Selected;
            if (actor != null)
                ShowUnitInspect(actor);
            else
                RestoreInspectEmpty();
            RefreshDeleteKey();
            RefreshPreview();
        }

        void ApplyInspector()
        {
            RestoreInspectEmpty();
            var track = _tracks[_track];
            var key = track.Keys[_key];
            _applying = true;
            if (track.Kind == TrackKind.Skill)
            {
                MountSkillInspect(key);
                Label(_inspect, "inspectKind").text = SkillKindLabel(key);
                var cast = Part(SkillRoot(), "castLink") as UI_ButtonCheck;
                if (cast != null)
                    cast.selected = key.LinkCast;
                var match = Part(SkillRoot(), "comboMatch") as GComboBox;
                if (match != null)
                    match.value = key.Match >= 1 && key.Match <= 4 ? key.Match.ToString() : "3";
                RenderTagRows();
                if (_conditionField != null)
                    _conditionField.SetText(FormulaField.Shown(key.Condition));
                RenderBuffRows();
                ShowCooldownClock(key);
                ApplyProjectile(key);
                ApplyScan(key);
            }
            else if (track.Kind == TrackKind.Spine && key.EffectId != 0)
            {
                ShowSpineEffect(key);
            }
            else if (track.Kind == TrackKind.Spine)
            {
                MountSpineInspect();
                Label(_inspect, "inspectKind").text = "Spine 关键帧";
                if (_cClipName != null)
                    _cClipName.selectedIndex = key.ClipSource == 1 ? 1 : 0;
                var clipByName = Radio(SpineRoot(), "clipByName");
                var clipByTrigger = Radio(SpineRoot(), "clipByTrigger");
                if (clipByName != null)
                    clipByName.selected = key.ClipSource != 1;
                if (clipByTrigger != null)
                    clipByTrigger.selected = key.ClipSource == 1;
                FillClipCombos(key);
                var speed = Input(SpineRoot(), "inputSpeed");
                if (speed != null)
                    speed.text = key.Speed;
                if (_cSpineEnd != null)
                    _cSpineEnd.selectedIndex = key.EndMode;
                var endPause = Radio(SpineRoot(), "endPause");
                var endLoop = Radio(SpineRoot(), "endLoop");
                if (endPause != null)
                    endPause.selected = key.EndMode == 0;
                if (endLoop != null)
                    endLoop.selected = key.EndMode == 1;
                var pauseAt = Control(SpineRoot(), "cPauseAt");
                if (pauseAt != null)
                    pauseAt.selectedIndex = key.PauseAt == 0 ? 0 : 1;
                var pauseFirst = Radio(SpineRoot(), "pauseFirst");
                var pauseLast = Radio(SpineRoot(), "pauseLast");
                if (pauseFirst != null)
                    pauseFirst.selected = key.PauseAt == 0;
                if (pauseLast != null)
                    pauseLast.selected = key.PauseAt == 1;
                var pingpong = Part(SpineRoot(), "pingpong") as UI_ButtonCheck;
                if (pingpong != null)
                    pingpong.selected = key.Pingpong;
            }
            else
            {
                ShowEmptyInspect();
                Label(_inspect, "inspectKind").text = "";
            }

            _applying = false;
            SyncClipBoxes();
            RefreshDeleteKey();
        }

        void RenderTracks()
        {
            var list = TrackList();
            if (list == null) return;

            list.itemRenderer = (index, obj) =>
            {
                var item = (UI_ItemTrack)obj;
                item.m_title.text = _tracks[index].Title;
            };
            list.numItems = _tracks.Count;
            list.ResizeToFit(_tracks.Count);
            LayoutTimeline();
        }

        void PlaceKeys(float px)
        {
            PlaceSpecialKeys();
            var keys = KeysPane();
            if (keys == null) return;
            RefreshCasterClips();

            for (var i = keys.numChildren - 1; i >= 0; i--)
            {
                var child = keys.GetChildAt(i);
                if (child.name == "extent") continue;
                child.Dispose();
            }
            for (var t = 0; t < _tracks.Count; t++)
            {
                var track = _tracks[t];
                for (var k = 0; k < track.Keys.Count; k++)
                {
                    var frame = track.Keys[k];
                    var skill = track.Kind == TrackKind.Skill;
                    var effect = !skill && frame.EffectId != 0;
                    var button = skill ? (GButton)UI_ItemKey.CreateInstance() : ClipButton();
                    button.name = skill ? "key" : effect ? "effect" : track.Kind == TrackKind.Spine ? "clip" : "span";
                    button.title = skill ? SkillKeyTitle(frame) : effect ? EffectLabel(frame) : ClipLabel(frame);
                    button.selected = t == _track && k == _key;
                    var start = skill ? frame.Frame / LogicRate() : frame.StartSeconds;
                    var length = ClipLengthSeconds(frame, skill);
                    button.SetXY(ToPixels(start, px), t * 44f + 6f);
                    button.SetSize(Mathf.Max(8f, ToPixels(length, px)), button.height);
                    button.data = frame;
                    BindKey(button, frame, px, skill);

                    keys.AddChild(button);
                }
            }

            PlaceTails();
        }

        void PlaceTails()
        {
            var keys = KeysPane();
            if (keys == null) return;
            for (var i = keys.numChildren - 1; i >= 0; i--)
            {
                var child = keys.GetChildAt(i);
                if (child.name == "tail") child.Dispose();
            }

            var clips = new List<GObject>();
            for (var i = 0; i < keys.numChildren; i++)
            {
                var child = keys.GetChildAt(i);
                if (child.name == "clip") clips.Add(child);
            }

            clips.Sort((a, b) =>
            {
                var row = a.y.CompareTo(b.y);
                return row != 0 ? row : a.x.CompareTo(b.x);
            });
            var px = PaneView(keys, true) / 60f;
            if (px < 1f) px = 1f;
            var endX = SimEndFrame() * px;
            for (var i = 0; i < clips.Count; i++)
            {
                var clip = clips[i];
                var nextX = endX;
                if (i + 1 < clips.Count && Mathf.Abs(clips[i + 1].y - clip.y) <= 2f)
                    nextX = clips[i + 1].x;
                var gap = nextX - (clip.x + clip.width);
                if (gap < 1f) continue;
                var tail = ClipButton();
                tail.name = "tail";
                tail.title = "";
                tail.touchable = false;
                tail.selected = false;
                tail.alpha = 0.55f;
                if (tail is UI_ItemClip view && view.m_bg != null)
                    view.m_bg.color = new Color32(28, 52, 88, 255);
                var height = Mathf.Max(8f, clip.height - 8f);
                tail.SetXY(clip.x + clip.width, clip.y + 4f);
                tail.SetSize(gap, height);
                keys.AddChildAt(tail, 0);
            }
        }

        void OnTimelineSize()
        {
            if (!_entered || _timelineLayout) return;
            LayoutTimeline();
        }

        void LayoutTimeline()
        {
            if (_timelineLayout) return;
            _timelineLayout = true;
            try
            {
                LayoutTimelineBody();
            }
            finally
            {
                _timelineLayout = false;
            }
        }

        void LayoutTimelineBody()
        {
            PlaceSpecialKeys();
            if (_board == null) return;
            _board.Layout(_tracks.Count, FrameSpan, PlaceKeys, PlaceSimEnd, BindProgress);
        }

        GList TrackList()
        {
            return _board == null ? null : _board.Tracks;
        }

        GComponent KeysPane()
        {
            return _board == null ? null : _board.Keys;
        }

        static Vector2 LocalDelta(GComponent parent, float dx, float dy)
        {
            return TimelineBoard.LocalDelta(parent, dx, dy);
        }

        float PaneView(GComponent com, bool horizontal)
        {
            var pane = com?.scrollPane;
            if (pane == null) return com == null ? 0f : horizontal ? com.width : com.height;
            var size = horizontal ? pane.viewWidth : pane.viewHeight;
            return size > 1f ? size : horizontal ? com.width : com.height;
        }

        int ClipSpan(float px)
        {
            return Mathf.Max(1, Mathf.CeilToInt(64f / Mathf.Max(px, 1f)));
        }

        void RefreshCasterClips()
        {
            SpellPreviewStage.CopyCasterAnimations(_animations);
            SpellPreviewStage.CopyCasterTriggers(_triggers);
        }

        GButton ClipButton()
        {
            var clip = UI_ItemClip.CreateInstance();
            return clip != null ? clip : UI_ItemKey.CreateInstance();
        }

        string ClipLabel(KeyFrame key)
        {
            var name = key.ClipSource == 1 ? ChoiceLabel(_triggers, key.Trigger) : ChoiceLabel(_animations, key.Anim);
            if (string.IsNullOrEmpty(name))
                name = key.ClipSource == 1 ? key.Trigger : key.Anim;
            if (string.IsNullOrEmpty(name))
                name = key.StartSeconds.ToString("0.00") + "s";
            var length = ClipLengthSeconds(key, false);
            return name + "  " + key.StartSeconds.ToString("0.00") + "s · " + length.ToString("0.00") + "s";
        }

        static string ChoiceLabel(List<SpellPreviewStage.SpineClipChoice> options, string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            for (var i = 0; i < options.Count; i++)
            {
                if (options[i].Id == id) return options[i].Label;
            }

            return id;
        }

        float SecondsOf(KeyFrame key)
        {
            var id = key.ClipSource == 1 ? key.Trigger : key.Anim;
            var options = key.ClipSource == 1 ? _triggers : _animations;
            return SpineClipEdit.Seconds(options, id);
        }

        static float ClipSpeed(string speedText)
        {
            if (float.TryParse(speedText, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) && parsed > 0.0001f)
                return parsed;
            return 1f;
        }

        void FitLength(KeyFrame key)
        {
            RefreshCasterClips();
            var id = key.ClipSource == 1 ? key.Trigger : key.Anim;
            var options = key.ClipSource == 1 ? _triggers : _animations;
            if (SpineClipEdit.TryDuration(options, id, ClipSpeed(key.Speed), out var duration))
            {
                key.AnimStart = 0f;
                key.DurationSeconds = duration;
                var track = TrackOf(key);
                if (track != null)
                    PushTail(track, key);
            }

            RenderTracks();
            var trackKind = TrackOf(key);
            RecordRender(trackKind == null ? TrackKind.Spine : trackKind.Kind);
        }

        Track TrackOf(KeyFrame key)
        {
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Keys.Contains(key)) return _tracks[i];
            }

            return null;
        }

        void PushTail(Track track, KeyFrame origin)
        {
            if (origin.EffectId != 0) return;
            var keys = track.Keys;
            var ordered = new List<KeyFrame>(keys);
            ordered.Sort((a, b) =>
            {
                var time = a.StartSeconds.CompareTo(b.StartSeconds);
                if (time != 0) return time;
                if (a == origin) return -1;
                if (b == origin) return 1;
                return keys.IndexOf(a).CompareTo(keys.IndexOf(b));
            });

            var start = ordered.IndexOf(origin);
            if (start < 0) return;
            var end = origin.StartSeconds + ClipLengthSeconds(origin, false);
            for (var i = start + 1; i < ordered.Count; i++)
            {
                var key = ordered[i];
                if (key.EffectId != 0) continue;
                if (key.StartSeconds >= end - 0.0001f) break;
                key.StartSeconds = end;
                end = key.StartSeconds + ClipLengthSeconds(key, false);
            }
        }

        void EnsureClipBoxes()
        {
            _comboAnim = Part(SpineRoot(), "comboAnim") as GComboBox;
            _comboTrigger = Part(SpineRoot(), "comboTrigger") as GComboBox;
            SyncClipBoxes();
        }

        void SyncClipBoxes()
        {
            var spine = _inspectKind == InspectSpine;
            var byName = _cClipName != null && _cClipName.selectedIndex != 1;
            if (_comboAnim != null) _comboAnim.visible = spine && byName;
            if (_comboTrigger != null) _comboTrigger.visible = spine && !byName;
            HideClipField("inputAnim");
            HideClipField("inputTrigger");
            HideClipField("bgAnim");
            HideClipField("bgTrigger");
        }

        void HideClipField(string name)
        {
            var child = Part(SpineRoot(), name);
            if (child != null)
                child.visible = false;
        }

        void FillClipCombos(KeyFrame key)
        {
            RefreshCasterClips();
            var applying = _applying;
            _applying = true;
            FillClipBox(_comboAnim, _animations, key.Anim, "选择动画", value => PickClip(0, value));
            FillClipBox(_comboTrigger, _triggers, key.Trigger, "选择触发器", value => PickClip(1, value));
            _applying = applying;
        }

        void FillClipBox(
            GComboBox box,
            List<SpellPreviewStage.SpineClipChoice> options,
            string current,
            string prompt,
            Action<string> pick)
        {
            SpineClipEdit.Fill(box, options, current, prompt, "预览单位没有这项", null, pick);
        }

        void PickClip(int source, string value)
        {
            if (_applying || _key < 0) return;
            if (_track < 0 || _track >= _tracks.Count || _tracks[_track].Kind != TrackKind.Spine) return;
            var key = Current();
            key.ClipSource = source;
            if (source == 0) key.Anim = value ?? "";
            else key.Trigger = value ?? "";
            _cClipName.selectedIndex = source;
            FitLength(key);
        }

        static bool IsLaneChrome(string name)
        {
            return name == "extent" || name == "tail";
        }

        static void CaptureRow(GButton button, List<PlacedClip> into)
        {
            into.Clear();
            var parent = button.parent;
            if (parent == null) return;
            for (var i = 0; i < parent.numChildren; i++)
            {
                var other = parent.GetChildAt(i);
                if (other == button || IsLaneChrome(other.name)) continue;
                if (Mathf.Abs(other.y - button.y) > 2f) continue;
                into.Add(new PlacedClip { View = other, X = other.x, Width = other.width });
            }

            into.Sort((a, b) => a.X.CompareTo(b.X));
        }

        void ResizeLeft(GButton button, float originX, float originW, float dx, float px, int home, KeyFrame key, float earliest)
        {
            var right = originX + originW;
            var start = Mathf.Max(0f, originX + dx);
            var wall = 0f;
            var track = TrackOf(key);
            if (track != null)
            {
                var homeSeconds = home / LogicRate();
                var keys = track.Keys;
                for (var i = 0; i < keys.Count; i++)
                {
                    var other = keys[i];
                    if (other == key || other.StartSeconds >= homeSeconds - 0.0001f) continue;
                    var otherEnd = ToPixels(other.StartSeconds + ClipLengthSeconds(other, false), px);
                    if (otherEnd > wall) wall = otherEnd;
                }
            }

            if (earliest > wall) wall = earliest;
            if (start < wall) start = wall;
            var minWidth = 8f;
            if (right - start < minWidth) start = right - minWidth;
            if (start < 0f) start = 0f;
            var progressX = ToPixels(PreviewTime(), px);
            if (Mathf.Abs(start - progressX) <= SnapRange(px)
                && progressX >= wall
                && right - progressX >= minWidth)
                start = progressX;
            button.x = start;
            button.SetSize(Mathf.Max(minWidth, right - start), button.height);
        }

        void ResizeRight(GButton button, float originX, float originW, float dx, float px, List<PlacedClip> row, float maxWidth)
        {
            var width = Mathf.Max(8f, originW + dx);
            if (width > maxWidth) width = maxWidth;
            var end = originX + width;
            var progressX = ToPixels(PreviewTime(), px);
            if (Mathf.Abs(end - progressX) <= SnapRange(px) && progressX >= originX + 8f)
            {
                end = progressX;
                width = end - originX;
            }

            if (width > maxWidth)
            {
                width = maxWidth;
                end = originX + width;
            }

            button.x = originX;
            button.SetSize(width, button.height);
            var cursor = originX + width;
            for (var i = 0; i < row.Count; i++)
            {
                var other = row[i];
                if (other.View == null || other.X + 0.5f < originX) continue;
                var next = Mathf.Max(cursor, other.X);
                other.View.x = next;
                other.View.SetSize(Mathf.Max(8f, other.Width), other.View.height);
                cursor = other.View.x + other.View.width;
            }
        }

        float BlockedX(GButton button, float homeX, float desiredX, float width)
        {
            desiredX = Mathf.Max(0f, desiredX);
            if (width < 8f) width = 8f;
            var parent = button.parent;
            if (parent == null) return desiredX;

            var occupied = new List<float>();
            for (var i = 0; i < parent.numChildren; i++)
            {
                var other = parent.GetChildAt(i);
                if (other == button || IsLaneChrome(other.name)) continue;
                if (Mathf.Abs(other.y - button.y) > 2f) continue;
                occupied.Add(other.x);
                occupied.Add(other.x + Mathf.Max(8f, other.width));
            }

            if (occupied.Count == 0) return desiredX;
            for (var i = 2; i < occupied.Count; i += 2)
            {
                var start = occupied[i];
                var end = occupied[i + 1];
                var j = i;
                while (j > 0 && occupied[j - 2] > start)
                {
                    occupied[j] = occupied[j - 2];
                    occupied[j + 1] = occupied[j - 1];
                    j -= 2;
                }

                occupied[j] = start;
                occupied[j + 1] = end;
            }

            var merged = new List<float>();
            for (var i = 0; i < occupied.Count; i += 2)
            {
                if (merged.Count == 0 || occupied[i] > merged[merged.Count - 1] + 0.5f)
                {
                    merged.Add(occupied[i]);
                    merged.Add(occupied[i + 1]);
                }
                else if (occupied[i + 1] > merged[merged.Count - 1])
                {
                    merged[merged.Count - 1] = occupied[i + 1];
                }
            }

            var best = desiredX;
            var bestDist = float.MaxValue;
            var found = false;
            Consider(0f, merged[0] - width);
            for (var i = 0; i < merged.Count - 2; i += 2)
                Consider(merged[i + 1], merged[i + 2] - width);
            Consider(merged[merged.Count - 1], float.MaxValue);
            return found ? best : desiredX;

            void Consider(float lo, float hi)
            {
                if (hi < 0f || hi < lo) return;
                if (lo < 0f) lo = 0f;
                var candidate = desiredX < lo ? lo : desiredX > hi ? hi : desiredX;
                var dist = Mathf.Abs(candidate - desiredX);
                if (found && dist > bestDist + 0.01f) return;
                if (found && Mathf.Abs(dist - bestDist) <= 0.01f && Mathf.Abs(candidate - homeX) >= Mathf.Abs(best - homeX)) return;
                best = candidate;
                bestDist = dist;
                found = true;
            }
        }

        int ContentFrames()
        {
            var frames = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                var keys = _tracks[i].Keys;
                var skill = _tracks[i].Kind == TrackKind.Skill;
                for (var k = 0; k < keys.Count; k++)
                {
                    if (skill && (keys[k].End || keys[k].Interrupt))
                        continue;
                    var end = skill
                        ? keys[k].Frame
                        : Mathf.CeilToInt((keys[k].StartSeconds + ClipLengthSeconds(keys[k], false)) * LogicRate());
                    if (end > frames) frames = end;
                }
            }

            return frames;
        }

        int FrameSpan(float px)
        {
            var span = 60;
            for (var i = 0; i < _tracks.Count; i++)
            {
                var keys = _tracks[i].Keys;
                var skill = _tracks[i].Kind == TrackKind.Skill;
                for (var k = 0; k < keys.Count; k++)
                {
                    var end = skill
                        ? keys[k].Frame + 1
                        : Mathf.CeilToInt((keys[k].StartSeconds + ClipLengthSeconds(keys[k], false)) * LogicRate());
                    if (end > span) span = end;
                }
            }

            var step = 12;
            return ((span + step - 1) / step) * step;
        }

        void BindLiveStep()
        {
            var toggle = Btn(_func, "toggleLiveStep");
            if (toggle != null)
            {
                toggle.selected = ProjectSession.LiveFrameStep;
                toggle.onChanged.Add(() =>
                {
                    if (ProjectSession.Archive == null) return;
                    ProjectSession.Archive.LiveFrameStep = toggle.selected ? 1u : 0u;
                    if (ProjectSession.IsOpen)
                        ProjectSession.Save();
                    _logicDirty = true;
                    if (!_editing)
                        RunPreviewSim();
                });
            }

            var tip = Btn(_func, "btnLiveStepTip");
            if (tip != null)
            {
                tip.onClick.Set(() => PanelBlank.Show(
                    "实时步进模拟",
                    "只是在编辑器下模拟每帧步进一次剩余时间。"));
            }
        }

        void ApplyProjectile(KeyFrame key)
        {
            if (!key.Projectile)
                return;
            var name = Label(SkillRoot(), "valueShot");
            if (name != null)
            {
                var record = ProjectileLibrary.Find(key.ProjectileId);
                name.text = record == null ? "未选择弹道" : ProjectileLibrary.Title(record);
            }

            var motion = Btn(SkillRoot(), "btnShotMotion");
            if (motion != null)
                motion.title = key.ShotMotion == SpellProjectileLaunch.Homing ? "追踪" : "直线";
            SetShotText("inputShotSpeed", key.ShotSpeed);
            SetShotText("inputShotDistance", key.ShotDistance);
            SetShotText("inputShotRadius0", key.ShotRadius0);
            SetShotText("inputShotRadius1", key.ShotRadius1);
            SetShotText("inputShotX", key.ShotX);
            SetShotText("inputShotY", key.ShotY);
            SetShotText("inputShotZ", key.ShotZ);
            SetShotText("inputShotPitch", key.ShotPitch);
            SetShotText("inputShotYaw", key.ShotYaw);
            SetShotText("inputShotRoll", key.ShotRoll);
            var relative = Btn(SkillRoot(), "shotAimRelative");
            if (relative != null)
                relative.selected = key.ShotAimRelative;
            var destroy = Btn(SkillRoot(), "shotDestroy");
            if (destroy != null)
                destroy.selected = key.ShotDestroy;
            var dodge = Btn(SkillRoot(), "shotDodge");
            if (dodge != null)
                dodge.selected = key.ShotDodge;
            SetShotText("inputShotTrack", key.ShotTrackDistance);
            SetShotFloat("inputShotTrackTime", key.ShotTrackSeconds);
        }

        void SetShotText(string name, Fixed64 value)
        {
            var input = Input(SkillRoot(), name);
            if (input != null)
                input.text = value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        void SetShotFloat(string name, float value)
        {
            var input = Input(SkillRoot(), name);
            if (input != null)
                input.text = value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        void ApplyScan(KeyFrame key)
        {
            var root = SkillRoot();
            if (root == null) return;
            var write = Input(root, "inputWriteSlot");
            if (write != null) write.text = key.WriteSlot ?? "";
            var read = Input(root, "inputReadSlot");
            if (read != null)
                read.text = key.Projectile ? key.TrackSlot ?? "" : key.ReadSlot ?? "";
            var center = Input(root, "inputCenterSlot");
            if (center != null) center.text = key.CenterSlot ?? "";
            var mode = root.GetChild("comboScanMode") as GComboBox;
            if (mode != null)
            {
                mode.items = new[] { "全局", "范围" };
                mode.values = new[] { "0", "1" };
                mode.value = key.ScanMode == 1 ? "1" : "0";
            }

            var writeMode = root.GetChild("comboWriteMode") as GComboBox;
            if (writeMode != null)
            {
                writeMode.items = new[] { "覆盖", "追加" };
                writeMode.values = new[] { "0", "1" };
                writeMode.value = key.WriteMode == 1 ? "1" : "0";
            }

            SetShotText("inputScanRadius", key.ScanRadius);
            SetShotText("inputScanAngle", key.ScanAngle);
            SetShotText("inputScanDist", key.ScanDistance);
            var interrupt = Btn(root, "scanInterrupt");
            if (interrupt != null)
                interrupt.selected = key.InterruptIfEmpty;
        }

        void BindScanFrame()
        {
            BindSlotInput("inputWriteSlot", (key, text) => key.WriteSlot = text);
            BindSlotInput("inputReadSlot", (key, text) =>
            {
                if (key.Projectile) key.TrackSlot = text;
                else key.ReadSlot = text;
            });
            BindSlotInput("inputCenterSlot", (key, text) => key.CenterSlot = text);
            BindSlotInput("inputScanRadius", (key, text) => key.ScanRadius = ParseFixed(text, key.ScanRadius));
            BindSlotInput("inputScanAngle", (key, text) => key.ScanAngle = ParseFixed(text, key.ScanAngle));
            BindSlotInput("inputScanDist", (key, text) => key.ScanDistance = ParseFixed(text, key.ScanDistance));
            var mode = SkillRoot() == null ? null : SkillRoot().GetChild("comboScanMode") as GComboBox;
            if (mode != null)
                mode.onChanged.Add(() =>
                {
                    if (_applying || !SkillSelected()) return;
                    Current().ScanMode = mode.value == "1" ? 1 : 0;
                    RecordLogic();
                    RefreshPreview();
                });
            var writeMode = SkillRoot() == null ? null : SkillRoot().GetChild("comboWriteMode") as GComboBox;
            if (writeMode != null)
                writeMode.onChanged.Add(() =>
                {
                    if (_applying || !SkillSelected()) return;
                    Current().WriteMode = writeMode.value == "1" ? 1 : 0;
                    RecordLogic();
                });
            var interrupt = Btn(SkillRoot(), "scanInterrupt");
            if (interrupt != null)
                interrupt.onChanged.Add(() =>
                {
                    if (_applying || !SkillSelected()) return;
                    Current().InterruptIfEmpty = interrupt.selected;
                    RecordLogic();
                });
            HideOrderButtons();
        }

        /// <summary>旧包里若还留着同拍提前、同拍延后，先藏起来。顺序改由轨道上下位置决定。</summary>
        void HideOrderButtons()
        {
            var root = SkillRoot();
            if (root == null) return;
            HideChild(root, "btnOrderUp");
            HideChild(root, "btnOrderDown");
        }

        /// <summary>藏起指定子控件。</summary>
        /// <param name="root">检视根。</param>
        /// <param name="name">子控件名。</param>
        static void HideChild(GComponent root, string name)
        {
            var child = root.GetChild(name);
            if (child == null) return;
            child.visible = false;
            child.touchable = false;
        }

        void BindSlotInput(string name, System.Action<KeyFrame, string> apply)
        {
            var input = Input(SkillRoot(), name);
            if (input == null) return;
            input.onChanged.Add(() =>
            {
                if (_applying || !SkillSelected()) return;
                apply(Current(), input.text ?? "");
                RecordLogic();
                RefreshPreview();
            });
        }

        void BindProjectileFrame()
        {
            var pick = Btn(SkillRoot(), "btnPickShot");
            if (pick != null)
                pick.onClick.Set(PickProjectile);
            var motion = Btn(SkillRoot(), "btnShotMotion");
            if (motion != null)
                motion.onClick.Set(() =>
                {
                    if (_applying || !ProjectileSelected()) return;
                    var key = Current();
                    key.ShotMotion = key.ShotMotion == SpellProjectileLaunch.Homing
                        ? SpellProjectileLaunch.Linear
                        : SpellProjectileLaunch.Homing;
                    motion.title = key.ShotMotion == SpellProjectileLaunch.Homing ? "追踪" : "直线";
                    RecordLogic();
                    ApplyInspector();
                });
            BindShotFixed("inputShotSpeed", (key, value) => key.ShotSpeed = NonNegative(value));
            BindShotFixed("inputShotDistance", (key, value) => key.ShotDistance = NonNegative(value));
            BindShotFixed("inputShotRadius0", (key, value) => key.ShotRadius0 = NonNegative(value));
            BindShotFixed("inputShotRadius1", (key, value) => key.ShotRadius1 = NonNegative(value));
            BindShotFixed("inputShotX", (key, value) => key.ShotX = value);
            BindShotFixed("inputShotY", (key, value) => key.ShotY = value);
            BindShotFixed("inputShotZ", (key, value) => key.ShotZ = value);
            BindShotFixed("inputShotPitch", (key, value) => key.ShotPitch = value);
            BindShotFixed("inputShotYaw", (key, value) => key.ShotYaw = value);
            BindShotFixed("inputShotRoll", (key, value) => key.ShotRoll = value);
            BindShotCheck("shotAimRelative", (key, value) => key.ShotAimRelative = value);
            BindShotFixed("inputShotTrack", (key, value) => key.ShotTrackDistance = NonNegative(value));
            BindShotFloat("inputShotTrackTime", (key, value) => key.ShotTrackSeconds = value < 0f ? 0f : value);
            BindShotCheck("shotDestroy", (key, value) => key.ShotDestroy = value);
            BindShotCheck("shotDodge", (key, value) => key.ShotDodge = value);
        }

        void PickProjectile()
        {
            if (!ProjectileSelected()) return;
            var items = ProjectileLibrary.CopySorted();
            if (items.Count == 0)
            {
                Debug.LogWarning("还没有弹道。先在主界面建一条。");
                return;
            }

            var labels = new List<string>(items.Count);
            for (var i = 0; i < items.Count; i++)
                labels.Add(ProjectileLibrary.Title(items[i]));
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "选择弹道",
                Items = labels,
                OnPick = chosen =>
                {
                    var index = labels.IndexOf(chosen);
                    if (index < 0 || !ProjectileSelected()) return;
                    Current().ProjectileId = items[index].Id;
                    RecordLogic();
                },
            });
        }

        bool ProjectileSelected()
        {
            return SkillSelected() && Current().Projectile;
        }

        static Fixed64 NonNegative(Fixed64 value)
        {
            return value < Fixed64.Zero ? Fixed64.Zero : value;
        }

        void BindShotFixed(string name, Action<KeyFrame, Fixed64> apply)
        {
            var input = Input(SkillRoot(), name);
            if (input == null)
                return;
            input.onChanged.Add(() =>
            {
                if (_applying || !ProjectileSelected()) return;
                if (!Fixed64.TryParse(input.text, CultureInfo.InvariantCulture, out var value))
                    return;
                apply(Current(), value);
                RecordLogic();
            });
        }

        void BindShotFloat(string name, Action<KeyFrame, float> apply)
        {
            var input = Input(SkillRoot(), name);
            if (input == null)
                return;
            input.onChanged.Add(() =>
            {
                if (_applying || !ProjectileSelected()) return;
                if (!float.TryParse(input.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                    return;
                apply(Current(), value);
                RecordLogic();
            });
        }

        void BindShotCheck(string name, Action<KeyFrame, bool> apply)
        {
            var button = Btn(SkillRoot(), name);
            if (button == null)
                return;
            button.onChanged.Add(() =>
            {
                if (_applying || !ProjectileSelected()) return;
                apply(Current(), button.selected);
                RecordLogic();
            });
        }

        void BindSkillFrame()
        {
            var match = Part(SkillRoot(), "comboMatch") as GComboBox;
            if (match != null)
            {
                match.items = new[] { "精确", "向上", "向下", "任意" };
                match.values = new[] { "1", "2", "3", "4" };
                match.onChanged.Add(() =>
                {
                    if (_applying || !SkillSelected()) return;
                    if (!int.TryParse(match.value, out var mode)) return;
                    Current().Match = mode;
                    RecordLogic();
                });
            }

            var cast = Part(SkillRoot(), "castLink") as UI_ButtonCheck;
            if (cast != null)
            {
                cast.onChanged.Add(() =>
                {
                    if (_applying || !SkillSelected()) return;
                    Current().LinkCast = cast.selected;
                    RecordLogic();
                });
            }

            var castTip = Btn(SkillRoot(), "btnCastTip");
            if (castTip != null)
                castTip.onClick.Set(() => PanelBlank.Show(
                    "与本次施法相关",
                    "每次施法会分配一个唯一施法识别码。目标标签中可能存储有施法识别码，勾选后只匹配识别码相同的标签。"));
            BindProjectileFrame();
            BindScanFrame();
            var addTag = Btn(SkillRoot(), "btnAddTag");
            if (addTag != null)
                addTag.onClick.Set(() => OpenTagPick(-1));
            BindConditionField();
            var addBuff = Btn(SkillRoot(), "btnAddBuff");
            if (addBuff != null)
                addBuff.onClick.Set(OpenBuffPick);
        }

        void ShowCooldownClock(KeyFrame key)
        {
            var root = SkillRoot();
            if (root == null || key == null || !key.Cooldown) return;
            BindCooldownField();
            if (_cooldownField != null)
                _cooldownField.SetText(key.StepsFormula ?? "");
            var clock = root.GetChild("btnCooldownClock") as GButton;
            if (clock != null)
                clock.title = key.ClockTag == 0 ? "选择时钟" : BuffRules.Tag(key.ClockTag);
            var match = root.GetChild("comboClock") as GComboBox;
            if (match != null)
            {
                match.items = new[] { "精确", "向上", "向下", "任意" };
                match.values = new[] { "1", "2", "3", "4" };
                match.value = key.ClockMatch >= 1 && key.ClockMatch <= 4 ? key.ClockMatch.ToString() : "3";
            }
        }

        /// <summary>绑定冷却检视上的时长公式、时钟按钮和匹配方式。</summary>
        void BindCooldownField()
        {
            var root = SkillRoot();
            if (root == null || _cooldownField != null)
                return;
            var formula = root.GetChild("cooldownFormula") as GComponent;
            if (formula == null)
                return;
            _cooldownField = FormulaField.Bind(formula, "spell-cooldown-steps");
            if (_cooldownField != null)
            {
                _cooldownField.SetTitle("冷却时长");
                _cooldownField.SetPrompt("1");
                _cooldownField.EmptyHintText = "结果按整数步取整。没有时钟时，按法术更新帧递减。";
                _cooldownField.ReadyHint = "结果按整数步取整。没有时钟时，按法术更新帧递减。";
                _cooldownField.Changed = OnCooldownSteps;
            }

            var clock = root.GetChild("btnCooldownClock") as GButton;
            if (clock != null)
                clock.onClick.Set(PickCooldownClock);
            var match = root.GetChild("comboClock") as GComboBox;
            if (match != null)
            {
                match.items = new[] { "精确", "向上", "向下", "任意" };
                match.values = new[] { "1", "2", "3", "4" };
                match.onChanged.Add(WriteCooldownMatch);
            }
        }

        static void PlaceSized(GObject child, float x, float y, float width, float height)
        {
            if (child == null) return;
            child.SetSize(width, height, true);
            child.SetXY(x, y);
        }

        void OnCooldownSteps()
        {
            if (_applying || !SkillSelected() || !Current().Cooldown || _cooldownField == null) return;
            var text = (_cooldownField.Text ?? "").Trim();
            var key = Current();
            if (text == (key.StepsFormula ?? "").Trim()) return;

            key.StepsFormula = text;
            RecordLogic();
        }

        void WriteCooldownMatch()
        {
            if (_applying || !SkillSelected() || !Current().Cooldown) return;
            var match = SkillRoot()?.GetChild("comboClock") as GComboBox;
            if (match == null || !int.TryParse(match.value, out var mode)) return;
            var key = Current();
            if (key.ClockMatch == mode) return;
            if (string.IsNullOrWhiteSpace(key.StepsFormula))
                key.StepsFormula = "1";
            key.ClockMatch = mode;
            RecordLogic();
        }

        void PickCooldownClock()
        {
            if (_applying || !SkillSelected() || !Current().Cooldown) return;
            PanelTagPick.Show(id =>
            {
                if (!SkillSelected() || !Current().Cooldown) return;
                var key = Current();
                if (key.ClockTag == id) return;
                if (string.IsNullOrWhiteSpace(key.StepsFormula))
                    key.StepsFormula = "1";
                key.ClockTag = id;
                RecordLogic();
                ShowCooldownClock(key);
            });
        }

        void BindCooldownButton()
        {
            var button = Btn(_func, "btnAddCooldown");
            if (button == null && _func != null)
            {
                var delete = Btn(_func, "btnDeleteKey");
                var admission = Btn(_func, "btnAdmission");
                var y = delete != null ? delete.y + delete.height + 8f : 380f;
                var created = UI_ButtonSecondary.CreateInstance();
                created.name = "btnAddCooldown";
                created.title = "创建冷却帧";
                PlaceSized(created, 16f, y, 288f, 36f);
                _func.AddChild(created);
                if (admission != null)
                    admission.y = y + 44f;
                var card = _func.GetChild("cardSkill");
                if (card != null)
                    card.SetSize(card.width, card.height + 44f);
                Shift(_func, "cardSpine", 44f);
                Shift(_func, "funcSpine", 44f);
                Shift(_func, "btnAddClip", 44f);
                Shift(_func, "btnAddGroup", 44f);
                Shift(_func, "btnAddSkin", 44f);
                button = created;
            }

            if (button != null)
                button.onClick.Set(AddCooldownKey);
        }

        static void Shift(GComponent view, string name, float dy)
        {
            var child = view == null ? null : view.GetChild(name);
            if (child != null)
                child.y += dy;
        }

        void BindAdmissionButton()
        {
            var button = Btn(_func, "btnAdmission");
            if (button == null && _func != null)
            {
                var cooldown = Btn(_func, "btnAddCooldown");
                var y = cooldown != null ? cooldown.y + 44f : 380f;
                var created = UI_ButtonSecondary.CreateInstance();
                created.name = "btnAdmission";
                created.title = "配置准入条件";
                PlaceSized(created, 16f, y, 288f, 36f);
                _func.AddChild(created);
                var card = _func.GetChild("cardSkill");
                if (card != null)
                    card.SetSize(card.width, y + 36f - card.y + 8f);
                if (cooldown == null)
                {
                    Move(_func, "cardSpine", 468);
                    Move(_func, "funcSpine", 476);
                    Move(_func, "btnAddClip", 504);
                    Move(_func, "btnAddGroup", 544);
                    Move(_func, "btnAddSkin", 584);
                }

                button = created;
            }

            if (button != null)
                button.onClick.Set(OpenAdmission);
        }

        void OpenAdmission()
        {
            if (_spellId == 0)
                return;
            PanelAdmission.Show(_spellId);
        }

        void BindConditionField()
        {
            var root = SkillRoot();
            if (root == null || _conditionField != null)
                return;
            Hide(root, "ownerCondition");
            var view = root.GetChild("condition") as GComponent;
            if (view == null)
                return;

            _conditionField = FormulaField.Bind(view, "spell-frame-condition");
            if (_conditionField == null)
                return;
            _conditionField.SetTitle("条件");
            _conditionField.SetPrompt("标签(目标, 0:1)");
            _conditionField.Changed = OnSkillCondition;
        }

        static void Hide(GComponent root, string name)
        {
            var child = root.GetChild(name);
            if (child != null)
                child.visible = false;
        }

        static void Move(GComponent root, string name, float y)
        {
            var child = root.GetChild(name);
            if (child != null)
                child.y = y;
        }

        void OnSkillCondition()
        {
            if (_applying || !SkillSelected() || _conditionField == null)
                return;
            var text = _conditionField.Text ?? "";
            if (text == (Current().Condition ?? ""))
                return;
            Current().Condition = text;
            RecordLogic();
        }

        bool SkillSelected()
        {
            return _track >= 0
                   && _key >= 0
                   && _track < _tracks.Count
                   && _key < _tracks[_track].Keys.Count
                   && _tracks[_track].Kind == TrackKind.Skill;
        }

        void RenderTagRows()
        {
            var list = ListOf(SkillRoot(), "tags");
            if (list == null || !SkillSelected()) return;
            var tags = Current().Tags;
            list.itemRenderer = (index, obj) =>
            {
                var row = obj.asCom;
                var id = tags[index];
                var captured = index;
                const float rowH = 28f;
                row.SetSize(list.width, rowH);
                var edit = row.GetChild("btnEdit") as GButton;
                var remove = row.GetChild("btnRemove") as GButton;
                if (remove != null)
                {
                    remove.SetSize(56f, rowH);
                    remove.SetXY(list.width - remove.width, 0f);
                    remove.onClick.Set(() => RemoveTag(captured));
                }

                if (edit != null)
                {
                    edit.SetSize(52f, rowH);
                    edit.SetXY(list.width - 56f - 4f - edit.width, 0f);
                    edit.onClick.Set(() => EditTag(id));
                }

                var title = row.GetChild("title") as GTextField;
                if (title != null)
                {
                    title.singleLine = true;
                    title.autoSize = AutoSizeType.Shrink;
                    title.SetXY(0f, 0f);
                    title.SetSize(Mathf.Max(24f, list.width - 116f), rowH);
                    title.text = TagPath(id);
                }
            };
            list.numItems = tags.Count;
        }

        void RenderBuffRows()
        {
            var list = ListOf(SkillRoot(), "buffs");
            if (list == null || !SkillSelected()) return;
            list.defaultItem = UI_ItemSpellTag.URL;
            var buffs = Current().Buffs;
            var order = new List<ulong>();
            var counts = new List<int>();
            for (var i = 0; i < buffs.Count; i++)
            {
                var id = buffs[i];
                var at = order.IndexOf(id);
                if (at >= 0)
                {
                    counts[at]++;
                    continue;
                }

                order.Add(id);
                counts.Add(1);
            }

            list.itemRenderer = (index, obj) =>
            {
                var row = (UI_ItemSpellTag)obj;
                var id = order[index];
                var count = counts[index];
                const float rowH = 28f;
                row.SetSize(list.width, rowH);
                row.m_btnRemove.SetSize(56f, rowH);
                row.m_btnRemove.SetXY(list.width - row.m_btnRemove.width, 0f);
                row.m_btnRemove.onClick.Set(() => RemoveBuff(Current().Buffs.IndexOf(id)));
                row.m_btnEdit.SetSize(52f, rowH);
                row.m_btnEdit.SetXY(list.width - 56f - 4f - row.m_btnEdit.width, 0f);
                row.m_btnEdit.onClick.Set(() => EditBuff(id));
                row.m_title.singleLine = true;
                row.m_title.autoSize = AutoSizeType.Shrink;
                row.m_title.SetXY(0f, 0f);
                row.m_title.SetSize(Mathf.Max(24f, list.width - 116f), rowH);
                row.m_title.text = BuffLabel(id, count);
            };
            list.numItems = order.Count;
        }

        void OpenBuffPick()
        {
            if (!SkillSelected()) return;
            PanelLayer.Dismiss<PanelBlank>();
            var keys = new List<string>();
            var titles = new List<string>();
            var seen = new HashSet<ulong>();
            AddBuffChoices(ProjectSession.OwnModule, null, seen, keys, titles);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                var source = ProjectSession.Sources[i];
                AddBuffChoices(source.Module, ProjectSession.KindLabel(source), seen, keys, titles);
            }

            PanelUnitPick.Show("选择 Buff", keys, titles, UseBuff);
        }

        static void AddBuffChoices(
            SpellModuleData module,
            string source,
            HashSet<ulong> seen,
            List<string> keys,
            List<string> titles)
        {
            if (module == null) return;
            for (var i = 0; i < module.Buffs.Count; i++)
            {
                var buff = module.Buffs[i];
                if (buff == null || buff.Id == 0 || !seen.Add(buff.Id)) continue;
                var title = ProjectSession.BuffName(buff.Id) + "  " + new BuffId(buff.Id)
                    + " · " + BuffRules.Policy(buff.DurationPolicy);
                if (!string.IsNullOrEmpty(source))
                    title += " · " + source;
                keys.Add(buff.Id.ToString());
                titles.Add(title);
            }
        }

        void UseBuff(string key)
        {
            if (!SkillSelected() || !ulong.TryParse(key, out var id) || id == 0) return;
            Current().Buffs.Add(id);
            ApplyInspector();
            RecordLogic();
        }

        void EditBuff(ulong id)
        {
            if (id == 0 || !ProjectSession.IsOpen) return;
            var buff = ProjectSession.EnsureOwnBuff(id);
            if (buff == null) return;
            if (!PanelLayer.Published("PackageBuff", "PanelBuff"))
            {
                Debug.LogWarning("PackageBuff 里还没有 PanelBuff，先在 FairyGUI 发布 Buff 包。");
                return;
            }

            CloseDialogs();
            RecordLogic();
            FGUIPanelManager.Instance.ShowPanel<PanelBuff>(
                "PackageBuff",
                "PanelBuff",
                new object[] { buff.Id },
                ShowTypeEnum.HideCurrent);
        }

        static string BuffLabel(ulong id, int count)
        {
            var name = ProjectSession.BuffName(id);
            if (count > 1)
                name += " x" + count.ToString();

            var buff = ProjectSession.FindBuff(ProjectSession.OwnModule, id);
            if (buff == null)
            {
                for (var i = 0; i < ProjectSession.Sources.Count; i++)
                {
                    buff = ProjectSession.FindBuff(ProjectSession.Sources[i].Module, id);
                    if (buff != null) break;
                }
            }

            if (buff == null) return name;
            return name + "  " + new BuffId(buff.Id)
                + " · " + BuffRules.Policy(buff.DurationPolicy);
        }

        void OpenTagPick(int index)
        {
            if (!SkillSelected()) return;
            PanelLayer.Dismiss<PanelBlank>();
            PanelTagPick.Show(id => UseTag(index, id));
        }

        void UseTag(int index, ulong id)
        {
            if (!SkillSelected() || id == 0) return;
            var tags = Current().Tags;
            if (index >= 0 && index < tags.Count)
            {
                if (tags[index] == id) return;
                for (var i = 0; i < tags.Count; i++)
                {
                    if (i != index && tags[i] == id) return;
                }

                tags[index] = id;
            }
            else if (!tags.Contains(id))
            {
                tags.Add(id);
            }
            else
            {
                return;
            }

            ApplyInspector();
            RecordLogic();
        }

        void RemoveTag(int index)
        {
            if (!SkillSelected()) return;
            var tags = Current().Tags;
            if (index < 0 || index >= tags.Count) return;
            tags.RemoveAt(index);
            ApplyInspector();
            RecordLogic();
        }

        void RemoveBuff(int index)
        {
            if (!SkillSelected()) return;
            var buffs = Current().Buffs;
            if (index < 0 || index >= buffs.Count) return;
            buffs.RemoveAt(index);
            ApplyInspector();
            RecordLogic();
        }

        void EditTag(ulong id)
        {
            if (id == 0) return;
            CloseDialogs();
            RecordLogic();
            FGUIPanelManager.Instance.ShowPanel<PanelTag>(
                UI_PanelTag.PackageName,
                UI_PanelTag.ResName,
                new object[] { id },
                ShowTypeEnum.HideCurrent);
        }

        void CloseDialogs()
        {
            PanelLayer.Dismiss<PanelTagPick>();
            PanelLayer.Dismiss<PanelUnitPick>();
            PanelLayer.Dismiss<PanelBlank>();
        }

        void SaveEnd(int mode, bool selected)
        {
            if (_applying || _key < 0 || !selected) return;
            if (_tracks[_track].Kind != TrackKind.Spine) return;
            Current().EndMode = mode;
            _cSpineEnd.selectedIndex = mode;
            RecordRender(TrackKind.Spine);
        }

        void SavePause(int at, bool selected)
        {
            if (_applying || _key < 0 || !selected) return;
            if (_tracks[_track].Kind != TrackKind.Spine) return;
            Current().PauseAt = at;
            _applying = true;
            var pauseAt = Control(SpineRoot(), "cPauseAt");
            if (pauseAt != null)
                pauseAt.selectedIndex = at;
            Radio(SpineRoot(), "pauseFirst").selected = at == 0;
            Radio(SpineRoot(), "pauseLast").selected = at == 1;
            _applying = false;
            RecordRender(TrackKind.Spine);
        }

        KeyFrame Current()
        {
            return _tracks[_track].Keys[_key];
        }

        void CollectOwners()
        {
            _owners.Clear();
            if (_spellId != 0)
            {
                var records = UnitLibrary.List();
                for (var i = 0; i < records.Count; i++)
                {
                    var unit = records[i].Unit;
                    if (unit.ActiveSpells.Contains(_spellId) || unit.PassiveSpells.Contains(_spellId))
                        _owners.Add(unit);
                }
            }

            _owner = _owners.Count == 0 ? -1 : 0;
            if (_hasPrefer)
            {
                var found = -1;
                for (var i = 0; i < _owners.Count; i++)
                {
                    if (_owners[i].Id == _preferOwner)
                    {
                        found = i;
                        break;
                    }
                }

                if (found < 0)
                {
                    var record = UnitLibrary.Find(_preferOwner);
                    if (record != null)
                    {
                        _owners.Insert(0, record.Unit);
                        found = 0;
                    }
                }

                if (found >= 0)
                    _owner = found;
            }

            ShowOwner();
        }

        void ShowOwner()
        {
            Label(_func, "unitName").text = _owner < 0
                ? "没有单位拥有这个技能"
                : ProjectSession.UnitName(_owners[_owner].Id);
            var owner = CurrentOwner();
            SpellPreviewStage.SetCaster(owner);
            if (_key >= 0 && _track >= 0 && _track < _tracks.Count && _tracks[_track].Kind == TrackKind.Spine)
                FillClipCombos(Current());
            var id = owner == null ? 0UL : owner.Id;
            if (_entered && id != _shownOwner)
                RecordLogic();
            _shownOwner = id;
        }

        EditorUnit CurrentOwner()
        {
            return _owner < 0 || _owner >= _owners.Count ? null : _owners[_owner];
        }

        void BindTransportKeys()
        {
            if (_transportKeys)
                return;
            _transportKeys = true;
            _onTransportKey ??= OnTransportKey;
            Stage.inst.onKeyDown.Add(_onTransportKey);
        }

        void UnbindTransportKeys()
        {
            if (!_transportKeys)
                return;
            _transportKeys = false;
            if (_onTransportKey != null)
                Stage.inst.onKeyDown.Remove(_onTransportKey);
        }

        void OnTransportKey(EventContext context)
        {
            if (!ReferenceEquals(FGUIPanelManager.Instance.GetCurrentPanel(), this))
                return;
            var focus = Stage.inst.focus;
            if (focus != null && focus.gOwner is GTextInput)
                return;
            var input = context.inputEvent;
            if (input == null)
                return;
            if (input.keyCode == KeyCode.Space)
            {
                TogglePlay();
                context.StopPropagation();
            }
            else if (input.keyCode == KeyCode.LeftArrow)
            {
                StepFrame(-1);
                context.StopPropagation();
            }
            else if (input.keyCode == KeyCode.RightArrow)
            {
                StepFrame(1);
                context.StopPropagation();
            }
        }

        void BindTransport()
        {
            if (_transportBound)
                return;
            var bar = _timeline == null ? null : _timeline.GetChild("transport") as GComponent;
            if (bar == null)
            {
                if (!_transportNoted)
                {
                    _transportNoted = true;
                    Debug.LogWarning("PackageSpell 里的时间轴还没有播放按钮，先在 FairyGUI 发布技能包。");
                }

                return;
            }

            _transportBound = true;
            BindTransportButton(bar, "btnFirst", () => SeekFrame(0));
            BindTransportButton(bar, "btnPrev", () => StepFrame(-1));
            BindTransportButton(bar, "btnPlay", TogglePlay);
            BindTransportButton(bar, "btnNext", () => StepFrame(1));
            BindTransportButton(bar, "btnLast", () => SeekFrame(SimEndFrame()));
        }

        static void BindTransportButton(GComponent bar, string name, EventCallback0 action)
        {
            var button = bar.GetChild(name) as GButton;
            if (button == null)
                return;
            button.focusable = false;
            button.onClick.Set(action);
        }

        void TogglePlay()
        {
            if (_play != null)
                StopPlay();
            else
                StartPlay();
        }

        void StartPlay()
        {
            StopPlay();
            if (_editing)
                ShowPreviewMode();
            else
                SimulateIfNeeded();
            var slider = ProgressSlider();
            if (slider == null)
                return;
            var end = SimEndSeconds();
            var start = (float)slider.value;
            if (start >= end - 0.5f / LogicRate())
            {
                start = 0f;
                ApplyProgress(0f, true);
            }

            var duration = end - start;
            if (duration < 0.01f)
                return;
            _play = GTween.ToDouble(start, end, duration)
                .SetEase(EaseType.Linear)
                .OnUpdate(tweener => ApplyProgress(tweener.value.d, true))
                .OnComplete(() =>
                {
                    _play = null;
                    ShowPlayIcon(false);
                    SpellPresentation.StopPreview();
                });
            ShowPlayIcon(true);
        }

        void StopPlay()
        {
            if (_play != null)
            {
                var tween = _play;
                _play = null;
                tween.Kill(false);
            }

            ShowPlayIcon(false);
        }

        void ShowPlayIcon(bool playing)
        {
            var bar = _timeline == null ? null : _timeline.GetChild("transport") as GComponent;
            var button = bar == null ? null : bar.GetChild("btnPlay") as GComponent;
            var state = button == null ? null : button.GetController("cState");
            if (state != null)
                state.selectedIndex = playing ? 1 : 0;
        }

        void StepFrame(int delta)
        {
            var frame = PreviewFrame() + delta;
            if (frame < 0)
                frame = 0;
            var end = SimEndFrame();
            if (frame > end)
                frame = end;
            SeekFrame(frame);
        }

        void SeekFrame(int frame)
        {
            if (frame < 0)
                frame = 0;
            ApplyProgress(frame / LogicRate(), false);
        }

        void ApplyProgress(double value, bool fromTween)
        {
            var slider = ProgressSlider();
            if (slider == null)
                return;
            _fromTween = fromTween;
            slider.value = value;
            slider.DispatchEvent("onChanged", null);
            _fromTween = false;
        }

        GSlider ProgressSlider()
        {
            var host = Part(_timeline, "progress");
            return host as GSlider ?? (host as GComponent)?.GetChild("progress") as GSlider;
        }

        int SimEndFrame()
        {
            return Mathf.Max(0, ContentFrames());
        }

        float SimEndSeconds()
        {
            return SimEndFrame() / LogicRate();
        }

        void PlaceSimEnd(GComponent marks, float px)
        {
            if (marks == null)
                return;
            for (var i = marks.numChildren - 1; i >= 0; i--)
            {
                var child = marks.GetChildAt(i);
                if (child.name == "simEnd")
                    child.Dispose();
            }

            var frame = SimEndFrame();
            var line = UI_ItemMark.CreateInstance();
            line.name = "simEnd";
            line.touchable = false;
            FillMark(line, frame);
            line.m_mark0.color = new Color32(0x3d, 0x8b, 0xff, 0xff);
            var bar = line.GetChild("line") as GGraph;
            if (bar != null && bar.shape != null)
            {
                var mesh = bar.shape.graphics.GetMeshFactory<RectMesh>();
                mesh.fillColor = new Color32(0x3d, 0x8b, 0xff, 0xff);
                bar.shape.graphics.SetMeshDirty();
            }

            var endX = frame * px;
            line.SetXY(endX, 0f);
            marks.AddChild(line);
            var endWidth = MarkTextWidth(line.m_mark0);
            for (var i = 0; i < marks.numChildren; i++)
            {
                var child = marks.GetChildAt(i);
                if (child.name != "tick")
                    continue;
                var tick = child as UI_ItemMark;
                if (tick == null)
                    continue;
                var tickFrame = px <= 0.001f ? 0 : Mathf.RoundToInt(tick.x / px);
                FillMark(tick, tickFrame);
                var tickWidth = MarkTextWidth(tick.m_mark0);
                var crowded = tick.x < endX + endWidth + 8f && endX < tick.x + tickWidth + 8f;
                tick.m_mark0.visible = !crowded;
            }
        }

        static float MarkTextWidth(GTextField label)
        {
            if (label == null)
                return 104f;
            var width = label.textWidth;
            if (width < 8f)
                width = label.width;
            return width;
        }

        static void FillMark(UI_ItemMark item, int frame)
        {
            TimelineBoard.FillMark(item, frame);
        }

        void BindProgress(GSlider slider)
        {
            if (_progressBound || slider == null) return;
            _progressBound = true;
            slider.onChanged.Add(() =>
            {
                if (_board != null && _board.Adjusting) return;
                if (!_fromTween)
                    StopPlay();
                Scrub();
            });
        }

        void Scrub()
        {
            if (_editing)
                ShowPreviewMode();
            ApplyWorld();
            ShowAt(PreviewTime(), false, 0);
        }

        void ShowPreviewMode()
        {
            var host = view.GetChild("modeToggle") as GComponent;
            var mode = host == null ? null : host.GetController("cMode");
            if (mode != null && mode.selectedIndex != 1)
            {
                mode.selectedIndex = 1;
                return;
            }

            ApplyMode(false);
        }

        void RebuildPreview()
        {
            if (_previewCatalog.IsCreated)
                _previewCatalog.Dispose();
            _previewCatalog = default;
            if (_spellId == 0) return;

            var spell = ProjectSession.EnsureOwnSpell(_spellId);
            var activation = SpellActivation.Active;
            var duration = 0;
            var cooldown = 0;
            if (spell != null)
            {
                if (spell.Activation == (int)SpellActivation.Passive)
                    activation = SpellActivation.Passive;
                else
                {
                    activation = SpellActivation.Active;
                    duration = Mathf.Max(0, spell.DurationFrames);
                    cooldown = Mathf.Max(0, spell.CooldownFrames);
                }
            }

            var definition = new SpellDefinitionData
            {
                Id = new SpellId(_spellId),
                Activation = activation,
                DurationFrames = duration,
                CooldownFrames = cooldown,
            };
            var lane = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                var track = _tracks[i];
                if (track.Kind != TrackKind.Spine)
                    continue;
                for (var k = 0; k < track.Keys.Count; k++)
                {
                    var key = track.Keys[k];
                    if (key.EffectId != 0) continue;
                    if (!TrySpineConfig(key, lane, out var config)) continue;
                    definition.PresentationTracks.Add(new SpellPresentationTrackAuthoring
                    {
                        TypeId = SpineSpellTracks.TypeId,
                        StartSeconds = Mathf.Max(0f, key.StartSeconds),
                        DurationSeconds = ManagedSeconds(track, key),
                        Parameters = config.ToByteArray(),
                    });
                }

                AppendPreviewEffects(definition, track);
                lane++;
            }

            try
            {
                _previewCatalog = SpellCatalog.Build(
                    new[] { definition },
                    Array.Empty<BuffId>(),
                    Allocator.Persistent,
                    out _);
                var rate = ProjectSession.LogicFrameRate;
                if (rate == 0) rate = ProjectSession.DefaultLogicFrameRate;
                SpellPresentation.SetFrameDuration(1f / rate);
                SpineSpellTracks.EnsureRegistered();
                SpellPresentation.Prepare(_previewCatalog);
            }
            catch (Exception error)
            {
                if (_previewCatalog.IsCreated)
                    _previewCatalog.Dispose();
                _previewCatalog = default;
                Debug.LogWarning(error.Message);
            }
        }

        const int ClipTriggerField = 16;

        static string ClipTrigger(ByteString parameters)
        {
            if (parameters == null || parameters.Length == 0)
                return "";
            var input = parameters.CreateCodedInput();
            while (true)
            {
                var tag = input.ReadTag();
                if (tag == 0)
                    return "";
                if (WireFormat.GetTagFieldNumber(tag) == ClipTriggerField
                    && WireFormat.GetTagWireType(tag) == WireFormat.WireType.LengthDelimited)
                    return input.ReadString() ?? "";
                input.SkipLastField();
            }
        }

        bool TryClipAnimation(KeyFrame key, out string animation)
        {
            animation = "";
            if (key.ClipSource == 1)
                return SpellPreviewStage.TryCasterTriggerAnimation(key.Trigger, out animation);
            animation = key.Anim ?? "";
            return animation.Length > 0;
        }

        bool TrySpineConfig(KeyFrame key, int lane, out SpineSpellTrackConfig config)
        {
            config = null;
            var trigger = key.ClipSource == 1 ? key.Trigger ?? "" : "";
            string animation;
            if (trigger.Length > 0)
            {
                if (!TryClipAnimation(key, out animation))
                    animation = key.Anim ?? "";
            }
            else
            {
                animation = key.Anim ?? "";
                if (animation.Length == 0)
                    return false;
            }

            var speed = ClipSpeed(key.Speed);
            var loop = key.EndMode == 1;
            var active = Mathf.Max(0.01f, key.DurationSeconds);
            config = new SpineSpellTrackConfig
            {
                AnimationName = animation ?? "",
                Loop = loop,
                TrackIndex = lane,
                Trigger = trigger,
                Speed = speed,
                HoldFirst = !loop && key.PauseAt == 0,
                PingPong = loop && key.Pingpong,
                ClipStart = Mathf.Max(0f, key.AnimStart),
                ClipEnd = Mathf.Max(0f, key.AnimStart) + active * speed,
            };
            return true;
        }

        void ShowAt(float time, bool play, ulong typeId)
        {
            if (_showingPreview || _spellId == 0) return;
            if (!_previewCatalog.IsCreated)
                RebuildPreview();
            if (!_previewCatalog.IsCreated) return;
            var owner = CurrentOwner();
            if (owner == null || owner.Id == 0) return;
            if (!SpellPreviewStage.TryBindCaster(owner.Id)) return;

            _showingPreview = true;
            try
            {
                var spell = new SpellId(_spellId);
                if (typeId == 0)
                    SpellPresentation.ShowTime(_previewCatalog, spell, owner.Id, Mathf.Max(0f, time), play);
                else
                    SpellPresentation.RefreshType(_previewCatalog, spell, owner.Id, new SpellPresentationTrackId(typeId), Mathf.Max(0f, time), play);
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
            }
            finally
            {
                _showingPreview = false;
            }
        }

        void ReleasePreview()
        {
            var owner = CurrentOwner();
            if (_previewCatalog.IsCreated && owner != null && owner.Id != 0)
            {
                try
                {
                    SpellPresentation.StopPreview();
                }
                catch (Exception)
                {
                }

                try
                {
                    SpineSpellTracks.Bind(owner.Id, null);
                }
                catch (Exception)
                {
                }
            }

            if (_previewCatalog.IsCreated)
                _previewCatalog.Dispose();
            _previewCatalog = default;
            _samples.Clear();
            ProjectileSpinePreview.Clear();
        }

        float LogicRate()
        {
            var rate = ProjectSession.LogicFrameRate;
            if (rate == 0) rate = ProjectSession.DefaultLogicFrameRate;
            return rate;
        }

        float ToPixels(float seconds, float px)
        {
            return TimelineBoard.ToPixels(seconds, px);
        }

        float SnapRange(float px)
        {
            var limit = ToPixels(0.08f, px);
            var pixels = 8f;
            if (pixels > limit)
                pixels = limit;
            if (pixels < 2f)
                pixels = 2f;
            return pixels;
        }

        float SnapToProgress(float x, float px)
        {
            var progressX = ToPixels(PreviewTime(), px);
            if (Mathf.Abs(x - progressX) <= SnapRange(px))
                return progressX;
            return x;
        }

        float ToSeconds(float pixels, float px)
        {
            return TimelineBoard.ToSeconds(pixels, px);
        }

        float ManagedSeconds(Track track, KeyFrame key)
        {
            var active = Mathf.Max(0.01f, ClipLengthSeconds(key, false));
            var next = -1f;
            for (var i = 0; i < track.Keys.Count; i++)
            {
                var other = track.Keys[i];
                if (other == key || other.EffectId != 0 || other.StartSeconds <= key.StartSeconds + 0.0001f) continue;
                if (next < 0f || other.StartSeconds < next) next = other.StartSeconds;
            }

            var end = next < 0f ? SimEndSeconds() : next;
            var span = end - key.StartSeconds;
            if (span <= active) return active;
            return next < 0f ? span + 0.0001f : span;
        }

        float ClipLengthSeconds(KeyFrame key, bool skill)
        {
            if (skill) return 1f / LogicRate();
            if (key.DurationSeconds > 0.0001f) return key.DurationSeconds;
            var keys = KeysPane();
            var px = keys == null ? 8f : PaneView(keys, true) / 60f;
            if (px < 1f) px = 1f;
            return ClipSpan(px) / LogicRate();
        }

        float PreviewTime()
        {
            var host = Part(_timeline, "progress");
            var slider = host as GSlider ?? (host as GComponent)?.GetChild("progress") as GSlider;
            if (slider == null) return 0f;
            return Mathf.Max(0f, (float)slider.value);
        }

        void OnStageChanged()
        {
            if (!_entered) return;
            SaveLayout();
            _logicDirty = true;
            if (ProjectSession.IsOpen)
                ProjectSession.Save();
        }

        void PoseAll()
        {
            RebuildPreview();
            ShowAt(PreviewTime(), false, 0);
            ApplyWorld();
        }

        void ApplyWorld()
        {
            if (_editing || _samples.Count == 0) return;
            var frame = Mathf.FloorToInt(PreviewTime() * LogicRate() + 0.0001f);
            if (frame < 0) frame = 0;
            if (frame >= _samples.Count) frame = _samples.Count - 1;
            SpellPreviewStage.ApplyFrame(_samples[frame], frame > 0 ? _samples[frame - 1] : null);
            ProjectileSpinePreview.Show(_samples[frame].Projectiles, _play != null);
            var actor = SpellPreviewStage.Selected;
            if (actor != null
                && _inspectKind != InspectScan
                && _inspectKind != InspectApply
                && _inspectKind != InspectLinear
                && _inspectKind != InspectHoming
                && _inspectKind != InspectCooldown
                && _inspectKind != InspectSpine
                && _inspectKind != InspectSpineEffect)
                ShowUnitInspect(actor);
        }

        void RecordLogic()
        {
            if (!_entered || _spellId == 0) return;
            if (EnsureStartKey() | EnsureEndKey() | EnsureInterruptKey())
                RenderTracks();
            WriteLogic();
            _logicDirty = true;
            if (ProjectSession.IsOpen)
                ProjectSession.Save();
            if (!_editing)
                RunPreviewSim();
        }

        void SimulateIfNeeded()
        {
            if (_logicDirty || _samples.Count == 0)
                RunPreviewSim();
            else
                ApplyWorld();
        }

        void RunPreviewSim()
        {
            if (_spellId == 0) return;
            SpellPreviewStage.CopySeeds(_seeds);
            var frames = ContentFrames();
            var next = SpellPreviewSim.Run(_spellId, Mathf.Max(1, frames + 1), _seeds);
            _samples.Clear();
            _samples.AddRange(next);
            if (next.Count > 0)
                _logicDirty = false;
            ApplyWorld();
            var marks = Piece(_timeline, "marks");
            var keys = KeysPane();
            if (marks != null && keys != null)
            {
                var px = PaneView(keys, true) / 60f;
                if (px < 1f) px = 1f;
                PlaceSimEnd(marks, px);
            }
        }

        void RecordRender(TrackKind kind)
        {
            if (!_entered || _spellId == 0) return;
            WritePresentation();
            RebuildPreview();
            if (kind == TrackKind.Spine)
            {
                ShowAt(PreviewTime(), false, SpineSpellTracks.TypeId.Value);
                ShowAt(PreviewTime(), false, SpineChangeGroup.Value);
                ShowAt(PreviewTime(), false, SpineChangeSkin.Value);
            }
            else
                ShowAt(PreviewTime(), false, TypeOf(kind));
            if (ProjectSession.IsOpen)
                ProjectSession.Save();
        }

        void WriteLogic()
        {
            var spell = ProjectSession.EnsureOwnSpell(_spellId);
            if (spell == null) return;
            var frames = ContentFrames();
            if (spell.Activation != (int)SpellActivation.Passive && frames > 0)
                spell.DurationFrames = frames;
            spell.Events.Clear();
            var launches = new List<SpellProjectileFrame>();
            var eventIndex = 0;
            spell.EndEvent = null;
            spell.InterruptEvent = null;
            spell.CooldownEvent = null;
            spell.CooldownClockTag = 0;
            spell.CooldownMatch = 0;
            spell.CooldownSteps = "";
            var cooldownFrame = 0;
            var packed = new List<KeyFrame>();
            var lane = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind != TrackKind.Skill) continue;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    var key = keys[k];
                    if (!key.End && !key.Interrupt)
                        key.Order = lane;
                    if (key.End)
                    {
                        spell.EndEvent = ToSpecial(key, SpellEventTrigger.OnEnd);
                        continue;
                    }

                    if (key.Interrupt)
                    {
                        spell.InterruptEvent = ToSpecial(key, SpellEventTrigger.OnEnd);
                        continue;
                    }

                    if (key.Cooldown)
                    {
                        if (spell.Activation == (int)SpellActivation.Passive)
                            continue;

                        var formula = (key.StepsFormula ?? "").Trim();
                        spell.CooldownSteps = formula;
                        if (int.TryParse(formula, out var literal) && literal >= 0)
                            cooldownFrame = literal;
                        spell.CooldownClockTag = key.ClockTag;
                        spell.CooldownMatch = key.ClockMatch;
                        spell.CooldownEvent = ToEvent(key);
                        continue;
                    }

                    packed.Add(key);
                }

                lane++;
            }

            packed.Sort((a, b) =>
            {
                var frame = a.Frame.CompareTo(b.Frame);
                if (frame != 0) return frame;
                var rank = PackRank(a).CompareTo(PackRank(b));
                if (rank != 0) return rank;
                return a.Order.CompareTo(b.Order);
            });

            for (var i = 0; i < packed.Count; i++)
            {
                var key = packed[i];
                spell.Events.Add(ToEvent(key));
                if (key.Projectile)
                {
                    var record = ProjectileLibrary.Find(key.ProjectileId);
                    launches.Add(new SpellProjectileFrame
                    {
                        SpellId = _spellId,
                        EventIndex = eventIndex,
                        ProjectileId = key.ProjectileId,
                        Motion = key.ShotMotion == SpellProjectileLaunch.Homing
                            ? SpellProjectileLaunch.Homing
                            : SpellProjectileLaunch.Linear,
                        Speed = key.ShotSpeed,
                        Distance = key.ShotDistance,
                        RadiusStart = key.ShotRadius0,
                        RadiusEnd = key.ShotRadius1,
                        DestroyOnHit = key.ShotDestroy,
                        Dodgeable = key.ShotDodge,
                        OffsetX = key.ShotX,
                        OffsetY = key.ShotY,
                        OffsetZ = key.ShotZ,
                        Pitch = key.ShotPitch,
                        Yaw = key.ShotYaw,
                        Roll = key.ShotRoll,
                        AimRelative = key.ShotAimRelative,
                        TrackDistance = key.ShotTrackDistance,
                        TrackSeconds = key.ShotTrackSeconds,
                        TrackSlot = key.ShotMotion == SpellProjectileLaunch.Homing ? key.TrackSlot : "",
                        StartSeconds = record == null ? 0f : SpellProjectileFrames.PhaseEnd(record.Start),
                        HitSeconds = record == null ? 0f : SpellProjectileFrames.PhaseEnd(record.Hit),
                        DestroySeconds = record == null ? 0f : SpellProjectileFrames.PhaseEnd(record.Destroy),
                    });
                }

                eventIndex++;
            }

            spell.CooldownFrames = cooldownFrame;
            SpellProjectileFrames.Replace(_spellId, launches);
            SaveProjectileReferences(launches);

            for (var i = 0; i < _extraEvents.Count; i++)
                spell.Events.Add(_extraEvents[i].Clone());
        }

        void SaveProjectileReferences(List<SpellProjectileFrame> launches)
        {
            var rows = new List<ResourceReferences.Binding>();
            var prefix = "spell/" + _spellId + "/shot/";
            for (var i = 0; i < launches.Count; i++)
            {
                var launch = launches[i];
                if (launch == null || launch.ProjectileId == 0)
                    continue;
                rows.Add(new ResourceReferences.Binding(
                    prefix + launch.EventIndex,
                    ResourceReferences.Projectile(launch.ProjectileId),
                    "技能 " + new SpellId(_spellId)));
            }

            ResourceReferences.ReplacePrefix(prefix, rows);
        }

        static SpellEventConfig ToEvent(KeyFrame key)
        {
            var evt = new SpellEventConfig();
            if (key.Frame <= 0)
            {
                evt.Trigger = (int)SpellEventTrigger.OnStart;
                evt.Frame = 0;
            }
            else
            {
                evt.Trigger = (int)SpellEventTrigger.Frame;
                evt.Frame = key.Frame;
            }

            evt.Match = key.Match;
            evt.IgnoreCastMask = key.LinkCast ? 0 : 1;
            evt.TargetCondition = key.Condition ?? "";
            for (var i = 0; i < key.Tags.Count; i++) evt.Tags.Add(key.Tags[i]);
            for (var i = 0; i < key.Buffs.Count; i++) evt.BuffIds.Add(key.Buffs[i]);
            evt.Kind = key.Scan
                ? (int)SpellEventKind.Scan
                : key.Projectile
                    ? (int)SpellEventKind.Projectile
                    : (int)SpellEventKind.Apply;
            evt.WriteSlot = key.Scan ? key.WriteSlot ?? "" : "";
            evt.ReadSlot = key.Scan || key.Projectile && key.ShotMotion != SpellProjectileLaunch.Homing
                ? ""
                : key.Projectile
                    ? key.TrackSlot ?? ""
                    : key.ReadSlot ?? "";
            evt.CenterSlot = key.Scan ? key.CenterSlot ?? "" : "";
            evt.ScanMode = key.ScanMode;
            evt.WriteMode = key.WriteMode;
            evt.InterruptIfEmpty = key.InterruptIfEmpty ? 1 : 0;
            evt.RangeRadius = key.ScanRadius.ToString();
            evt.AngleOffset = key.ScanAngle.ToString();
            evt.DistanceOffset = key.ScanDistance.ToString();
            evt.Order = key.Order;
            return evt;
        }

        static int PackRank(KeyFrame key)
        {
            if (key.Scan) return 0;
            if (key.Projectile) return 3;
            if (key.Frame <= 0) return 1;
            return 2;
        }

        static SpellEventConfig ToSpecial(KeyFrame key, SpellEventTrigger trigger)
        {
            var evt = ToEvent(key);
            evt.Trigger = (int)trigger;
            evt.Frame = 0;
            return evt;
        }

        static KeyFrame FromSpecial(SpellEventConfig evt, bool end)
        {
            var key = new KeyFrame
            {
                End = end,
                Interrupt = !end,
                Match = evt.Match,
                LinkCast = evt.IgnoreCastMask == 0,
                Condition = evt.TargetCondition ?? "",
            };
            key.Tags.AddRange(evt.Tags);
            key.Buffs.AddRange(evt.BuffIds);
            ReadScan(key, evt);
            return key;
        }

        static void ReadScan(KeyFrame key, SpellEventConfig evt)
        {
            key.Scan = evt.Kind == (int)SpellEventKind.Scan;
            key.WriteSlot = string.IsNullOrEmpty(evt.WriteSlot) ? "目标" : evt.WriteSlot;
            key.ReadSlot = string.IsNullOrEmpty(evt.ReadSlot) ? "目标" : evt.ReadSlot;
            key.TrackSlot = string.IsNullOrEmpty(evt.ReadSlot) ? "目标" : evt.ReadSlot;
            key.CenterSlot = evt.CenterSlot ?? "";
            key.ScanMode = evt.ScanMode;
            key.WriteMode = evt.WriteMode;
            key.InterruptIfEmpty = evt.InterruptIfEmpty != 0;
            key.ScanRadius = ParseFixed(evt.RangeRadius, (Fixed64)4);
            key.ScanAngle = ParseFixed(evt.AngleOffset, Fixed64.Zero);
            key.ScanDistance = ParseFixed(evt.DistanceOffset, Fixed64.Zero);
            key.Order = evt.Order;
        }

        static Fixed64 ParseFixed(string text, Fixed64 fallback)
        {
            return Fixed64.TryParse(text, out var value) ? value : fallback;
        }

        void WritePresentation()
        {
            var spell = ProjectSession.EnsureOwnSpell(_spellId);
            if (spell == null) return;
            spell.PresentationTracks.Clear();
            var lane = 0;
            for (var i = 0; i < _tracks.Count; i++)
            {
                var track = _tracks[i];
                var type = TypeOf(track.Kind);
                if (type == 0) continue;
                for (var k = 0; k < track.Keys.Count; k++)
                {
                    var key = track.Keys[k];
                    if (key.EffectId != 0) continue;
                    var item = new SpellPresentationTrack
                    {
                        TypeId = type,
                        StartSeconds = Mathf.Max(0f, key.StartSeconds),
                        DurationSeconds = track.Kind == TrackKind.Spine
                            ? ManagedSeconds(track, key)
                            : Mathf.Max(0.01f, ClipLengthSeconds(key, false)),
                    };
                    if (track.Kind == TrackKind.Spine)
                    {
                        if (!TrySpineConfig(key, lane, out var config))
                            continue;
                        item.Parameters = config.ToByteString();
                    }
                    else if (key.Parameters != null && key.Parameters.Length > 0)
                    {
                        item.Parameters = Google.Protobuf.ByteString.CopyFrom(key.Parameters);
                    }
                    else
                    {
                        continue;
                    }

                    spell.PresentationTracks.Add(item);
                }

                if (track.Kind == TrackKind.Spine)
                {
                    AppendSavedEffects(spell, track);
                    lane++;
                }
            }

            for (var i = 0; i < _extraTracks.Count; i++)
                spell.PresentationTracks.Add(_extraTracks[i].Clone());
        }

        void LoadTracks()
        {
            _extraEvents.Clear();
            _extraTracks.Clear();
            var spell = ProjectSession.EnsureOwnSpell(_spellId);
            if (spell == null) return;
            var skill = SkillTrack();
            for (var i = 0; i < spell.Events.Count; i++)
            {
                var evt = spell.Events[i];
                var trigger = (SpellEventTrigger)evt.Trigger;
                if (trigger != SpellEventTrigger.OnStart && trigger != SpellEventTrigger.Frame)
                {
                    _extraEvents.Add(evt.Clone());
                    continue;
                }

                var key = new KeyFrame
                {
                    Frame = trigger == SpellEventTrigger.OnStart ? 0 : evt.Frame,
                    Match = evt.Match,
                    LinkCast = evt.IgnoreCastMask == 0,
                    Condition = evt.TargetCondition ?? "",
                };
                key.Tags.AddRange(evt.Tags);
                key.Buffs.AddRange(evt.BuffIds);
                ReadScan(key, evt);
                var shot = SpellProjectileFrames.Find(_spellId, i);
                if (shot != null)
                {
                    key.Projectile = true;
                    key.ProjectileId = shot.ProjectileId;
                    key.ShotMotion = shot.Motion == SpellProjectileLaunch.Homing
                        ? SpellProjectileLaunch.Homing
                        : SpellProjectileLaunch.Linear;
                    key.ShotSpeed = shot.Speed;
                    key.ShotDistance = shot.Distance;
                    key.ShotRadius0 = shot.RadiusStart;
                    key.ShotRadius1 = shot.RadiusEnd;
                    key.ShotDestroy = shot.DestroyOnHit;
                    key.ShotDodge = shot.Dodgeable;
                    key.ShotX = shot.OffsetX;
                    key.ShotY = shot.OffsetY;
                    key.ShotZ = shot.OffsetZ;
                    key.ShotPitch = shot.Pitch;
                    key.ShotYaw = shot.Yaw;
                    key.ShotRoll = shot.Roll;
                    key.ShotAimRelative = shot.AimRelative;
                    key.ShotTrackDistance = shot.TrackDistance;
                    key.ShotTrackSeconds = shot.TrackSeconds;
                    key.TrackSlot = string.IsNullOrEmpty(shot.TrackSlot) ? "目标" : shot.TrackSlot;
                }

                skill.Keys.Add(key);
            }

            if (spell.EndEvent != null && spell.EndEvent.Trigger != 0)
                skill.Keys.Add(FromSpecial(spell.EndEvent, end: true));
            if (spell.InterruptEvent != null && spell.InterruptEvent.Trigger != 0)
                skill.Keys.Add(FromSpecial(spell.InterruptEvent, end: false));
            if (spell.CooldownEvent != null && spell.CooldownEvent.Trigger != 0)
            {
                var cooldown = FromSpecial(spell.CooldownEvent, end: false);
                cooldown.End = false;
                cooldown.Interrupt = false;
                cooldown.Cooldown = true;
                cooldown.Frame = spell.CooldownEvent.Frame;
                cooldown.StepsFormula = string.IsNullOrWhiteSpace(spell.CooldownSteps)
                    ? Mathf.Max(0, spell.CooldownFrames).ToString()
                    : spell.CooldownSteps;
                cooldown.ClockTag = spell.CooldownClockTag;
                cooldown.ClockMatch = spell.CooldownMatch == 0 ? 3 : spell.CooldownMatch;
                skill.Keys.Add(cooldown);
            }

            if (skill.Keys.Count > 1)
                PackSkillTracks();

            for (var i = 0; i < spell.PresentationTracks.Count; i++)
            {
                var source = spell.PresentationTracks[i];
                var kind = KindOf(source.TypeId);
                var row = Row(kind);
                if (row == null)
                {
                    _extraTracks.Add(source.Clone());
                    continue;
                }

                var key = new KeyFrame
                {
                    StartSeconds = source.StartSeconds,
                    DurationSeconds = source.DurationSeconds,
                    Parameters = source.Parameters == null || source.Parameters.Length == 0
                        ? Array.Empty<byte>()
                        : source.Parameters.ToByteArray(),
                };
                if (source.TypeId == SpineChangeGroup.Value || source.TypeId == SpineChangeSkin.Value)
                {
                    var skin = source.TypeId == SpineChangeSkin.Value;
                    key.EffectId = skin ? SpineEffectSkin : SpineEffectGroup;
                    if (skin)
                    {
                        key.SkinPart = ProtoString(source.Parameters, 1);
                        key.SkinName = ProtoString(source.Parameters, 2);
                    }
                    else
                    {
                        key.GroupName = ProtoString(source.Parameters, 1);
                    }
                }
                else if (kind == TrackKind.Spine && source.Parameters != null && source.Parameters.Length > 0)
                {
                    var config = SpineSpellTrackConfig.Parser.ParseFrom(source.Parameters);
                    key.Anim = config.AnimationName ?? "";
                    key.EndMode = config.Loop ? 1 : 0;
                    key.PauseAt = config.HoldFirst ? 0 : 1;
                    key.Pingpong = config.PingPong;
                    key.Speed = config.Speed > 0.0001f
                        ? config.Speed.ToString(CultureInfo.InvariantCulture)
                        : "1";
                    key.AnimStart = Mathf.Max(0f, config.ClipStart);
                    if (config.ClipEnd > key.AnimStart + 0.0001f)
                        key.DurationSeconds = (config.ClipEnd - key.AnimStart) / ClipSpeed(key.Speed);
                    var trigger = config.Trigger ?? "";
                    if (trigger.Length == 0)
                        trigger = ClipTrigger(source.Parameters);
                    if (trigger.Length > 0)
                    {
                        key.ClipSource = 1;
                        key.Trigger = trigger;
                    }
                }

                row.Keys.Add(key);
            }

            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind == TrackKind.Skill || _tracks[i].Keys.Count == 0) continue;
                KeyFrame origin = null;
                var keys = _tracks[i].Keys;
                for (var k = 0; k < keys.Count; k++)
                {
                    if (keys[k].EffectId != 0) continue;
                    origin = keys[k];
                    break;
                }

                if (origin != null)
                    PushTail(_tracks[i], origin);
            }
        }

        Track Row(TrackKind kind)
        {
            if (kind == TrackKind.Skill) return null;
            for (var i = 0; i < _tracks.Count; i++)
            {
                if (_tracks[i].Kind == kind) return _tracks[i];
            }

            return null;
        }

        static ulong TypeOf(TrackKind kind)
        {
            switch (kind)
            {
                case TrackKind.Particles: return ParticleSpellTracks.TypeId.Value;
                case TrackKind.Vfx: return VfxSpellTracks.TypeId.Value;
                case TrackKind.Spine: return SpineSpellTracks.TypeId.Value;
                case TrackKind.Animation: return AnimationSpellTracks.TypeId.Value;
                default: return 0;
            }
        }

        static TrackKind KindOf(ulong typeId)
        {
            if (typeId == ParticleSpellTracks.TypeId.Value) return TrackKind.Particles;
            if (typeId == VfxSpellTracks.TypeId.Value) return TrackKind.Vfx;
            if (typeId == SpineSpellTracks.TypeId.Value) return TrackKind.Spine;
            if (typeId == SpineChangeGroup.Value || typeId == SpineChangeSkin.Value) return TrackKind.Spine;
            if (typeId == AnimationSpellTracks.TypeId.Value) return TrackKind.Animation;
            return TrackKind.Skill;
        }

        void SaveLayout()
        {
            var archive = ProjectSession.Archive;
            if (archive == null || _spellId == 0) return;
            SpellPreviewLayout layout = null;
            for (var i = 0; i < archive.SpellPreviews.Count; i++)
            {
                if (archive.SpellPreviews[i].SpellId != _spellId) continue;
                layout = archive.SpellPreviews[i];
                break;
            }

            if (layout == null)
            {
                layout = new SpellPreviewLayout { SpellId = _spellId };
                archive.SpellPreviews.Add(layout);
            }

            layout.Actors.Clear();
            SpellPreviewStage.CopySeeds(_seeds);
            var seen = new HashSet<ulong>();
            for (var i = 0; i < _seeds.Count; i++)
            {
                var seed = _seeds[i];
                if (seed.StableId != 0 && !seen.Add(seed.StableId))
                    continue;
                var record = new SpellPreviewActorRecord
                {
                    StableId = seed.StableId,
                    X = seed.Position.x,
                    Y = seed.Position.y,
                    Z = seed.Position.z,
                };
                record.PresetId = seed.PresetId;
                var owner = CurrentOwner();
                if (owner != null && owner.Id == seed.StableId)
                    record.UnitId = owner.Id;
                record.Tags.AddRange(seed.Tags);
                record.CastTags.AddRange(seed.CastTags);
                record.Values.AddRange(seed.PreviewValues);
                record.HiddenAttributes.AddRange(seed.HiddenAttributes);
                record.TrackedAttributes.AddRange(seed.TrackedAttributes);
                layout.Actors.Add(record);
            }
        }

        void RestoreLayout()
        {
            var archive = ProjectSession.Archive;
            if (archive == null || _spellId == 0) return;
            SpellPreviewLayout layout = null;
            for (var i = 0; i < archive.SpellPreviews.Count; i++)
            {
                if (archive.SpellPreviews[i].SpellId != _spellId) continue;
                layout = archive.SpellPreviews[i];
                break;
            }

            SpellPreviewStage.ClearDummies();
            if (layout == null) return;
            var owner = CurrentOwner();
            var seen = new HashSet<ulong>();
            for (var i = 0; i < layout.Actors.Count; i++)
            {
                var record = layout.Actors[i];
                if (record.StableId != 0 && !seen.Add(record.StableId))
                    continue;
                var caster = owner != null && (record.UnitId == owner.Id || record.StableId == owner.Id);
                if (caster)
                {
                    var actor = SpellPreviewStage.CasterActor();
                    if (actor != null && actor.StableId == owner.Id)
                        ApplyPreviewRecord(actor, record, true);
                    continue;
                }

                var dummy = SpellPreviewStage.SpawnDummy(record.StableId, new Vector3(record.X, record.Y, record.Z));
                if (dummy == null) continue;
                ApplyPreviewRecord(dummy, record, false);
            }

            var selected = SpellPreviewStage.Selected;
            if (selected != null)
                ShowUnitInspect(selected);
        }

        static void ApplyPreviewRecord(PreviewActor actor, SpellPreviewActorRecord record, bool caster)
        {
            actor.transform.position = SpellPreviewStage.Cell(new Vector3(record.X, record.Y, record.Z));
            actor.Tags.Clear();
            actor.Tags.AddRange(record.Tags);
            actor.CastTags.Clear();
            actor.CastTags.AddRange(record.CastTags);
            actor.PresetId = caster ? 0UL : record.PresetId;
            actor.InitialValues.Clear();
            for (var i = 0; i < record.Values.Count; i++)
            {
                var value = record.Values[i];
                actor.InitialValues.Add(value.Copy());
            }

            actor.HiddenAttributes.Clear();
            actor.HiddenAttributes.AddRange(record.HiddenAttributes);
            actor.TrackedAttributes.Clear();
            actor.TrackedAttributes.AddRange(record.TrackedAttributes);
            actor.RememberHome();
            actor.RememberTags();
        }

        void ToggleUnits()
        {
            if (_owners.Count == 0) return;
            var keys = new List<string>();
            var titles = new List<string>();
            for (var i = 0; i < _owners.Count; i++)
            {
                keys.Add(i.ToString());
                titles.Add(ProjectSession.UnitName(_owners[i].Id));
            }

            PanelUnitPick.Show("预览单位", keys, titles, key =>
            {
                if (!int.TryParse(key, out var index) || index < 0 || index >= _owners.Count) return;
                _owner = index;
                ShowOwner();
            });
        }

        void RefreshPreview()
        {
            ShowOwner();
            ShowScanRange();
        }

        void ShowScanRange()
        {
            if (!SkillSelected())
            {
                SpellPreviewStage.ClearScanRange();
                return;
            }

            var key = Current();
            if (!key.Scan || key.ScanMode != 1)
            {
                SpellPreviewStage.ClearScanRange();
                return;
            }

            SpellPreviewStage.ShowScanRange(
                (float)key.ScanRadius,
                (float)key.ScanAngle,
                (float)key.ScanDistance,
                key.CenterSlot);
        }

        GComponent SpineEffectRoot()
        {
            return _spineEffect;
        }

        void ShowSpineEffect(KeyFrame key)
        {
            var skin = key.EffectId == SpineEffectSkin;
            MountSpineEffect();
            Label(_inspect, "inspectKind").text = skin ? "更换皮肤" : "更换群组";
            var root = SpineEffectRoot();
            var kind = Control(root, "cEffect");
            if (kind != null)
                kind.selectedIndex = skin ? 1 : 0;
            SetText(root, "inputGroup", key.GroupName);
            SetText(root, "inputPart", key.SkinPart);
            SetText(root, "inputSkin", key.SkinName);
        }

        void BindEffectInput(string name, System.Action<string> apply)
        {
            var input = Input(SpineEffectRoot(), name);
            if (input == null || apply == null) return;
            input.onChanged.Add(() =>
            {
                if (_applying) return;
                apply(input.text ?? "");
            });
        }

        bool EditingEffect(int effectId)
        {
            if (_applying || _key < 0 || _track < 0 || _track >= _tracks.Count) return false;
            if (_tracks[_track].Kind != TrackKind.Spine) return false;
            var key = Current();
            return key != null && key.EffectId == effectId;
        }

        static void SetText(GComponent part, string name, string value)
        {
            if (part == null) return;
            var input = part.GetChild(name) as GTextInput;
            if (input != null)
                input.text = value ?? "";
        }

        static string EffectLabel(KeyFrame key)
        {
            if (key.EffectId == SpineEffectSkin)
            {
                var part = string.IsNullOrEmpty(key.SkinPart) ? "部位" : key.SkinPart;
                var skin = string.IsNullOrEmpty(key.SkinName) ? "皮肤" : key.SkinName;
                return part + " / " + skin;
            }

            return "群组 " + (string.IsNullOrEmpty(key.GroupName) ? "未命名" : key.GroupName);
        }

        void AppendPreviewEffects(SpellDefinitionData definition, Track track)
        {
            var effects = SortedEffects(track);
            for (var i = 0; i < effects.Count; i++)
            {
                var key = effects[i];
                definition.PresentationTracks.Add(new SpellPresentationTrackAuthoring
                {
                    TypeId = key.EffectId == SpineEffectSkin ? SpineChangeSkin : SpineChangeGroup,
                    StartSeconds = Mathf.Max(0f, key.StartSeconds),
                    DurationSeconds = 0,
                    Parameters = EffectPayload(key),
                });
            }
        }

        void AppendSavedEffects(SpellData spell, Track track)
        {
            var effects = SortedEffects(track);
            for (var i = 0; i < effects.Count; i++)
            {
                var key = effects[i];
                spell.PresentationTracks.Add(new SpellPresentationTrack
                {
                    TypeId = key.EffectId == SpineEffectSkin ? SpineChangeSkin.Value : SpineChangeGroup.Value,
                    StartSeconds = Mathf.Max(0f, key.StartSeconds),
                    DurationSeconds = 0,
                    Parameters = Google.Protobuf.ByteString.CopyFrom(EffectPayload(key)),
                });
            }
        }

        List<KeyFrame> SortedEffects(Track track)
        {
            var effects = new List<KeyFrame>();
            for (var i = 0; i < track.Keys.Count; i++)
            {
                if (track.Keys[i].EffectId != 0) effects.Add(track.Keys[i]);
            }

            effects.Sort((a, b) =>
            {
                var time = a.StartSeconds.CompareTo(b.StartSeconds);
                if (time != 0) return time;
                return track.Keys.IndexOf(a).CompareTo(track.Keys.IndexOf(b));
            });
            return effects;
        }

        static byte[] EffectPayload(KeyFrame key)
        {
            return key.EffectId == SpineEffectSkin
                ? ProtoStrings(key.SkinPart, key.SkinName)
                : ProtoStrings(key.GroupName);
        }

        static byte[] ProtoStrings(params string[] values)
        {
            var stream = new System.IO.MemoryStream();
            var output = new CodedOutputStream(stream);
            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i] ?? "";
                if (value.Length == 0) continue;
                output.WriteTag(WireFormat.MakeTag(i + 1, WireFormat.WireType.LengthDelimited));
                output.WriteString(value);
            }

            output.Flush();
            return stream.ToArray();
        }

        static string ProtoString(Google.Protobuf.ByteString parameters, int field)
        {
            if (parameters == null || parameters.Length == 0) return "";
            var input = parameters.CreateCodedInput();
            var found = "";
            while (true)
            {
                var tag = input.ReadTag();
                if (tag == 0) return found;
                if (WireFormat.GetTagFieldNumber(tag) == field
                    && WireFormat.GetTagWireType(tag) == WireFormat.WireType.LengthDelimited)
                    found = input.ReadString() ?? "";
                else
                    input.SkipLastField();
            }
        }
    }
}
