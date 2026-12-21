using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using FairyGUI;
using FixedMathSharp;
using Google.Protobuf;
using PackageSpell;
using RebornFrame.GameData;
using RebornFrame.Spell;
using RebornFrame.Spell.Audio;
using RebornFrame.Spell.Spine;
using RebornFrame.Spell.Vfx;
using GameContentEditor;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 弹道表现。时间轴按创建、移动、命中、销毁分页。
    /// Spine 和特效轨道跟随对应拓展包，音频一直在。时间轴和 Spine 片段跟技能编辑器共用同一套控制。
    /// 预览运动数值只留在这条弹道上。木桩是追踪弹道的目标。
    /// </summary>
    public class PanelProjectile : FguiPanelBase
    {
        static readonly string[] PhaseNotes =
        {
            "创建是生成动画。这段时间不做命中判断。",
            "移动按弹道自己的飞行时间走，每帧做命中判断。时间轴播完后，循环的继续循环，暂停的停在设定的那一帧，并且跟着弹道移动。",
            "命中单位时播放这段表现。播完后如果不进入销毁，回到移动表现。",
            "销毁是弹道结束时的表现。",
        };

        GComponent _view;
        GComponent _motion;
        GComponent _phases;
        GComponent _inspect;
        GComponent _spine;
        GComponent _resource;
        TimelineBoard _board;
        readonly List<PhaseLane> _lanes = new List<PhaseLane>();
        bool _timelineLayout;

        sealed class PhaseLane
        {
            public ulong TypeId;
            public string Title;
        }
        GComboBox _comboAnim;
        GComboBox _comboTrigger;
        Controller _cPhase;
        Controller _cMotion;
        Controller _cClip;
        Controller _cClipName;
        Controller _cSpineEnd;
        Controller _cPauseAt;
        GButton _pingpong;
        ProjectileRecord _record;
        SpellPresentationTrack _selected;
        GButton _clipView;
        bool _applying;
        bool _stageBound;
        bool _fromPlayback;
        bool _sliderBound;
        bool _refreshing;
        int _flightFrame = -1;
        GTweener _play;
        bool _transportKeys;
        EventCallback1 _onTransportKey;
        readonly List<ProjectilePreview.Sample> _flight = new List<ProjectilePreview.Sample>();
        float _px = 8f;
        string _choiceKey = "";
        readonly List<SpellPreviewSim.Seed> _seeds = new List<SpellPreviewSim.Seed>();
        readonly List<SpellPreviewStage.SpineClipChoice> _animations = new List<SpellPreviewStage.SpineClipChoice>();
        readonly List<SpellPreviewStage.SpineClipChoice> _triggers = new List<SpellPreviewStage.SpineClipChoice>();

        public override void Start(object[] data)
        {
            _view = FGUIComponent;
            var id = data != null && data.Length > 0 && data[0] is ulong value ? value : 0UL;
            _record = ProjectileLibrary.Find(id);
            _motion = _view.GetChild("motion") as GComponent;
            _phases = _view.GetChild("phases") as GComponent;
            _inspect = _view.GetChild("inspect") as GComponent;
            _spine = _inspect == null ? null : _inspect.GetChild("spineInspect") as GComponent;
            _resource = _inspect == null ? null : _inspect.GetChild("resourceClip") as GComponent;
            var timeline = _view.GetChild("timeline") as GComponent;
            _board = new TimelineBoard();
            _board.Attach(timeline);
            if (timeline != null)
                timeline.onSizeChanged.Add(OnTimelineSize);
            BindTransport();
            BindTransportKeys();
            BindPreviewSlider();

            var backdrop = _view.GetChild("bg");
            if (backdrop != null)
                backdrop.visible = false;
            StylePhaseTabs();

            _cPhase = _phases == null ? null : _phases.GetController("cPhase");
            _cMotion = _motion == null ? null : _motion.GetController("cMotion");
            _cClip = _inspect == null ? null : _inspect.GetController("cClip");
            _cClipName = _spine == null ? null : _spine.GetController("cClipName");
            _cSpineEnd = _spine == null ? null : _spine.GetController("cSpineEnd");
            _cPauseAt = _spine == null ? null : _spine.GetController("cPauseAt");
            _pingpong = _spine == null ? null : _spine.GetChild("pingpong") as GButton;
            BindShell();
            BindInspect();
            if (_record == null)
            {
                FGUIPanelManager.Instance.Back();
                return;
            }

            FillMotion();
            BuildLanes();

            PlaceClips();
            FillInspect();
            SetPhaseNote();
            PanelLayer.Text(_view, "previewNote", "面板上的速度、距离和半径驱动这里的预览。木桩是追踪弹道的目标。");
            OpenStage();
            DeleteGesture.Bind(this, DeleteClip);
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, DeleteClip);
            BindTransportKeys();
        }

        public override void OnHide()
        {
            StopPlay();
            UnbindTransportKeys();
        }

        public override void OnClose()
        {
            DeleteGesture.Unbind(this);
            StopPlay();
            UnbindTransportKeys();
            SpellPreviewStage.ShowProjectiles(null);
            ProjectileSpinePreview.Clear();
            SaveActors();
            if (ProjectSession.IsOpen)
            {
                ProjectSession.Save();
            }

            if (_stageBound)
            {
                SpellPreviewStage.Changed -= OnStageChanged;
                _stageBound = false;
                SpellPreviewStage.Close();
            }
        }

        void BindShell()
        {
            Click(_motion, "btnBack", () => FGUIPanelManager.Instance.Back());
            Click(_view, "btnAddDummy", () => SpellPreviewStage.AddDummy());
            Click(_view, "btnResetCamera", () => SpellPreviewStage.ResetCamera());
            Click(_phases, "btnAddSpine", () => AddClip(SpineSpellTracks.TypeId.Value));
            Click(_phases, "btnAddVfx", () => AddClip(VfxSpellTracks.TypeId.Value));
            Click(_phases, "btnAddAudio", () => AddClip(AudioSpellTracks.TypeId.Value));
            Click(_phases, "btnDeleteClip", DeleteClip);
            if (_cPhase != null)
            {
                _cPhase.onChanged.Add(OnPhase);
            }

            if (_cMotion != null)
            {
                _cMotion.onChanged.Add(() =>
                {
                    if (_applying || _record == null)
                    {
                        return;
                    }

                    _record.Motion = _cMotion.selectedIndex == 1 ? 2 : 1;
                    ShowRadius(_motion, _record.Motion == 2);
                    ProjectSession.Save();
                    RefreshPreview();
                });
            }

            BindText(_motion, "inputName", text =>
            {
                _record.Name = text ?? "";
                PanelLayer.Text(_motion, "title", ProjectileLibrary.Title(_record));
            });
            BindFloat(_motion, "inputSpeed", value => _record.Speed = value);
            BindFloat(_motion, "inputDistance", value => _record.Distance = value);
            BindFloat(_motion, "inputTrack", value => _record.TrackDistance = value);
            BindFloat(_motion, "inputTrackTime", value => _record.TrackSeconds = value);
            BindFloat(_motion, "inputRadius0", value => _record.RadiusStart = value);
            BindFloat(_motion, "inputRadius1", value => _record.RadiusEnd = value);
            BindSigned(_motion, "inputPitch", value => _record.Pitch = value);
            BindSigned(_motion, "inputYaw", value => _record.Yaw = value);
            BindSigned(_motion, "inputRoll", value => _record.Roll = value);
            BindCheck(_motion, "aimRelative", value =>
            {
                _record.AimRelative = value;
                RefreshPreview();
            });
            BindSigned(_motion, "inputOriginX", value => _record.OriginX = value);
            BindSigned(_motion, "inputOriginY", value => _record.OriginY = value);
            BindSigned(_motion, "inputOriginZ", value => _record.OriginZ = value);
            BindCheck(_motion, "destroyHit", value =>
            {
                _record.DestroyOnHit = value;
                RefreshPreview();
            });
            BindCheck(_motion, "dodgeable", value =>
            {
                _record.Dodgeable = value;
                RefreshPreview();
            });
        }

        void BindInspect()
        {
            BindFloat(_inspect, "inputStart", value =>
            {
                if (_selected == null)
                {
                    return;
                }

                _selected.StartSeconds = value;
                MoveClipView();
            });
            BindFloat(_inspect, "inputDuration", value =>
            {
                if (_selected == null)
                {
                    return;
                }

                _selected.DurationSeconds = Mathf.Max(0.05f, value);
                AlignSpine(_selected);
                MoveClipView();
            });
            Click(_inspect, "btnData", PickSpine);
            Click(_resource, "btnPick", PickResource);
            _comboAnim = _spine == null ? null : _spine.GetChild("comboAnim") as GComboBox;
            _comboTrigger = _spine == null ? null : _spine.GetChild("comboTrigger") as GComboBox;
            if (_comboAnim != null)
            {
                HideSpineField("inputAnim");
                HideSpineField("bgAnim");
            }

            if (_comboTrigger != null)
            {
                HideSpineField("inputTrigger");
                HideSpineField("bgTrigger");
            }

            if (_cClipName != null)
            {
                _cClipName.onChanged.Add(() =>
                {
                    if (_applying) return;
                    if (_cClipName.selectedIndex == 1)
                    {
                        var chosen = _comboTrigger == null ? "" : _comboTrigger.value ?? "";
                        EditSpine(config => config.Trigger = chosen);
                    }
                    else
                    {
                        EditSpine(config => config.Trigger = "");
                    }

                    FitSelected();
                });
            }

            BindSpineText("inputAnim", (config, text) => config.AnimationName = text ?? "");
            BindSpineText("inputTrigger", (config, text) => config.Trigger = text ?? "");
            BindSpineText("inputSpeed", (config, text) =>
            {
                config.Speed = SpineClipEdit.Speed(ParseOr(text, 1f));
            });
            if (_cSpineEnd != null)
            {
                _cSpineEnd.onChanged.Add(() => EditSpine(config => config.Loop = _cSpineEnd.selectedIndex == 1));
            }

            if (_cPauseAt != null)
            {
                _cPauseAt.onChanged.Add(() => EditSpine(config => config.HoldFirst = _cPauseAt.selectedIndex == 0));
            }

            if (_pingpong != null)
            {
                _pingpong.onChanged.Add(() => EditSpine(config => config.PingPong = _pingpong.selected));
            }

            BindFloat(_resource, "inputVolume", value =>
            {
                if (_selected == null || _selected.TypeId != AudioSpellTracks.TypeId.Value)
                {
                    return;
                }

                var config = ReadAudio(_selected);
                config.Volume = value;
                _selected.Parameters = Pack(config);
            });
        }

        void FillMotion()
        {
            _applying = true;
            PanelLayer.Text(_motion, "title", ProjectileLibrary.Title(_record));
            PanelLayer.Text(_motion, "identity", new ProjectileId(_record.Id).ToString());
            SetText(Input(_motion, "inputName"), _record.Name ?? "");
            if (_cMotion != null)
            {
                _cMotion.selectedIndex = _record.Motion == 2 ? 1 : 0;
            }

            SetText(Input(_motion, "inputSpeed"), Format(_record.Speed));
            SetText(Input(_motion, "inputDistance"), Format(_record.Distance));
            SetText(Input(_motion, "inputTrack"), Format(_record.TrackDistance));
            SetText(Input(_motion, "inputTrackTime"), Format(_record.TrackSeconds));
            SetText(Input(_motion, "inputRadius0"), Format(_record.RadiusStart));
            SetText(Input(_motion, "inputRadius1"), Format(_record.RadiusEnd));
            ShowRadius(_motion, _record.Motion == 2);
            SetText(Input(_motion, "inputPitch"), Format(_record.Pitch));
            SetText(Input(_motion, "inputYaw"), Format(_record.Yaw));
            SetText(Input(_motion, "inputRoll"), Format(_record.Roll));
            SetCheck(_motion, "aimRelative", _record.AimRelative);
            SetText(Input(_motion, "inputOriginX"), Format(_record.OriginX));
            SetText(Input(_motion, "inputOriginY"), Format(_record.OriginY));
            SetText(Input(_motion, "inputOriginZ"), Format(_record.OriginZ));
            SetCheck(_motion, "destroyHit", _record.DestroyOnHit);
            SetCheck(_motion, "dodgeable", _record.Dodgeable);
            _applying = false;
        }

        void OnPhase()
        {
            if (_applying)
            {
                return;
            }

            _selected = null;
            _clipView = null;
            PlaceClips();
            FillInspect();
            SetPhaseNote();
            if (_fromPlayback)
                return;
            var frame = FrameOf(PhaseIndex(), 0f);
            if (frame >= 0)
                ShowFlight(frame);
            else
            {
                SpellPreviewStage.ShowProjectiles(null);
                ProjectileSpinePreview.Clear();
            }
        }

        void SetPhaseNote()
        {
            var index = PhaseIndex();
            var note = index >= 0 && index < PhaseNotes.Length ? PhaseNotes[index] : "";
            PanelLayer.Text(_view, "phaseNote", note);
        }

        int PhaseIndex()
        {
            if (_cPhase == null)
            {
                return 0;
            }

            return Mathf.Clamp(_cPhase.selectedIndex, 0, ProjectileRecord.PhaseCount - 1);
        }

        void OnTimelineSize()
        {
            if (_timelineLayout)
                return;
            PlaceClips();
        }

        void BuildLanes()
        {
            _lanes.Clear();
            var mask = ResourceLibrary.PluginMask();
            if ((mask & GameDataRenderPlugins.Spine) != 0)
                _lanes.Add(new PhaseLane { TypeId = SpineSpellTracks.TypeId.Value, Title = "Spine" });
            if ((mask & GameDataRenderPlugins.Vfx) != 0)
                _lanes.Add(new PhaseLane { TypeId = VfxSpellTracks.TypeId.Value, Title = "特效" });
            _lanes.Add(new PhaseLane { TypeId = AudioSpellTracks.TypeId.Value, Title = "音频" });
            SetVisible(_phases, "btnAddSpine", LaneIndex(SpineSpellTracks.TypeId.Value) >= 0);
            SetVisible(_phases, "btnAddVfx", LaneIndex(VfxSpellTracks.TypeId.Value) >= 0);
            var list = _board == null ? null : _board.Tracks;
            if (list == null)
                return;
            list.itemRenderer = RenderLane;
            list.numItems = _lanes.Count;
            list.ResizeToFit(_lanes.Count);
        }

        void RenderLane(int index, GObject obj)
        {
            var item = (UI_ItemTrack)obj;
            item.m_title.text = index >= 0 && index < _lanes.Count ? _lanes[index].Title : "";
        }

        void PlaceClips()
        {
            if (_board == null || _record == null || _timelineLayout)
                return;
            _timelineLayout = true;
            try
            {
                _board.Layout(_lanes.Count, SpanOf, PlaceClipButtons, null, null);
            }
            finally
            {
                _timelineLayout = false;
            }
        }

        int SpanOf(float px)
        {
            var span = 60;
            var phase = _record.Phase(PhaseIndex());
            var rate = TimelineBoard.LogicRate();
            for (var i = 0; i < phase.Count; i++)
            {
                var clip = phase[i];
                if (Lane(clip) < 0)
                    continue;
                var end = Mathf.CeilToInt((clip.StartSeconds + clip.DurationSeconds) * rate);
                if (end > span)
                    span = end;
            }

            if (PhaseIndex() != 1)
            {
                var covered = Mathf.CeilToInt(PhaseCovered(PhaseIndex()) * rate);
                if (covered > span)
                    span = covered;
            }

            const int step = 12;
            return ((span + step - 1) / step) * step;
        }

        void PlaceClipButtons(float px)
        {
            _px = px;
            var keys = _board.Keys;
            if (keys == null)
                return;
            for (var i = keys.numChildren - 1; i >= 0; i--)
            {
                var child = keys.GetChildAt(i);
                if (child.name == "extent")
                    continue;
                child.Dispose();
            }

            _clipView = null;
            var phase = _record.Phase(PhaseIndex());
            for (var i = 0; i < phase.Count; i++)
            {
                var clip = phase[i];
                var lane = Lane(clip);
                if (lane < 0)
                    continue;
                var button = UI_ItemClip.CreateInstance();
                button.name = clip.TypeId == SpineSpellTracks.TypeId.Value ? "clip" : "span";
                button.title = ClipTitle(clip);
                button.selected = clip == _selected;
                button.SetXY(TimelineBoard.ToPixels(clip.StartSeconds, px), lane * 44f + 6f);
                button.SetSize(Mathf.Max(8f, TimelineBoard.ToPixels(clip.DurationSeconds, px)), button.height);
                BindDrag(button, clip);
                keys.AddChild(button);
                if (clip == _selected)
                    _clipView = button;
            }
        }

        void BindDrag(GButton button, SpellPresentationTrack clip)
        {
            var originX = 0f;
            var originW = 0f;
            var originDuration = 0f;
            var originAnim = 0f;
            var pointer = 0f;
            var edge = 0;
            var moved = false;
            var spine = clip.TypeId == SpineSpellTracks.TypeId.Value;
            var earliest = 0f;
            var maxWidth = float.PositiveInfinity;
            button.onTouchBegin.Add(context =>
            {
                context.CaptureTouch();
                moved = false;
                originX = button.x;
                originW = button.width;
                originDuration = TimelineBoard.ToSeconds(originW, _px);
                pointer = context.inputEvent.x;
                edge = 0;
                earliest = 0f;
                maxWidth = float.PositiveInfinity;
                var parent = button.parent as GComponent;
                if (parent != null)
                {
                    var local = parent.GlobalToLocal(context.inputEvent.position);
                    var grip = Mathf.Min(8f, button.width * 0.25f);
                    if (local.x <= button.x + grip)
                        edge = 1;
                    else if (local.x >= button.x + button.width - grip)
                        edge = 2;
                }

                _selected = clip;
                _clipView = button;
                PlaceSelection();
                FillInspect();
                if (spine)
                {
                    var config = ReadSpine(clip);
                    originAnim = config.ClipStart;
                    var speed = SpineClipEdit.Speed(config.Speed);
                    earliest = SpineClipEdit.EarliestX(originX, originAnim, speed, _px);
                    var options = string.IsNullOrEmpty(config.Trigger) ? _animations : _triggers;
                    var id = string.IsNullOrEmpty(config.Trigger) ? config.AnimationName : config.Trigger;
                    maxWidth = SpineClipEdit.MaxWidth(SpineClipEdit.Seconds(options, id), originAnim, speed, _px);
                }
            });
            button.onTouchMove.Add(context =>
            {
                var parent = button.parent as GComponent;
                if (parent == null)
                    return;
                var dx = TimelineBoard.LocalDelta(parent, context.inputEvent.x - pointer, 0f).x;
                if (!moved && Mathf.Abs(dx) < 4f)
                    return;
                moved = true;
                if (edge == 1)
                {
                    var right = originX + originW;
                    var start = Mathf.Max(earliest, originX + dx);
                    if (right - start < 8f)
                        start = right - 8f;
                    if (start < 0f)
                        start = 0f;
                    button.x = start;
                    button.SetSize(Mathf.Max(8f, right - start), button.height);
                }
                else if (edge == 2)
                {
                    var width = Mathf.Max(8f, originW + dx);
                    if (width > maxWidth)
                        width = maxWidth;
                    button.SetSize(width, button.height);
                }
                else
                {
                    button.x = Mathf.Max(0f, originX + dx);
                }

                clip.StartSeconds = TimelineBoard.ToSeconds(button.x, _px);
                clip.DurationSeconds = Mathf.Max(TimelineBoard.ToSeconds(8f, _px), TimelineBoard.ToSeconds(button.width, _px));
                FillTimes();
            });
            button.onTouchEnd.Add(() =>
            {
                if (!moved)
                    return;
                if (spine)
                {
                    var config = ReadSpine(clip);
                    var options = string.IsNullOrEmpty(config.Trigger) ? _animations : _triggers;
                    var id = string.IsNullOrEmpty(config.Trigger) ? config.AnimationName : config.Trigger;
                    SpineClipEdit.ApplyResize(
                        edge,
                        button.x,
                        button.width,
                        _px,
                        originAnim,
                        originDuration,
                        SpineClipEdit.Seconds(options, id),
                        config.Speed,
                        out var start,
                        out var duration,
                        out var animStart);
                    clip.StartSeconds = start;
                    clip.DurationSeconds = duration;
                    config.ClipStart = animStart;
                    config.ClipEnd = animStart + duration * SpineClipEdit.Speed(config.Speed);
                    clip.Parameters = Pack(config);
                }
                else
                {
                    clip.StartSeconds = TimelineBoard.ToSeconds(button.x, _px);
                    clip.DurationSeconds = Mathf.Max(TimelineBoard.ToSeconds(8f, _px), TimelineBoard.ToSeconds(button.width, _px));
                }

                Commit();
                button.title = ClipTitle(clip);
                FillTimes();
            });
        }

        void PlaceSelection()
        {
            var keys = _board == null ? null : _board.Keys;
            if (keys == null)
                return;
            for (var i = 0; i < keys.numChildren; i++)
            {
                if (keys.GetChildAt(i) is GButton button && button.name != "extent")
                    button.selected = button == _clipView;
            }
        }

        void AddClip(ulong typeId)
        {
            if (_record == null || LaneIndex(typeId) < 0)
                return;

            var clip = new SpellPresentationTrack
            {
                TypeId = typeId,
                StartSeconds = Playhead(),
                DurationSeconds = 0.5f,
            };
            if (typeId == SpineSpellTracks.TypeId.Value)
            {
                clip.Parameters = Pack(new SpineSpellTrackConfig { Speed = 1f, ClipEnd = 0.5f });
            }
            else if (typeId == AudioSpellTracks.TypeId.Value)
            {
                clip.Parameters = Pack(new AudioSpellTrackConfig { Volume = 1f, Spatial = true });
            }
            else
            {
                clip.Parameters = Pack(new VfxSpellTrackConfig());
            }

            _record.Phase(PhaseIndex()).Add(clip);
            _selected = clip;
            PlaceClips();
            FillInspect();
            Commit();
        }

        void DeleteClip()
        {
            if (_record == null || _selected == null)
            {
                return;
            }

            _record.Phase(PhaseIndex()).Remove(_selected);
            _selected = null;
            _clipView = null;
            PlaceClips();
            FillInspect();
            Commit();
        }

        float Playhead()
        {
            var slider = _board == null ? null : _board.Slider;
            if (slider == null)
                return 0f;
            return Mathf.Max(0f, (float)slider.value);
        }

        void FillInspect()
        {
            _applying = true;
            var spine = _selected != null && _selected.TypeId == SpineSpellTracks.TypeId.Value;
            var vfx = _selected != null && _selected.TypeId == VfxSpellTracks.TypeId.Value;
            var audio = _selected != null && _selected.TypeId == AudioSpellTracks.TypeId.Value;
            if (_cClip != null)
                _cClip.selectedIndex = _selected == null ? 0 : spine ? 1 : 2;
            PanelLayer.Text(_inspect, "kind", spine ? "Spine" : vfx ? "特效" : audio ? "音频" : "");
            FillTimes();
            if (spine)
            {
                var config = ReadSpine(_selected);
                if (_cClipName != null)
                {
                    _cClipName.selectedIndex = string.IsNullOrEmpty(config.Trigger) ? 0 : 1;
                }

                SetText(Input(_spine, "inputAnim"), config.AnimationName ?? "");
                SetText(Input(_spine, "inputTrigger"), config.Trigger ?? "");
                SetText(Input(_spine, "inputSpeed"), Format(config.Speed > 0.0001f ? config.Speed : 1f));
                if (_cSpineEnd != null)
                {
                    _cSpineEnd.selectedIndex = config.Loop ? 1 : 0;
                }

                if (_cPauseAt != null)
                {
                    _cPauseAt.selectedIndex = config.HoldFirst ? 0 : 1;
                }

                if (_pingpong != null)
                {
                    _pingpong.selected = config.PingPong;
                }

                PanelLayer.Text(_inspect, "valueData", config.DataKey ?? "");
                LoadSpineChoices(config.DataKey);
                var named = !string.IsNullOrEmpty(config.DataKey);
                SpineClipEdit.Fill(_comboAnim, _animations, config.AnimationName, "选择动画",
                    named ? "这份 Spine 没有动画" : "先选择 Spine", () => _applying, value =>
                    {
                        EditSpine(item =>
                        {
                            item.AnimationName = value ?? "";
                            item.Trigger = "";
                        });
                        FitSelected();
                    });
                SpineClipEdit.Fill(_comboTrigger, _triggers, config.Trigger, "选择触发器",
                    named ? "这份 Spine 没有触发器" : "先选择 Spine", () => _applying, value =>
                    {
                        EditSpine(item => item.Trigger = value ?? "");
                        FitSelected();
                    });
            }

            if (vfx)
            {
                PanelLayer.Text(_resource, "valueKey", ReadVfx(_selected).PrefabKey ?? "");
            }

            if (audio)
            {
                var config = ReadAudio(_selected);
                PanelLayer.Text(_resource, "valueKey", config.ClipKey ?? "");
                SetText(Input(_resource, "inputVolume"), Format(config.Volume));
            }

            SetVisible(_resource, "labelVolume", audio);
            SetVisible(_resource, "bgVolume", audio);
            SetVisible(_resource, "inputVolume", audio);
            _applying = false;
        }

        void FillTimes()
        {
            var was = _applying;
            _applying = true;
            SetText(Input(_inspect, "inputStart"), _selected == null ? "" : Format(_selected.StartSeconds));
            SetText(Input(_inspect, "inputDuration"), _selected == null ? "" : Format(_selected.DurationSeconds));
            _applying = was;
        }

        void MoveClipView()
        {
            if (_clipView == null || _selected == null)
            {
                return;
            }

            _clipView.SetXY(TimelineBoard.ToPixels(_selected.StartSeconds, _px), _clipView.y);
            _clipView.SetSize(Mathf.Max(8f, TimelineBoard.ToPixels(_selected.DurationSeconds, _px)), _clipView.height);
            _clipView.title = ClipTitle(_selected);
        }

        void PickSpine()
        {
            if (_selected == null)
            {
                return;
            }

            Pick(asset => ResourceLibrary.IsSpine(asset.Kind), key =>
            {
                EditSpine(config => config.DataKey = key);
                LoadSpineChoices(key, true);
                FitSelected();
                FillInspect();
            });
        }

        void PickResource()
        {
            if (_selected == null)
            {
                return;
            }

            var audio = _selected.TypeId == AudioSpellTracks.TypeId.Value;
            Pick(asset => audio
                    ? ResourceLibrary.IsAudio(asset.Kind)
                    : ResourceLibrary.IsParticles(asset.Kind)
                      || (asset.Kind ?? "").IndexOf("vfx", StringComparison.OrdinalIgnoreCase) >= 0,
                key =>
                {
                    if (audio)
                    {
                        var config = ReadAudio(_selected);
                        config.ClipKey = key;
                        _selected.Parameters = Pack(config);
                    }
                    else
                    {
                        var config = ReadVfx(_selected);
                        config.PrefabKey = key;
                        _selected.Parameters = Pack(config);
                    }

                    FillInspect();
                    if (_clipView != null)
                    {
                        _clipView.title = ClipTitle(_selected);
                    }

                    Commit();
                });
        }

        void Pick(Func<ResourceAsset, bool> match, Action<string> apply)
        {
            var labels = new List<string>();
            var keys = new List<string>();
            var assets = ResourceLibrary.List();
            for (var i = 0; i < assets.Count; i++)
            {
                var asset = assets[i];
                if (asset == null || string.IsNullOrEmpty(asset.Key) || !match(asset))
                {
                    continue;
                }

                keys.Add(asset.Key);
                var name = string.IsNullOrEmpty(asset.Name) ? asset.Key : asset.Name;
                labels.Add(name + "    " + asset.Key);
            }

            if (labels.Count == 0)
            {
                Debug.LogWarning("没有可选资源。");
                return;
            }

            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "选择资源",
                Items = labels,
                OnPick = chosen =>
                {
                    var index = labels.IndexOf(chosen);
                    if (index >= 0 && apply != null)
                    {
                        apply(keys[index]);
                    }
                },
            });
        }

        void EditSpine(Action<SpineSpellTrackConfig> edit)
        {
            if (_applying || _selected == null || edit == null)
            {
                return;
            }

            var config = ReadSpine(_selected);
            edit(config);
            _selected.Parameters = Pack(config);
            PanelLayer.Text(_inspect, "valueData", config.DataKey ?? "");
            if (_clipView != null)
            {
                _clipView.title = ClipTitle(_selected);
            }

            Commit();
        }

        void Commit()
        {
            if (_record == null)
            {
                return;
            }

            AlignSpine(_selected);
            ProjectileLibrary.SyncClipReferences(_record);
            if (ProjectSession.IsOpen)
            {
                ProjectSession.Save();
            }

            RefreshPreview();
        }

        void OpenStage()
        {
            var hit = _view.GetChild("previewHit");
            if (hit != null)
            {
                hit.alpha = 0f;
                hit.visible = true;
                hit.touchable = true;
            }

            SpellPreviewStage.SetPlacement(true);
            SpellPreviewStage.Open(hit, null);
            SpellPreviewStage.ClearDummies();
            RestoreActors();
            SpellPreviewStage.Changed += OnStageChanged;
            _stageBound = true;
            RefreshPreview();
        }

        void OnStageChanged()
        {
            if (_record == null)
            {
                return;
            }

            SaveActors();
            if (ProjectSession.IsOpen)
            {
                ProjectSession.Save();
            }

            RefreshPreview();
        }

        void RefreshPreview()
        {
            if (_refreshing || _record == null || !_stageBound)
                return;
            _refreshing = true;
            try
            {
                StopPlay();
                var phase = _flightFrame >= 0 && _flightFrame < _flight.Count ? _flight[_flightFrame].Phase : PhaseIndex();
                var time = _flightFrame >= 0 && _flightFrame < _flight.Count ? _flight[_flightFrame].PhaseTime : 0f;
                SpellPreviewStage.CopySeeds(_seeds);
                var source = 0UL;
                var caster = SpellPreviewStage.CasterActor();
                if (caster != null)
                    source = caster.StableId;
                ProjectilePreview.Run(LaunchOf(), _seeds, source, _flight);
                if (!_timelineLayout)
                    PlaceClips();
                var frame = FrameOf(phase, time);
                ShowFlight(frame >= 0 ? frame : 0);
            }
            finally
            {
                _refreshing = false;
            }
        }

        SpellProjectileLaunch LaunchOf()
        {
            return new SpellProjectileLaunch
            {
                ProjectileId = _record.Id,
                Motion = _record.Motion == 2 ? SpellProjectileLaunch.Homing : SpellProjectileLaunch.Linear,
                Speed = (Fixed64)_record.Speed,
                Distance = (Fixed64)_record.Distance,
                RadiusStart = (Fixed64)_record.RadiusStart,
                RadiusEnd = (Fixed64)_record.RadiusEnd,
                TrackDistance = (Fixed64)_record.TrackDistance,
                TrackSeconds = _record.TrackSeconds,
                DestroyOnHit = _record.DestroyOnHit,
                Dodgeable = _record.Dodgeable,
                OffsetX = (Fixed64)_record.OriginX,
                OffsetY = (Fixed64)_record.OriginY,
                OffsetZ = (Fixed64)_record.OriginZ,
                Pitch = (Fixed64)_record.Pitch,
                Yaw = (Fixed64)_record.Yaw,
                Roll = (Fixed64)_record.Roll,
                AimRelative = _record.AimRelative,
                WorldOffset = true,
                StartSeconds = SpellProjectileFrames.PhaseEnd(_record.Start),
                HitSeconds = SpellProjectileFrames.PhaseEnd(_record.Hit),
                DestroySeconds = SpellProjectileFrames.PhaseEnd(_record.Destroy),
            };
        }

        float PhaseCovered(int phase)
        {
            var seconds = 0f;
            var found = false;
            for (var i = 0; i < _flight.Count; i++)
            {
                if (_flight[i].Phase != phase)
                    continue;
                found = true;
                if (_flight[i].PhaseTime > seconds)
                    seconds = _flight[i].PhaseTime;
            }

            if (!found)
                return 0f;
            return seconds + 1f / TimelineBoard.LogicRate();
        }

        int FrameOf(int phase, float time)
        {
            var best = -1;
            var bestDist = 0f;
            for (var i = 0; i < _flight.Count; i++)
            {
                if (_flight[i].Phase != phase)
                    continue;
                var dist = Mathf.Abs(_flight[i].PhaseTime - time);
                if (best >= 0 && dist >= bestDist)
                    continue;
                best = i;
                bestDist = dist;
            }

            return best;
        }

        void ShowFlight(int index)
        {
            if (_flight.Count == 0)
            {
                _flightFrame = -1;
                SpellPreviewStage.ShowProjectiles(null);
                ProjectileSpinePreview.Clear();
                return;
            }

            if (index < 0)
                index = 0;
            if (index >= _flight.Count)
                index = _flight.Count - 1;
            _flightFrame = index;
            var sample = _flight[index];
            if (_cPhase != null && _cPhase.selectedIndex != sample.Phase)
            {
                _fromPlayback = true;
                _cPhase.selectedIndex = sample.Phase;
                _fromPlayback = false;
            }

            var slider = _board == null ? null : _board.Slider;
            if (slider != null)
            {
                var shown = sample.PhaseTime;
                if (sample.Phase == 1 && shown > (float)slider.max)
                    shown = (float)slider.max;
                _fromPlayback = true;
                slider.value = shown;
                _fromPlayback = false;
            }

            PresentSpine(sample);
        }

        void PresentSpine(ProjectilePreview.Sample sample)
        {
            SpellPreviewStage.ShowProjectiles(null);
            if (sample == null || sample.Shots.Count == 0 || _record == null)
            {
                ProjectileSpinePreview.Clear();
                return;
            }

            var shot = sample.Shots[0];
            var forward = shot.Facing.sqrMagnitude > 0.0001f ? shot.Facing : Vector3.forward;
            ProjectileSpinePreview.Show(
                shot.Position,
                forward,
                _record.Phase(sample.Phase),
                sample.PhaseTime,
                _play != null,
                sample.Phase);
        }

        void BindSigned(GComponent view, string name, Action<float> apply)
        {
            var input = Input(view, name);
            if (input == null)
                return;
            input.onChanged.Add(() =>
            {
                if (_applying || _record == null)
                    return;
                if (!float.TryParse(input.text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                    return;
                apply(value);
                Commit();
            });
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
            var timeline = _view == null ? null : _view.GetChild("timeline") as GComponent;
            var bar = timeline == null ? null : timeline.GetChild("transport") as GComponent;
            if (bar == null)
                return;
            BindTransportButton(bar, "btnFirst", () => SeekFrame(0));
            BindTransportButton(bar, "btnPrev", () => StepFrame(-1));
            BindTransportButton(bar, "btnPlay", TogglePlay);
            BindTransportButton(bar, "btnNext", () => StepFrame(1));
            BindTransportButton(bar, "btnLast", () => SeekFrame(_flight.Count - 1));
        }

        static void BindTransportButton(GComponent bar, string name, EventCallback0 action)
        {
            var button = bar.GetChild(name) as GButton;
            if (button == null || action == null)
                return;
            button.focusable = false;
            button.onClick.Set(action);
        }

        void BindPreviewSlider()
        {
            var slider = _board == null ? null : _board.Slider;
            if (slider == null || _sliderBound)
                return;
            _sliderBound = true;
            slider.onChanged.Add(() =>
            {
                if (!_stageBound || _fromPlayback || _refreshing || _applying || _board.Adjusting)
                    return;
                if (_flight.Count == 0)
                    RefreshPreview();
                var frame = FrameOf(PhaseIndex(), (float)slider.value);
                if (frame >= 0)
                    ShowFlight(frame);
            });
        }

        void SeekFrame(int index)
        {
            StopPlay();
            if (_flight.Count == 0)
                RefreshPreview();
            ShowFlight(index);
        }

        void StepFrame(int delta)
        {
            StopPlay();
            if (_flight.Count == 0)
                RefreshPreview();
            var index = _flightFrame < 0 ? 0 : _flightFrame + delta;
            ShowFlight(index);
        }

        void TogglePlay()
        {
            if (_play != null)
            {
                StopPlay();
                return;
            }

            if (_flight.Count == 0)
                RefreshPreview();
            if (_flight.Count < 2)
                return;
            var start = _flightFrame < 0 ? 0 : _flightFrame;
            if (start >= _flight.Count - 1)
                start = 0;
            var frames = _flight.Count - 1 - start;
            var duration = frames / TimelineBoard.LogicRate();
            if (duration < 0.01f)
                return;
            var origin = start;
            _play = GTween.ToDouble(origin, _flight.Count - 1, duration)
                .SetEase(EaseType.Linear)
                .OnUpdate(tweener => ShowFlight(Mathf.RoundToInt((float)tweener.value.d)))
                .OnComplete(() =>
                {
                    _play = null;
                    ShowPlayIcon(false);
                });
            ShowPlayIcon(true);
        }

        void StopPlay()
        {
            if (_play == null)
            {
                ShowPlayIcon(false);
                return;
            }

            var tween = _play;
            _play = null;
            tween.Kill(false);
            ShowPlayIcon(false);
        }

        void ShowPlayIcon(bool playing)
        {
            var timeline = _view == null ? null : _view.GetChild("timeline") as GComponent;
            var bar = timeline == null ? null : timeline.GetChild("transport") as GComponent;
            var button = bar == null ? null : bar.GetChild("btnPlay") as GComponent;
            var state = button == null ? null : button.GetController("cState");
            if (state != null)
                state.selectedIndex = playing ? 1 : 0;
        }

        void SaveActors()
        {
            if (_record == null)
            {
                return;
            }

            _record.Actors.Clear();
            SpellPreviewStage.CopySeeds(_seeds);
            var caster = SpellPreviewStage.CasterActor();
            var casterId = caster == null ? 0UL : caster.StableId;
            var seen = new HashSet<ulong>();
            for (var i = 0; i < _seeds.Count; i++)
            {
                var seed = _seeds[i];
                if (casterId != 0 && seed.StableId == casterId)
                {
                    continue;
                }

                if (seed.StableId != 0 && !seen.Add(seed.StableId))
                {
                    continue;
                }

                var actor = new SpellPreviewActorRecord
                {
                    StableId = seed.StableId,
                    PresetId = seed.PresetId,
                    X = seed.Position.x,
                    Y = seed.Position.y,
                    Z = seed.Position.z,
                };
                actor.Tags.AddRange(seed.Tags);
                actor.CastTags.AddRange(seed.CastTags);
                actor.Values.AddRange(seed.PreviewValues);
                actor.HiddenAttributes.AddRange(seed.HiddenAttributes);
                actor.TrackedAttributes.AddRange(seed.TrackedAttributes);
                _record.Actors.Add(actor);
            }
        }

        void RestoreActors()
        {
            if (_record == null)
            {
                return;
            }

            var seen = new HashSet<ulong>();
            for (var i = 0; i < _record.Actors.Count; i++)
            {
                var record = _record.Actors[i];
                if (record.StableId != 0 && !seen.Add(record.StableId))
                {
                    continue;
                }

                var dummy = SpellPreviewStage.SpawnDummy(record.StableId, new Vector3(record.X, record.Y, record.Z));
                if (dummy == null)
                {
                    continue;
                }

                dummy.transform.position = SpellPreviewStage.Cell(new Vector3(record.X, record.Y, record.Z));
                dummy.Tags.Clear();
                dummy.Tags.AddRange(record.Tags);
                dummy.CastTags.Clear();
                dummy.CastTags.AddRange(record.CastTags);
                dummy.PresetId = record.PresetId;
                dummy.InitialValues.Clear();
                for (var v = 0; v < record.Values.Count; v++)
                {
                    dummy.InitialValues.Add(record.Values[v].Copy());
                }

                dummy.HiddenAttributes.Clear();
                dummy.HiddenAttributes.AddRange(record.HiddenAttributes);
                dummy.TrackedAttributes.Clear();
                dummy.TrackedAttributes.AddRange(record.TrackedAttributes);
                dummy.RememberHome();
                dummy.RememberTags();
            }
        }

        int Lane(SpellPresentationTrack clip)
        {
            return clip == null ? -1 : LaneIndex(clip.TypeId);
        }

        int LaneIndex(ulong typeId)
        {
            for (var i = 0; i < _lanes.Count; i++)
            {
                if (_lanes[i].TypeId == typeId)
                    return i;
            }

            return -1;
        }

        void FitSelected()
        {
            if (_applying || _selected == null || _selected.TypeId != SpineSpellTracks.TypeId.Value)
                return;
            var config = ReadSpine(_selected);
            var byTrigger = !string.IsNullOrEmpty(config.Trigger);
            var options = byTrigger ? _triggers : _animations;
            var id = byTrigger ? config.Trigger : config.AnimationName;
            if (!SpineClipEdit.TryDuration(options, id, config.Speed, out var duration))
                return;
            _selected.DurationSeconds = duration;
            config.ClipStart = 0f;
            config.ClipEnd = duration * SpineClipEdit.Speed(config.Speed);
            _selected.Parameters = Pack(config);
            PlaceClips();
            FillTimes();
            if (_clipView != null)
                _clipView.title = ClipTitle(_selected);
            Commit();
        }

        static string ClipTitle(SpellPresentationTrack clip)
        {
            var name = "";
            if (clip.TypeId == SpineSpellTracks.TypeId.Value)
            {
                var config = ReadSpine(clip);
                name = string.IsNullOrEmpty(config.Trigger) ? config.AnimationName : config.Trigger;
                if (string.IsNullOrEmpty(name))
                    name = "Spine";
            }
            else if (clip.TypeId == VfxSpellTracks.TypeId.Value)
            {
                name = ReadVfx(clip).PrefabKey;
                if (string.IsNullOrEmpty(name))
                    name = "特效";
            }
            else
            {
                name = ReadAudio(clip).ClipKey;
                if (string.IsNullOrEmpty(name))
                    name = "音频";
            }

            return name + "  " + Format(clip.DurationSeconds) + " 秒";
        }

        static void AlignSpine(SpellPresentationTrack clip)
        {
            if (clip == null || clip.TypeId != SpineSpellTracks.TypeId.Value)
            {
                return;
            }

            var config = ReadSpine(clip);
            var speed = config.Speed > 0.0001f ? config.Speed : 1f;
            config.ClipEnd = Mathf.Max(0f, config.ClipStart) + Mathf.Max(0.01f, clip.DurationSeconds) * speed;
            clip.Parameters = Pack(config);
        }

        static ByteString Pack(Google.Protobuf.IMessage message)
        {
            return Google.Protobuf.ByteString.CopyFrom(Google.Protobuf.MessageExtensions.ToByteArray(message));
        }

        static SpineSpellTrackConfig ReadSpine(SpellPresentationTrack clip)
        {
            try
            {
                if (clip.Parameters != null && clip.Parameters.Length > 0)
                {
                    return SpineSpellTrackConfig.Parser.ParseFrom(clip.Parameters);
                }
            }
            catch (Exception)
            {
            }

            return new SpineSpellTrackConfig { Speed = 1f };
        }

        static VfxSpellTrackConfig ReadVfx(SpellPresentationTrack clip)
        {
            try
            {
                if (clip.Parameters != null && clip.Parameters.Length > 0)
                {
                    return VfxSpellTrackConfig.Parser.ParseFrom(clip.Parameters);
                }
            }
            catch (Exception)
            {
            }

            return new VfxSpellTrackConfig();
        }

        static AudioSpellTrackConfig ReadAudio(SpellPresentationTrack clip)
        {
            try
            {
                if (clip.Parameters != null && clip.Parameters.Length > 0)
                {
                    return AudioSpellTrackConfig.Parser.ParseFrom(clip.Parameters);
                }
            }
            catch (Exception)
            {
            }

            return new AudioSpellTrackConfig { Volume = 1f, Spatial = true };
        }

        void BindSpineText(string name, Action<SpineSpellTrackConfig, string> apply)
        {
            var input = Input(_spine, name);
            if (input == null)
            {
                return;
            }

            input.onChanged.Add(() =>
            {
                EditSpine(config => apply(config, input.text));
                FitSelected();
            });
        }

        void BindText(GComponent view, string name, Action<string> apply)
        {
            var input = Input(view, name);
            if (input == null)
            {
                return;
            }

            input.onChanged.Add(() =>
            {
                if (_applying || _record == null)
                {
                    return;
                }

                apply(input.text);
                if (ProjectSession.IsOpen)
                {
                    ProjectSession.Save();
                }
            });
        }

        void BindFloat(GComponent view, string name, Action<float> apply)
        {
            var input = Input(view, name);
            if (input == null)
            {
                return;
            }

            input.onChanged.Add(() =>
            {
                if (_applying || _record == null || !TryFloat(input.text, out var value))
                {
                    return;
                }

                apply(value);
                Commit();
            });
        }

        void BindCheck(GComponent view, string name, Action<bool> apply)
        {
            var button = view == null ? null : view.GetChild(name) as GButton;
            if (button == null)
            {
                return;
            }

            button.onChanged.Add(() =>
            {
                if (_applying || _record == null)
                {
                    return;
                }

                apply(button.selected);
                if (ProjectSession.IsOpen)
                {
                    ProjectSession.Save();
                }
            });
        }

        static void Click(GComponent view, string name, EventCallback0 action)
        {
            var button = view == null ? null : view.GetChild(name) as GButton;
            if (button != null && action != null)
            {
                button.onClick.Set(action);
            }
        }

        static void SetCheck(GComponent view, string name, bool selected)
        {
            if (view != null && view.GetChild(name) is GButton button)
            {
                button.selected = selected;
            }
        }

        static void SetVisible(GComponent view, string name, bool visible)
        {
            var child = view == null ? null : view.GetChild(name);
            if (child != null)
            {
                child.visible = visible;
            }
        }

        static void ShowRadius(GComponent view, bool homing)
        {
            if (view != null && view.GetChild("labelRadius0") is GTextField label)
                label.text = homing ? "保持距离" : "起始半径";
            SetVisible(view, "labelRadius1", !homing);
            SetVisible(view, "bgRadius1", !homing);
            SetVisible(view, "inputRadius1", !homing);
            SetSize(view, "labelRadius0", homing ? 328f : 160f, 18f);
            SetSize(view, "bgRadius0", homing ? 328f : 160f, 32f);
            SetSize(view, "inputRadius0", homing ? 304f : 136f, 32f);
            SetVisible(view, "labelAim", !homing);
            SetVisible(view, "bgPitch", !homing);
            SetVisible(view, "bgYaw", !homing);
            SetVisible(view, "bgRoll", !homing);
            SetVisible(view, "inputPitch", !homing);
            SetVisible(view, "inputYaw", !homing);
            SetVisible(view, "inputRoll", !homing);
            SetVisible(view, "aimRelative", !homing);
        }

        static void SetSize(GComponent view, string name, float width, float height)
        {
            var child = view == null ? null : view.GetChild(name);
            if (child != null)
                child.SetSize(width, height);
        }

        static void SetText(GTextInput input, string value)
        {
            if (input != null && input.text != (value ?? ""))
            {
                input.text = value ?? "";
            }
        }

        static GTextInput Input(GComponent view, string name)
        {
            return view == null ? null : view.GetChild(name) as GTextInput;
        }

        static string TextOf(GComponent view, string name)
        {
            var input = Input(view, name);
            return input == null ? "" : input.text ?? "";
        }

        static bool TryFloat(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= 0f;
        }

        static float ParseOr(string text, float fallback)
        {
            return TryFloat(text, out var value) ? value : fallback;
        }

        static string Format(float value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        void StylePhaseTabs()
        {
            if (_phases == null)
                return;
            var names = new[] { "phaseStart", "phaseMove", "phaseHit", "phaseDestroy" };
            var line = new Color32(0x6a, 0x9c, 0xff, 0xff);
            var active = new Color32(0xe8, 0xe6, 0xe3, 0xff);
            var idle = new Color32(0x8d, 0x88, 0x7e, 0xff);
            for (var i = 0; i < names.Length; i++)
            {
                var button = _phases.GetChild(names[i]) as GButton;
                if (button == null || button.GetChild("ring") == null)
                    continue;
                button.GetChild("ring").visible = false;
                button.SetXY(8f + i * 72f, 0f);
                button.SetSize(72f, 36f);
                if (button.GetChild("dot") is GGraph dot)
                {
                    dot.touchable = false;
                    dot.SetXY(0f, 34f);
                    dot.SetSize(72f, 2f);
                    dot.DrawRect(72f, 2f, 0, Color.clear, line);
                }

                var title = button.GetChild("title") as GTextField;
                if (title != null)
                {
                    title.SetXY(0f, 0f);
                    title.SetSize(72f, 32f);
                    var format = title.textFormat;
                    format.size = 15;
                    format.align = AlignType.Center;
                    title.textFormat = format;
                }

                var tab = button;
                var label = title;
                void Paint()
                {
                    if (label != null)
                        label.color = tab.selected ? active : idle;
                }

                tab.onChanged.Add(Paint);
                Paint();
            }
        }

        void HideSpineField(string name)
        {
            var child = _spine == null ? null : _spine.GetChild(name);
            if (child != null)
                child.visible = false;
        }

        void LoadSpineChoices(string key, bool force = false)
        {
            key = key ?? "";
            if (!force && key == _choiceKey)
                return;
            _choiceKey = key;
            _animations.Clear();
            _triggers.Clear();
            if (key.Length == 0)
                return;
            var asset = FindSpineAsset(key);
            if (asset == null)
                return;
            SpinePreviewSetup setup = null;
            if (ResourceLibrary.TryReadSpineSetup(asset, out var text, out _) && !string.IsNullOrEmpty(text))
            {
                setup = new SpinePreviewSetup();
                setup.Read(text);
            }

            if (ResourceLibrary.TryOpenSpine(asset, out var document, out _))
                ReadAnimations(document, _animations);
            if (setup == null)
                return;
            var seconds = new Dictionary<string, float>();
            for (var i = 0; i < _animations.Count; i++)
                seconds[_animations[i].Id] = _animations[i].Seconds;
            for (var i = 0; i < setup.Triggers.Count; i++)
            {
                var trigger = setup.Triggers[i];
                if (trigger == null || string.IsNullOrEmpty(trigger.Id))
                    continue;
                var clip = setup.Clip(trigger.Id, setup.GroupId);
                var length = 0f;
                if (!string.IsNullOrEmpty(clip))
                    seconds.TryGetValue(clip, out length);
                var label = string.IsNullOrEmpty(trigger.Name) ? trigger.Id : trigger.Name;
                _triggers.Add(new SpellPreviewStage.SpineClipChoice(trigger.Id, label, length));
            }
        }

        static ResourceAsset FindSpineAsset(string key)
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

        static void ReadAnimations(ResourceLibrary.SpineDocument document, List<SpellPreviewStage.SpineClipChoice> into)
        {
            if (document == null || document.Skeleton == null || document.Skeleton.Length == 0)
                return;
            try
            {
                var loader = new SpineNameLoader();
                Spine.SkeletonData data;
                if (document.Binary)
                {
                    using var stream = new MemoryStream(document.Skeleton, false);
                    data = new Spine.SkeletonBinary(loader).ReadSkeletonData(stream);
                }
                else
                {
                    using var stream = new MemoryStream(document.Skeleton, false);
                    using var reader = new StreamReader(stream);
                    data = new Spine.SkeletonJson(loader).ReadSkeletonData(reader);
                }

                if (data == null || data.Animations == null)
                    return;
                for (var i = 0; i < data.Animations.Count; i++)
                {
                    var item = data.Animations.Items[i];
                    if (item == null || string.IsNullOrEmpty(item.Name))
                        continue;
                    into.Add(new SpellPreviewStage.SpineClipChoice(item.Name, item.Name, item.Duration));
                }
            }
            catch (Exception)
            {
            }
        }

        sealed class SpineNameLoader : Spine.AttachmentLoader
        {
            public Spine.RegionAttachment NewRegionAttachment(Spine.Skin skin, string placeholder, string name, string path, Spine.Sequence sequence)
            {
                return null;
            }

            public Spine.MeshAttachment NewMeshAttachment(Spine.Skin skin, string placeholder, string name, string path, Spine.Sequence sequence)
            {
                return null;
            }

            public Spine.BoundingBoxAttachment NewBoundingBoxAttachment(Spine.Skin skin, string placeholder, string name)
            {
                return new Spine.BoundingBoxAttachment(name);
            }

            public Spine.PathAttachment NewPathAttachment(Spine.Skin skin, string placeholder, string name)
            {
                return new Spine.PathAttachment(name);
            }

            public Spine.PointAttachment NewPointAttachment(Spine.Skin skin, string placeholder, string name)
            {
                return new Spine.PointAttachment(name);
            }

            public Spine.ClippingAttachment NewClippingAttachment(Spine.Skin skin, string placeholder, string name)
            {
                return new Spine.ClippingAttachment(name);
            }
        }
    }
}
