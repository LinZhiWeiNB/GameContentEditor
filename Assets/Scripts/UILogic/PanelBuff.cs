using System;
using FairyGUI;
using Google.Protobuf.Collections;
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
            ((GTextField)view.GetChild("title")).text = "Buff " + new BuffId(_buff.Id);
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
            _steps.onFocusOut.Add(WriteSteps);
            _scope.onChanged.Add(WriteScope);
            _iterator.onChanged.Add(WriteIterator);
            _clock.onFocusOut.Add(WriteClock);
        }

        public void Refresh()
        {
            _suppress = true;
            var enabled = (BuffDurationPolicy)_buff.DurationPolicy == BuffDurationPolicy.Duration;
            _steps.text = _buff.DurationSteps.ToString();
            BuffChoices.Enum(_scope, new[] { "全局", "目标", "来源" }, new[] { "0", "1", "2" }, _buff.DurationScope);
            BuffChoices.Iterator(_iterator, _buff.DurationIterator);
            _clock.text = _buff.DurationIterator == 0 ? "" : new BuffIteratorId(_buff.DurationIterator).ToString();
            Enable(_steps, enabled);
            Enable(_scope, enabled);
            Enable(_iterator, enabled);
            Enable(_clock, enabled);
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

        void WriteScope()
        {
            if (_suppress || !int.TryParse(_scope.value, out var scope) || scope == _buff.DurationScope)
            {
                return;
            }

            _buff.DurationScope = scope;
            _commit();
        }

        void WriteIterator()
        {
            if (_suppress || !ulong.TryParse(_iterator.value, out var id) || id == _buff.DurationIterator)
            {
                return;
            }

            _buff.DurationIterator = id;
            _commit();
        }

        void WriteClock()
        {
            if (_suppress)
            {
                return;
            }

            var text = (_clock.text ?? "").Trim();
            if (text.Length == 0)
            {
                _commit();
                return;
            }

            if (!BuffRules.TryParsePair(text, out var id) || id == _buff.DurationIterator)
            {
                _commit();
                return;
            }

            _buff.DurationIterator = id;
            _commit();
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
        readonly GComboBox _requirement;
        readonly GList _required;
        readonly GList _immunity;
        readonly GList _granted;
        readonly GButton _addGranted;
        bool _suppress;

        public BuffTagSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _view = view;
            _buff = buff;
            _commit = commit;
            _requirement = (GComboBox)view.GetChild("comboRequirement");
            _required = (GList)view.GetChild("listRequired");
            _immunity = (GList)view.GetChild("listImmunity");
            _granted = (GList)view.GetChild("listGranted");
            _addGranted = (GButton)view.GetChild("btnAddGranted");
            _requirement.onChanged.Add(WriteRequirement);
            ((GButton)view.GetChild("btnAddRequired")).onClick.Set(() => Add(_buff.RequiredTags));
            ((GButton)view.GetChild("btnAddImmunity")).onClick.Set(() => Add(_buff.ImmunityTags));
            _addGranted.onClick.Set(() => Add(_buff.GrantedTags));
            _required.itemRenderer = (index, obj) => Render(_buff.RequiredTags, index, obj);
            _immunity.itemRenderer = (index, obj) => Render(_buff.ImmunityTags, index, obj);
            _granted.itemRenderer = (index, obj) => Render(_buff.GrantedTags, index, obj);
        }

        public void Refresh()
        {
            _suppress = true;
            BuffInstant.Apply(_view, BuffRules.IsInstant(_buff));
            BuffChoices.Enum(
                _requirement,
                new[] { "无", "全部满足", "满足任意", "全部不满足" },
                new[] { "0", "1", "2", "3" },
                _buff.Requirement);
            _required.numItems = _buff.RequiredTags.Count;
            _immunity.numItems = _buff.ImmunityTags.Count;
            _granted.numItems = _buff.GrantedTags.Count;
            _suppress = false;
        }

        void WriteRequirement()
        {
            if (_suppress || !int.TryParse(_requirement.value, out var value) || value == _buff.Requirement)
            {
                return;
            }

            _buff.Requirement = value;
            _commit();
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
