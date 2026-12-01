using System;
using System.Collections.Generic;
using FairyGUI;
using Google.Protobuf;
using RebornFrame.Spell;

namespace UILogic
{
    sealed class BuffEffectForm
    {
        readonly GComponent _view;
        readonly Controller _kind;
        readonly GComboBox _kindBox;
        readonly GComboBox _attribute;
        readonly GComboBox _channel;
        readonly GTextInput _value;
        readonly GTextField _hint;
        readonly GTextInput _order;
        readonly GTextField _tag;
        readonly GTextField _custom;
        readonly Func<bool> _allowGrant;
        readonly Action _committed;
        readonly List<AttributeDefinitionConfig> _attributes = new List<AttributeDefinitionConfig>();
        BuffEffectConfig _effect;
        bool _suppress;

        public BuffEffectForm(GComponent view, Func<bool> allowGrant, Action committed)
        {
            _view = view;
            _allowGrant = allowGrant;
            _committed = committed;
            _kind = view.GetController("cKind");
            _kindBox = (GComboBox)view.GetChild("comboKind");
            _attribute = (GComboBox)view.GetChild("comboAttribute");
            _channel = (GComboBox)view.GetChild("comboChannel");
            _value = (GTextInput)view.GetChild("inputValue");
            _hint = (GTextField)view.GetChild("valueHint");
            _order = (GTextInput)view.GetChild("inputOrder");
            _tag = (GTextField)view.GetChild("valueTag");
            _custom = (GTextField)view.GetChild("valueCustom");
            _kindBox.onChanged.Add(OnKind);
            _attribute.onChanged.Add(OnAttribute);
            _channel.onChanged.Add(OnChannel);
            _value.onFocusOut.Add(OnValue);
            _order.onFocusOut.Add(OnOrder);
            ((GButton)view.GetChild("btnTag")).onClick.Set(PickTag);
        }

        public void Show(BuffEffectConfig effect)
        {
            _suppress = true;
            _effect = effect;
            if (effect == null)
            {
                _kind.selectedIndex = 0;
                _suppress = false;
                return;
            }

            var page = Page(effect);
            if (page > 0 && page < 5 && !TryRead(effect, out _))
            {
                page = 5;
            }

            _kind.selectedIndex = page;
            FillKind();
            FillAttribute();
            FillChannel();
            FillNumbers();
            FillTag();
            FillCustom();
            _suppress = false;
        }

        void OnKind()
        {
            if (_suppress || _effect == null || !ulong.TryParse(_kindBox.value, out var id) || id == _effect.EffectId)
            {
                return;
            }

            _effect.EffectId = id;
            _effect.Version = LibraryBuff.BuiltinPayloadVersion;
            _effect.Parameters = DefaultPayload(id);
            _committed();
        }

        void OnAttribute()
        {
            if (_suppress || _effect == null || !ulong.TryParse(_attribute.value, out var id))
            {
                return;
            }

            var effect = new BuffEffectId(_effect.EffectId);
            if (effect == LibraryBuff.AddModifierEffect && TryModifier(out var modifier))
            {
                if (modifier.Attribute == id)
                {
                    return;
                }

                modifier.Attribute = id;
                if (BuffRules.TryParseBits(_value.text, BuffRules.Fractional(id, modifier.Channel), out var bits))
                {
                    modifier.ValueBits = bits;
                }

                Write(modifier);
            }
            else if (effect == LibraryBuff.RequestCurrentValueEffect && TryCurrent(out var current))
            {
                if (current.Attribute == id)
                {
                    return;
                }

                current.Attribute = id;
                if (BuffRules.TryParseBits(_value.text, BuffRules.Fractional(id, -1), out var bits))
                {
                    current.DeltaBits = bits;
                }

                Write(current);
            }
            else
            {
                return;
            }

            _committed();
        }

        void OnChannel()
        {
            if (_suppress || _effect == null || !TryModifier(out var modifier) || !int.TryParse(_channel.value, out var channel))
            {
                return;
            }

            if (modifier.Channel == channel)
            {
                return;
            }

            modifier.Channel = channel;
            if (BuffRules.TryParseBits(_value.text, BuffRules.Fractional(modifier.Attribute, channel), out var bits))
            {
                modifier.ValueBits = bits;
            }

            Write(modifier);
            _committed();
        }

        void OnValue()
        {
            if (_suppress || _effect == null)
            {
                return;
            }

            var effect = new BuffEffectId(_effect.EffectId);
            if (effect == LibraryBuff.AddModifierEffect && TryModifier(out var modifier))
            {
                if (!BuffRules.TryParseBits(_value.text, BuffRules.Fractional(modifier.Attribute, modifier.Channel), out var bits))
                {
                    _committed();
                    return;
                }

                if (modifier.ValueBits == bits)
                {
                    return;
                }

                modifier.ValueBits = bits;
                Write(modifier);
                _committed();
                return;
            }

            if (effect == LibraryBuff.RequestCurrentValueEffect && TryCurrent(out var current))
            {
                if (!BuffRules.TryParseBits(_value.text, BuffRules.Fractional(current.Attribute, -1), out var bits))
                {
                    _committed();
                    return;
                }

                if (current.DeltaBits == bits)
                {
                    return;
                }

                current.DeltaBits = bits;
                Write(current);
                _committed();
            }
        }

        void OnOrder()
        {
            if (_suppress || _effect == null || !TryModifier(out var modifier))
            {
                return;
            }

            if (!int.TryParse((_order.text ?? "").Trim(), out var order))
            {
                _committed();
                return;
            }

            if (modifier.Order == order)
            {
                return;
            }

            modifier.Order = order;
            if (modifier.ModifierLocalId == 0)
            {
                modifier.ModifierLocalId = 1;
            }

            Write(modifier);
            _committed();
        }

        void PickTag()
        {
            if (_effect == null)
            {
                return;
            }

            var effect = new BuffEffectId(_effect.EffectId);
            PanelTagPick.Show(id =>
            {
                if (effect == LibraryBuff.GrantTagEffect)
                {
                    Write(new GrantTagBuffEffectConfig { Tag = id });
                }
                else if (effect == LibraryBuff.RemoveTagEffect)
                {
                    Write(new RemoveTagBuffEffectConfig { Tag = id });
                }
                else
                {
                    return;
                }

                _committed();
            });
        }

        void FillKind()
        {
            var labels = new List<string>();
            var values = new List<string>();
            Add(LibraryBuff.AddModifierEffect.Value, "登记修改器");
            Add(LibraryBuff.RequestCurrentValueEffect.Value, "改当前值");
            var current = new BuffEffectId(_effect.EffectId);
            if (_allowGrant() || current == LibraryBuff.GrantTagEffect)
            {
                Add(LibraryBuff.GrantTagEffect.Value, "授予标签");
            }

            Add(LibraryBuff.RemoveTagEffect.Value, "移除标签");
            if (Page(_effect) == 5)
            {
                Add(_effect.EffectId, "自定义");
            }

            _kindBox.items = labels.ToArray();
            _kindBox.values = values.ToArray();
            _kindBox.value = _effect.EffectId.ToString();

            void Add(ulong id, string label)
            {
                labels.Add(label);
                values.Add(id.ToString());
            }
        }

        void FillAttribute()
        {
            BuffRules.CollectAttributes(_attributes);
            var labels = new List<string> { "未选择" };
            var values = new List<string> { "0" };
            var selected = SelectedAttribute();
            var found = selected == 0;
            for (var i = 0; i < _attributes.Count; i++)
            {
                var id = _attributes[i].Id;
                labels.Add(BuffRules.Attribute(id));
                values.Add(id.ToString());
                if (id == selected)
                {
                    found = true;
                }
            }

            if (!found)
            {
                labels.Add(BuffRules.Attribute(selected));
                values.Add(selected.ToString());
            }

            _attribute.items = labels.ToArray();
            _attribute.values = values.ToArray();
            _attribute.value = selected.ToString();
        }

        void FillChannel()
        {
            _channel.items = new[]
            {
                "基础重载", "基础加值", "基础百分比", "额外重载", "额外加值", "额外百分比", "最终重载",
            };
            _channel.values = new[] { "0", "1", "2", "3", "4", "5", "6" };
            var channel = 1;
            if (TryModifier(out var modifier))
            {
                channel = modifier.Channel;
            }

            _channel.value = channel.ToString();
        }

        void FillNumbers()
        {
            long bits = 0;
            var attribute = SelectedAttribute();
            var channel = -1;
            var order = 0;
            if (TryModifier(out var modifier))
            {
                bits = modifier.ValueBits;
                attribute = modifier.Attribute;
                channel = modifier.Channel;
                order = modifier.Order;
            }
            else if (TryCurrent(out var current))
            {
                bits = current.DeltaBits;
                attribute = current.Attribute;
            }

            _value.text = BuffRules.FormatBits(bits, BuffRules.Fractional(attribute, channel));
            _hint.text = BuffRules.ValueHint(attribute, channel);
            _order.text = order.ToString();
        }

        void FillTag()
        {
            ulong tag = 0;
            if (TryGrant(out var grant))
            {
                tag = grant.Tag;
            }
            else if (TryRemove(out var remove))
            {
                tag = remove.Tag;
            }

            _tag.text = BuffRules.Tag(tag);
        }

        void FillCustom()
        {
            var id = new BuffEffectId(_effect.EffectId);
            _custom.text = id + " · 版本 " + _effect.Version + "\n参数按原样保留。改成内置类型会换掉参数。";
        }

        ulong SelectedAttribute()
        {
            if (TryModifier(out var modifier))
            {
                return modifier.Attribute;
            }

            if (TryCurrent(out var current))
            {
                return current.Attribute;
            }

            return 0;
        }

        void Write(IMessage message)
        {
            _effect.Version = LibraryBuff.BuiltinPayloadVersion;
            _effect.Parameters = ByteString.CopyFrom(message.ToByteArray());
        }

        static int Page(BuffEffectConfig effect)
        {
            var id = new BuffEffectId(effect.EffectId);
            if (id == LibraryBuff.AddModifierEffect)
            {
                return 1;
            }

            if (id == LibraryBuff.RequestCurrentValueEffect)
            {
                return 2;
            }

            if (id == LibraryBuff.GrantTagEffect)
            {
                return 3;
            }

            if (id == LibraryBuff.RemoveTagEffect)
            {
                return 4;
            }

            return 5;
        }

        static ByteString DefaultPayload(ulong id)
        {
            var effect = new BuffEffectId(id);
            IMessage message;
            if (effect == LibraryBuff.AddModifierEffect)
            {
                message = new AddModifierBuffEffectConfig
                {
                    Channel = (int)AttributeModifierChannel.BaseAdd,
                    ModifierLocalId = 1,
                };
            }
            else if (effect == LibraryBuff.RequestCurrentValueEffect)
            {
                message = new RequestCurrentValueBuffEffectConfig();
            }
            else if (effect == LibraryBuff.GrantTagEffect)
            {
                message = new GrantTagBuffEffectConfig();
            }
            else if (effect == LibraryBuff.RemoveTagEffect)
            {
                message = new RemoveTagBuffEffectConfig();
            }
            else
            {
                return ByteString.Empty;
            }

            return ByteString.CopyFrom(message.ToByteArray());
        }

        bool TryRead(BuffEffectConfig effect, out IMessage message)
        {
            var id = new BuffEffectId(effect.EffectId);
            try
            {
                if (id == LibraryBuff.AddModifierEffect)
                {
                    message = AddModifierBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    return true;
                }

                if (id == LibraryBuff.RequestCurrentValueEffect)
                {
                    message = RequestCurrentValueBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    return true;
                }

                if (id == LibraryBuff.GrantTagEffect)
                {
                    message = GrantTagBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    return true;
                }

                if (id == LibraryBuff.RemoveTagEffect)
                {
                    message = RemoveTagBuffEffectConfig.Parser.ParseFrom(effect.Parameters);
                    return true;
                }
            }
            catch (Exception)
            {
                message = null;
                return false;
            }

            message = null;
            return false;
        }

        bool TryModifier(out AddModifierBuffEffectConfig message)
        {
            message = null;
            if (_effect == null || new BuffEffectId(_effect.EffectId) != LibraryBuff.AddModifierEffect)
            {
                return false;
            }

            try
            {
                message = AddModifierBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        bool TryCurrent(out RequestCurrentValueBuffEffectConfig message)
        {
            message = null;
            if (_effect == null || new BuffEffectId(_effect.EffectId) != LibraryBuff.RequestCurrentValueEffect)
            {
                return false;
            }

            try
            {
                message = RequestCurrentValueBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        bool TryGrant(out GrantTagBuffEffectConfig message)
        {
            message = null;
            if (_effect == null || new BuffEffectId(_effect.EffectId) != LibraryBuff.GrantTagEffect)
            {
                return false;
            }

            try
            {
                message = GrantTagBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        bool TryRemove(out RemoveTagBuffEffectConfig message)
        {
            message = null;
            if (_effect == null || new BuffEffectId(_effect.EffectId) != LibraryBuff.RemoveTagEffect)
            {
                return false;
            }

            try
            {
                message = RemoveTagBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
