using System;
using System.Collections.Generic;
using FairyGUI;
using PackageSpell;
using RebornFrame.Spell;
using GameContentEditor;

namespace UILogic
{
    public class PanelSpellList : FguiPanelBase
    {
        sealed class Row
        {
            public SpellData Spell;
            public bool Owned;
            public string Source;
            public string Title;
            public string Meta;
        }

        UI_PanelSpellList view;
        readonly List<Row> _rows = new List<Row>();
        readonly List<Row> _shown = new List<Row>();
        SpellData _selected;
        bool _selectedOwned;
        GTextInput _nameInput;
        bool _fillingName;

        public override void Start(object[] data)
        {
            view = (UI_PanelSpellList)FGUIComponent;
            view.m_btnBack.onClick.Set(() => FGUIPanelManager.Instance.Back());
            view.m_search.text = "";
            view.m_search.onChanged.Add(Refresh);
            view.m_spells.itemRenderer = RenderRow;
            view.m_spells.onClickItem.Add(OnClick);
            view.m_btnAdd.onClick.Set(AddSpell);
            view.m_btnDelete.onClick.Set(DeleteSpell);
            DeleteGesture.Bind(this, DeleteSpell);
            view.m_btnCopy.onClick.Set(CopySpell);
            view.m_btnEdit.onClick.Set(EditSpell);
            BindName();
            Reload();
            ClearSelection();
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, DeleteSpell);
            if (view != null && _selected != null)
                ShowDetail();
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
            if (module == null) return;
            for (var i = 0; i < module.Spells.Count; i++)
            {
                var spell = module.Spells[i];
                if (spell == null || !seen.Add(spell.Id)) continue;
                var id = new SpellId(spell.Id);
                _rows.Add(new Row
                {
                    Spell = spell,
                    Owned = owned,
                    Source = source ?? "",
                    Title = ProjectSession.SpellName(spell.Id),
                    Meta = id + "  ·  " + Summary(spell, owned, source),
                });
            }
        }

        void Refresh()
        {
            var query = (view.m_search.text ?? "").Trim();
            _shown.Clear();
            for (var i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                var idText = new SpellId(row.Spell.Id).ToString();
                if (query.Length > 0
                    && row.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && idText.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && row.Meta.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;
                _shown.Add(row);
            }

            view.m_spells.numItems = _shown.Count;
            var still = false;
            for (var i = 0; i < _shown.Count; i++)
            {
                if (_selected == null || _shown[i].Spell.Id != _selected.Id || _shown[i].Owned != _selectedOwned)
                    continue;
                still = true;
                break;
            }

            if (_selected != null && !still)
                ClearSelection();
            else if (_selected != null)
                ShowDetail();
        }

        void RenderRow(int index, GObject obj)
        {
            var row = _shown[index];
            var item = (UI_ItemSpell)obj;
            item.title = row.Title;
            item.m_meta.text = row.Meta;
            item.m_cTone.selectedIndex = (int)UI_ItemSpell.EcTone.本源;
            item.selected = _selected != null && row.Spell.Id == _selected.Id && row.Owned == _selectedOwned;
        }

        void OnClick(EventContext context)
        {
            var index = view.m_spells.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _shown.Count) return;
            var row = _shown[index];
            _selected = row.Spell;
            _selectedOwned = row.Owned;
            ShowDetail();
            view.m_spells.numItems = _shown.Count;
        }

        void ShowDetail()
        {
            var spell = _selected;
            view.m_cDetail.selectedIndex = (int)UI_PanelSpellList.EcDetail.已选中;
            view.m_basicTitle.text = ProjectSession.SpellName(spell.Id);
            FillName(spell.Id);
            view.m_btnEdit.grayed = false;
            view.m_btnEdit.touchable = true;
            view.m_valueId.text = new SpellId(spell.Id).ToString();
            view.m_valueActivation.text = ActivationLabel(spell.Activation);
            view.m_valueDuration.text = spell.DurationFrames.ToString();
            view.m_valueCooldown.text = string.IsNullOrWhiteSpace(spell.CooldownSteps)
                ? spell.CooldownFrames.ToString()
                : spell.CooldownSteps;
            ShowAdmission(spell);
        }

        void ClearSelection()
        {
            _selected = null;
            _selectedOwned = false;
            view.m_cDetail.selectedIndex = (int)UI_PanelSpellList.EcDetail.未选中;
            FillName(0);
            ShowAdmission(null);
        }

        void BindName()
        {
            _nameInput = view.GetChild("inputName") as GTextInput;
            if (_nameInput == null)
                return;
            _nameInput.onFocusOut.Add(CommitName);
        }

        void FillName(ulong id)
        {
            if (_nameInput == null)
                return;
            _fillingName = true;
            _nameInput.text = id == 0 ? "" : ProjectSession.SpellRemark(id);
            _fillingName = false;
        }

        void CommitName()
        {
            if (_fillingName || _nameInput == null || _selected == null)
                return;
            ProjectSession.SetSpellName(_selected.Id, _nameInput.text);
            Reload();
        }

        void AddSpell()
        {
            if (!ProjectSession.IsOpen || ProjectSession.OwnModule == null) return;
            var spell = new SpellData
            {
                Id = SpellId.Combine(ProjectSession.AuthorId, NextLocalId()).Value,
                Activation = (int)SpellActivation.Active,
                AdmissionCondition = FormulaField.DefaultCondition,
            };
            ProjectSession.OwnModule.Spells.Add(spell);
            ProjectSession.Save();
            _selected = spell;
            _selectedOwned = true;
            Reload();
        }

        void DeleteSpell()
        {
            if (_selected == null || ProjectSession.OwnModule == null) return;
            var spells = ProjectSession.OwnModule.Spells;
            SpellData own = null;
            for (var i = 0; i < spells.Count; i++)
            {
                if (spells[i] != null && spells[i].Id == _selected.Id)
                {
                    own = spells[i];
                    break;
                }
            }

            if (own == null) return;
            spells.Remove(own);
            if (!SpellRemains(own.Id))
                ProjectSession.ForgetSpellName(own.Id);
            ProjectSession.Save();
            _selected = null;
            Reload();
            ClearSelection();
        }

        bool SpellRemains(ulong id)
        {
            if (ProjectSession.FindSpell(ProjectSession.OwnModule, id) != null)
                return true;
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                if (ProjectSession.FindSpell(ProjectSession.Sources[i].Module, id) != null)
                    return true;
            }

            return false;
        }

        void CopySpell()
        {
            if (_selected == null || !ProjectSession.IsOpen || ProjectSession.OwnModule == null) return;
            var copy = _selected.Clone();
            copy.Id = SpellId.Combine(ProjectSession.AuthorId, NextLocalId()).Value;
            ProjectSession.CarrySpellName(_selected.Id, copy.Id);
            ProjectSession.OwnModule.Spells.Add(copy);
            ProjectSession.Save();
            _selected = copy;
            _selectedOwned = true;
            Reload();
        }

        void EditSpell()
        {
            if (_selected == null || !ProjectSession.IsOpen || ProjectSession.OwnModule == null) return;
            var spell = ProjectSession.EnsureOwnSpell(_selected);
            if (spell == null) return;
            _selected = spell;
            _selectedOwned = true;
            Reload();
            FGUIPanelManager.Instance.ShowPanel<PanelSpell>(
                UI_PanelSpell.PackageName,
                UI_PanelSpell.ResName,
                new object[] { spell.Id },
                ShowTypeEnum.HideCurrent);
        }

        uint NextLocalId()
        {
            var author = ProjectSession.AuthorId;
            var floor = author == 0 ? LibrarySpell.ReservedLocalIdCount : 1u;
            var highest = floor - 1;
            Consider(ProjectSession.OwnModule);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
                Consider(ProjectSession.Sources[i].Module);
            var next = highest + 1;
            return next < floor ? floor : next;

            void Consider(SpellModuleData module)
            {
                if (module == null) return;
                for (var i = 0; i < module.Spells.Count; i++)
                {
                    var id = new SpellId(module.Spells[i].Id);
                    if (id.AuthorId == author && id.LocalId > highest)
                        highest = id.LocalId;
                }
            }
        }

        static string Summary(SpellData spell, bool owned, string source)
        {
            var text = ActivationLabel(spell.Activation) + "  ·  持续 " + spell.DurationFrames + " 帧";
            if (!owned && !string.IsNullOrEmpty(source))
                text += "  ·  " + source;
            return text;
        }

        void ShowAdmission(SpellData spell)
        {
            var formula = view.GetChild("admission");
            if (formula != null)
            {
                formula.visible = false;
                Place("deriveTitle", 312);
                Place("deriveBlank", 352, 180);
                Place("unitTitle", 556);
                Place("unitBlank", 596, 260);
            }

            var label = view.GetChild("labelAdmission");
            if (label != null)
                label.visible = true;
            var value = view.GetChild("valueAdmission") as GTextField;
            if (value == null)
                return;
            value.visible = true;
            var live = spell == null
                ? null
                : ProjectSession.FindSpell(ProjectSession.OwnModule, spell.Id) ?? spell;
            value.text = FormulaField.Shown(live == null ? "" : live.AdmissionCondition);
        }

        void Place(string name, float y, float height = -1f)
        {
            var child = view.GetChild(name);
            if (child == null)
                return;
            child.y = y;
            if (height >= 0f)
                child.SetSize(child.width, height);
        }

        static string ActivationLabel(int activation)
        {
            switch ((SpellActivation)activation)
            {
                case SpellActivation.Active: return "主动";
                case SpellActivation.Passive: return "被动";
                default: return "未设置";
            }
        }
    }
}
