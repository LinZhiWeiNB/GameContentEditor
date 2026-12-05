using System;
using FairyGUI;
using Google.Protobuf.Collections;
using PackageCommon;
using PackageResource;
using PackageSpell;
using RebornFrame.Spell;
using GameContentEditor;

namespace UILogic
{
    public class PanelBuff : FguiPanelBase
    {
        BuffDefinitionConfig _buff;
        GComponent _view;
        BuffPolicySection _policy;
        BuffDurationSection _duration;
        BuffExclusiveSection _exclusive;
        BuffTagSection _tags;
        BuffEffectSection _effects;
        BuffTriggerSection _triggers;

        public override void Start(object[] data)
        {
            _view = FGUIComponent;
            var view = _view;
            var id = data != null && data.Length > 0 && data[0] is ulong value ? value : 0UL;
            _buff = ProjectSession.FindBuff(ProjectSession.OwnModule, id);
            if (_buff == null)
            {
                FGUIPanelManager.Instance.Back();
                return;
            }

            if (BuffRules.Normalize(_buff))
            {
                ProjectSession.Save();
            }

            ((GButton)view.GetChild("btnBack")).onClick.Set(() => FGUIPanelManager.Instance.Back());
            ((GTextField)view.GetChild("title")).text = ProjectSession.BuffName(_buff.Id);
            _policy = new BuffPolicySection((GComponent)view.GetChild("policy"), _buff, Commit);
            _duration = new BuffDurationSection((GComponent)view.GetChild("duration"), _buff, Commit);
            _exclusive = new BuffExclusiveSection((GComponent)view.GetChild("exclusive"), _buff, Commit);
            _tags = new BuffTagSection((GComponent)view.GetChild("tags"), _buff, Commit);
            _effects = new BuffEffectSection((GComponent)view.GetChild("effects"), _buff, Commit);
            _triggers = new BuffTriggerSection((GComponent)view.GetChild("triggers"), _buff, Commit);
            Refresh();
        }

        public override void OnShow()
        {
            if (_buff != null)
            {
                Refresh();
            }
        }

        void Commit()
        {
            BuffRules.Normalize(_buff);
            ProjectSession.Save();
            Refresh();
        }

        void Refresh()
        {
            var instant = BuffRules.IsInstant(_buff);
            BuffInstant.Apply(_view, instant);
            if (instant)
            {
                var section = _view.GetController("cSection");
                if (section != null && (section.selectedIndex == 1 || section.selectedIndex == 2 || section.selectedIndex == 5))
                {
                    section.selectedIndex = 0;
                }
            }

            _policy.Refresh();
            _duration.Refresh();
            _exclusive.Refresh();
            _tags.Refresh();
            _effects.Refresh();
            _triggers.Refresh();
        }
    }

    sealed class BuffPolicySection
    {
        readonly GComponent _view;
        readonly BuffDefinitionConfig _buff;
        readonly Action _commit;
        readonly GComboBox _policy;
        readonly GComboBox _identity;
        readonly GTextInput _stacks;
        readonly GComboBox _overflow;
        readonly GComboBox _mode;
        readonly GComboBox _refresh;
        readonly GComboBox _period;
        bool _suppress;

        public BuffPolicySection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _view = view;
            _buff = buff;
            _commit = commit;
            _policy = Combo("comboPolicy");
            _identity = Combo("comboIdentity");
            _stacks = Input("inputStacks");
            _overflow = Combo("comboOverflow");
            _mode = Combo("comboMode");
            _refresh = Combo("comboRefresh");
            _period = Combo("comboPeriod");
            _policy.onChanged.Add(() => WriteEnum(_policy, value => _buff.DurationPolicy = value));
            _identity.onChanged.Add(() => WriteEnum(_identity, value => _buff.Identity = value));
            _overflow.onChanged.Add(() => WriteEnum(_overflow, value => _buff.Overflow = value));
            _mode.onChanged.Add(() => WriteEnum(_mode, value => _buff.DurationMode = value));
            _refresh.onChanged.Add(() => WriteEnum(_refresh, value => _buff.RefreshPolicy = value));
            _period.onChanged.Add(() => WriteEnum(_period, value => _buff.PeriodReset = value));
            _stacks.onFocusOut.Add(WriteStacks);
        }

        public void Refresh()
        {
            _suppress = true;
            BuffInstant.Apply(_view, BuffRules.IsInstant(_buff));
            BuffChoices.Enum(_policy, new[] { "瞬时", "计时", "永久" }, new[] { "1", "2", "3" }, _buff.DurationPolicy);
            BuffChoices.Enum(_identity, new[] { "同目标", "同目标同来源" }, new[] { "1", "2" }, _buff.Identity);
            BuffChoices.Enum(_overflow, new[] { "拒绝", "只刷新时长" }, new[] { "1", "2" }, _buff.Overflow);
            BuffChoices.Enum(_mode, new[] { "共用", "按层" }, new[] { "1", "2" }, _buff.DurationMode);
            BuffChoices.Enum(_refresh, new[] { "保留剩余", "全部重置" }, new[] { "1", "2" }, _buff.RefreshPolicy);
            BuffChoices.Enum(_period, new[] { "保留倒计时", "拨回间隔" }, new[] { "1", "2" }, _buff.PeriodReset);
            _stacks.text = _buff.MaxStacks.ToString();
            _suppress = false;
        }

        void WriteEnum(GComboBox box, Action<int> write)
        {
            if (_suppress || !int.TryParse(box.value, out var value))
            {
                return;
            }

            write(value);
            _commit();
        }

        void WriteStacks()
        {
            if (_suppress || BuffRules.IsInstant(_buff))
            {
                return;
            }

            if (!int.TryParse((_stacks.text ?? "").Trim(), out var stacks))
            {
                _commit();
                return;
            }

            if (stacks == _buff.MaxStacks)
            {
                return;
            }

            _buff.MaxStacks = stacks;
            _commit();
        }

        GComboBox Combo(string name)
        {
            return (GComboBox)_view.GetChild(name);
        }

        GTextInput Input(string name)
        {
            return (GTextInput)_view.GetChild(name);
        }
    }

    sealed class BuffDurationSection
    {
        readonly GComponent _view;
        readonly BuffDefinitionConfig _buff;
        readonly Action _commit;
        readonly GTextInput _steps;
        readonly GComboBox _scope;
        readonly GComboBox _iterator;
        readonly GTextInput _clock;
        readonly GButton _pickClock;
        bool _suppress;

        public BuffDurationSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _view = view;
            _buff = buff;
            _commit = commit;
            _steps = (GTextInput)view.GetChild("inputSteps");
            _scope = (GComboBox)view.GetChild("comboScope");
            _iterator = (GComboBox)view.GetChild("comboIterator");
            _clock = (GTextInput)view.GetChild("inputClock");
            SetLabel(view, "labelScope", "时钟");
            SetLabel(view, "labelIterator", "匹配方式");
            Hide(view, "labelClock");
            _scope.visible = false;
            var clockBg = view.GetChild("bgClock");
            if (clockBg != null)
            {
                clockBg.SetXY(24, 132);
                clockBg.SetSize(308, 32);
            }

            _clock.SetXY(36, 132);
            _clock.SetSize(284, 32);
            _clock.editable = false;
            _pickClock = view.GetChild("btnPickClock") as GButton;
            if (_pickClock == null)
            {
                var button = UI_ButtonSecondary.CreateInstance();
                button.name = "btnPickClock";
                button.title = "选择";
                button.SetXY(344, 132);
                button.SetSize(100, 32);
                view.AddChild(button);
                _pickClock = button;
            }

            _steps.onFocusOut.Add(WriteSteps);
            _iterator.onChanged.Add(WriteMatch);
            _pickClock.onClick.Set(PickClock);
            _clock.onClick.Set(PickClock);
        }

        public void Refresh()
        {
            _suppress = true;
            var enabled = (BuffDurationPolicy)_buff.DurationPolicy == BuffDurationPolicy.Duration;
            _steps.text = _buff.DurationSteps.ToString();
            var match = _buff.DurationMatch == 0 ? (int)TagMatch.Downward : _buff.DurationMatch;
            BuffChoices.Enum(_iterator, new[] { "精确", "向上", "向下", "任意" }, new[] { "1", "2", "3", "4" }, match);
            _clock.text = _buff.DurationClockTag == 0 ? "" : BuffRules.Tag(_buff.DurationClockTag);
            _clock.promptText = "选择时钟 Tag";
            Enable(_steps, enabled);
            Enable(_iterator, enabled);
            Enable(_clock, enabled);
            Enable(_pickClock, enabled);
            _suppress = false;
        }

        void WriteSteps()
        {
            if (_suppress)
            {
                return;
            }

            if (!int.TryParse((_steps.text ?? "").Trim(), out var steps))
            {
                _commit();
                return;
            }

            if (steps == _buff.DurationSteps)
            {
                return;
            }

            _buff.DurationSteps = steps;
            _commit();
        }

        void WriteMatch()
        {
            if (_suppress || !int.TryParse(_iterator.value, out var match) || match == _buff.DurationMatch)
                return;

            _buff.DurationMatch = match;
            _commit();
        }

        void PickClock()
        {
            if (_suppress)
                return;

            PanelTagPick.Show(id =>
            {
                if (id == _buff.DurationClockTag)
                    return;
                _buff.DurationClockTag = id;
                _commit();
                Refresh();
            });
        }

        static void SetLabel(GComponent view, string name, string text)
        {
            if (view.GetChild(name) is GTextField label)
                label.text = text;
        }

        static void Hide(GComponent view, string name)
        {
            var child = view.GetChild(name);
            if (child != null)
                child.visible = false;
        }

        static void Enable(GObject field, bool enabled)
        {
            field.touchable = enabled;
            field.grayed = !enabled;
        }
    }

    sealed class BuffExclusiveSection
    {
        readonly BuffDefinitionConfig _buff;
        readonly Action _commit;
        readonly GTextField _group;
        readonly GTextInput _priority;
        bool _suppress;

        public BuffExclusiveSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _buff = buff;
            _commit = commit;
            _group = (GTextField)view.GetChild("valueGroup");
            _priority = (GTextInput)view.GetChild("inputPriority");
            ((GButton)view.GetChild("btnPick")).onClick.Set(Pick);
            ((GButton)view.GetChild("btnClear")).onClick.Set(Clear);
            _priority.onFocusOut.Add(WritePriority);
        }

        public void Refresh()
        {
            _suppress = true;
            _group.text = _buff.ExclusiveGroup == 0 ? "不互斥" : BuffRules.Tag(_buff.ExclusiveGroup);
            _priority.text = _buff.ExclusivePriority.ToString();
            _suppress = false;
        }

        void Pick()
        {
            PanelTagPick.Show(id =>
            {
                if (id == 0 || id == _buff.ExclusiveGroup)
                {
                    return;
                }

                _buff.ExclusiveGroup = id;
                _commit();
            });
        }

        void Clear()
        {
            if (_buff.ExclusiveGroup == 0)
            {
                return;
            }

            _buff.ExclusiveGroup = 0;
            _commit();
        }

        void WritePriority()
        {
            if (_suppress || !int.TryParse((_priority.text ?? "").Trim(), out var priority))
            {
                _commit();
                return;
            }

            if (priority == _buff.ExclusivePriority)
            {
                return;
            }

            _buff.ExclusivePriority = priority;
            _commit();
        }
    }

    sealed class BuffTagSection
    {
        readonly GComponent _view;
        readonly BuffDefinitionConfig _buff;
        readonly Action _commit;
        readonly GComboBox _requirementMode;
        readonly GComboBox _immunityMode;
        readonly FormulaField _requirement;
        readonly FormulaField _immunityFormula;
        readonly GList _required;
        readonly GList _immunity;
        readonly GList _granted;
        readonly GButton _addRequired;
        readonly GButton _addImmunity;
        readonly GButton _addGranted;
        bool _suppress;

        public BuffTagSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _view = view;
            _buff = buff;
            _commit = commit;
            var requirement = view.GetChild("requirement") as GComponent;
            var immunity = view.GetChild("immunity") as GComponent;
            var granted = view.GetChild("granted") as GComponent;
            if (requirement != null && immunity != null && granted != null)
            {
                Text(requirement, "title", "施加条件");
                Text(immunity, "title", "免疫条件");
                Text(granted, "title", "授予标签");
                _requirementMode = requirement.GetChild("combo") as GComboBox;
                _immunityMode = immunity.GetChild("combo") as GComboBox;
                _requirement = BindFormula(requirement, "formula", "buff-requirement:" + buff.Id, WriteRequirement);
                _immunityFormula = BindFormula(immunity, "formula", "buff-immunity:" + buff.Id, WriteImmunity);
                _required = requirement.GetChild("tags") as GList;
                _immunity = immunity.GetChild("tags") as GList;
                _granted = granted.GetChild("tags") as GList;
                _addRequired = requirement.GetChild("btnAdd") as GButton;
                _addImmunity = immunity.GetChild("btnAdd") as GButton;
                _addGranted = granted.GetChild("btnAdd") as GButton;
            }
            else
            {
                Hide("cardRequirement");
                Hide("labelRequirement");
                Text(view, "labelRequired", "施加条件");
                Text(view, "labelImmunity", "免疫条件");
                Text(view, "labelGranted", "授予标签");
                _requirementMode = ModeBox("comboRequirement", 24, 122);
                _immunityMode = ModeBox("comboImmunity", 536, 122);
                _requirement = BindFormula(view, "requirementFormula", "buff-requirement:" + buff.Id, WriteRequirement);
                _immunityFormula = BindFormula(view, "immunityFormula", "buff-immunity:" + buff.Id, WriteImmunity);
                _required = view.GetChild("listRequired") as GList;
                _immunity = view.GetChild("listImmunity") as GList;
                _granted = view.GetChild("listGranted") as GList;
                _addRequired = view.GetChild("btnAddRequired") as GButton;
                _addImmunity = view.GetChild("btnAddImmunity") as GButton;
                _addGranted = view.GetChild("btnAddGranted") as GButton;
                Place("btnAddRequired", 340, 122);
                Place("listRequired", 24, 166, 472, 460);
                Place("btnAddImmunity", 852, 122);
                Place("listImmunity", 536, 166, 472, 460);
                if (_requirement != null)
                    _requirement.View.SetXY(24, 166);
                if (_immunityFormula != null)
                    _immunityFormula.View.SetXY(536, 166);
            }
            if (_addRequired != null)
                _addRequired.onClick.Set(() => Add(_buff.RequirementTags));
            if (_addImmunity != null)
                _addImmunity.onClick.Set(() => Add(_buff.ImmunityTags));
            if (_addGranted != null)
                _addGranted.onClick.Set(() => Add(_buff.GrantedTags));
            if (_required != null)
                _required.itemRenderer = (index, obj) => Render(_buff.RequirementTags, index, obj);
            if (_immunity != null)
                _immunity.itemRenderer = (index, obj) => Render(_buff.ImmunityTags, index, obj);
            if (_granted != null)
                _granted.itemRenderer = (index, obj) => Render(_buff.GrantedTags, index, obj);
            if (_requirementMode != null)
                _requirementMode.onChanged.Add(WriteRequirementMode);
            if (_immunityMode != null)
                _immunityMode.onChanged.Add(WriteImmunityMode);
            var note = view.GetChild("note") as GTextField;
            if (note != null)
                note.text = "施加和免疫都先选命中全部或命中任意。选自定义才用公式。施加大于 0 才创建，免疫大于 0 就拒绝。目标是被施加的单位，来源是给出效果的单位。授予的标签挂在这条实例上，实例结束时摘掉。";
        }

        public void Refresh()
        {
            _suppress = true;
            BuffInstant.Apply(_view, BuffRules.IsInstant(_buff));
            var requirement = BuffGate.Requirement((BuffGateMode)_buff.RequirementMode, _buff.RequirementCondition);
            var immunity = BuffGate.Immunity((BuffGateMode)_buff.ImmunityMode);
            FillMode(_requirementMode, requirement);
            FillMode(_immunityMode, immunity);
            if (_requirement != null)
                _requirement.SetText(FormulaField.Shown(_buff.RequirementCondition));
            if (_immunityFormula != null)
                _immunityFormula.SetText(string.IsNullOrWhiteSpace(_buff.ImmunityCondition) ? "0" : _buff.ImmunityCondition);
            ShowGate(requirement, _addRequired, _required, _requirement);
            ShowGate(immunity, _addImmunity, _immunity, _immunityFormula);
            if (_required != null)
                _required.numItems = _buff.RequirementTags.Count;
            if (_immunity != null)
                _immunity.numItems = _buff.ImmunityTags.Count;
            if (_granted != null)
                _granted.numItems = _buff.GrantedTags.Count;
            _suppress = false;
        }

        void WriteRequirementMode()
        {
            if (_suppress || _requirementMode == null)
                return;
            var mode = (int)ParseMode(_requirementMode.value);
            if (mode == _buff.RequirementMode)
            {
                ShowGate((BuffGateMode)mode, _addRequired, _required, _requirement);
                return;
            }

            _buff.RequirementMode = mode;
            if ((BuffGateMode)mode == BuffGateMode.Custom && string.IsNullOrWhiteSpace(_buff.RequirementCondition))
                _buff.RequirementCondition = FormulaField.DefaultCondition;
            _commit();
        }

        void WriteImmunityMode()
        {
            if (_suppress || _immunityMode == null)
                return;
            var mode = (int)ParseMode(_immunityMode.value);
            if (mode == _buff.ImmunityMode)
            {
                ShowGate((BuffGateMode)mode, _addImmunity, _immunity, _immunityFormula);
                return;
            }

            _buff.ImmunityMode = mode;
            if ((BuffGateMode)mode == BuffGateMode.Custom && string.IsNullOrWhiteSpace(_buff.ImmunityCondition))
                _buff.ImmunityCondition = "0";
            _commit();
        }

        void WriteRequirement()
        {
            if (_suppress || _requirement == null)
                return;
            var text = _requirement.Text ?? "";
            if (text == (_buff.RequirementCondition ?? ""))
                return;
            _buff.RequirementCondition = text;
            _buff.RequirementMode = (int)BuffGateMode.Custom;
            _commit();
        }

        void WriteImmunity()
        {
            if (_suppress || _immunityFormula == null)
                return;
            var text = _immunityFormula.Text ?? "";
            if (text == (_buff.ImmunityCondition ?? ""))
                return;
            _buff.ImmunityCondition = text;
            _buff.ImmunityMode = (int)BuffGateMode.Custom;
            _commit();
        }

        static void ShowGate(BuffGateMode mode, GButton add, GList tags, FormulaField formula)
        {
            var custom = mode == BuffGateMode.Custom;
            if (add != null)
                add.visible = !custom;
            if (tags != null)
                tags.visible = !custom;
            if (formula != null && formula.View != null)
                formula.View.visible = custom;
        }

        static void FillMode(GComboBox box, BuffGateMode mode)
        {
            if (box == null)
                return;
            box.items = new[] { "命中全部", "命中任意", "自定义" };
            box.values = new[] { "2", "1", "3" };
            box.value = ((int)mode).ToString();
        }

        static BuffGateMode ParseMode(string value)
        {
            return value == "2" ? BuffGateMode.All : value == "3" ? BuffGateMode.Custom : BuffGateMode.Any;
        }

        GComboBox ModeBox(string name, float x, float y)
        {
            var box = _view.GetChild(name) as GComboBox;
            if (box == null)
            {
                var created = UI_ComboValue.CreateInstance();
                created.name = name;
                created.SetSize(300, 32);
                _view.AddChild(created);
                box = created;
            }

            box.SetXY(x, y);
            return box;
        }

        FormulaField BindFormula(GComponent root, string name, string key, Action changed)
        {
            var view = root.GetChild(name) as GComponent;
            if (view == null)
            {
                view = UI_ItemFieldFormula.CreateInstance();
                view.name = name;
                view.SetSize(472, 244);
                root.AddChild(view);
            }

            var field = FormulaField.Bind(view, key);
            if (field == null)
                return null;
            field.SetTitle("公式");
            field.SetPrompt("标签(目标, 0:1)");
            field.Changed = changed;
            return field;
        }

        void Place(string name, float x, float y, float width = -1f, float height = -1f)
        {
            var child = _view.GetChild(name);
            if (child == null)
                return;
            child.SetXY(x, y);
            if (width >= 0f)
                child.SetSize(width, height);
        }

        static void Text(GComponent root, string name, string value)
        {
            if (root != null && root.GetChild(name) is GTextField field)
                field.text = value;
        }

        void Hide(string name)
        {
            var child = _view.GetChild(name);
            if (child != null)
                child.visible = false;
        }

        void Add(RepeatedField<ulong> tags)
        {
            if (tags == _buff.GrantedTags && BuffRules.IsInstant(_buff))
            {
                return;
            }

            PanelTagPick.Show(id =>
            {
                if (id == 0 || tags.IndexOf(id) >= 0)
                {
                    return;
                }

                tags.Add(id);
                _commit();
            });
        }

        void Render(RepeatedField<ulong> tags, int index, GObject obj)
        {
            var captured = index;
            var row = (UI_ItemSpellLine)obj;
            row.m_title.text = BuffRules.Tag(tags[captured]);
            row.m_btnRemove.onClick.Set(() =>
            {
                if (captured < 0 || captured >= tags.Count)
                {
                    return;
                }

                tags.RemoveAt(captured);
                _commit();
            });
        }
    }

    static class BuffChoices
    {
        public static void Enum(GComboBox box, string[] labels, string[] values, int current)
        {
            var text = current.ToString();
            if (Array.IndexOf(values, text) >= 0)
            {
                box.items = labels;
                box.values = values;
                box.value = text;
                return;
            }

            var nextLabels = new string[labels.Length + 1];
            var nextValues = new string[values.Length + 1];
            nextLabels[0] = "未设置";
            nextValues[0] = text;
            Array.Copy(labels, 0, nextLabels, 1, labels.Length);
            Array.Copy(values, 0, nextValues, 1, values.Length);
            box.items = nextLabels;
            box.values = nextValues;
            box.value = text;
        }

        public static void Iterator(GComboBox box, ulong id)
        {
            var labels = new System.Collections.Generic.List<string>();
            var values = new System.Collections.Generic.List<string>();
            if (id == 0)
            {
                labels.Add("未设置");
                values.Add("0");
            }

            labels.Add("逻辑帧");
            values.Add(LibraryBuff.FrameIterator.Value.ToString());
            labels.Add("回合");
            values.Add(LibraryBuff.RoundIterator.Value.ToString());
            if (id != 0 && id != LibraryBuff.FrameIterator.Value && id != LibraryBuff.RoundIterator.Value)
            {
                labels.Add(new BuffIteratorId(id).ToString());
                values.Add(id.ToString());
            }

            box.items = labels.ToArray();
            box.values = values.ToArray();
            box.value = id.ToString();
        }
    }

    static class BuffInstant
    {
        public static void Apply(GComponent view, bool instant)
        {
            var controller = view == null ? null : view.GetController("cInstant");
            if (controller != null)
            {
                controller.selectedIndex = instant ? 1 : 0;
            }
        }
    }
}
