using System;
using System.Collections.Generic;
using FairyGUI;
using PackageSpell;
using RebornFrame.Spell;
using GameContentEditor;

namespace UILogic
{
    /// <summary>
    /// Buff 列表。当前项目和其他数据源分开。编辑其他数据源时，先在当前项目放一份相同标识。
    /// </summary>
    public class PanelBuffList : FguiPanelBase
    {
        sealed class Row
        {
            public BuffDefinitionConfig Buff;
            public bool Owned;
            public string Source;
        }

        GComponent _view;
        GList _ownList;
        GList _otherList;
        readonly List<Row> _rows = new List<Row>();
        readonly List<Row> _own = new List<Row>();
        readonly List<Row> _other = new List<Row>();
        ulong _selectedId;
        bool _selectedOwned;
        bool _hasSelection;
        GTextInput _nameInput;
        bool _fillingName;

        public override void Start(object[] data)
        {
            _view = FGUIComponent;
            _ownList = (GList)_view.GetChild("buffs");
            _otherList = (GList)_view.GetChild("others");
            ((GButton)_view.GetChild("btnBack")).onClick.Set(() => FGUIPanelManager.Instance.Back());
            var search = (GTextInput)_view.GetChild("search");
            search.text = "";
            search.onChanged.Add(Refresh);
            BindName();
            ((GButton)_view.GetChild("toggleOthers")).onChanged.Add(OnToggleOthers);
            _ownList.itemRenderer = RenderOwn;
            _otherList.itemRenderer = RenderOther;
            _ownList.onClickItem.Add(OnClickOwn);
            _otherList.onClickItem.Add(OnClickOther);
            ((GButton)_view.GetChild("btnAdd")).onClick.Set(AddBuff);
            ((GButton)_view.GetChild("btnDelete")).onClick.Set(DeleteBuff);
            var copy = _view.GetChild("btnCopy") as GButton;
            if (copy != null)
            {
                copy.onClick.Set(CopyBuff);
            }

            ((GButton)_view.GetChild("btnEdit")).onClick.Set(EditBuff);
            DeleteGesture.Bind(this, DeleteBuff);
            Reload();
            ClearSelection();
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, DeleteBuff);
            if (_view != null)
            {
                Reload();
            }
        }

        public override void OnClose()
        {
            DeleteGesture.Unbind(this);
        }

        void Reload()
        {
            _rows.Clear();
            var seen = new HashSet<ulong>();
            AddModule(ProjectSession.OwnModule, null, true, seen);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                var source = ProjectSession.Sources[i];
                AddModule(source.Module, ProjectSession.KindLabel(source), false, seen);
            }

            Refresh();
        }

        void AddModule(SpellModuleData module, string source, bool owned, HashSet<ulong> seen)
        {
            if (module == null)
            {
                return;
            }

            for (var i = 0; i < module.Buffs.Count; i++)
            {
                var buff = module.Buffs[i];
                if (buff == null || !seen.Add(buff.Id))
                {
                    continue;
                }

                _rows.Add(new Row
                {
                    Buff = buff,
                    Owned = owned,
                    Source = source ?? "",
                });
            }
        }

        void Refresh()
        {
            var query = (((GTextInput)_view.GetChild("search")).text ?? "").Trim();
            _own.Clear();
            _other.Clear();
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                if (!Match(row, query))
                {
                    continue;
                }

                if (row.Owned)
                {
                    _own.Add(row);
                }
                else
                {
                    _other.Add(row);
                }
            }

            _ownList.numItems = _own.Count;
            _otherList.numItems = _other.Count;
            var selected = FindShown();
            if (_hasSelection && selected == null)
            {
                ClearSelection();
                return;
            }

            if (selected != null)
            {
                ShowDetail(selected);
            }

            PaintDelete(selected);
        }

        bool Match(Row row, string query)
        {
            if (query.Length == 0)
            {
                return true;
            }

            var id = new BuffId(row.Buff.Id).ToString();
            var name = ProjectSession.BuffName(row.Buff.Id);
            var policy = BuffRules.Policy(row.Buff.DurationPolicy);
            return id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                   || name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                   || policy.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0
                   || (row.Source ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void RenderOwn(int index, GObject obj)
        {
            Render(_own[index], obj as GButton);
        }

        void RenderOther(int index, GObject obj)
        {
            Render(_other[index], obj as GButton);
        }

        void Render(Row row, GButton item)
        {
            if (item == null)
                return;
            var id = new BuffId(row.Buff.Id);
            item.title = ProjectSession.BuffName(row.Buff.Id);
            var meta = id + " · " + BuffRules.Policy(row.Buff.DurationPolicy) + " · 上限 " + row.Buff.MaxStacks;
            if (!row.Owned && !string.IsNullOrEmpty(row.Source))
            {
                meta += " · " + row.Source;
            }

            var metaText = item.GetChild("meta") as GTextField;
            if (metaText != null)
                metaText.text = meta;
            var tone = item.GetController("cTone");
            if (tone != null)
                tone.selectedIndex = row.Owned ? 0 : 1;
            item.selected = _hasSelection && row.Buff.Id == _selectedId && row.Owned == _selectedOwned;
        }

        void OnClickOwn(EventContext context)
        {
            var index = _ownList.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _own.Count)
            {
                return;
            }

            Select(_own[index]);
        }

        void OnClickOther(EventContext context)
        {
            var index = _otherList.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _other.Count)
            {
                return;
            }

            Select(_other[index]);
        }

        void Select(Row row)
        {
            _selectedId = row.Buff.Id;
            _selectedOwned = row.Owned;
            _hasSelection = true;
            _ownList.numItems = _own.Count;
            _otherList.numItems = _other.Count;
            ShowDetail(row);
            PaintDelete(row);
        }

        void ShowDetail(Row row)
        {
            var buff = row.Buff;
            _view.GetController("cDetail").selectedIndex = 1;
            ((GTextField)_view.GetChild("basicTitle")).text = ProjectSession.BuffName(buff.Id);
            FillName(buff.Id);
            Set("valueId", new BuffId(buff.Id).ToString());
            Set("valueSource", row.Owned ? "当前项目" : row.Source);
            Set("note", Note(row));
            Set("valuePolicy", BuffRules.Policy(buff.DurationPolicy));
            Set("valueIdentity", BuffRules.Identity(buff.Identity));
            Set("valueStacks", buff.MaxStacks.ToString());
            Set("valueOverflow", BuffRules.Overflow(buff.Overflow));
            Set("valueMode", BuffRules.Mode(buff.DurationMode));
            Set("valueRefresh", BuffRules.Refresh(buff.RefreshPolicy));
            Set("valuePeriod", BuffRules.Period(buff.PeriodReset));
            Set("valueDuration", BuffRules.Duration(buff));
            Set("valueExclusive", BuffRules.Exclusive(buff));
            Set("valueRequire", BuffRules.Requirement(buff));
            Set("valueImmunity", BuffRules.Immunity(buff));
            Set("valueGranted", BuffRules.JoinTags(buff.GrantedTags));
            Set("valueEffects", BuffRules.Effects(buff));
            Set("valueTriggers", BuffRules.Triggers(buff));
        }

        static string Note(Row row)
        {
            if (!row.Owned)
            {
                return "编辑会把一份相同标识的定义写入当前项目。";
            }

            if (BuffRules.Shadows(row.Buff.Id))
            {
                return "和其他数据源的同标识 Buff 一起加载时，后加载的这份生效。";
            }

            return "";
        }

        void ClearSelection()
        {
            _hasSelection = false;
            _selectedOwned = false;
            _view.GetController("cDetail").selectedIndex = 0;
            PaintDelete(null);
            FillName(0);
        }

        void BindName()
        {
            _nameInput = _view.GetChild("inputName") as GTextInput;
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
            _nameInput.text = id == 0 ? "" : ProjectSession.BuffRemark(id);
            _fillingName = false;
        }

        void CommitName()
        {
            if (_fillingName || _nameInput == null || !_hasSelection)
            {
                return;
            }

            ProjectSession.SetBuffName(_selectedId, _nameInput.text);
            Reload();
        }

        void PaintDelete(Row row)
        {
            var button = (GButton)_view.GetChild("btnDelete");
            var enabled = row != null && row.Owned;
            button.grayed = !enabled;
            button.touchable = enabled;
        }

        void OnToggleOthers(EventContext context)
        {
            var toggle = (GButton)_view.GetChild("toggleOthers");
            _view.GetController("cOwn").selectedIndex = toggle.selected ? 0 : 1;
        }

        void AddBuff()
        {
            if (!ProjectSession.IsOpen || ProjectSession.OwnModule == null)
            {
                return;
            }

            var buff = new BuffDefinitionConfig
            {
                Id = BuffId.Combine(ProjectSession.AuthorId, NextLocalId()).Value,
                DurationPolicy = (int)BuffDurationPolicy.Infinite,
                Identity = (int)BuffStackIdentity.PerTarget,
                MaxStacks = 1,
                Overflow = (int)BuffStackOverflow.Reject,
                DurationMode = (int)BuffDurationMode.Shared,
                RefreshPolicy = (int)BuffRefreshPolicy.KeepRemain,
                PeriodReset = (int)BuffPeriodResetPolicy.Keep,
                RequirementMode = (int)BuffGateMode.Any,
                RequirementCondition = FormulaField.DefaultCondition,
                ImmunityMode = (int)BuffGateMode.Any,
                ImmunityCondition = "0",
            };
            ProjectSession.OwnModule.Buffs.Add(buff);
            ProjectSession.Save();
            _selectedId = buff.Id;
            _selectedOwned = true;
            _hasSelection = true;
            Reload();
        }

        void DeleteBuff()
        {
            if (!_hasSelection || !_selectedOwned || ProjectSession.OwnModule == null)
            {
                return;
            }

            var buff = ProjectSession.FindBuff(ProjectSession.OwnModule, _selectedId);
            if (buff == null)
            {
                return;
            }

            ProjectSession.DeleteBuff(buff);
            _hasSelection = false;
            Reload();
            ClearSelection();
        }

        void CopyBuff()
        {
            var row = FindShown();
            if (row == null || row.Buff == null || !ProjectSession.IsOpen || ProjectSession.OwnModule == null)
            {
                return;
            }

            var copy = row.Buff.Clone();
            copy.Id = BuffId.Combine(ProjectSession.AuthorId, NextLocalId()).Value;
            ProjectSession.CarryBuffName(row.Buff.Id, copy.Id);
            BuffRules.Normalize(copy);
            ProjectSession.OwnModule.Buffs.Add(copy);
            ProjectSession.Save();
            _selectedId = copy.Id;
            _selectedOwned = true;
            _hasSelection = true;
            Reload();
            OpenEditor(copy.Id);
        }

        void EditBuff()
        {
            var row = FindShown();
            if (row == null || !ProjectSession.IsOpen)
            {
                return;
            }

            var buff = ProjectSession.EnsureOwnBuff(row.Buff);
            if (buff == null)
            {
                return;
            }

            _selectedId = buff.Id;
            _selectedOwned = true;
            _hasSelection = true;
            Reload();
            OpenEditor(buff.Id);
        }

        void OpenEditor(ulong id)
        {
            if (!PanelLayer.Published("PackageBuff", "PanelBuff"))
            {
                UnityEngine.Debug.LogWarning("PackageBuff 里还没有 PanelBuff，先在 FairyGUI 发布 Buff 包。");
                return;
            }

            FGUIPanelManager.Instance.ShowPanel<PanelBuff>(
                "PackageBuff",
                "PanelBuff",
                new object[] { id },
                ShowTypeEnum.HideCurrent);
        }

        Row FindShown()
        {
            if (!_hasSelection)
            {
                return null;
            }

            for (var i = 0; i < _own.Count; i++)
            {
                if (_selectedOwned && _own[i].Buff.Id == _selectedId)
                {
                    return _own[i];
                }
            }

            for (var i = 0; i < _other.Count; i++)
            {
                if (!_selectedOwned && _other[i].Buff.Id == _selectedId)
                {
                    return _other[i];
                }
            }

            return null;
        }

        uint NextLocalId()
        {
            var author = ProjectSession.AuthorId;
            var floor = author == 0 ? LibraryBuff.ReservedLocalIdCount : 1u;
            var used = new HashSet<uint>();
            Note(ProjectSession.OwnModule);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                Note(ProjectSession.Sources[i].Module);
            }

            var candidate = floor;
            while (used.Contains(candidate) && candidate < uint.MaxValue)
            {
                candidate++;
            }

            return candidate;

            void Note(SpellModuleData module)
            {
                if (module == null)
                {
                    return;
                }

                for (var i = 0; i < module.Buffs.Count; i++)
                {
                    if (module.Buffs[i] == null)
                    {
                        continue;
                    }

                    var id = new BuffId(module.Buffs[i].Id);
                    if (id.AuthorId == author)
                    {
                        used.Add(id.LocalId);
                    }
                }
            }
        }

        void Set(string name, string value)
        {
            ((GTextField)_view.GetChild(name)).text = value ?? "";
        }
    }
}
