using System;
using FairyGUI;
using Google.Protobuf.Collections;
using PackageSpell;
using RebornFrame.Spell;

namespace UILogic
{
    sealed class BuffEffectSection
    {
        readonly BuffDefinitionConfig _buff;
        readonly Action _commit;
        readonly Controller _phase;
        readonly GButton _add;
        readonly GButton _update;
        readonly GButton _removeTab;
        readonly GList _list;
        readonly GTextField _note;
        readonly BuffEffectForm _form;
        int _selected = -1;
        bool _suppress;

        public BuffEffectSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _buff = buff;
            _commit = commit;
            _phase = view.GetController("cPhase");
            _add = (GButton)view.GetChild("btnAdd");
            _update = (GButton)view.GetChild("tabUpdate");
            _removeTab = (GButton)view.GetChild("tabRemove");
            _list = (GList)view.GetChild("effects");
            _note = (GTextField)view.GetChild("note");
            _form = new BuffEffectForm((GComponent)view.GetChild("form"), () => !BuffRules.IsInstant(buff), commit);
            _phase.onChanged.Add(OnPhase);
            _add.onClick.Set(Add);
            ((GButton)view.GetChild("btnRemove")).onClick.Set(Remove);
            _list.itemRenderer = Render;
            _list.onClickItem.Add(OnClick);
        }

        public void Refresh()
        {
            _suppress = true;
            var instant = BuffRules.IsInstant(_buff);
            _update.touchable = !instant;
            _update.grayed = instant;
            _removeTab.touchable = !instant;
            _removeTab.grayed = instant;
            _add.touchable = !instant || _phase.selectedIndex == 0;
            _add.grayed = instant && _phase.selectedIndex != 0;
            if (instant && _phase.selectedIndex != 0)
            {
                _phase.selectedIndex = 0;
            }

            _note.text = instant ? "瞬时只有创建效果，并且不能授予标签。" : "";
            var effects = Current();
            if (_selected >= effects.Count)
            {
                _selected = effects.Count - 1;
            }

            _list.numItems = effects.Count;
            _form.Show(_selected >= 0 ? effects[_selected] : null);
            _suppress = false;
        }

        void OnPhase()
        {
            if (_suppress)
            {
                return;
            }

            _selected = -1;
            Refresh();
        }

        void OnClick(EventContext context)
        {
            var index = _list.GetChildIndex((GObject)context.data);
            var effects = Current();
            if (index < 0 || index >= effects.Count)
            {
                return;
            }

            _selected = index;
            Refresh();
        }

        void Add()
        {
            if (BuffRules.IsInstant(_buff) && _phase.selectedIndex != 0)
            {
                return;
            }

            var effects = Current();
            effects.Add(BuffRules.NewCurrentValue());
            _selected = effects.Count - 1;
            _commit();
        }

        void Remove()
        {
            var effects = Current();
            if (_selected < 0 || _selected >= effects.Count)
            {
                return;
            }

            effects.RemoveAt(_selected);
            if (_selected >= effects.Count)
            {
                _selected = effects.Count - 1;
            }

            _commit();
        }

        void Render(int index, GObject obj)
        {
            var effect = Current()[index];
            var row = (UI_ItemSpell)obj;
            row.title = BuffRules.EffectTitle(effect);
            row.m_meta.text = BuffRules.EffectMeta(effect);
            row.m_cTone.selectedIndex = (int)UI_ItemSpell.EcTone.本源;
            row.selected = index == _selected;
        }

        RepeatedField<BuffEffectConfig> Current()
        {
            switch (_phase.selectedIndex)
            {
                case 1: return _buff.UpdateEffects;
                case 2: return _buff.RemoveEffects;
                default: return _buff.CreateEffects;
            }
        }
    }
}
