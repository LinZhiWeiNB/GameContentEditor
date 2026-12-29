using System;
using System.Collections.Generic;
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
            _clock.editable = false;
            _pickClock = view.GetChild("btnPickClock") as GButton;
            if (_pickClock == null)
            {
                var button = UI_ButtonSecondary.CreateInstance();
                button.name = "btnPickClock";
                button.title = "选择";
                view.AddChild(button);
                _pickClock = button;
            }

            _interval = (GTextInput)view.GetChild("inputInterval");
            _onCreate = view.GetChild("toggleOnCreate") as GButton;
            if (_onCreate == null)
            {
                var check = UI_ButtonCheck.CreateInstance();
                check.name = "toggleOnCreate";
                check.title = "创建时触发";
                view.AddChild(check);
                _onCreate = check;
            }

            SetLabel(view, "labelSignal", "事件");
            SetLabel(view, "labelSignalId", "事件");
            _signal = (GTextInput)view.GetChild("inputSignal");
            _signal.editable = false;
            _signal.promptText = "选择事件";
            Hide(view, "labelCooldown");
            Hide(view, "bgCooldown");
            Hide(view, "inputCooldown");
            Hide(view, "labelQuery");
            Hide(view, "comboQuery");
            Hide(view, "labelTags");
            Hide(view, "btnAddTag");
            Hide(view, "tags");
            Hide(view, "btnRemoveTrigger");
            var formula = view.GetChild("signalCondition") as GComponent;
            if (formula == null)
            {
                formula = UIPackage.CreateObject("PackageShared", "ItemFieldFormula") as GComponent;
                if (formula == null)
                    return;
                formula.name = "signalCondition";
                view.AddChild(formula);
            }

            Arrange(view);
            _condition = FormulaField.Bind(formula, "buff-event:" + buff.Id);
            if (_condition != null)
            {
                _condition.SetTitle("条件");
                _condition.SetPrompt("标签(目标, 0:1)");
                _condition.Changed = WriteCondition;
            }

            _effects = (GList)view.GetChild("triggerEffects");
            _form = new BuffEffectForm(
                (GComponent)view.GetChild("form"),
                () => !BuffRules.IsInstant(buff),
                commit,
                WritableEventFields);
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
            _onCreate.onChanged.Add(WriteOnCreate);
            _signal.onClick.Set(PickEvent);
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
                && _index < _buff.EventTriggers.Count;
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
            else if (_pick == Pick.Signal && _index >= _buff.EventTriggers.Count)
            {
                _pick = Pick.None;
                _index = -1;
            }

            _pickController.selectedIndex = (int)_pick;
            _periodics.numItems = _buff.PeriodicTriggers.Count;
            _signals.numItems = _buff.EventTriggers.Count;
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
                FormulaField.EventFields = null;
                return;
            }

            _onCreate.visible = false;
            _pickClock.visible = false;
            if (_pick == Pick.Signal && _index >= 0 && _index < _buff.EventTriggers.Count)
            {
                var trigger = _buff.EventTriggers[_index];
                _signal.text = EventTitle(trigger.EventId);
                ShowCondition(true);
                if (_condition != null)
                    _condition.SetText(FormulaField.Shown(trigger.Condition));
                FormulaField.EventFields = EventFieldNames(trigger.EventId);
            }
            else
            {
                ShowCondition(false);
                FormulaField.EventFields = null;
            }
        }

        void ShowCondition(bool visible)
        {
            if (_condition != null && _condition.View != null)
                _condition.View.visible = visible;
        }

        static void Arrange(GComponent view)
        {
            var width = view.width < 1200f ? 1568f : view.width;
            var height = view.height < 400f ? 776f : view.height;
            const float gap = 16f;
            const float leftW = 400f;
            const float midW = 440f;
            const float pad = 16f;
            var leftH = (height - gap) * 0.5f;
            var midX = leftW + gap;
            var rightX = midX + midW + gap;
            var rightW = width - rightX;
            var fieldX = midX + pad;
            var inner = midW - pad * 2f;

            Box(view, "cardPeriodic", 0, 0, leftW, leftH);
            Place(view, "labelPeriodic", pad, pad);
            Size(view, "labelPeriodic", 160, 28);
            var addX = leftW - pad - 88f - 8f - 88f;
            var removeX = leftW - pad - 88f;
            Box(view, "btnAddPeriodic", addX, pad, 88, 28);
            Box(view, "btnRemovePeriodic", removeX, pad, 88, 28);
            Box(view, "periodics", 8, 56, leftW - 16f, leftH - 68f);

            var signalY = leftH + gap;
            Box(view, "cardSignal", 0, signalY, leftW, leftH);
            Place(view, "labelSignal", pad, signalY + pad);
            Size(view, "labelSignal", 160, 28);
            Box(view, "btnAddSignal", addX, signalY + pad, 88, 28);
            Box(view, "btnRemoveSignal", removeX, signalY + pad, 88, 28);
            Box(view, "signals", 8, signalY + 56f, leftW - 16f, leftH - 68f);

            Box(view, "emptyHint", midX, pad, width - midX - pad, 28);

            Box(view, "cardPeriodicFields", midX, 0, midW, 270);
            Place(view, "labelScope", fieldX, 16);
            Size(view, "labelScope", inner, 22);
            Box(view, "bgClock", fieldX, 42, inner - 92f, 32);
            Box(view, "inputClock", fieldX + 12f, 42, inner - 116f, 32);
            Box(view, "btnPickClock", fieldX + inner - 84f, 42, 84, 32);
            Place(view, "labelIterator", fieldX, 86);
            Size(view, "labelIterator", inner, 22);
            Box(view, "comboIterator", fieldX, 112, inner, 32);
            Place(view, "labelInterval", fieldX, 156);
            Size(view, "labelInterval", inner, 22);
            Box(view, "bgInterval", fieldX, 182, inner, 32);
            Box(view, "inputInterval", fieldX + 12f, 182, inner - 24f, 32);
            Box(view, "toggleOnCreate", fieldX, 226, 220, 28);

            const float formulaY = 86f;
            const float formulaH = 320f;
            Box(view, "cardSignalFields", midX, 0, midW, formulaY + formulaH + pad);
            Place(view, "labelSignalId", fieldX, 16);
            Size(view, "labelSignalId", inner, 22);
            Box(view, "bgSignal", fieldX, 42, inner, 32);
            Box(view, "inputSignal", fieldX + 12f, 42, inner - 24f, 32);
            Box(view, "signalCondition", fieldX, formulaY, inner, formulaH);

            const float effectListH = 168f;
            var effectCardH = 56f + effectListH + 12f;
            Box(view, "cardEffects", rightX, 0, rightW, effectCardH);
            Place(view, "labelEffects", rightX + pad, pad);
            Size(view, "labelEffects", 160, 28);
            var effectRemoveX = rightX + rightW - pad - 88f;
            Box(view, "btnAddEffect", effectRemoveX - 8f - 88f, pad, 88, 28);
            Box(view, "btnRemoveEffect", effectRemoveX, pad, 88, 28);
            Box(view, "triggerEffects", rightX + 8f, 56f, rightW - 16f, effectListH);
            var formY = effectCardH + gap;
            Box(view, "form", rightX, formY, rightW, height - formY);
        }

        static void Place(GComponent view, string name, float x, float y)
        {
            var child = view.GetChild(name);
            if (child != null)
                child.SetXY(x, y);
        }

        static void Size(GComponent view, string name, float width, float height)
        {
            var child = view.GetChild(name);
            if (child != null)
                child.SetSize(width, height);
        }

        static void Box(GComponent view, string name, float x, float y, float width, float height)
        {
            var child = view.GetChild(name);
            if (child == null)
                return;
            child.SetXY(x, y);
            child.SetSize(width, height);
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
            if (index < 0 || index >= _buff.EventTriggers.Count)
            {
                return;
            }

            _pick = Pick.Signal;
            _index = index;
            _effect = _buff.EventTriggers[index].Effects.Count > 0 ? 0 : -1;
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

            _buff.EventTriggers.Add(new BuffEventTriggerConfig
            {
                Condition = FormulaField.DefaultCondition,
            });
            _pick = Pick.Signal;
            _index = _buff.EventTriggers.Count - 1;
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
            if (_pick != Pick.Signal || _index < 0 || _index >= _buff.EventTriggers.Count)
                return;
            _buff.EventTriggers.RemoveAt(_index);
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

        void PickEvent()
        {
            var trigger = Signal();
            if (_suppress || trigger == null)
                return;

            var events = new List<BuffEventBase>();
            BuffEvents.Copy(events);
            var items = new List<string>(events.Count);
            for (var index = 0; index < events.Count; index++)
                items.Add(events[index].Name + "  " + events[index].Id);

            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "选择事件",
                Hint = "事件由项目里的事件类提供。条件和效果公式可以读它的字段。",
                Items = items,
                OnPick = chosen =>
                {
                    var at = items.IndexOf(chosen);
                    if (at < 0)
                        return;
                    var id = events[at].Id.Value;
                    if (id == trigger.EventId)
                        return;
                    trigger.EventId = id;
                    _commit();
                    Refresh();
                },
            });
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
            var row = obj as GButton;
            if (row == null)
                return;
            row.title = "每 " + trigger.Interval + " 步";
            var meta = row.GetChild("meta") as GTextField;
            if (meta != null)
            {
                meta.text = BuffRules.Tag(trigger.ClockTag)
                    + " · "
                    + BuffRules.Match(trigger.Match)
                    + (trigger.TriggerOnCreate ? " · 创建时触发" : "");
            }

            var tone = row.GetController("cTone");
            if (tone != null)
                tone.selectedIndex = 0;
            row.selected = _pick == Pick.Periodic && index == _index;
        }

        void RenderSignal(int index, GObject obj)
        {
            var trigger = _buff.EventTriggers[index];
            var row = obj as GButton;
            if (row == null)
                return;
            row.title = EventTitle(trigger.EventId);
            var meta = row.GetChild("meta") as GTextField;
            if (meta != null)
                meta.text = FormulaField.Shown(trigger.Condition);
            var tone = row.GetController("cTone");
            if (tone != null)
                tone.selectedIndex = 0;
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
            var row = obj as GButton;
            if (row == null)
                return;
            row.title = BuffRules.EffectTitle(effect);
            var meta = row.GetChild("meta") as GTextField;
            if (meta != null)
                meta.text = BuffRules.EffectMeta(effect);
            var tone = row.GetController("cTone");
            if (tone != null)
                tone.selectedIndex = 0;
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

        BuffEventTriggerConfig Signal()
        {
            if (_pick != Pick.Signal || _index < 0 || _index >= _buff.EventTriggers.Count)
            {
                return null;
            }

            return _buff.EventTriggers[_index];
        }

        static string EventTitle(ulong id)
        {
            if (id == 0)
                return "未选择事件";

            var found = BuffEvents.Find(new BuffEventId(id));
            return found == null ? new BuffEventId(id).ToString() : found.Name;
        }

        string[] WritableEventFields()
        {
            var trigger = Signal();
            if (trigger == null)
            {
                return null;
            }

            if (trigger.EventId == 0)
            {
                return Array.Empty<string>();
            }

            var found = BuffEvents.Find(new BuffEventId(trigger.EventId));
            if (found == null || found.Fields == null || found.Fields.Length == 0)
            {
                return Array.Empty<string>();
            }

            var names = new List<string>();
            for (var index = 0; index < found.Fields.Length; index++)
            {
                var field = found.Fields[index];
                if (field.Writable && !string.IsNullOrEmpty(field.Name))
                {
                    names.Add(field.Name);
                }
            }

            return names.ToArray();
        }

        static string[] EventFieldNames(ulong id)
        {
            var found = BuffEvents.Find(new BuffEventId(id));
            if (found == null || found.Fields == null || found.Fields.Length == 0)
                return null;

            var names = new string[found.Fields.Length];
            for (var index = 0; index < found.Fields.Length; index++)
                names[index] = found.Fields[index].Name;
            return names;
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
