using System.Collections.Generic;
using FairyGUI;
using GameContentEditor;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 按朝向数量画一圈扇区。和摄像机同向的画面正上方固定在圆的上方，起始偏移让扇区绕着它转。
    /// 点中一格后，在圆心改这一格的群组名和镜像。
    /// </summary>
    sealed class SpineDirectionWheel
    {
        const string SectorUrl = "ui://mov3ykknsps01";

        readonly List<GComponent> _chips = new List<GComponent>();
        GComponent _wheel;
        GGraph _disc;
        GComponent _marks;
        GObject _front;
        GObject _editor;
        GTextField _picked;
        GTextInput _input;
        GButton _mirror;
        SpineDirectionDisc _mesh;
        SpineLookSettings _settings;
        bool _editable;
        bool _filling;
        int _selected;

        public void Show(GComponent wheel, SpineLookSettings settings, bool editable)
        {
            if (wheel == null || settings == null)
                return;
            if (_wheel != wheel)
                Bind(wheel);
            _settings = settings;
            _editable = editable;
            if (_selected >= settings.Groups.Count)
                _selected = 0;
            Refresh();
        }

        public void Refresh()
        {
            if (_wheel == null || _settings == null || _disc == null)
                return;
            var count = _settings.Groups.Count;
            var center = new Vector2(_disc.width * 0.5f, _disc.height * 0.5f);
            var outer = Mathf.Min(_disc.width, _disc.height) * 0.5f - 52f;
            var inner = Mathf.Max(96f, outer * 0.58f);
            if (_mesh == null)
                _mesh = _disc.shape.graphics.GetMeshFactory<SpineDirectionDisc>();
            _mesh.Center = center;
            _mesh.Outer = outer;
            _mesh.Inner = inner;
            _mesh.Count = count;
            _mesh.OffsetDegrees = _settings.GroupOffsetDegrees;
            _mesh.Selected = count == 0 ? -1 : _selected;
            _disc.color = Color.white;
            _disc.shape.graphics.SetMeshDirty();
            if (_front != null)
            {
                _front.visible = count > 0;
                if (_front is GTextField front)
                    front.text = "正上";
                _front.SetXY(center.x - _front.width * 0.5f, center.y - outer - 22f);
            }

            if (_editor != null)
            {
                _editor.visible = count > 0;
                _editor.SetXY(center.x - _editor.width * 0.5f, center.y - _editor.height * 0.5f);
            }
            EnsureChips(count);
            var labelRadius = count > 8 ? outer + 24f : (inner + outer) * 0.5f;
            for (var index = 0; index < _chips.Count; index++)
            {
                var chip = _chips[index];
                var at = Point(center, labelRadius, SectorCenter(_settings, index));
                chip.SetXY(at.x - chip.width * 0.5f, at.y - chip.height * 0.5f);
                PaintChip(index);
            }

            FillEditor();
        }

        void Bind(GComponent wheel)
        {
            _wheel = wheel;
            _disc = wheel.GetChild("disc") as GGraph;
            _marks = wheel.GetChild("marks") as GComponent;
            _front = wheel.GetChild("front");
            _editor = wheel.GetChild("editor");
            _picked = wheel.GetChild("picked") as GTextField;
            _input = wheel.GetChild("inputGroup") as GTextInput;
            _mirror = wheel.GetChild("checkMirror") as GButton;
            if (_marks != null)
                _marks.opaque = false;
            _mesh = null;
            if (_disc != null)
                _disc.onClick.Set(OnDisc);
            if (_input != null)
                _input.onChanged.Set(OnName);
            if (_mirror != null)
                _mirror.onChanged.Set(OnMirror);
            ClearChips();
        }

        void OnDisc()
        {
            if (_disc == null || _settings == null || _mesh == null)
                return;
            var index = _mesh.IndexAt(_disc.GlobalToLocal(Stage.inst.touchPosition), _settings.GroupOffsetDegrees);
            if (index < 0)
                return;
            _selected = index;
            Refresh();
        }

        void OnName()
        {
            if (_filling || !_editable || _settings == null || _input == null)
                return;
            if (_selected < 0 || _selected >= _settings.Groups.Count)
                return;
            _settings.Groups[_selected] = _input.text ?? "";
            PaintChip(_selected);
        }

        void OnMirror()
        {
            if (_filling || !_editable || _settings == null || _mirror == null)
                return;
            if (_selected < 0 || _selected >= _settings.Groups.Count)
                return;
            while (_settings.Mirrors.Count <= _selected)
                _settings.Mirrors.Add(false);
            _settings.Mirrors[_selected] = _mirror.selected;
            PaintChip(_selected);
        }

        void Select(int index)
        {
            if (_settings == null || index < 0 || index >= _settings.Groups.Count)
                return;
            _selected = index;
            Refresh();
        }

        void EnsureChips(int count)
        {
            if (_marks == null)
                return;
            while (_chips.Count > count)
            {
                var extra = _chips[_chips.Count - 1];
                _chips.RemoveAt(_chips.Count - 1);
                extra.RemoveFromParent();
                extra.Dispose();
            }

            while (_chips.Count < count)
            {
                var chip = UIPackage.CreateObjectFromURL(SectorUrl) as GComponent;
                if (chip == null)
                    return;
                var index = _chips.Count;
                chip.onClick.Set(() => Select(index));
                _marks.AddChild(chip);
                _chips.Add(chip);
            }
        }

        void ClearChips()
        {
            for (var index = 0; index < _chips.Count; index++)
            {
                _chips[index].RemoveFromParent();
                _chips[index].Dispose();
            }

            _chips.Clear();
        }

        void PaintChip(int index)
        {
            if (index < 0 || index >= _chips.Count || _settings == null)
                return;
            var chip = _chips[index];
            var selected = index == _selected;
            if (chip.GetChild("hit") is GGraph hit)
                hit.shape.DrawRect(0, Color.clear, selected
                    ? new Color(0.77f, 0.54f, 0.23f, 0.95f)
                    : new Color(0.08f, 0.09f, 0.11f, 0.9f));
            if (chip.GetChild("title") is GTextField title)
            {
                var name = index < _settings.Groups.Count ? _settings.Groups[index] ?? "" : "";
                title.text = name.Length == 0 ? "未命名" : name;
                title.color = name.Length == 0 ? new Color(0.55f, 0.53f, 0.49f) : new Color(0.91f, 0.90f, 0.89f);
            }

            if (chip.GetChild("mirror") is GTextField mirror)
                mirror.text = index < _settings.Mirrors.Count && _settings.Mirrors[index] ? "镜像" : "";
        }

        void FillEditor()
        {
            var count = _settings == null ? 0 : _settings.Groups.Count;
            var has = count > 0 && _selected >= 0 && _selected < count;
            _filling = true;
            if (_picked != null)
                _picked.text = has ? "第 " + (_selected + 1) + " 格 · " + SlotTitle(_settings, _selected) : "";
            if (_input != null)
            {
                _input.touchable = _editable && has;
                _input.text = has ? _settings.Groups[_selected] ?? "" : "";
            }

            if (_mirror != null)
            {
                _mirror.touchable = _editable && has;
                _mirror.selected = has && _selected < _settings.Mirrors.Count && _settings.Mirrors[_selected];
            }

            _filling = false;
        }

        static string SlotTitle(SpineLookSettings settings, int index)
        {
            var center = SectorCenter(settings, index);
            if (center < 0.5f || center > 359.5f)
                return "正上方";
            return "顺时针 " + center.ToString("0.#") + "°";
        }

        static float SectorCenter(SpineLookSettings settings, int index)
        {
            var count = settings.Groups.Count;
            if (count <= 0)
                return 0f;
            var center = settings.GroupOffsetDegrees + index * (360f / count);
            center %= 360f;
            if (center < 0f)
                center += 360f;
            return center;
        }

        static Vector2 Point(Vector2 center, float radius, float degrees)
        {
            var rad = degrees * Mathf.Deg2Rad;
            return new Vector2(
                center.x + Mathf.Sin(rad) * radius,
                center.y - Mathf.Cos(rad) * radius);
        }
    }

    /// <summary>扇区网格。0° 在上方，角度顺时针增加，和朝向分组用的是同一套角度。</summary>
    public sealed class SpineDirectionDisc : IMeshFactory
    {
        static readonly Color32[] Palette =
        {
            new Color32(0x3d, 0x4a, 0x5c, 0xff),
            new Color32(0x4a, 0x43, 0x38, 0xff),
            new Color32(0x3a, 0x4e, 0x48, 0xff),
            new Color32(0x4a, 0x3d, 0x4e, 0xff),
        };

        static readonly Color32 SelectedColor = new Color32(0xc4, 0x8a, 0x3a, 0xff);
        static readonly Color32 Front = new Color32(0xe8, 0xe6, 0xe3, 0xff);

        public Vector2 Center;
        public float Outer = 160f;
        public float Inner = 96f;
        public int Count;
        public float OffsetDegrees;
        public int Selected = -1;

        public void OnPopulateMesh(VertexBuffer vb)
        {
            if (Count <= 0 || Outer <= Inner)
                return;
            var sector = 360f / Count;
            var gap = Mathf.Min(1.6f, sector * 0.12f);
            for (var index = 0; index < Count; index++)
            {
                var start = OffsetDegrees + (index - 0.5f) * sector + gap;
                var end = OffsetDegrees + (index + 0.5f) * sector - gap;
                if (end <= start)
                    continue;
                AddWedge(vb, start, end, index == Selected ? SelectedColor : Palette[index % Palette.Length]);
            }

            AddWedge(vb, -4f, 4f, Front, Outer + 2f, Outer + 14f);
        }

        public int IndexAt(Vector2 local, float offsetDegrees)
        {
            if (Count <= 0)
                return -1;
            var dx = local.x - Center.x;
            var dy = local.y - Center.y;
            var distance = Mathf.Sqrt(dx * dx + dy * dy);
            if (distance < Inner - 4f || distance > Outer + 28f)
                return -1;
            var degrees = Mathf.Atan2(dx, -dy) * Mathf.Rad2Deg - offsetDegrees;
            degrees %= 360f;
            if (degrees < 0f)
                degrees += 360f;
            var sector = 360f / Count;
            return Mathf.FloorToInt((degrees + sector * 0.5f) / sector) % Count;
        }

        void AddWedge(VertexBuffer vb, float start, float end, Color32 color)
        {
            AddWedge(vb, start, end, color, Inner, Outer);
        }

        void AddWedge(VertexBuffer vb, float start, float end, Color32 color, float inner, float outer)
        {
            var steps = Mathf.Max(1, Mathf.CeilToInt((end - start) / 6f));
            var begin = vb.currentVertCount;
            for (var step = 0; step <= steps; step++)
            {
                var degrees = Mathf.Lerp(start, end, step / (float)steps);
                var rim = Point(degrees, outer);
                var hole = Point(degrees, inner);
                vb.AddVert(new Vector3(rim.x, rim.y, 0f), color);
                vb.AddVert(new Vector3(hole.x, hole.y, 0f), color);
            }

            for (var step = 0; step < steps; step++)
            {
                var index = begin + step * 2;
                vb.AddTriangle(index, index + 2, index + 1);
                vb.AddTriangle(index + 1, index + 2, index + 3);
            }
        }

        Vector2 Point(float degrees, float radius)
        {
            var rad = degrees * Mathf.Deg2Rad;
            return new Vector2(
                Center.x + Mathf.Sin(rad) * radius,
                Center.y - Mathf.Cos(rad) * radius);
        }
    }
}
