using System;
using FairyGUI;
using GameContentEditor;
using PackageSpell;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// ComTimeline 的滚动、刻度和进度条。技能编辑器和弹道编辑器共用这一份。
    /// 轨道、刻度、关键帧和进度区域都不能拖动滚动，只有自定义滑块滚动。
    /// </summary>
    public sealed class TimelineBoard
    {
        GComponent _root;
        GComponent _marks;
        GComponent _tracks;
        GComponent _progress;
        GComponent _scrollH;
        GComponent _scrollV;
        bool _scrollReady;
        bool _dragH;
        bool _dragV;
        bool _pan;
        bool _adjusting;
        bool _laying;
        float _hPointer;
        float _hGrip;
        float _vPointer;
        float _vGrip;
        float _panX;
        float _panY;
        float _panPosX;
        float _panPosY;
        float _scrollable;
        float _laneOrigin = -1f;
        float _progressY = -1f;

        public GList Tracks { get; private set; }

        public GComponent Keys { get; private set; }

        public GSlider Slider { get; private set; }

        public bool Adjusting
        {
            get { return _adjusting; }
        }

        public void Attach(GComponent timeline)
        {
            _root = timeline;
            if (timeline == null)
                return;
            _marks = timeline.GetChild("marks") as GComponent;
            _tracks = timeline.GetChild("tracks") as GComponent;
            _progress = timeline.GetChild("progress") as GComponent;
            Tracks = _tracks == null ? null : _tracks.GetChild("tracks") as GList;
            Keys = _tracks == null ? null : _tracks.GetChild("keys") as GComponent;
            Slider = _progress == null ? null : _progress.GetChild("progress") as GSlider;
            BindScroll();
        }

        public void Layout(
            int laneCount,
            Func<float, int> spanAt,
            Action<float> placeContent,
            Action<GComponent, float> decorateMarks,
            Action<GSlider> bindSlider)
        {
            if (_laying || _marks == null || _tracks == null || _progress == null || Keys == null)
                return;
            _laying = true;
            try
            {
                LayoutBody(laneCount, spanAt, placeContent, decorateMarks, bindSlider);
            }
            finally
            {
                _laying = false;
            }
        }

        void LayoutBody(
            int laneCount,
            Func<float, int> spanAt,
            Action<float> placeContent,
            Action<GComponent, float> decorateMarks,
            Action<GSlider> bindSlider)
        {
            BindScroll();
            ReleaseLaneRelations(_marks, _progress);
            if (_laneOrigin < 0f)
                _laneOrigin = Keys.x;
            else
                Keys.x = _laneOrigin;
            if (_progressY < 0f)
                _progressY = _progress.y;

            var kept = ScrollPerc(Keys);
            var laneX = _tracks.x + _laneOrigin;
            var laneW = Keys.width;
            _marks.SetXY(laneX, _marks.y);
            _marks.SetSize(laneW, _marks.height);
            _progress.SetXY(laneX, _progressY);
            _progress.SetSize(laneW, _progress.height);
            if (_scrollH != null)
            {
                _scrollH.SetXY(laneX, _scrollH.y);
                _scrollH.SetSize(laneW, _scrollH.height);
            }

            var contentH = laneCount == 0 ? 0f : laneCount * 40f + (laneCount - 1) * 4f;
            if (Tracks != null)
                Tracks.SetSize(Tracks.width, contentH);
            Keys.SetSize(Keys.width, Mathf.Max(contentH, 1f));

            var px = PaneView(Keys, true) / 60f;
            if (px < 1f)
                px = 1f;
            var span = spanAt == null ? 60 : spanAt(px);
            var timeline = Mathf.CeilToInt(px * span);
            if (placeContent != null)
                placeContent(px);
            var content = timeline;
            for (var i = 0; i < Keys.numChildren; i++)
            {
                var child = Keys.GetChildAt(i);
                if (child.name == "extent")
                    continue;
                content = Mathf.Max(content, Mathf.CeilToInt(child.x + child.width));
            }

            PlaceMarks(_marks, px, span);
            if (decorateMarks != null)
                decorateMarks(_marks, px);
            for (var i = 0; i < _marks.numChildren; i++)
            {
                var child = _marks.GetChildAt(i);
                if (child.name != "tick")
                    continue;
                content = Mathf.Max(content, Mathf.CeilToInt(child.x + child.width));
            }

            var markList = _marks.GetChild("marks") as GList;
            if (markList != null)
            {
                markList.visible = false;
                markList.SetSize(0f, 0f);
            }

            var extent = Keys.GetChild("extent");
            if (extent != null)
                extent.SetSize(content, Mathf.Max(contentH, Keys.height));

            if (Slider != null)
            {
                Slider.RemoveRelation(Slider.parent, RelationType.Width);
                _adjusting = true;
                Slider.SetXY(0f, 0f);
                Slider.max = span / LogicRate();
                Slider.SetSize(timeline, Slider.height);
                Slider.opaque = true;
                SnapPlayhead(Slider);
                _adjusting = false;
                if (bindSlider != null)
                    bindSlider(Slider);
            }

            Pad(_marks, content);
            Pad(_progress, content);
            _marks.EnsureBoundsCorrect();
            _tracks.EnsureBoundsCorrect();
            _progress.EnsureBoundsCorrect();
            Keys.EnsureBoundsCorrect();
            _scrollable = SharedScrollable(_marks, Keys, _progress);
            Stretch(_marks, "pad");
            Stretch(Keys, "extent");
            Stretch(_progress, "pad");
            ApplyScrollX(kept);
            if (Slider != null)
                Slider.SetXY(0f, 0f);
            UpdateScrollBars();
            Timers.inst.CallLater(RefreshScrollLater);
        }

        public static float LogicRate()
        {
            var rate = ProjectSession.LogicFrameRate;
            if (rate == 0)
                rate = ProjectSession.DefaultLogicFrameRate;
            return rate;
        }

        public static float ToPixels(float seconds, float px)
        {
            return Mathf.Max(0f, seconds) * px * LogicRate();
        }

        public static float ToSeconds(float pixels, float px)
        {
            return Mathf.Max(0f, pixels) / (px * LogicRate());
        }

        public static Vector2 LocalDelta(GComponent parent, float dx, float dy)
        {
            var origin = parent.GlobalToLocal(Vector2.zero);
            var shifted = parent.GlobalToLocal(new Vector2(dx, dy));
            return shifted - origin;
        }

        public static void FillMark(UI_ItemMark item, int frame)
        {
            if (item == null || item.m_mark0 == null)
                return;
            item.m_mark0.singleLine = true;
            item.m_mark0.autoSize = AutoSizeType.None;
            item.m_mark0.SetSize(104f, 18f);
            var seconds = frame / LogicRate();
            item.m_mark0.text = frame + " (" + seconds.ToString("0.00") + "s)";
        }

        void BindScroll()
        {
            if (_scrollReady || _root == null)
                return;
            _scrollH = _root.GetChild("scrollH") as GComponent;
            _scrollV = _root.GetChild("scrollV") as GComponent;
            if (_marks == null || _tracks == null || _progress == null || Keys == null || _scrollH == null || _scrollV == null)
                return;

            Hold(_marks);
            Hold(_tracks);
            Hold(_progress);
            Hold(Keys);
            _progress.opaque = false;
            BindGrip(_scrollH, true);
            BindGrip(_scrollV, false);
            BindPan(_root);
            BindPan(_marks);
            BindPan(_tracks);
            BindPan(_progress);
            BindPan(Keys);
            if (_root.displayObject != null)
                _root.displayObject.onMouseWheel.Add(OnMouseWheel);
            _scrollReady = true;
        }

        /// <summary>滚轮只推动垂直滚动条。</summary>
        /// <param name="context">滚轮事件。</param>
        void OnMouseWheel(EventContext context)
        {
            if (context.inputEvent == null || _tracks == null || _tracks.scrollPane == null)
                return;
            var pane = _tracks.scrollPane;
            var room = pane.contentHeight - pane.viewHeight;
            if (room <= 1f)
                return;
            pane.percY = Mathf.Clamp01(pane.percY + context.inputEvent.mouseWheelDelta * 0.08f);
            UpdateScrollBars();
            context.StopPropagation();
        }

        /// <summary>中键按住拖动时同时推动水平和垂直滚动条。</summary>
        /// <param name="host">接收拖动的区域。</param>
        void BindPan(GComponent host)
        {
            if (host == null)
                return;
            host.onTouchBegin.Add(context =>
            {
                if (context.inputEvent == null || context.inputEvent.button != 2)
                    return;
                context.CaptureTouch();
                _pan = true;
                _panX = context.inputEvent.x;
                _panY = context.inputEvent.y;
                _panPosX = Keys != null && Keys.scrollPane != null ? Keys.scrollPane.posX : 0f;
                _panPosY = _tracks != null && _tracks.scrollPane != null ? _tracks.scrollPane.posY : 0f;
            });
            host.onTouchMove.Add(context =>
            {
                if (!_pan || context.inputEvent == null)
                    return;
                var delta = LocalDelta(host, context.inputEvent.x - _panX, context.inputEvent.y - _panY);
                ApplyScrollX((_scrollable <= 0f ? 0f : (_panPosX - delta.x) / _scrollable));
                if (_tracks != null && _tracks.scrollPane != null)
                {
                    var room = _tracks.scrollPane.contentHeight - _tracks.scrollPane.viewHeight;
                    _tracks.scrollPane.percY = room <= 1f ? 0f : Mathf.Clamp01((_panPosY - delta.y) / room);
                }

                UpdateScrollBars();
            });
            host.onTouchEnd.Add(() => { _pan = false; });
        }

        static void Hold(GComponent com)
        {
            var pane = com == null ? null : com.scrollPane;
            if (pane == null)
                return;
            pane.touchEffect = false;
            pane.mouseWheelEnabled = false;
            pane.bouncebackEffect = false;
        }

        void BindGrip(GComponent bar, bool horizontal)
        {
            var grip = bar.GetChild("grip");
            if (grip == null)
                return;
            grip.onTouchBegin.Add(context =>
            {
                context.CaptureTouch();
                if (horizontal)
                {
                    _dragH = true;
                    _hPointer = context.inputEvent.x;
                    _hGrip = grip.x;
                }
                else
                {
                    _dragV = true;
                    _vPointer = context.inputEvent.y;
                    _vGrip = grip.y;
                }
            });
            grip.onTouchMove.Add(context =>
            {
                if (horizontal)
                {
                    if (!_dragH)
                        return;
                    var dx = LocalDelta(bar, context.inputEvent.x - _hPointer, 0f).x;
                    var travel = Mathf.Max(0f, bar.width - grip.width);
                    grip.x = Mathf.Clamp(_hGrip + dx, 0f, travel);
                    ApplyScrollX(travel <= 0f ? 0f : grip.x / travel);
                    return;
                }

                if (!_dragV)
                    return;
                var dy = LocalDelta(bar, 0f, context.inputEvent.y - _vPointer).y;
                var room = Mathf.Max(0f, bar.height - grip.height);
                grip.y = Mathf.Clamp(_vGrip + dy, 0f, room);
                ApplyScrollY(room <= 0f ? 0f : grip.y / room);
            });
            grip.onTouchEnd.Add(() =>
            {
                if (horizontal)
                    _dragH = false;
                else
                    _dragV = false;
            });
        }

        void ApplyScrollX(float perc)
        {
            var pos = _scrollable * Mathf.Clamp01(perc);
            SetPosX(_marks, pos);
            SetPosX(Keys, pos);
            SetPosX(_progress, pos);
        }

        void ApplyScrollY(float perc)
        {
            var pane = _tracks == null ? null : _tracks.scrollPane;
            if (pane == null)
                return;
            pane.percY = perc;
        }

        static void SetPosX(GComponent com, float pos)
        {
            var pane = com == null ? null : com.scrollPane;
            if (pane == null)
                return;
            if (Mathf.Approximately(pane.posX, pos))
                pane.posX = pos > 0f ? pos - 1f : pos + 1f;
            pane.posX = pos;
        }

        void UpdateScrollBars()
        {
            if (_scrollH != null && Keys != null && Keys.scrollPane != null)
            {
                var pane = Keys.scrollPane;
                LayoutGrip(_scrollH, pane.viewWidth, pane.contentWidth, true, pane.percX);
            }

            if (_scrollV != null && _tracks != null && _tracks.scrollPane != null)
            {
                var pane = _tracks.scrollPane;
                LayoutGrip(_scrollV, pane.viewHeight, pane.contentHeight, false, pane.percY);
            }
        }

        void LayoutGrip(GComponent bar, float viewSize, float content, bool horizontal, float perc)
        {
            var grip = bar.GetChild("grip");
            var show = content > viewSize + 1f;
            bar.visible = show;
            if (!show || grip == null)
                return;

            var span = horizontal ? bar.width : bar.height;
            var size = Mathf.Clamp(span * (viewSize / content), 28f, span);
            var travel = Mathf.Max(0f, span - size);
            if (horizontal)
            {
                grip.width = size;
                if (!_dragH)
                    grip.x = travel * perc;
            }
            else
            {
                grip.height = size;
                if (!_dragV)
                    grip.y = travel * perc;
            }
        }

        void RefreshScrollLater(object param)
        {
            UpdateScrollBars();
        }

        static void ReleaseLaneRelations(GComponent marks, GComponent progress)
        {
            DropStretch(marks);
            DropStretch(progress);
        }

        static void DropStretch(GComponent com)
        {
            if (com == null || com.parent == null)
                return;
            com.RemoveRelation(com.parent, RelationType.RightExt_Right);
            com.RemoveRelation(com.parent, RelationType.Width);
        }

        static void SnapPlayhead(GSlider slider)
        {
            var bar = slider.GetChild("bar");
            if (bar == null)
                return;
            var edge = bar.x + bar.width;
            var grip = slider.GetChild("grip");
            if (grip != null)
                grip.x = edge - grip.width * 0.5f;
            var line = slider.GetChild("n3");
            if (line != null)
                line.x = edge - line.width * 0.5f;
        }

        static void PlaceMarks(GComponent marks, float px, int span)
        {
            for (var i = marks.numChildren - 1; i >= 0; i--)
            {
                var child = marks.GetChildAt(i);
                if (child.name == "tick")
                    child.Dispose();
            }

            const int step = 12;
            for (var frame = 0; frame <= span; frame += step)
            {
                var item = UI_ItemMark.CreateInstance();
                item.name = "tick";
                item.touchable = false;
                item.SetXY(frame * px, 0f);
                FillMark(item, frame);
                marks.AddChild(item);
            }
        }

        static void Pad(GComponent host, float width)
        {
            var pad = host.GetChild("pad");
            if (pad == null)
            {
                var graph = new GGraph();
                graph.name = "pad";
                graph.touchable = false;
                host.AddChild(graph);
                pad = graph;
            }

            pad.SetXY(0f, 0f);
            pad.SetSize(width, 1f);
        }

        static float ScrollPerc(GComponent keys)
        {
            var pane = keys == null ? null : keys.scrollPane;
            if (pane == null || pane.contentWidth <= pane.viewWidth + 1f)
                return 0f;
            return pane.percX;
        }

        static float SharedScrollable(GComponent marks, GComponent keys, GComponent progress)
        {
            return Mathf.Max(Scrollable(marks), Mathf.Max(Scrollable(keys), Scrollable(progress)));
        }

        static float Scrollable(GComponent com)
        {
            var pane = com == null ? null : com.scrollPane;
            if (pane == null)
                return 0f;
            return Mathf.Max(0f, pane.contentWidth - pane.viewWidth);
        }

        void Stretch(GComponent com, string spacer)
        {
            var pane = com == null ? null : com.scrollPane;
            var child = com == null ? null : com.GetChild(spacer);
            if (pane == null || child == null)
                return;
            var desired = pane.viewWidth + _scrollable;
            if (pane.contentWidth + 0.5f >= desired)
                return;
            child.SetSize(desired, Mathf.Max(child.height, 1f));
            com.EnsureBoundsCorrect();
        }

        static float PaneView(GComponent com, bool horizontal)
        {
            var pane = com == null ? null : com.scrollPane;
            if (pane == null)
                return com == null ? 0f : horizontal ? com.width : com.height;
            var size = horizontal ? pane.viewWidth : pane.viewHeight;
            return size > 1f ? size : horizontal ? com.width : com.height;
        }
    }
}
