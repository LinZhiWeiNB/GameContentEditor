using System;
using System.Collections.Generic;
using System.Reflection;
using FairyGUI;
using GameContentEditor;
using Google.Protobuf;
using RebornFrame.Spell;

namespace UILogic
{
    sealed class BuffEffectForm
    {
        const string Package = "PackageSpell";

        readonly GComponent _view;
        readonly Controller _kind;
        readonly GComboBox _kindBox;
        readonly GList _fields;
        readonly Func<bool> _allowGrant;
        readonly Action _committed;
        readonly List<AttributeDefinitionConfig> _attributes = new List<AttributeDefinitionConfig>();
        GComboBox _attribute;
        GComboBox _channel;
        GTextInput _value;
        GTextField _hint;
        GTextInput _order;
        GTextField _tag;
        GTextField _custom;
        GTextInput _formula;
        FormulaField _formulaField;
        BuffEffectConfig _effect;
        BuffEffectConfig _caretOwner;
        bool _suppress;
        int _formulaCount;
        readonly List<RuntimeControl> _runtime = new List<RuntimeControl>();
        readonly List<WriteBox> _writes = new List<WriteBox>();
        readonly List<PartyRow> _parties = new List<PartyRow>();
        readonly Func<string[]> _writableFields;
        GComboBox _applyBuff;
        PartyRow _aimTo;
        PartyRow _aimFrom;

        sealed class WriteBox
        {
            public string Name;
            public FormulaField Field;
        }

        sealed class PartyRow
        {
            public GComboBox Combo;
            public FormulaField Formula;
            public string PartyField;
            public string TextField;
            public Action Commit;
        }

        sealed class RuntimeControl
        {
            public BuffEffectLibrary.EditorSlot Slot;
            public GComboBox Combo;
            public GTextInput Input;
            public GTextField Tag;
            public GTextInput Formula;
        }

        public BuffEffectForm(
            GComponent view,
            Func<bool> allowGrant,
            Action committed,
            Func<string[]> writableFields = null)
        {
            _view = view;
            _allowGrant = allowGrant;
            _committed = committed;
            _writableFields = writableFields;
            _kind = view.GetController("cKind");
            _kindBox = (GComboBox)view.GetChild("comboKind");
            _fields = view.GetChild("fields") as GList;
            if (_fields != null)
            {
                _fields.autoResizeItem = false;
            }

            _kindBox.onChanged.Add(OnKind);
        }

        public void Show(BuffEffectConfig effect)
        {
            if (!ReferenceEquals(_caretOwner, effect))
            {
                if (_caretOwner != null)
                {
                    FormulaField.ForgetPrefix(_caretOwner.EffectId + ":");
                }

                _caretOwner = effect;
            }

            _suppress = true;
            _effect = effect;
            if (effect == null)
            {
                _kind.selectedIndex = 0;
                RebuildFields();
                _suppress = false;
                return;
            }

            _kind.selectedIndex = 1;

            FillKind();
            RebuildFields();
            FillAttribute();
            FillChannel();
            FillNumbers();
            FillTag();
            FillCustom();
            FillFormula();
            _suppress = false;
        }

        void OnKind()
        {
            if (_suppress || _effect == null || !ulong.TryParse(_kindBox.value, out var id) || id == _effect.EffectId)
            {
                return;
            }

            _effect.EffectId = id;
            var imported = BuffEffectLibrary.Find(id);
            _effect.Version = imported == null ? LibraryBuff.BuiltinPayloadVersion : imported.Version;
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
                if (!FormulaValue()
                    && _value != null
                    && BuffRules.TryParseBits(_value.text, BuffRules.Fractional(modifier.Channel), out var bits))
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
                if (!FormulaValue() && _value != null && BuffRules.TryParseBits(_value.text, false, out var bits))
                {
                    current.DeltaBits = bits;
                }

                Write(current);
            }
            else if (TryImported(out var attribute, out var number, out var tag, out var formula)
                && BuffEffectLibrary.HasTool(BuffEffectLibrary.Find(_effect.EffectId), EditorToolType.Attribute))
            {
                if (attribute == id)
                {
                    return;
                }

                if (_value == null || !BuffRules.TryParseBits(_value.text, false, out var bits))
                {
                    bits = number;
                }

                WriteImported(id, bits, tag, formula);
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
            if (!FormulaValue() && _value != null && BuffRules.TryParseBits(_value.text, BuffRules.Fractional(channel), out var bits))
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
            if (FormulaValue()
                && (effect == LibraryBuff.AddModifierEffect || effect == LibraryBuff.RequestCurrentValueEffect))
            {
                return;
            }

            if (effect == LibraryBuff.AddModifierEffect && TryModifier(out var modifier))
            {
                if (!BuffRules.TryParseBits(_value.text, BuffRules.Fractional(modifier.Channel), out var bits))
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
                if (!BuffRules.TryParseBits(_value.text, false, out var bits))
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
                return;
            }

            if (TryImported(out var attribute, out var number, out var tag, out var formula)
                && BuffEffectLibrary.HasTool(BuffEffectLibrary.Find(_effect.EffectId), EditorToolType.InputField))
            {
                if (!BuffRules.TryParseBits(_value.text, false, out var next))
                {
                    _committed();
                    return;
                }

                if (number == next)
                {
                    return;
                }

                WriteImported(attribute, next, tag, formula);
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
                else if (TryImported(out var attribute, out var number, out _, out var formula)
                    && BuffEffectLibrary.HasTool(BuffEffectLibrary.Find(_effect.EffectId), EditorToolType.Tag))
                {
                    WriteImported(attribute, number, id, formula);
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
            var current = new BuffEffectId(_effect.EffectId);
            var imported = new List<BuffEffectLibrary.EffectInfo>();
            BuffEffectLibrary.Collect(imported);
            var listed = false;
            for (var i = 0; i < imported.Count; i++)
            {
                var info = imported[i];
                if (info.Id == LibraryBuff.GrantTagEffect.Value && !_allowGrant() && current != LibraryBuff.GrantTagEffect)
                {
                    continue;
                }

                Add(info.Id, info.Label);
                if (info.Id == _effect.EffectId)
                {
                    listed = true;
                }
            }

            if (!listed && Page(_effect) >= 5)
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
            if (_attribute == null)
            {
                return;
            }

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
            if (_channel == null)
            {
                return;
            }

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
            if (_value == null && _order == null)
            {
                return;
            }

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
            else if (TryImported(out var importedAttribute, out var importedNumber, out _, out _))
            {
                bits = importedNumber;
                attribute = importedAttribute;
            }

            if (_value != null)
            {
                _value.text = BuffRules.FormatBits(bits, BuffRules.Fractional(channel));
            }

            if (_hint != null)
            {
                _hint.text = BuffRules.ValueHint(attribute, channel);
            }

            if (_order != null)
            {
                _order.text = order.ToString();
            }
        }

        void FillTag()
        {
            if (_tag == null)
            {
                return;
            }

            ulong tag = 0;
            if (TryGrant(out var grant))
            {
                tag = grant.Tag;
            }
            else if (TryRemove(out var remove))
            {
                tag = remove.Tag;
            }
            else
            {
                TryImported(out _, out _, out tag, out _);
            }

            _tag.text = BuffRules.Tag(tag);
        }

        void FillCustom()
        {
            if (_custom == null || _effect == null)
            {
                return;
            }

            var imported = BuffEffectLibrary.Find(_effect.EffectId);
            if (imported != null)
            {
                _custom.text = imported.Label + " · 版本 " + imported.Version
                    + "\n参数按原样保留。改成内置类型会换掉参数。";
                return;
            }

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

            if (TryImported(out var attribute, out _, out _, out _))
            {
                return attribute;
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

            var imported = BuffEffectLibrary.Find(effect.EffectId);
            if (imported != null && imported.Tools != null && imported.Tools.Length > 0)
            {
                return 6;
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
                    Formula = "0",
                };
            }
            else if (effect == LibraryBuff.RequestCurrentValueEffect)
            {
                message = new RequestCurrentValueBuffEffectConfig { Formula = "0" };
            }
            else if (effect == LibraryBuff.GrantTagEffect)
            {
                message = new GrantTagBuffEffectConfig();
            }
            else if (effect == LibraryBuff.RemoveTagEffect)
            {
                message = new RemoveTagBuffEffectConfig();
            }
            else if (effect == LibraryBuff.ApplyBuffEffect)
            {
                message = new ApplyBuffEffectConfig
                {
                    TargetParty = (int)BuffEffectParty.Target,
                    SourceParty = (int)BuffEffectParty.Source,
                };
            }
            else
            {
                var imported = BuffEffectLibrary.Find(id);
                if (imported != null && imported.Runtime)
                {
                    return ByteString.Empty;
                }

                if (imported != null && imported.Tools != null && imported.Tools.Length > 0)
                {
                    return BuffEffectLibrary.WriteTools(imported.Tools, 0, 0, 0, "");
                }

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

        bool TryImported(out ulong attribute, out long number, out ulong tag, out string formula)
        {
            attribute = 0;
            number = 0;
            tag = 0;
            formula = "";
            var imported = _effect == null ? null : BuffEffectLibrary.Find(_effect.EffectId);
            if (imported == null || imported.Runtime || imported.Tools == null || imported.Tools.Length == 0)
            {
                return false;
            }

            BuffEffectLibrary.ReadTools(
                imported.Tools,
                _effect.Parameters,
                out attribute,
                out number,
                out tag,
                out formula);
            return true;
        }

        void WriteImported(ulong attribute, long number, ulong tag, string formula)
        {
            var imported = BuffEffectLibrary.Find(_effect.EffectId);
            if (imported == null)
            {
                return;
            }

            _effect.Version = imported.Version;
            _effect.Parameters = BuffEffectLibrary.WriteTools(imported.Tools, attribute, number, tag, formula);
        }

        void FillFormula()
        {
            if (_writes.Count > 0 || UsesRuntimeForm() || _formula == null)
            {
                return;
            }

            var text = LibraryFormula();
            if (text == null && TryImported(out _, out _, out _, out var formula))
            {
                text = formula ?? "";
            }

            text ??= "";
            if (_formulaField != null)
            {
                _formulaField.SetText(text);
            }
        }

        void OnFormula()
        {
            if (_suppress || _effect == null)
            {
                return;
            }

            if (_writes.Count > 0)
            {
                CommitWrites();
                return;
            }

            if (_formula == null)
            {
                return;
            }

            if (UsesRuntimeForm())
            {
                CommitRuntime();
                return;
            }

            if (FormulaValue() && TryModifier(out var modifier))
            {
                var modifierText = FormulaField.Canonical(_formula.text ?? "");
                if (modifierText == (modifier.Formula ?? ""))
                {
                    return;
                }

                modifier.Formula = modifierText;
                Write(modifier);
                _committed();
                return;
            }

            if (FormulaValue() && TryCurrent(out var current))
            {
                var currentText = FormulaField.Canonical(_formula.text ?? "");
                if (currentText == (current.Formula ?? ""))
                {
                    return;
                }

                current.Formula = currentText;
                Write(current);
                _committed();
                return;
            }

            if (!TryImported(out var attribute, out var number, out var tag, out var formula)
                || !BuffEffectLibrary.HasTool(BuffEffectLibrary.Find(_effect.EffectId), EditorToolType.Formula))
            {
                return;
            }

            var text = FormulaField.Canonical(_formula.text ?? "");
            if (text == (formula ?? ""))
            {
                return;
            }

            WriteImported(attribute, number, tag, text);
            _committed();
        }


        string FormulaKey(int index)
        {
            var id = _effect == null ? 0UL : _effect.EffectId;
            return id + ":" + index;
        }

        string LibraryFormula()
        {
            if (!FormulaValue())
            {
                return null;
            }

            if (TryModifier(out var modifier))
            {
                return string.IsNullOrEmpty(modifier.Formula)
                    ? BuffRules.FormatBits(modifier.ValueBits, BuffRules.Fractional(modifier.Channel))
                    : modifier.Formula;
            }

            if (TryCurrent(out var current))
            {
                return string.IsNullOrEmpty(current.Formula)
                    ? BuffRules.FormatBits(current.DeltaBits, false)
                    : current.Formula;
            }

            return null;
        }

        bool FormulaValue()
        {
            return _formula != null && DeclaresFormula();
        }

        bool DeclaresFormula()
        {
            if (_effect == null)
            {
                return false;
            }

            var id = new BuffEffectId(_effect.EffectId);
            Type type = null;
            if (id == LibraryBuff.AddModifierEffect)
            {
                type = typeof(AddModifierBuffEffect);
            }
            else if (id == LibraryBuff.RequestCurrentValueEffect)
            {
                type = typeof(RequestCurrentValueBuffEffect);
            }

            if (type == null)
            {
                return BuffEffectLibrary.HasTool(BuffEffectLibrary.Find(_effect.EffectId), EditorToolType.Formula);
            }

            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public);
            for (var i = 0; i < fields.Length; i++)
            {
                var tool = fields[i].GetCustomAttribute<EditorToolAttribute>();
                if (tool != null && tool.Type == EditorToolType.Formula)
                {
                    return true;
                }
            }

            return false;
        }

        void RebuildFields()
        {
            _formulaCount = 0;
            _attribute = null;
            _channel = null;
            _value = null;
            _hint = null;
            _order = null;
            _tag = null;
            _custom = null;
            _formula = null;
            _formulaField = null;
            _runtime.Clear();
            _writes.Clear();
            _parties.Clear();
            _applyBuff = null;
            _aimTo = null;
            _aimFrom = null;
            if (_fields != null)
            {
                _fields.RemoveChildren(0, -1, true);
            }

            if (_effect == null || _fields == null)
            {
                return;
            }

            AddAim();
            var id = new BuffEffectId(_effect.EffectId);
            var builtin = id == LibraryBuff.AddModifierEffect
                || id == LibraryBuff.RequestCurrentValueEffect
                || id == LibraryBuff.GrantTagEffect
                || id == LibraryBuff.RemoveTagEffect;
            if (builtin && !TryRead(_effect, out _))
            {
                AddNote();
                return;
            }

            if (id == LibraryBuff.AddModifierEffect)
            {
                AddAttribute();
                AddChannel();
                AddFormula(null);
                AddOrder();
                return;
            }

            if (id == LibraryBuff.RequestCurrentValueEffect)
            {
                AddAttribute();
                AddFormula(null);
                return;
            }

            if (id == LibraryBuff.GrantTagEffect || id == LibraryBuff.RemoveTagEffect)
            {
                AddTag();
                return;
            }

            if (id == LibraryBuff.WriteEventFieldEffect)
            {
                AddWriteFields();
                return;
            }

            if (id == LibraryBuff.ApplyBuffEffect)
            {
                AddApplyFields();
                return;
            }

            if (UsesRuntimeForm())
            {
                AddRuntimeFields();
                return;
            }

            var imported = BuffEffectLibrary.Find(_effect.EffectId);
            if (imported == null || imported.Tools == null || imported.Tools.Length == 0)
            {
                AddNote();
                return;
            }

            for (var i = 0; i < imported.Tools.Length; i++)
            {
                switch (imported.Tools[i])
                {
                    case EditorToolType.Attribute:
                        AddAttribute();
                        break;
                    case EditorToolType.Dropdown:
                        AddCombo("选项");
                        break;
                    case EditorToolType.InputField:
                        AddInput("数值");
                        break;
                    case EditorToolType.CheckBox:
                        AddCheck();
                        break;
                    case EditorToolType.Tag:
                        AddTag();
                        break;
                    case EditorToolType.Formula:
                        AddFormula(null);
                        break;
                }
            }
        }

        GComponent AddField(string component, float height)
        {
            var row = UIPackage.CreateObject(Package, component) as GComponent;
            if (row == null)
            {
                return null;
            }

            var width = _fields.width > 0f ? _fields.width : row.width;
            row.SetSize(width, height);
            row.AddRelation(_fields, RelationType.Width);
            _fields.AddChild(row);
            return row;
        }

        void AddAttribute()
        {
            var box = AddCombo("属性");
            if (box == null)
            {
                return;
            }

            _attribute = box;
            _attribute.onChanged.Add(OnAttribute);
        }

        void AddChannel()
        {
            var box = AddCombo("通道");
            if (box == null)
            {
                return;
            }

            _channel = box;
            _channel.onChanged.Add(OnChannel);
        }

        GComboBox AddCombo(string title)
        {
            var row = AddField("ItemFieldCombo", 58f);
            if (row == null)
            {
                return null;
            }

            ((GTextField)row.GetChild("title")).text = title;
            return (GComboBox)row.GetChild("combo");
        }

        void AddInput(string title)
        {
            var row = AddField("ItemFieldInput", 90f);
            if (row == null)
            {
                return;
            }

            ((GTextField)row.GetChild("title")).text = title;
            if (title == "排序权重")
            {
                _order = (GTextInput)row.GetChild("input");
                _order.restrict = "[0-9-]";
                _order.promptText = "0";
                _order.onFocusOut.Add(OnOrder);
                return;
            }

            _value = (GTextInput)row.GetChild("input");
            _hint = (GTextField)row.GetChild("hint");
            _value.onFocusOut.Add(OnValue);
        }

        void AddOrder()
        {
            AddInput("排序权重");
        }

        void AddCheck()
        {
            var row = AddField("ItemFieldCheck", 32f);
            if (row == null)
            {
                return;
            }

            ((GButton)row.GetChild("check")).title = "选项";
        }

        void AddTag()
        {
            var row = AddField("ItemFieldTag", 58f);
            if (row == null)
            {
                return;
            }

            _tag = (GTextField)row.GetChild("value");
            ((GButton)row.GetChild("btnPick")).onClick.Set(PickTag);
        }

        bool InEvent()
        {
            return _writableFields != null && _writableFields() != null;
        }

        PartyRow AddParty(string title, int party, string formula, Action commit)
        {
            var row = new PartyRow
            {
                Combo = AddCombo(title),
                Formula = AddFormula(null),
                Commit = commit,
            };
            _parties.Add(row);
            if (row.Formula != null)
            {
                row.Formula.Changed = () =>
                {
                    if (!_suppress && row.Commit != null)
                    {
                        row.Commit();
                    }
                };
            }

            if (row.Combo != null)
            {
                row.Combo.onChanged.Add(() =>
                {
                    ShowPartyFormula(row);
                    if (_suppress || row.Commit == null || PendingOther(row))
                    {
                        return;
                    }

                    row.Commit();
                });
            }

            FillParty(row, party, formula);
            return row;
        }

        void FillParty(PartyRow row, int party, string formula)
        {
            if (row == null)
            {
                return;
            }

            var other = IsOtherFormula(formula);
            var labels = new List<string> { "此buff的目标", "此buff的来源" };
            var values = new List<string> { "0", "1" };
            if (InEvent() || other)
            {
                labels.Add("其他");
                values.Add("2");
            }

            if (row.Combo != null)
            {
                row.Combo.items = labels.ToArray();
                row.Combo.values = values.ToArray();
                row.Combo.value = PartyChoice(party, formula);
            }

            if (row.Formula != null)
            {
                row.Formula.SetText(other ? formula : "");
            }

            ShowPartyFormula(row);
        }

        static bool OtherChoice(GComboBox combo)
        {
            return combo != null && (combo.value == "2" || combo.text == "其他");
        }

        static bool PendingOther(PartyRow row)
        {
            if (!OtherChoice(row == null ? null : row.Combo))
            {
                return false;
            }

            var text = row.Formula == null ? "" : row.Formula.Text;
            return string.IsNullOrWhiteSpace(text) || !IsOtherFormula(text);
        }

        static string PartyChoice(int party, string formula)
        {
            if (IsOtherFormula(formula))
            {
                return "2";
            }

            if (formula == "来源" || formula == "source"
                || (string.IsNullOrWhiteSpace(formula) && party == (int)BuffEffectParty.Source))
            {
                return "1";
            }

            return "0";
        }

        static bool IsOtherFormula(string formula)
        {
            if (string.IsNullOrWhiteSpace(formula))
            {
                return false;
            }

            var text = formula.Trim();
            return text != "目标" && text != "来源" && text != "target" && text != "source";
        }

        static void ReadParty(PartyRow row, out int party, out string formula)
        {
            party = (int)BuffEffectParty.Target;
            formula = "";
            if (row == null || row.Combo == null)
            {
                return;
            }

            if (row.Combo.value == "1")
            {
                party = (int)BuffEffectParty.Source;
                return;
            }

            if (OtherChoice(row.Combo))
            {
                formula = row.Formula == null ? "" : row.Formula.Text ?? "";
            }
        }

        void ShowPartyFormula(PartyRow row)
        {
            var view = row == null || row.Formula == null ? null : row.Formula.View;
            if (view == null)
            {
                return;
            }

            var show = OtherChoice(row.Combo);
            view.visible = show;
            view.SetSize(view.width, show ? 244f : 0f);
            if (_fields != null)
            {
                _fields.EnsureBoundsCorrect();
            }
        }

        FormulaField AddFormula(string title)
        {
            var row = AddField("ItemFieldFormula", 244f);
            if (row == null)
            {
                return null;
            }

            var field = FormulaField.Bind(row, FormulaKey(_formulaCount));
            _formulaCount++;
            if (field == null || field.Input == null)
            {
                return null;
            }

            if (!string.IsNullOrEmpty(title))
            {
                field.SetTitle(title);
            }

            field.Changed = OnFormula;
            _formulaField = field;
            _formula = field.Input;
            return field;
        }

        void AddApplyFields()
        {
            var saved = new ApplyBuffEffectConfig
            {
                TargetParty = (int)BuffEffectParty.Target,
                SourceParty = (int)BuffEffectParty.Source,
            };
            if (_effect != null && _effect.Parameters != null && _effect.Parameters.Length > 0)
            {
                try
                {
                    saved = ApplyBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
                }
                catch (Exception)
                {
                    saved = new ApplyBuffEffectConfig
                    {
                        TargetParty = (int)BuffEffectParty.Target,
                        SourceParty = (int)BuffEffectParty.Source,
                    };
                }
            }

            _applyBuff = AddCombo("Buff");
            FillBuffs(_applyBuff, saved.BuffId);
            if (_applyBuff != null)
            {
                _applyBuff.onChanged.Add(CommitApply);
            }

            _formula = null;
            _formulaField = null;
        }

        void AddAim()
        {
            var targetParty = _effect.TargetParty;
            var target = _effect.Target;
            var sourceParty = _effect.SourceParty;
            var source = _effect.Source;
            if (AimUnset(targetParty, target, sourceParty, source)
                && TryReadApplyPayload(out var payload))
            {
                targetParty = payload.TargetParty == (int)BuffEffectParty.Source ? 2 : 0;
                target = payload.Target;
                sourceParty = payload.SourceParty == (int)BuffEffectParty.Target ? 1 : 0;
                source = payload.Source;
            }

            _aimTo = AddParty("施加给", DropdownParty(targetParty, target, false), target, CommitAim);
            _aimFrom = AddParty("施加来源", DropdownParty(sourceParty, source, true), source, CommitAim);
        }

        void CommitAim()
        {
            if (_suppress || _effect == null || _aimTo == null)
            {
                return;
            }

            ReadParty(_aimTo, out var targetParty, out var target);
            ReadParty(_aimFrom, out var sourceParty, out var source);
            _effect.TargetParty = StoredParty(targetParty, target, false);
            _effect.Target = target ?? "";
            _effect.SourceParty = StoredParty(sourceParty, source, true);
            _effect.Source = source ?? "";
            if (new BuffEffectId(_effect.EffectId) == LibraryBuff.ApplyBuffEffect)
            {
                WriteApplyPayload();
            }

            _committed();
        }

        void CommitApply()
        {
            if (_suppress || _effect == null)
            {
                return;
            }

            CommitAim();
        }

        void WriteApplyPayload()
        {
            var message = new ApplyBuffEffectConfig
            {
                TargetParty = (int)BuffEffectParty.Target,
                SourceParty = (int)BuffEffectParty.Source,
            };
            if (_applyBuff != null && ulong.TryParse(_applyBuff.value, out var buffId))
            {
                message.BuffId = buffId;
            }
            else if (TryReadApplyPayload(out var saved))
            {
                message.BuffId = saved.BuffId;
            }

            _effect.Version = LibraryBuff.BuiltinPayloadVersion;
            _effect.Parameters = message.ToByteString();
        }

        bool TryReadApplyPayload(out ApplyBuffEffectConfig payload)
        {
            payload = null;
            if (_effect == null
                || new BuffEffectId(_effect.EffectId) != LibraryBuff.ApplyBuffEffect
                || _effect.Parameters == null
                || _effect.Parameters.Length == 0)
            {
                return false;
            }

            try
            {
                payload = ApplyBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        static bool AimUnset(int targetParty, string target, int sourceParty, string source)
        {
            return targetParty == 0
                && sourceParty == 0
                && string.IsNullOrWhiteSpace(target)
                && string.IsNullOrWhiteSpace(source);
        }

        static int DropdownParty(int stored, string formula, bool sourceSide)
        {
            if (!string.IsNullOrWhiteSpace(formula) && IsOtherFormula(formula))
            {
                return (int)BuffEffectParty.Target;
            }

            if (sourceSide)
            {
                return stored == 1 ? (int)BuffEffectParty.Target : (int)BuffEffectParty.Source;
            }

            return stored == 2 ? (int)BuffEffectParty.Source : (int)BuffEffectParty.Target;
        }

        static int StoredParty(int party, string formula, bool sourceSide)
        {
            if (!string.IsNullOrWhiteSpace(formula))
            {
                return 0;
            }

            if (sourceSide)
            {
                return party == (int)BuffEffectParty.Target ? 1 : 0;
            }

            return party == (int)BuffEffectParty.Source ? 2 : 0;
        }

        void AddWriteFields()
        {
            var names = _writableFields == null ? null : _writableFields();
            if (names == null)
            {
                AddNote();
                if (_custom != null)
                {
                    _custom.text = "写入事件只在事件触发里可用。";
                }

                return;
            }

            if (names.Length == 0)
            {
                AddNote();
                if (_custom != null)
                {
                    _custom.text = "这个事件没有可写字段。";
                }

                return;
            }

            var saved = ReadWrites();
            for (var index = 0; index < names.Length; index++)
            {
                var name = names[index];
                var field = AddFormula(name);
                if (field == null)
                {
                    continue;
                }

                field.SetText(FormulaFor(saved, name));
                _writes.Add(new WriteBox { Name = name, Field = field });
            }

            _formula = null;
            _formulaField = null;
        }

        void CommitWrites()
        {
            if (_effect == null)
            {
                return;
            }

            var message = new WriteEventFieldBuffEffectConfig();
            for (var index = 0; index < _writes.Count; index++)
            {
                var box = _writes[index];
                var text = box.Field == null ? "" : box.Field.Text ?? "";
                if (string.IsNullOrWhiteSpace(text))
                {
                    continue;
                }

                message.Entries.Add(new WriteEventFieldEntry
                {
                    Field = box.Name ?? "",
                    Formula = text,
                });
            }

            Write(message);
            _committed();
        }

        WriteEventFieldBuffEffectConfig ReadWrites()
        {
            if (_effect == null || _effect.Parameters == null || _effect.Parameters.Length == 0)
            {
                return new WriteEventFieldBuffEffectConfig();
            }

            try
            {
                return WriteEventFieldBuffEffectConfig.Parser.ParseFrom(_effect.Parameters);
            }
            catch (Exception)
            {
                return new WriteEventFieldBuffEffectConfig();
            }
        }

        static string FormulaFor(WriteEventFieldBuffEffectConfig message, string name)
        {
            if (message == null)
            {
                return "";
            }

            for (var index = 0; index < message.Entries.Count; index++)
            {
                if (message.Entries[index].Field == name)
                {
                    return message.Entries[index].Formula ?? "";
                }
            }

            return "";
        }

        void AddNote()
        {
            var row = AddField("ItemFieldNote", 64f);
            if (row == null)
            {
                return;
            }

            _custom = (GTextField)row.GetChild("value");
        }

        bool UsesRuntimeForm()
        {
            if (_effect == null)
            {
                return false;
            }

            var id = new BuffEffectId(_effect.EffectId);
            if (id == LibraryBuff.AddModifierEffect
                || id == LibraryBuff.RequestCurrentValueEffect
                || id == LibraryBuff.GrantTagEffect
                || id == LibraryBuff.RemoveTagEffect
                || id == LibraryBuff.ApplyBuffEffect)
            {
                return false;
            }

            var info = BuffEffectLibrary.Find(_effect.EffectId);
            return info != null && info.Runtime && info.Slots != null && info.Slots.Length > 0;
        }

        void AddRuntimeFields()
        {
            var info = BuffEffectLibrary.Find(_effect.EffectId);
            var message = info == null ? null : BuffEffectLibrary.LoadRuntime(info, _effect.Parameters);
            if (info == null || info.Slots == null || message == null)
            {
                AddNote();
                return;
            }

            for (var i = 0; i < info.Slots.Length; i++)
            {
                var slot = info.Slots[i];
                var control = new RuntimeControl { Slot = slot };
                switch (slot.Type)
                {
                    case EditorToolType.Party:
                    {
                        var partyRow = AddParty(
                            slot.Title,
                            BuffEffectLibrary.ReadInt(message, slot.ValueField),
                            BuffEffectLibrary.ReadString(message, slot.TextField),
                            CommitRuntime);
                        partyRow.PartyField = slot.ValueField;
                        partyRow.TextField = slot.TextField;
                        control.Combo = partyRow.Combo;
                        control.Formula = partyRow.Formula == null ? null : partyRow.Formula.Input;
                        break;
                    }
                    case EditorToolType.Buff:
                        control.Combo = AddCombo(slot.Title);
                        FillBuffs(control.Combo, BuffEffectLibrary.ReadULong(message, slot.ValueField));
                        if (control.Combo != null)
                        {
                            control.Combo.onChanged.Add(CommitRuntime);
                        }

                        break;
                    case EditorToolType.Attribute:
                        control.Combo = AddCombo(slot.Title);
                        FillRuntimeAttribute(control.Combo, BuffEffectLibrary.ReadULong(message, slot.ValueField));
                        if (control.Combo != null)
                        {
                            control.Combo.onChanged.Add(CommitRuntime);
                        }

                        break;
                    case EditorToolType.Dropdown:
                        control.Combo = AddCombo(slot.Title);
                        FillRuntimeEnum(control.Combo, slot.EnumType, BuffEffectLibrary.ReadInt(message, slot.ValueField));
                        if (control.Combo != null)
                        {
                            control.Combo.onChanged.Add(CommitRuntime);
                        }

                        break;
                    case EditorToolType.InputField:
                        control.Input = AddPlainInput(slot.Title);
                        if (control.Input != null)
                        {
                            var number = BuffEffectLibrary.ReadNumber(message, slot.ValueField);
                            control.Input.text = number.ToString();
                            control.Input.onFocusOut.Add(CommitRuntime);
                        }

                        break;
                    case EditorToolType.Tag:
                        control.Tag = AddTagValue(slot.Title);
                        if (control.Tag != null)
                        {
                            control.Tag.text = BuffRules.Tag(BuffEffectLibrary.ReadULong(message, slot.ValueField));
                        }

                        break;
                    case EditorToolType.Formula:
                    {
                        var formula = AddFormula(slot.Title);
                        control.Formula = formula == null ? null : formula.Input;
                        if (formula != null)
                        {
                            var text = BuffEffectLibrary.ReadString(message, slot.ValueField);
                            if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(slot.NumberField))
                            {
                                text = BuffEffectLibrary.ReadNumber(message, slot.NumberField).ToString();
                            }

                            formula.SetText(text ?? "");
                        }

                        break;
                    }
                    case EditorToolType.CheckBox:
                        AddCheck();
                        break;
                }

                _runtime.Add(control);
            }
        }

        static void FillBuffs(GComboBox box, ulong selected)
        {
            if (box == null)
            {
                return;
            }

            var labels = new List<string> { "未选择" };
            var values = new List<string> { "0" };
            var seen = new HashSet<ulong>();
            AddBuffs(ProjectSession.OwnModule, null, seen, labels, values);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                var source = ProjectSession.Sources[i];
                AddBuffs(source.Module, ProjectSession.KindLabel(source), seen, labels, values);
            }

            if (selected != 0 && !seen.Contains(selected))
            {
                labels.Add(ProjectSession.BuffName(selected));
                values.Add(selected.ToString());
            }

            box.items = labels.ToArray();
            box.values = values.ToArray();
            box.value = selected.ToString();
        }

        static void AddBuffs(
            SpellModuleData module,
            string source,
            HashSet<ulong> seen,
            List<string> labels,
            List<string> values)
        {
            if (module == null)
            {
                return;
            }

            for (var i = 0; i < module.Buffs.Count; i++)
            {
                var buff = module.Buffs[i];
                if (buff == null || buff.Id == 0 || !seen.Add(buff.Id))
                {
                    continue;
                }

                var title = ProjectSession.BuffName(buff.Id) + "  " + new BuffId(buff.Id);
                if (!string.IsNullOrEmpty(source))
                {
                    title += " · " + source;
                }

                labels.Add(title);
                values.Add(buff.Id.ToString());
            }
        }

        void FillRuntimeAttribute(GComboBox box, ulong selected)
        {
            if (box == null)
            {
                return;
            }

            BuffRules.CollectAttributes(_attributes);
            var labels = new List<string> { "未选择" };
            var values = new List<string> { "0" };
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

            box.items = labels.ToArray();
            box.values = values.ToArray();
            box.value = selected.ToString();
        }

        void FillRuntimeEnum(GComboBox box, Type enumType, int selected)
        {
            if (box == null)
            {
                return;
            }

            var labels = new List<string>();
            var values = new List<string>();
            if (enumType != null && enumType.IsEnum)
            {
                var names = Enum.GetValues(enumType);
                for (var i = 0; i < names.Length; i++)
                {
                    var value = names.GetValue(i);
                    labels.Add(EnumLabel(enumType, value));
                    values.Add(Convert.ToInt32(value).ToString());
                }
            }

            if (labels.Count == 0)
            {
                labels.Add(selected.ToString());
                values.Add(selected.ToString());
            }

            box.items = labels.ToArray();
            box.values = values.ToArray();
            box.value = selected.ToString();
        }

        static string EnumLabel(Type enumType, object value)
        {
            var name = Enum.GetName(enumType, value) ?? "";
            if (enumType == typeof(BuffEffectParty))
            {
                return name == "Source" ? "当前buff的来源" : "当前buff的目标";
            }

            if (enumType == typeof(BuffSourceFilter))
            {
                if (name == "EffectSource")
                {
                    return "来源是当前buff的来源";
                }

                if (name == "EffectTarget")
                {
                    return "来源是当前buff的目标";
                }

                return "不看来源";
            }

            if (enumType == typeof(BuffCastAim))
            {
                if (name == "None")
                {
                    return "不指定";
                }

                return name == "Source" ? "当前buff的来源" : "当前buff的目标";
            }

            return string.IsNullOrEmpty(name) ? Convert.ToInt32(value).ToString() : name;
        }

        GTextInput AddPlainInput(string title)
        {
            var row = AddField("ItemFieldInput", 90f);
            if (row == null)
            {
                return null;
            }

            ((GTextField)row.GetChild("title")).text = title;
            var input = (GTextInput)row.GetChild("input");
            input.restrict = "[0-9-]";
            input.promptText = "0";
            var hint = (GTextField)row.GetChild("hint");
            if (hint != null)
            {
                hint.text = "";
            }

            return input;
        }

        GTextField AddTagValue(string title)
        {
            var row = AddField("ItemFieldTag", 58f);
            if (row == null)
            {
                return null;
            }

            var caption = row.GetChild("title") as GTextField;
            if (caption != null)
            {
                caption.text = title;
            }

            var value = (GTextField)row.GetChild("value");
            ((GButton)row.GetChild("btnPick")).onClick.Set(() => PickRuntimeTag(value));
            return value;
        }

        void PickRuntimeTag(GTextField value)
        {
            if (_effect == null || value == null)
            {
                return;
            }

            PanelTagPick.Show(id =>
            {
                value.text = BuffRules.Tag(id);
                value.data = id;
                CommitRuntime();
            });
        }

        void CommitRuntime()
        {
            if (_suppress || _effect == null || !UsesRuntimeForm())
            {
                return;
            }

            var info = BuffEffectLibrary.Find(_effect.EffectId);
            var message = info == null ? null : BuffEffectLibrary.LoadRuntime(info, _effect.Parameters);
            if (message == null)
            {
                return;
            }

            for (var i = 0; i < _runtime.Count; i++)
            {
                var control = _runtime[i];
                var slot = control.Slot;
                if (slot == null)
                {
                    continue;
                }

                switch (slot.Type)
                {
                    case EditorToolType.Party:
                        for (var p = 0; p < _parties.Count; p++)
                        {
                            var partyRow = _parties[p];
                            if (partyRow.Combo != control.Combo)
                            {
                                continue;
                            }

                            ReadParty(partyRow, out var party, out var partyText);
                            BuffEffectLibrary.WriteInt(message, partyRow.PartyField, party);
                            BuffEffectLibrary.WriteString(message, partyRow.TextField, partyText);
                            break;
                        }

                        break;
                    case EditorToolType.Buff:
                        if (control.Combo != null && ulong.TryParse(control.Combo.value, out var buff))
                        {
                            BuffEffectLibrary.WriteULong(message, slot.ValueField, buff);
                        }

                        break;
                    case EditorToolType.Attribute:
                        if (control.Combo != null && ulong.TryParse(control.Combo.value, out var attribute))
                        {
                            BuffEffectLibrary.WriteULong(message, slot.ValueField, attribute);
                        }

                        break;
                    case EditorToolType.Dropdown:
                        if (control.Combo != null && int.TryParse(control.Combo.value, out var option))
                        {
                            BuffEffectLibrary.WriteInt(message, slot.ValueField, option);
                        }

                        break;
                    case EditorToolType.InputField:
                        if (control.Input != null && long.TryParse((control.Input.text ?? "").Trim(), out var number))
                        {
                            if (slot.ValueType == typeof(ulong) || slot.ValueType == typeof(BuffId) || slot.ValueType == typeof(SpellId))
                            {
                                BuffEffectLibrary.WriteULong(message, slot.ValueField, number < 0 ? 0UL : (ulong)number);
                            }
                            else
                            {
                                BuffEffectLibrary.WriteNumber(message, slot.ValueField, number);
                            }
                        }

                        break;
                    case EditorToolType.Tag:
                        if (control.Tag != null && control.Tag.data is ulong tag)
                        {
                            BuffEffectLibrary.WriteULong(message, slot.ValueField, tag);
                        }

                        break;
                    case EditorToolType.Formula:
                        if (control.Formula == null)
                        {
                            break;
                        }

                        var text = FormulaField.Canonical(control.Formula.text ?? "");
                        BuffEffectLibrary.WriteString(message, slot.ValueField, text);
                        if (!string.IsNullOrEmpty(slot.NumberField) && long.TryParse(text.Trim(), out var bits))
                        {
                            BuffEffectLibrary.WriteNumber(message, slot.NumberField, bits);
                        }

                        break;
                }
            }

            _effect.Version = info.Version;
            _effect.Parameters = message.ToByteString();
            _committed();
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
