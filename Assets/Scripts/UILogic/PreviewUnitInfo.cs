using System.Collections.Generic;
using FairyGUI;
using GameContentEditor;
using RebornFrame.Spell;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 把单位头顶的空物体换算到屏幕，挂上信息条。标签在上，这一帧的 Buff 在中，资源属性在下。
    /// </summary>
    public static class PreviewUnitInfo
    {
        const string Package = "PackageSpell";
        const string Component = "ComUnitInfo";

        static readonly Dictionary<PreviewActor, GComponent> Views = new Dictionary<PreviewActor, GComponent>();
        static readonly List<PreviewActor> Drop = new List<PreviewActor>();
        static readonly List<ulong> Ids = new List<ulong>();
        static readonly List<long> Currents = new List<long>();
        static readonly List<long> Maxes = new List<long>();
        static readonly List<string> Deltas = new List<string>();
        static readonly List<string> Leaves = new List<string>();
        static readonly List<SpellBuffSample> Buffs = new List<SpellBuffSample>();
        static readonly List<string> Slots = new List<string>();
        static readonly Color32 ActiveBuff = new Color32(0xE8, 0xE6, 0xE3, 0xFF);
        static readonly Color32 ActiveBuffDetail = new Color32(0xB0, 0xAC, 0xA6, 0xFF);
        static readonly Color32 EndedBuff = new Color32(0x8D, 0x88, 0x7E, 0xFF);
        static readonly Color32 EndedBuffDetail = new Color32(0x6E, 0x6A, 0x64, 0xFF);
        static bool _missing;
        static bool _buffMissing;
        static float _designWidth = -1f;
        static float _panelExtra;
        static float _deltaColumn = -1f;

        public static void Clear()
        {
            foreach (var pair in Views)
            {
                if (pair.Value != null)
                    pair.Value.Dispose();
            }

            Views.Clear();
        }

        public static void Follow(PreviewActor[] actors, GObject hit, Camera camera, bool editing)
        {
            var parent = hit == null ? null : hit.parent as GComponent;
            if (parent == null || camera == null)
            {
                Clear();
                return;
            }

            Drop.Clear();
            foreach (var pair in Views)
                Drop.Add(pair.Key);
            if (actors != null)
            {
                for (var i = 0; i < actors.Length; i++)
                {
                    var actor = actors[i];
                    if (actor == null || !actor.gameObject.activeInHierarchy)
                        continue;
                    Drop.Remove(actor);
                    var view = ViewOf(parent, actor);
                    if (view == null)
                        continue;
                    Fill(view, actor, editing);
                    Place(view, actor, parent, camera);
                }
            }

            for (var i = 0; i < Drop.Count; i++)
            {
                if (Views.TryGetValue(Drop[i], out var view) && view != null)
                    view.Dispose();
                Views.Remove(Drop[i]);
            }
        }

        static GComponent ViewOf(GComponent parent, PreviewActor actor)
        {
            if (Views.TryGetValue(actor, out var view) && view != null)
                return view;
            var created = UIPackage.CreateObject(Package, Component) as GComponent;
            if (created == null)
            {
                if (!_missing)
                {
                    _missing = true;
                    Debug.LogWarning("PackageSpell 里还没有 ComUnitInfo，先在 FairyGUI 发布技能包。");
                }

                return null;
            }

            created.touchable = false;
            var tags = created.GetChild("tags") as GList;
            if (tags != null)
            {
                tags.touchable = false;
                tags.layout = ListLayoutType.FlowHorizontal;
                tags.autoResizeItem = false;
            }

            var attrs = created.GetChild("attrs") as GList;
            if (attrs != null)
                attrs.touchable = false;
            var buffs = created.GetChild("buffs") as GList;
            if (buffs != null)
                buffs.touchable = false;
            parent.AddChild(created);
            Views[actor] = created;
            return created;
        }

        static void Fill(GComponent view, PreviewActor actor, bool editing)
        {
            FitWidth(view);
            CollectTags(actor, Leaves);
            CollectBuffs(actor, editing, Buffs);
            CollectResources(actor, editing, Ids, Currents, Maxes, Deltas);
            Slots.Clear();
            if (!editing)
                Slots.AddRange(actor.Slots);
            var tags = view.GetChild("tags") as GList;
            var buffs = view.GetChild("buffs") as GList;
            var attrs = view.GetChild("attrs") as GList;
            var slots = view.GetChild("slots") as GList;
            const float pad = 8f;
            var inner = Mathf.Max(40f, view.width - pad * 2f);
            if (tags != null)
            {
                tags.SetSize(inner, tags.height);
                var leaves = Leaves;
                tags.itemRenderer = (index, obj) => FillTag((GComponent)obj, leaves[index]);
                tags.numItems = leaves.Count;
                tags.ResizeToFit();
            }

            if (buffs != null)
            {
                buffs.SetSize(inner, buffs.height);
                var samples = Buffs;
                buffs.itemRenderer = (index, obj) =>
                {
                    var row = (GComponent)obj;
                    row.SetSize(buffs.width, row.height);
                    FillBuff(row, samples[index]);
                };
                buffs.numItems = samples.Count;
                buffs.ResizeToFit();
            }
            else if (!editing && actor.HasSample && !_buffMissing)
            {
                _buffMissing = true;
                Debug.LogWarning("PackageSpell 里的单位信息还没有 Buff 列表，先在 FairyGUI 发布技能包。");
            }

            if (attrs != null)
            {
                attrs.SetSize(inner, attrs.height);
                var ids = Ids;
                var currents = Currents;
                var maxes = Maxes;
                var deltas = Deltas;
                attrs.itemRenderer = (index, obj) =>
                {
                    var row = (GComponent)obj;
                    row.SetSize(attrs.width, row.height);
                    FillAttr(row, ids[index], currents[index], maxes[index], deltas[index]);
                };
                attrs.numItems = ids.Count;
                attrs.ResizeToFit();
            }

            var tagsHeight = tags == null || Leaves.Count == 0 ? 0f : tags.height;
            var buffsHeight = buffs == null || Buffs.Count == 0 ? 0f : buffs.height;
            var cursor = pad + tagsHeight;
            if (tagsHeight > 0f && (buffsHeight > 0f || Ids.Count > 0))
                cursor += 6f;
            var buffsY = cursor;
            if (buffsHeight > 0f)
                cursor += buffsHeight;
            if (buffsHeight > 0f && Ids.Count > 0)
                cursor += 6f;
            var attrsY = cursor;
            if (tags != null)
                tags.SetXY(pad, pad);
            if (buffs != null)
                buffs.SetXY(pad, buffsY);
            if (attrs != null)
                attrs.SetXY(pad, attrsY);
            var slotsY = attrsY + (attrs == null || Ids.Count == 0 ? 0f : attrs.height);
            if (Slots.Count > 0 && (tagsHeight > 0f || buffsHeight > 0f || Ids.Count > 0))
                slotsY += 6f;
            if (slots != null)
            {
                slots.SetSize(inner, slots.height);
                slots.itemRenderer = (index, obj) => FillTag((GComponent)obj, Slots[index]);
                slots.numItems = Slots.Count;
                slots.ResizeToFit();
                slots.SetXY(pad, slotsY);
            }

            var height = slotsY + (slots == null || Slots.Count == 0 ? 0f : slots.height) + pad;
            view.SetSize(view.width, Mathf.Max(pad * 2f, height));
            var bg = view.GetChild("bg");
            if (bg != null)
                bg.SetSize(view.width, view.height);
            view.visible = Leaves.Count > 0 || Buffs.Count > 0 || Ids.Count > 0 || Slots.Count > 0;
        }

        static void FillBuff(GComponent row, SpellBuffSample sample)
        {
            if (row == null)
                return;
            var title = row.GetChild("title") as GTextField;
            var detail = row.GetChild("detail") as GTextField;
            var active = sample.Alive != 0;
            if (title != null)
            {
                title.text = BuffRules.FrameTitle(sample.Id);
                title.color = active ? ActiveBuff : EndedBuff;
            }

            if (detail != null)
            {
                detail.text = BuffRules.FrameDetail(sample.Id, sample.Stacks, sample.Remain);
                detail.color = active ? ActiveBuffDetail : EndedBuffDetail;
            }
        }

        static void CollectBuffs(PreviewActor actor, bool editing, List<SpellBuffSample> into)
        {
            into.Clear();
            if (editing || !actor.HasSample)
                return;
            into.AddRange(actor.Buffs);
        }

        static void FillTag(GComponent row, string leaf)
        {
            if (row == null)
                return;
            var title = row.GetChild("title") as GTextField;
            var bg = row.GetChild("bg") as GGraph;
            if (title != null)
                title.text = leaf;
            var width = title == null ? 48f : Mathf.Max(28f, Mathf.Ceil(title.textWidth) + 16f);
            row.SetSize(width, 22f);
            if (bg != null)
                bg.SetSize(width, 22f);
            if (title != null)
            {
                title.SetXY(8f, 1f);
                title.SetSize(width - 16f, 20f);
            }
        }

        static void FillAttr(GComponent row, ulong id, long current, long max, string delta)
        {
            if (row == null)
                return;
            var title = row.GetChild("title") as GTextField;
            var track = row.GetChild("track") as GGraph;
            var fill = row.GetChild("fill") as GGraph;
            var name = ProjectSession.AttributeName(id, new AttributeId(id).LocalId);
            var resource = IsResource(id);
            var fractional = AttributeNumbers.Kind(id) == AttributeValueKind.Fixed64;
            var shown = fractional ? AttributeNumbers.FormatMilli(current) : current.ToString();
            var number = row.GetChild("value") as GTextField;
            var change = row.GetChild("delta") as GTextField;
            if (title != null)
                title.text = resource || number != null ? name : name + "  " + shown;
            if (change != null && _deltaColumn > 0f)
                change.SetSize(_deltaColumn, change.height);
            PaintDelta(change, delta);
            if (change != null)
                change.SetXY(row.width - change.width, change.y);
            var barX = track != null ? track.x : number != null ? number.x : 0f;
            var barRight = change != null ? change.x : row.width;
            var barW = Mathf.Max(0f, barRight - barX);
            if (number != null)
            {
                number.visible = !resource;
                number.text = shown;
                number.SetXY(barX, number.y);
                number.SetSize(barW, number.height);
            }

            if (track != null)
                track.visible = resource;
            if (fill != null)
                fill.visible = resource;
            if (!resource || track == null)
                return;
            var ratio = max <= 0 ? 0f : Mathf.Clamp01((float)(current / (double)max));
            track.SetSize(barW, track.height);
            if (fill != null)
            {
                fill.SetXY(track.x, track.y);
                fill.SetSize(barW * ratio, track.height);
            }
        }

        static void FitWidth(GComponent view)
        {
            if (view == null)
                return;
            if (_designWidth < 0f)
            {
                _designWidth = view.width;
                _panelExtra = MeasureDelta(view);
            }

            var width = _designWidth + _panelExtra;
            if (!Mathf.Approximately(view.width, width))
                view.SetSize(width, view.height);
        }

        static float MeasureDelta(GComponent view)
        {
            var list = view.GetChild("attrs") as GList;
            if (list == null || string.IsNullOrEmpty(list.defaultItem))
                return 0f;
            var row = UIPackage.CreateObjectFromURL(list.defaultItem) as GComponent;
            var change = row == null ? null : row.GetChild("delta") as GTextField;
            if (change == null)
            {
                row?.Dispose();
                return 0f;
            }

            var designed = change.width;
            change.autoSize = AutoSizeType.Both;
            change.text = "+888888";
            var need = Mathf.Ceil(change.textWidth) + 2f;
            if (need < 8f)
                need = 56f;
            _deltaColumn = Mathf.Max(designed, need);
            row.Dispose();
            return _deltaColumn - designed;
        }

        static void PaintDelta(GTextField change, string delta)
        {
            if (change == null)
                return;
            change.text = string.IsNullOrEmpty(delta) ? "0" : delta;
            if (change.text.StartsWith("+"))
                change.color = new Color32(0x3D, 0xB8, 0x6A, 0xFF);
            else if (change.text.StartsWith("-"))
                change.color = new Color32(0xF0, 0x61, 0x5A, 0xFF);
            else
                change.color = new Color32(0xB0, 0xAC, 0xA6, 0xFF);
        }

        static void Place(GComponent view, PreviewActor actor, GComponent parent, Camera camera)
        {
            var dummy = actor.GetComponent<PreviewDummy>();
            var world = dummy != null ? dummy.HeadPosition : actor.transform.position + Vector3.up * 1.9f;
            var screen = camera.WorldToScreenPoint(world);
            if (screen.z < 0f)
            {
                view.visible = false;
                return;
            }

            var stagePoint = StageOf(screen);
            var local = parent.GlobalToLocal(stagePoint);
            view.SetXY(local.x - view.width * 0.5f, local.y - view.height);
        }

        static Vector2 StageOf(Vector3 screen)
        {
            var stage = Stage.inst;
            var cam = StageCamera.main;
            if (stage == null || cam == null)
                return new Vector2(screen.x, Screen.height - screen.y);
            var depth = cam.WorldToScreenPoint(stage.cachedTransform.position).z;
            var world = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, depth));
            var local = stage.cachedTransform.InverseTransformPoint(world);
            return new Vector2(local.x, -local.y);
        }

        static void CollectTags(PreviewActor actor, List<string> leaves)
        {
            leaves.Clear();
            for (var i = 0; i < actor.Tags.Count; i++)
                leaves.Add(Leaf(actor.Tags[i]));
        }

        static string Leaf(ulong id)
        {
            var path = ComTagEditor.Path(id);
            if (string.IsNullOrEmpty(path))
                return id.ToString();
            var cut = path.LastIndexOf('/');
            return cut < 0 ? path : path.Substring(cut + 1);
        }

        static void CollectResources(PreviewActor actor, bool editing, List<ulong> ids, List<long> currents, List<long> maxes, List<string> deltas)
        {
            ids.Clear();
            currents.Clear();
            maxes.Clear();
            deltas.Clear();
            if (actor.Unit == null)
            {
                for (var i = 0; i < actor.InitialValues.Count; i++)
                    AddTracked(actor, ids, actor.InitialValues[i].AttributeId);
            }
            else
            {
                var presetAttributes = new List<ulong>();
                UnitCatalogs.CollectPresetAttributes(actor.Unit.PresetId, presetAttributes);
                AddTracked(actor, ids, presetAttributes);
                for (var i = 0; i < actor.InitialValues.Count; i++)
                    AddTracked(actor, ids, actor.InitialValues[i].AttributeId);
            }

            var framed = !editing && actor.HasSample;
            for (var i = 0; i < ids.Count; i++)
            {
                var id = ids[i];
                var kind = AttributeNumbers.Kind(id);
                var fractional = kind == AttributeValueKind.Fixed64;
                var initial = InitialValue(actor, id);
                if (framed)
                {
                    var sample = Listed(actor.Sampled, id);
                    var current = Amount(sample, kind, false);
                    var max = Amount(sample, kind, true);
                    currents.Add(current);
                    maxes.Add(IsResource(id) ? max : current);
                    var prior = Listed(actor.Previous, id);
                    var before = Amount(prior ?? initial, kind, false);
                    deltas.Add(AttributeNumbers.FormatDelta(current - before, fractional));
                    continue;
                }

                currents.Add(Amount(initial, kind, false));
                maxes.Add(IsResource(id) ? Amount(initial, kind, true) : Amount(initial, kind, false));
                deltas.Add("0");
            }
        }

        static EditorUnitValue InitialValue(PreviewActor actor, ulong id)
        {
            var preview = Listed(actor.InitialValues, id);
            if (preview != null)
                return preview;
            return actor.Unit == null ? null : AttributeNumbers.Find(actor.Unit, id);
        }

        static EditorUnitValue Listed(List<EditorUnitValue> values, ulong id)
        {
            for (var i = 0; i < values.Count; i++)
            {
                if (values[i].AttributeId == id)
                    return values[i];
            }

            return null;
        }

        static long Amount(EditorUnitValue value, AttributeValueKind kind, bool max)
        {
            if (value == null)
                return 0;
            if (kind == AttributeValueKind.Fixed64)
                return AttributeNumbers.Milli(value, max);
            return max ? value.Max : value.Raw;
        }

        static void AddTracked(PreviewActor actor, List<ulong> ids, List<ulong> source)
        {
            for (var i = 0; i < source.Count; i++)
                AddTracked(actor, ids, source[i]);
        }

        static void AddTracked(PreviewActor actor, List<ulong> ids, ulong id)
        {
            if (id == 0 || Contains(ids, id) || !actor.Tracks(id))
                return;
            ids.Add(id);
        }

        static bool Contains(List<ulong> ids, ulong id)
        {
            for (var i = 0; i < ids.Count; i++)
            {
                if (ids[i] == id)
                    return true;
            }

            return false;
        }

        static bool IsResource(ulong id)
        {
            return Behavior(ProjectSession.OwnModule, id) == AttributeBehavior.Resource
                || BehaviorOfSources(id) == AttributeBehavior.Resource;
        }

        static AttributeBehavior BehaviorOfSources(ulong id)
        {
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                var behavior = Behavior(ProjectSession.Sources[i].Module, id);
                if (behavior != AttributeBehavior.None)
                    return behavior;
            }

            return AttributeBehavior.None;
        }

        static AttributeBehavior Behavior(SpellModuleData module, ulong id)
        {
            if (module == null)
                return AttributeBehavior.None;
            for (var i = 0; i < module.Attributes.Count; i++)
            {
                var attribute = module.Attributes[i];
                if (attribute.Id == id)
                    return (AttributeBehavior)attribute.Behavior;
            }

            return AttributeBehavior.None;
        }
    }
}
