using System;
using System.Collections.Generic;
using FairyGUI;
using PackageResource;
using PackageUnit;
using RebornFrame.Spell;
using GameContentEditor;

namespace UILogic
{
    public class PanelUnitList : FguiPanelBase
    {
        UI_PanelUnitList view;
        readonly List<UnitRecord> _shown = new List<UnitRecord>();
        readonly List<ulong> _presetAttributes = new List<ulong>();
        readonly ResourceSpinePreview _spine = new ResourceSpinePreview();
        UnitRecord _selected;
        string _spineKey = "";
        GTextInput _nameInput;
        bool _fillingName;

        public override void Start(object[] data)
        {
            view = (UI_PanelUnitList)FGUIComponent;
            view.m_btnBack.onClick.Set(() => FGUIPanelManager.Instance.Back());
            view.m_search.text = "";
            view.m_search.onChanged.Add(Refresh);
            view.m_units.itemRenderer = RenderRow;
            view.m_units.onClickItem.Add(OnClick);
            view.m_btnAdd.onClick.Set(AddUnit);
            view.m_btnDelete.onClick.Set(DeleteUnit);
            DeleteGesture.Bind(this, DeleteFromKey);
            view.m_btnCopy.onClick.Set(CopyUnit);
            var edit = ButtonIn("basic", "btnEdit");
            if (edit != null)
                edit.onClick.Set(EditUnit);
            var open = ButtonIn("spine", "btnOpenResource");
            if (open != null)
                open.onClick.Set(OpenResource);
            BindName();
            if (NestedDetail())
                Detail().onSizeChanged.Add(LayoutDetail);
            else
                OpenPreviewSpace();
            view.m_cSpine.selectedIndex = UnitCatalogs.SpineEnabled()
                ? (int)UI_PanelUnitList.EcSpine.开
                : (int)UI_PanelUnitList.EcSpine.关;
            Refresh();
            ClearSelection();
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, DeleteFromKey);
            if (view != null)
            {
                Refresh();
            }
        }

        void Refresh()
        {
            _shown.Clear();
            var records = UnitLibrary.List();
            var query = (view.m_search.text ?? "").Trim();
            for (var i = 0; i < records.Count; i++)
            {
                var record = records[i];
                var unit = record.Unit;
                var title = new SpellId(unit.Id).ToString();
                var name = ProjectSession.UnitName(unit.Id);
                var meta = Meta(record);
                if (query.Length > 0
                    && title.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && meta.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && (unit.SpineKey ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                _shown.Add(record);
            }

            view.m_units.numItems = _shown.Count;
            if (_selected == null)
            {
                return;
            }

            var again = UnitLibrary.Find(_selected.Unit.Id);
            if (again == null)
            {
                ClearSelection();
                return;
            }

            _selected = again;
            ShowDetail();
        }

        void RenderRow(int index, GObject obj)
        {
            var record = _shown[index];
            var item = (UI_ItemUnitRow)obj;
            item.title = ProjectSession.UnitName(record.Unit.Id);
            item.m_meta.text = Meta(record);
            item.selected = _selected != null && record.Unit.Id == _selected.Unit.Id;
        }

        void OnClick(EventContext context)
        {
            var index = view.m_units.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _shown.Count)
            {
                return;
            }

            _selected = _shown[index];
            ShowDetail();
            view.m_units.numItems = _shown.Count;
        }

        void ShowDetail()
        {
            var record = _selected;
            var unit = record.Unit;
            view.m_cDetail.selectedIndex = (int)UI_PanelUnitList.EcDetail.已选中;
            SetText("basic", "basicTitle", "basicTitle", ProjectSession.UnitName(unit.Id));
            SetText("basic", "valueId", "valueId", new SpellId(unit.Id).ToString());
            FillName(unit.Id);
            SetText("basic", "valueSource", "valueSource", SourceLine(record));
            SetText("preset", "title", "labelPreset", "单位预设");
            SetText("values", "title", "labelValues", "属性值");
            SetText("active", "title", "labelActive", "主动技能");
            SetText("passive", "title", "labelPassive", "被动技能");
            SetText("spine", "valueSpine", "valueSpine", string.IsNullOrEmpty(unit.SpineKey) ? "未选择" : unit.SpineKey);
            var hasSpine = !string.IsNullOrEmpty(unit.SpineKey);
            var open = ButtonIn("spine", "btnOpenResource");
            if (open != null)
            {
                open.grayed = !hasSpine;
                open.touchable = hasSpine;
            }
            if (record.Owned)
            {
                view.m_btnDelete.title = "删除";
                view.m_btnDelete.grayed = false;
                view.m_btnDelete.touchable = true;
            }
            else if (record.Diff)
            {
                view.m_btnDelete.title = "还原";
                view.m_btnDelete.grayed = false;
                view.m_btnDelete.touchable = true;
            }
            else
            {
                view.m_btnDelete.title = "删除";
                view.m_btnDelete.grayed = true;
                view.m_btnDelete.touchable = false;
            }

            UnitCatalogs.CollectPresetAttributes(unit.PresetId, _presetAttributes);
            FillPreset(unit);
            FillValueLines(unit);
            FillFlow(Lines("active", "activeSpells"), unit.ActiveSpells, UnitCatalogs.SpellLabel);
            FillFlow(Lines("passive", "passiveSpells"), unit.PassiveSpells, UnitCatalogs.SpellLabel);
            if (NestedDetail())
                LayoutDetail();
            ShowSpine(unit.SpineKey);
            if (NestedDetail())
                _spine.Refit();
        }

        void FillFlow(GList list, List<ulong> ids, Func<ulong, string> label)
        {
            if (list == null || ids == null)
                return;
            PrepareFlow(list);
            list.itemRenderer = (index, obj) =>
            {
                var row = (UI_ItemLine)obj;
                row.m_title.text = label(ids[index]);
                FitChip(row, list.width);
            };
            list.numItems = ids.Count;
            list.EnsureBoundsCorrect();
        }

        void FillPreset(EditorUnit unit)
        {
            var title = UnitCatalogs.PresetLine(unit.PresetId);
            var list = Lines("preset", "presets");
            if (list == null)
                return;
            list.itemRenderer = (index, obj) =>
            {
                obj.SetSize(list.width, 28f);
                ((UI_ItemLine)obj).m_title.text = title;
            };
            list.numItems = title.Length == 0 ? 0 : 1;
        }

        void FillValueLines(EditorUnit unit)
        {
            var list = Lines("values", "values");
            if (list == null)
                return;
            PrepareFlow(list);
            list.itemRenderer = (index, obj) =>
            {
                var row = (UI_ItemLine)obj;
                var id = _presetAttributes[index];
                row.m_title.text = UnitCatalogs.AttributeLabel(id) + "    " + AttributeNumbers.FormatUnit(unit, id);
                FitChip(row, list.width);
            };
            list.numItems = _presetAttributes.Count;
            list.EnsureBoundsCorrect();
        }

        void ClearSelection()
        {
            _selected = null;
            _spine.Clear();
            _spineKey = "";
            view.m_cDetail.selectedIndex = (int)UI_PanelUnitList.EcDetail.未选中;
            view.m_btnDelete.title = "删除";
            FillName(0);
        }

        void BindName()
        {
            var host = Block("basic") ?? view;
            _nameInput = host.GetChild("inputName") as GTextInput;
            if (_nameInput == null)
            {
                return;
            }

            _nameInput.onFocusOut.Add(CommitName);
        }

        void FillName(ulong id)
        {
            if (_nameInput == null)
            {
                return;
            }

            _fillingName = true;
            _nameInput.text = id == 0 ? "" : ProjectSession.UnitRemark(id);
            _fillingName = false;
        }

        void CommitName()
        {
            if (_fillingName || _nameInput == null || _selected == null)
            {
                return;
            }

            ProjectSession.SetUnitName(_selected.Unit.Id, _nameInput.text);
            Refresh();
        }

        void OpenPreviewSpace()
        {
            var presets = view.GetChild("presets");
            var labelValues = view.GetChild("labelValues");
            var values = view.GetChild("values");
            var labelActive = view.GetChild("labelActive");
            var activeSpells = view.GetChild("activeSpells");
            var labelPassive = view.GetChild("labelPassive");
            var passiveSpells = view.GetChild("passiveSpells");
            var labelSpine = view.GetChild("labelSpine");
            var valueSpine = view.GetChild("valueSpine");
            var previewLabel = view.GetChild("previewLabel");
            var preview = view.GetChild("preview");
            var open = view.GetChild("btnOpenResource");
            if (presets == null || values == null || preview == null || open == null)
                return;
            const float cut = 24f;
            presets.height -= cut;
            if (labelValues != null)
                labelValues.y -= cut;
            values.y -= cut;
            values.height -= cut;
            if (labelActive != null)
                labelActive.y -= cut * 2f;
            if (activeSpells != null)
            {
                activeSpells.y -= cut * 2f;
                activeSpells.height -= cut;
            }

            if (labelPassive != null)
                labelPassive.y -= cut * 3f;
            if (passiveSpells != null)
            {
                passiveSpells.y -= cut * 3f;
                passiveSpells.height -= cut;
            }

            var lift = cut * 4f;
            if (labelSpine != null)
                labelSpine.y -= lift;
            if (valueSpine != null)
                valueSpine.y -= lift;
            if (previewLabel != null)
                previewLabel.y -= lift;
            preview.y -= lift;
            preview.height += lift;
            open.SetXY(preview.x + preview.width - open.width, (labelSpine == null ? preview.y : labelSpine.y) - 4f);
            var spinePreview = view.GetChild("spinePreview");
            if (spinePreview != null)
            {
                spinePreview.SetXY(preview.x, preview.y);
                spinePreview.SetSize(preview.width, preview.height);
            }
        }

        GComponent Detail()
        {
            return view == null ? null : view.GetChild("detail") as GComponent;
        }

        bool NestedDetail()
        {
            var detail = Detail();
            return detail != null && detail.GetChild("basic") != null;
        }

        GComponent Block(string name)
        {
            var detail = Detail();
            return detail == null ? null : detail.GetChild(name) as GComponent;
        }

        GButton ButtonIn(string block, string name)
        {
            var host = Block(block) ?? (GComponent)view;
            return host == null ? null : host.GetChild(name) as GButton;
        }

        void SetText(string block, string nestedName, string flatName, string text)
        {
            var nested = Block(block);
            var field = nested != null
                ? nested.GetChild(nestedName) as GTextField
                : view.GetChild(flatName) as GTextField;
            if (field != null)
                field.text = text ?? "";
        }

        GList Lines(string block, string flatName)
        {
            var section = Block(block);
            if (section != null)
                return section.GetChild("lines") as GList;
            return view.GetChild(flatName) as GList;
        }

        void LayoutDetail()
        {
            var detail = Detail();
            if (detail == null || !NestedDetail())
                return;
            var width = detail.width;
            FitBasic(Block("basic"), width);
            FitSection(Block("preset"), width, false);
            FitSection(Block("values"), width, true);
            FitSection(Block("active"), width, true);
            FitSection(Block("passive"), width, true);
            var y = 0f;
            y = Stack(Block("basic"), y, true);
            y = Stack(Block("preset"), y, true);
            y = Stack(Block("values"), y, true);
            y = Stack(Block("active"), y, true);
            y = Stack(Block("passive"), y, true);
            var spine = Block("spine");
            var showSpine = view.m_cSpine.selectedIndex == (int)UI_PanelUnitList.EcSpine.开;
            var spineY = y > 0f ? y + 8f : y;
            if (showSpine)
                FitSpine(spine, width, ViewHeight(detail), spineY);
            Stack(spine, y, showSpine);
        }

        static float ViewHeight(GComponent detail)
        {
            var pane = detail.scrollPane;
            if (pane != null && pane.viewHeight > 1f)
                return pane.viewHeight;
            return detail.height;
        }

        static void FitBasic(GComponent block, float width)
        {
            if (block == null)
                return;
            block.width = width;
            var edit = block.GetChild("btnEdit");
            if (edit != null)
                edit.x = width - edit.width - 16f;
            var source = block.GetChild("valueSource");
            if (source != null)
                source.x = width - source.width - 16f;
            var bgName = block.GetChild("bgName");
            if (bgName != null && edit != null)
                bgName.width = Wider(edit.x - 8f - bgName.x, 80f);
            var input = block.GetChild("inputName");
            if (input != null && bgName != null)
            {
                input.SetXY(bgName.x + 12f, bgName.y);
                input.SetSize(Wider(bgName.width - 24f, 40f), bgName.height);
            }

            var card = block.GetChild("bg");
            if (card != null)
                card.SetSize(width, block.height);
        }

        static void PrepareFlow(GList list)
        {
            list.layout = ListLayoutType.FlowHorizontal;
            list.columnGap = 12;
            list.lineGap = 4;
            list.autoResizeItem = false;
        }

        static void FitChip(GComponent row, float limit)
        {
            if (row == null)
                return;
            var title = row.GetChild("title") as GTextField;
            var chip = 8f;
            if (title != null)
            {
                var measured = (float)System.Math.Ceiling(title.textWidth);
                if (measured > chip)
                    chip = measured;
            }

            if (limit > 16f && chip > limit)
                chip = limit;
            row.SetSize(chip, 28f);
        }

        static void FitSection(GComponent block, float width, bool flow)
        {
            if (block == null)
                return;
            block.width = width;
            var list = block.GetChild("lines") as GList;
            var empty = block.GetChild("empty");
            var inner = Wider(width - 32f, 32f);
            var useList = list != null && list.numItems > 0;
            if (list != null)
            {
                list.visible = useList;
                list.x = 16f;
                list.width = inner;
                if (useList && flow)
                {
                    PrepareFlow(list);
                    for (var i = 0; i < list.numChildren; i++)
                        FitChip(list.GetChildAt(i) as GComponent, inner);
                    list.EnsureBoundsCorrect();
                    list.height = FlowHeight(list);
                }
                else if (useList)
                {
                    for (var i = 0; i < list.numChildren; i++)
                        list.GetChildAt(i).SetSize(inner, 28f);
                    list.height = ContentHeight(list, 28f);
                }
                else
                    list.height = 0f;
            }

            if (empty != null)
            {
                empty.visible = !useList;
                empty.x = 16f;
                empty.width = inner;
            }

            var body = useList ? (GObject)list : empty;
            var bottom = 44f;
            if (body != null && body.visible)
                bottom = body.y + body.height + 12f;
            var card = block.GetChild("bg");
            if (card != null)
                card.SetSize(width, bottom);
            block.height = bottom;
        }

        static void FitSpine(GComponent block, float width, float viewHeight, float y)
        {
            if (block == null)
                return;
            block.width = width;
            var open = block.GetChild("btnOpenResource");
            if (open != null)
                open.x = width - open.width - 16f;
            var value = block.GetChild("valueSpine");
            if (value != null && open != null)
                value.width = Wider(open.x - 8f - value.x, 80f);
            var preview = block.GetChild("preview");
            var inner = Wider(width - 32f, 32f);
            var top = preview == null ? 72f : preview.y;
            var room = viewHeight - y - top - 16f;
            var previewHeight = room < 164f ? 164f : room;
            if (preview != null)
            {
                preview.x = 16f;
                preview.SetSize(inner, previewHeight);
            }

            var shown = block.GetChild("spinePreview");
            if (shown != null && preview != null)
            {
                shown.SetXY(preview.x, preview.y);
                shown.SetSize(preview.width, preview.height);
            }

            var bottom = top + previewHeight + 16f;
            var card = block.GetChild("bg");
            if (card != null)
                card.SetSize(width, bottom);
            block.height = bottom;
        }

        static float Stack(GComponent block, float y, bool show)
        {
            if (block == null)
                return y;
            block.visible = show;
            if (!show)
            {
                block.height = 0f;
                return y;
            }

            if (y > 0f)
                y += 8f;
            block.SetXY(0f, y);
            return y + block.height;
        }

        static float FlowHeight(GList list)
        {
            var height = 0f;
            for (var i = 0; i < list.numChildren; i++)
            {
                var child = list.GetChildAt(i);
                if (!child.visible)
                    continue;
                var bottom = child.y + child.height;
                if (bottom > height)
                    height = bottom;
            }

            return height;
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

        static float Wider(float value, float floor)
        {
            return value < floor ? floor : value;
        }

        void ShowSpine(string key)
        {
            if (!UnitCatalogs.SpineEnabled() || string.IsNullOrEmpty(key))
            {
                _spine.Clear();
                _spineKey = "";
                return;
            }

            if (key == _spineKey)
            {
                return;
            }

            var asset = FindSpine(key);
            if (asset == null || !ResourceLibrary.TryOpenSpine(asset, out var document, out _))
            {
                _spine.Clear();
                _spineKey = "";
                return;
            }

            var host = Block("spine") ?? view;
            var frame = host.GetChild("preview") as GGraph;
            var open = host.GetChild("btnOpenResource");
            if (frame == null || !_spine.Show(host, open, frame, asset, document, true, out _))
            {
                _spineKey = "";
                return;
            }

            _spineKey = key;
        }

        static ResourceAsset FindSpine(string key)
        {
            var assets = ResourceLibrary.List();
            for (var i = 0; i < assets.Count; i++)
            {
                var asset = assets[i];
                if (asset != null && asset.Key == key && ResourceLibrary.IsSpine(asset.Kind))
                {
                    return asset;
                }
            }

            return null;
        }

        public override void OnClose()
        {
            DeleteGesture.Unbind(this);
            _spine.Clear();
            _spineKey = "";
        }

        void DeleteFromKey()
        {
            if (view.m_btnDelete == null || !view.m_btnDelete.touchable || view.m_btnDelete.grayed)
                return;
            DeleteUnit();
        }

        void AddUnit()
        {
            var record = UnitLibrary.Create();
            if (record == null)
            {
                return;
            }

            _selected = record;
            Refresh();
        }

        void DeleteUnit()
        {
            if (_selected == null || !UnitLibrary.Remove(_selected))
            {
                return;
            }

            _selected = null;
            Refresh();
            ClearSelection();
        }

        void CopyUnit()
        {
            var copy = UnitLibrary.Copy(_selected);
            if (copy == null)
            {
                return;
            }

            _selected = copy;
            Refresh();
        }

        void EditUnit()
        {
            if (_selected == null)
            {
                return;
            }

            FGUIPanelManager.Instance.ShowPanel<PanelUnitEdit>(
                UI_PanelUnitEdit.PackageName,
                UI_PanelUnitEdit.ResName,
                new object[] { _selected.Unit.Id },
                ShowTypeEnum.HideCurrent);
        }

        void OpenResource()
        {
            if (_selected == null || string.IsNullOrEmpty(_selected.Unit.SpineKey))
            {
                return;
            }

            FGUIPanelManager.Instance.ShowPanel<PanelResource>(
                UI_PanelResource.PackageName,
                UI_PanelResource.ResName,
                new object[] { _selected.Unit.SpineKey },
                ShowTypeEnum.HideCurrent);
        }

        static string Meta(UnitRecord record)
        {
            var unit = record.Unit;
            var origin = record.Owned ? "本项目" : record.Source;
            if (record.Diff)
            {
                origin += " · 本地差异";
            }

            var preset = UnitCatalogs.FindPreset(unit.PresetId);
            var presetName = unit.PresetId == 0
                ? "未选预设"
                : preset == null
                    ? "预设 " + new SpellId(unit.PresetId).LocalId
                    : UnitCatalogs.PresetTitle(preset);
            var attributeCount = 0;
            if (preset != null)
            {
                for (var i = 0; i < preset.Attributes.Count; i++)
                {
                    if (preset.Attributes[i] != 0)
                        attributeCount++;
                }
            }

            return new SpellId(unit.Id) + "  ·  " + origin + "  ·  " + presetName + "  ·  属性 " + attributeCount
                + "  ·  技能 " + (unit.ActiveSpells.Count + unit.PassiveSpells.Count);
        }

        static string SourceLine(UnitRecord record)
        {
            if (record.Owned)
            {
                return "本项目";
            }

            if (record.Diff)
            {
                return "来自 " + record.Source + "  ·  本地差异，游戏按模组载入顺序覆盖";
            }

            return "来自 " + record.Source;
        }
    }
}
