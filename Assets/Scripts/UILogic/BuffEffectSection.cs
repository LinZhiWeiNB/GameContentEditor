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
        readonly GComponent _view;
        readonly Action _commit;
        readonly Controller _phase;
        readonly GButton _add;
        readonly GList _list;
        readonly GTextField _note;
        readonly BuffEffectForm _form;
        int _selected = -1;
        bool _suppress;

        public BuffEffectSection(GComponent view, BuffDefinitionConfig buff, Action commit)
        {
            _buff = buff;
            _view = view;
            _commit = commit;
            _phase = view.GetController("cPhase");
            _add = (GButton)view.GetChild("btnAdd");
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
            BuffInstant.Apply(_view, instant);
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
