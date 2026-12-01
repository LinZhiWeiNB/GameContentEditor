using System;
using FairyGUI;
using Google.Protobuf.Collections;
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
        readonly GList _periodics;
        readonly GList _signals;
        readonly GComboBox _scope;
        readonly GComboBox _iterator;
        readonly GTextInput _clock;
        readonly GTextInput _interval;
        readonly GTextInput _signal;
        readonly GTextInput _cooldown;
        readonly GComboBox _query;
        readonly GList _tags;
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
            _periodics = (GList)view.GetChild("periodics");
            _signals = (GList)view.GetChild("signals");
            _scope = (GComboBox)view.GetChild("comboScope");
            _iterator = (GComboBox)view.GetChild("comboIterator");
            _clock = (GTextInput)view.GetChild("inputClock");
            _interval = (GTextInput)view.GetChild("inputInterval");
            _signal = (GTextInput)view.GetChild("inputSignal");
            _cooldown = (GTextInput)view.GetChild("inputCooldown");
            _query = (GComboBox)view.GetChild("comboQuery");
            _tags = (GList)view.GetChild("tags");
            _effects = (GList)view.GetChild("triggerEffects");
            _form = new BuffEffectForm((GComponent)view.GetChild("form"), () => !BuffRules.IsInstant(buff), commit);
            _addPeriodic.onClick.Set(AddPeriodic);
            _addSignal.onClick.Set(AddSignal);
            ((GButton)view.GetChild("btnAddTag")).onClick.Set(AddTag);
            ((GButton)view.GetChild("btnAddEffect")).onClick.Set(AddEffect);
            ((GButton)view.GetChild("btnRemoveEffect")).onClick.Set(RemoveEffect);
            ((GButton)view.GetChild("btnRemoveTrigger")).onClick.Set(RemoveTrigger);
            _periodics.itemRenderer = RenderPeriodic;
            _signals.itemRenderer = RenderSignal;
            _effects.itemRenderer = RenderEffect;
            _tags.itemRenderer = RenderTag;
            _periodics.onClickItem.Add(OnPeriodic);
            _signals.onClickItem.Add(OnSignal);
            _effects.onClickItem.Add(OnEffect);
            _scope.onChanged.Add(WriteScope);
            _iterator.onChanged.Add(WriteIterator);
            _clock.onFocusOut.Add(WriteClock);
            _interval.onFocusOut.Add(WriteInterval);
            _signal.onFocusOut.Add(WriteSignal);
            _cooldown.onFocusOut.Add(WriteCooldown);
            _query.onChanged.Add(WriteQuery);
        }

        public void Refresh()
        {
            _suppress = true;
            var instant = BuffRules.IsInstant(_buff);
            _addPeriodic.touchable = !instant;
            _addPeriodic.grayed = instant;
            _addSignal.touchable = !instant;
            _addSignal.grayed = instant;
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
                BuffChoices.Enum(_scope, new[] { "全局", "目标", "来源" }, new[] { "0", "1", "2" }, trigger.Scope);
                BuffChoices.Iterator(_iterator, trigger.IteratorId);
                _clock.text = trigger.IteratorId == 0 ? "" : new BuffIteratorId(trigger.IteratorId).ToString();
                _interval.text = trigger.Interval.ToString();
                _tags.numItems = 0;
                return;
            }

            if (_pick == Pick.Signal && _index >= 0 && _index < _buff.SignalTriggers.Count)
            {
                var trigger = _buff.SignalTriggers[_index];
                _signal.text = trigger.SignalId == 0 ? "" : new BuffSignalId(trigger.SignalId).ToString();
                _cooldown.text = trigger.Interval.ToString();
                BuffChoices.Enum(
                    _query,
                    new[] { "未设置", "全部满足", "满足任意", "全部不满足" },
                    new[] { "0", "1", "2", "3" },
                    trigger.Query);
                _tags.numItems = trigger.Tags.Count;
            }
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
                Scope = (int)BuffClockScope.Global,
                IteratorId = LibraryBuff.FrameIterator.Value,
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
                Query = (int)BuffTagQuery.All,
            });
            _pick = Pick.Signal;
            _index = _buff.SignalTriggers.Count - 1;
            _effect = -1;
            _commit();
        }

        void RemoveTrigger()
        {
            if (_pick == Pick.Periodic && _index >= 0 && _index < _buff.PeriodicTriggers.Count)
            {
                _buff.PeriodicTriggers.RemoveAt(_index);
            }
            else if (_pick == Pick.Signal && _index >= 0 && _index < _buff.SignalTriggers.Count)
            {
                _buff.SignalTriggers.RemoveAt(_index);
            }
            else
            {
                return;
            }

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

        void AddTag()
        {
            var trigger = Signal();
            if (trigger == null)
            {
                return;
            }

            PanelTagPick.Show(id =>
            {
                if (id == 0 || trigger.Tags.IndexOf(id) >= 0)
                {
                    return;
                }

                trigger.Tags.Add(id);
                _commit();
            });
        }

        void WriteScope()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null || !int.TryParse(_scope.value, out var scope) || scope == trigger.Scope)
            {
                return;
            }

            trigger.Scope = scope;
            _commit();
        }

        void WriteIterator()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null || !ulong.TryParse(_iterator.value, out var id) || id == trigger.IteratorId)
            {
                return;
            }

            trigger.IteratorId = id;
            _commit();
        }

        void WriteClock()
        {
            var trigger = Periodic();
            if (_suppress || trigger == null)
            {
                return;
            }

            var text = (_clock.text ?? "").Trim();
            if (text.Length == 0 || !BuffRules.TryParsePair(text, out var id) || id == trigger.IteratorId)
            {
                _commit();
                return;
            }

            trigger.IteratorId = id;
            _commit();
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

        void WriteQuery()
        {
            var trigger = Signal();
            if (_suppress || trigger == null || !int.TryParse(_query.value, out var query) || query == trigger.Query)
            {
                return;
            }

            trigger.Query = query;
            _commit();
        }

        void RenderPeriodic(int index, GObject obj)
        {
            var trigger = _buff.PeriodicTriggers[index];
            var row = (UI_ItemSpell)obj;
            row.title = "每 " + trigger.Interval + " 步";
            row.m_meta.text = BuffRules.Scope(trigger.Scope) + " · " + BuffRules.Iterator(trigger.IteratorId);
            row.m_cTone.selectedIndex = (int)UI_ItemSpell.EcTone.本源;
            row.selected = _pick == Pick.Periodic && index == _index;
        }

        void RenderSignal(int index, GObject obj)
        {
            var trigger = _buff.SignalTriggers[index];
            var row = (UI_ItemSpell)obj;
            row.title = trigger.SignalId == 0 ? "未设置信号" : new BuffSignalId(trigger.SignalId).ToString();
            row.m_meta.text = "冷却 " + trigger.Interval + " · " + BuffRules.Query(trigger.Query);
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

        void RenderTag(int index, GObject obj)
        {
            var trigger = Signal();
            if (trigger == null || index >= trigger.Tags.Count)
            {
                return;
            }

            var captured = index;
            var row = (UI_ItemSpellLine)obj;
            row.m_title.text = BuffRules.Tag(trigger.Tags[captured]);
            row.m_btnRemove.onClick.Set(() =>
            {
                if (captured < 0 || captured >= trigger.Tags.Count)
                {
                    return;
                }

                trigger.Tags.RemoveAt(captured);
                _commit();
            });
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
