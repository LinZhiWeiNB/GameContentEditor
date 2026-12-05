using System;
using FairyGUI;
using Google.Protobuf.Collections;
using PackageCommon;
using PackageSpell;
using RebornFrame.Spell;

namespace UILogic
{
    sealed class BuffTriggerSection
    {
        enum Pick
        {
            None = 0,
            Periodic = 1,
            Signal = 2,
        }

        readonly BuffDefinitionConfig _buff;
        readonly Action _commit;
        readonly Controller _pickController;
        readonly GButton _addPeriodic;
        readonly GButton _addSignal;
        readonly GButton _removePeriodic;
        readonly GButton _removeSignal;
        readonly GList _periodics;
        readonly GList _signals;
        readonly GComboBox _scope;
        readonly GComboBox _iterator;
        readonly GTextInput _clock;
        readonly GButton _pickClock;
        readonly GTextInput _interval;
        readonly GButton _onCreate;
        readonly GTextInput _signal;
        readonly GTextInput _cooldown;
        readonly FormulaField _condition;
        readonly GList _effects;
        readonly BuffEffectForm _form;
        Pick _pick;
        int _index = -1;
        int _effect = -1;
        bool _suppress;

        public BuffTriggerSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _buff = buff;
            _commit = commit;
            _pickController = view.GetController("cPick");
            _addPeriodic = (GButton)view.GetChild("btnAddPeriodic");
            _addSignal = (GButton)view.GetChild("btnAddSignal");
            _removePeriodic = view.GetChild("btnRemovePeriodic") as GButton;
            _removeSignal = view.GetChild("btnRemoveSignal") as GButton;
            _periodics = (GList)view.GetChild("periodics");
            _signals = (GList)view.GetChild("signals");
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
                clockBg.SetXY(596, 0);
                clockBg.SetSize(268, 32);
            }

            _clock.SetXY(608, 0);
            _clock.SetSize(244, 32);
            _clock.editable = false;
            Place(view, "labelInterval", 468, 88);
            Place(view, "bgInterval", 596, 88);
            _pickClock = view.GetChild("btnPickClock") as GButton;
            if (_pickClock == null)
            {
                var button = UI_ButtonSecondary.CreateInstance();
                button.name = "btnPickClock";
                button.title = "选择";
                button.SetXY(876, 0);
                button.SetSize(80, 32);
                view.AddChild(button);
                _pickClock = button;
            }
            _interval = (GTextInput)view.GetChild("inputInterval");
            _interval.SetXY(608, 88);
            _onCreate = view.GetChild("toggleOnCreate") as GButton;
            if (_onCreate == null)
            {
                var check = UI_ButtonCheck.CreateInstance();
                check.name = "toggleOnCreate";
                check.title = "创建时触发";
                check.SetXY(596, 132);
                check.SetSize(200, 28);
                view.AddChild(check);
                _onCreate = check;
            }

            _signal = (GTextInput)view.GetChild("inputSignal");
            _cooldown = (GTextInput)view.GetChild("inputCooldown");
            Hide(view, "labelQuery");
            Hide(view, "comboQuery");
            Hide(view, "labelTags");
            Hide(view, "btnAddTag");
            Hide(view, "tags");
            var formula = view.GetChild("signalCondition") as GComponent;
            if (formula == null)
            {
                formula = UI_ItemFieldFormula.CreateInstance();
                formula.name = "signalCondition";
                formula.SetXY(468, 88);
                formula.SetSize(488, 240);
                view.AddChild(formula);
            }

            _condition = FormulaField.Bind(formula, "buff-signal:" + buff.Id);
            if (_condition != null)
            {
                _condition.SetTitle("条件");
                _condition.SetPrompt("标签(目标, 0:1)");
                _condition.Changed = WriteCondition;
            }

            _effects = (GList)view.GetChild("triggerEffects");
            _form = new BuffEffectForm((GComponent)view.GetChild("form"), () => !BuffRules.IsInstant(buff), commit);
            _addPeriodic.onClick.Set(AddPeriodic);
            _addSignal.onClick.Set(AddSignal);
            if (_removePeriodic != null)
                _removePeriodic.onClick.Set(RemovePeriodic);
            if (_removeSignal != null)
                _removeSignal.onClick.Set(RemoveSignal);
            ((GButton)view.GetChild("btnAddEffect")).onClick.Set(AddEffect);
            ((GButton)view.GetChild("btnRemoveEffect")).onClick.Set(RemoveEffect);
            ((GButton)view.GetChild("btnRemoveTrigger")).onClick.Set(RemoveTrigger);
            _periodics.itemRenderer = RenderPeriodic;
            _signals.itemRenderer = RenderSignal;
            _effects.itemRenderer = RenderEffect;
            _periodics.onClickItem.Add(OnPeriodic);
            _signals.onClickItem.Add(OnSignal);
            _effects.onClickItem.Add(OnEffect);
            _iterator.onChanged.Add(WriteMatch);
            _pickClock.onClick.Set(PickClock);
            _clock.onClick.Set(PickClock);
            _interval.onFocusOut.Add(WriteInterval);
            _onCreate.SetXY(596, 132);
            _onCreate.onChanged.Add(WriteOnCreate);
            _signal.onFocusOut.Add(WriteSignal);
            _cooldown.onFocusOut.Add(WriteCooldown);
            ShowCondition(false);
        }

        public void Refresh()
        {
            _suppress = true;
            var instant = BuffRules.IsInstant(_buff);
            _addPeriodic.touchable = !instant;
            _addPeriodic.grayed = instant;
            _addSignal.touchable = !instant;
            _addSignal.grayed = instant;
            var periodicSelected = !instant
                && _pick == Pick.Periodic
                && _index >= 0
                && _index < _buff.PeriodicTriggers.Count;
            var signalSelected = !instant
                && _pick == Pick.Signal
                && _index >= 0
                && _index < _buff.SignalTriggers.Count;
            if (_removePeriodic != null)
            {
                _removePeriodic.touchable = periodicSelected;
                _removePeriodic.grayed = !periodicSelected;
            }

            if (_removeSignal != null)
            {
                _removeSignal.touchable = signalSelected;
                _removeSignal.grayed = !signalSelected;
            }
            if (instant)
            {
                _pick = Pick.None;
                _index = -1;
                _effect = -1;
            }
            else if (_pick == Pick.Periodic && _index >= _buff.PeriodicTriggers.Count)
            {
                _pick = Pick.None;
                _index = -1;
            }
            else if (_pick == Pick.Signal && _index >= _buff.SignalTriggers.Count)
            {
                _pick = Pick.None;
                _index = -1;
            }

            _pickController.selectedIndex = (int)_pick;
            _periodics.numItems = _buff.PeriodicTriggers.Count;
            _signals.numItems = _buff.SignalTriggers.Count;
            FillFields();
            var effects = Effects();
            if (effects == null || _effect >= effects.Count)
            {
                _effect = effects == null || effects.Count == 0 ? -1 : effects.Count - 1;
            }

            _effects.numItems = effects == null ? 0 : effects.Count;
            _form.Show(effects != null && _effect >= 0 ? effects[_effect] : null);
            _suppress = false;
        }

        void FillFields()
        {
            if (_pick == Pick.Periodic && _index >= 0 && _index < _buff.PeriodicTriggers.Count)
            {
                var trigger = _buff.PeriodicTriggers[_index];
                var match = trigger.Match == 0 ? (int)TagMatch.Downward : trigger.Match;
                BuffChoices.Enum(_iterator, new[] { "精确", "向上", "向下", "任意" }, new[] { "1", "2", "3", "4" }, match);
                _clock.text = trigger.ClockTag == 0 ? "" : BuffRules.Tag(trigger.ClockTag);
                _clock.promptText = "选择时钟 Tag";
                _interval.text = trigger.Interval.ToString();
                _onCreate.selected = trigger.TriggerOnCreate;
                _onCreate.visible = true;
                _pickClock.visible = true;
                ShowCondition(false);
                return;
            }

            _onCreate.visible = false;
            _pickClock.visible = false;
            if (_pick == Pick.Signal && _index >= 0 && _index < _buff.SignalTriggers.Count)
            {
                var trigger = _buff.SignalTriggers[_index];
                _signal.text = trigger.SignalId == 0 ? "" : new BuffSignalId(trigger.SignalId).ToString();
                _cooldown.text = trigger.Interval.ToString();
                ShowCondition(true);
                if (_condition != null)
                    _condition.SetText(FormulaField.Shown(trigger.Condition));
            }
            else
            {
                ShowCondition(false);
            }
        }

        void ShowCondition(bool visible)
        {
            if (_condition != null && _condition.View != null)
                _condition.View.visible = visible;
        }

        static void Place(GComponent view, string name, float x, float y)
        {
            var child = view.GetChild(name);
            if (child != null)
                child.SetXY(x, y);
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

        void OnPeriodic(EventContext context)
        {
            var index = _periodics.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _buff.PeriodicTriggers.Count)
            {
                return;
            }

            _pick = Pick.Periodic;
            _index = index;
            _effect = _buff.PeriodicTriggers[index].Effects.Count > 0 ? 0 : -1;
            Refresh();
        }

        void OnSignal(EventContext context)
        {
            var index = _signals.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _buff.SignalTriggers.Count)
            {
                return;
            }

            _pick = Pick.Signal;
            _index = index;
            _effect = _buff.SignalTriggers[index].Effects.Count > 0 ? 0 : -1;
            Refresh();
        }

        void OnEffect(EventContext context)
        {
            var effects = Effects();
            var index = _effects.GetChildIndex((GObject)context.data);
            if (effects == null || index < 0 || index >= effects.Count)
            {
                return;
            }

            _effect = index;
            Refresh();
        }

        void AddPeriodic()
        {
            if (BuffRules.IsInstant(_buff))
            {
                return;
            }

            _buff.PeriodicTriggers.Add(new BuffPeriodicTriggerConfig
            {
                Match = (int)TagMatch.Downward,
                Interval = 1,
            });
            _pick = Pick.Periodic;
            _index = _buff.PeriodicTriggers.Count - 1;
            _effect = -1;
            _commit();
        }

        void AddSignal()
        {
            if (BuffRules.IsInstant(_buff))
            {
                return;
            }

            _buff.SignalTriggers.Add(new BuffSignalTriggerConfig
            {
                Condition = FormulaField.DefaultCondition,
            });
            _pick = Pick.Signal;
            _index = _buff.SignalTriggers.Count - 1;
            _effect = -1;
            _commit();
        }

        void RemovePeriodic()
        {
            if (_pick != Pick.Periodic || _index < 0 || _index >= _buff.PeriodicTriggers.Count)
                return;
            _buff.PeriodicTriggers.RemoveAt(_index);
            ClearPick();
        }

        void RemoveSignal()
        {
            if (_pick != Pick.Signal || _index < 0 || _index >= _buff.SignalTriggers.Count)
                return;
            _buff.SignalTriggers.RemoveAt(_index);
            ClearPick();
        }

        void RemoveTrigger()
        {
            if (_pick == Pick.Periodic)
                RemovePeriodic();
            else if (_pick == Pick.Signal)
                RemoveSignal();
        }

        void ClearPick()
        {
            _pick = Pick.None;
            _index = -1;
            _effect = -1;
            _commit();
        }

        void AddEffect()
        {
            var effects = Effects();
            if (effects == null)
            {
                return;
            }

            effects.Add(BuffRules.NewCurrentValue());
            _effect = effects.Count - 1;
            _commit();
        }

        void RemoveEffect()
        {
            var effects = Effects();
            if (effects == null || _effect < 0 || _effect >= effects.Count)
            {
                return;
            }

            effects.RemoveAt(_effect);
            if (_effect >= effects.Count)
            {
                _effect = effects.Count - 1;
            }

            _commit();
        }

        void WriteMatch()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null || !int.TryParse(_iterator.value, out var match) || match == trigger.Match)
                return;

            trigger.Match = match;
            _commit();
        }

        void PickClock()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null)
                return;

            PanelTagPick.Show(id =>
            {
                if (id == trigger.ClockTag)
                    return;
                trigger.ClockTag = id;
                _commit();
                Refresh();
            });
        }

        void WriteInterval()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null)
            {
                return;
            }

            if (!int.TryParse((_interval.text ?? "").Trim(), out var interval))
            {
                _commit();
                return;
            }

            if (interval < 1)
            {
                interval = 1;
            }

            if (interval == trigger.Interval)
            {
                return;
            }

            trigger.Interval = interval;
            _commit();
        }

        void WriteOnCreate()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null || _onCreate.selected == trigger.TriggerOnCreate)
                return;

            trigger.TriggerOnCreate = _onCreate.selected;
            _commit();
        }

        void WriteSignal()
        {
            var trigger = Signal();
            if (_suppress || trigger == null)
            {
                return;
            }

            var text = (_signal.text ?? "").Trim();
            if (text.Length == 0)
            {
                if (trigger.SignalId == 0)
                {
                    return;
                }

                trigger.SignalId = 0;
                _commit();
                return;
            }

            if (!BuffRules.TryParsePair(text, out var id) || id == trigger.SignalId)
            {
                _commit();
                return;
            }

            trigger.SignalId = id;
            _commit();
        }

        void WriteCooldown()
        {
            var trigger = Signal();
            if (_suppress || trigger == null)
            {
                return;
            }

            if (!int.TryParse((_cooldown.text ?? "").Trim(), out var interval))
            {
                _commit();
                return;
            }

            if (interval < 0)
            {
                interval = 0;
            }

            if (interval == trigger.Interval)
            {
                return;
            }

            trigger.Interval = interval;
            _commit();
        }

        void WriteCondition()
        {
            var trigger = Signal();
            if (_suppress || trigger == null || _condition == null)
                return;
            var text = _condition.Text ?? "";
            if (text == (trigger.Condition ?? ""))
                return;
            trigger.Condition = text;
            _commit();
        }

        void RenderPeriodic(int index, GObject obj)
        {
            var trigger = _buff.PeriodicTriggers[index];
            var row = (UI_ItemSpell)obj;
            row.title = "每 " + trigger.Interval + " 步";
            row.m_meta.text = BuffRules.Tag(trigger.ClockTag)
                + " · "
                + BuffRules.Match(trigger.Match)
                + (trigger.TriggerOnCreate ? " · 创建时触发" : "");
            row.m_cTone.selectedIndex = (int)UI_ItemSpell.EcTone.本源;
            row.selected = _pick == Pick.Periodic && index == _index;
        }

        void RenderSignal(int index, GObject obj)
        {
            var trigger = _buff.SignalTriggers[index];
            var row = (UI_ItemSpell)obj;
            row.title = trigger.SignalId == 0 ? "未设置信号" : new BuffSignalId(trigger.SignalId).ToString();
            var condition = FormulaField.Shown(trigger.Condition);
            row.m_meta.text = "冷却 " + trigger.Interval + " · " + condition;
            row.m_cTone.selectedIndex = (int)UI_ItemSpell.EcTone.本源;
            row.selected = _pick == Pick.Signal && index == _index;
        }

        void RenderEffect(int index, GObject obj)
        {
            var effects = Effects();
            if (effects == null || index >= effects.Count)
            {
                return;
            }

            var effect = effects[index];
            var row = (UI_ItemSpell)obj;
            row.title = BuffRules.EffectTitle(effect);
            row.m_meta.text = BuffRules.EffectMeta(effect);
            row.m_cTone.selectedIndex = (int)UI_ItemSpell.EcTone.本源;
            row.selected = index == _effect;
        }

        BuffPeriodicTriggerConfig Periodic()
        {
            if (_pick != Pick.Periodic || _index < 0 || _index >= _buff.PeriodicTriggers.Count)
            {
                return null;
            }

            return _buff.PeriodicTriggers[_index];
        }

        BuffSignalTriggerConfig Signal()
        {
            if (_pick != Pick.Signal || _index < 0 || _index >= _buff.SignalTriggers.Count)
            {
                return null;
            }

            return _buff.SignalTriggers[_index];
        }

        RepeatedField<BuffEffectConfig> Effects()
        {
            var periodic = Periodic();
            if (periodic != null)
            {
                return periodic.Effects;
            }

            var signal = Signal();
            return signal == null ? null : signal.Effects;
        }
    }
}
