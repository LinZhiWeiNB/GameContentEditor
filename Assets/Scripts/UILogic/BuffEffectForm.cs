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
        readonly GTextInput _formula;
        readonly GTextField _formulaHint;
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
            _formula = view.GetChild("inputFormula") as GTextInput;
            _formulaHint = view.GetChild("formulaHint") as GTextField;
            _kindBox.onChanged.Add(OnKind);
            _attribute.onChanged.Add(OnAttribute);
            _channel.onChanged.Add(OnChannel);
            _value.onFocusOut.Add(OnValue);
            _order.onFocusOut.Add(OnOrder);
            ((GButton)view.GetChild("btnTag")).onClick.Set(PickTag);
            if (_formula != null)
            {
                _formula.onFocusOut.Add(OnFormula);
            }

            var formulaAttribute = view.GetChild("btnFormulaAttribute") as GButton;
            if (formulaAttribute != null)
            {
                formulaAttribute.onClick.Set(InsertAttribute);
            }

            var formulaTag = view.GetChild("btnFormulaTag") as GButton;
            if (formulaTag != null)
            {
                formulaTag.onClick.Set(InsertTag);
            }

            var formulaElement = view.GetChild("btnFormulaElement") as GButton;
            if (formulaElement != null)
            {
                formulaElement.onClick.Set(InsertElement);
            }

            var formulaBuff = view.GetChild("btnFormulaBuff") as GButton;
            if (formulaBuff != null)
            {
                formulaBuff.onClick.Set(InsertBuff);
            }

            var formulaSymbols = view.GetChild("btnFormulaSymbols") as GButton;
            if (formulaSymbols != null)
            {
                formulaSymbols.onClick.Set(ShowFormulaSymbols);
            }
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

            if (page >= _kind.pageCount)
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
            FillFormula();
            ApplyTools();
            PlaceLibraryFormula();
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
                if (!FormulaValue() && BuffRules.TryParseBits(_value.text, false, out var bits))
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

                if (!BuffRules.TryParseBits(_value.text, false, out var bits))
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
            if (!FormulaValue() && BuffRules.TryParseBits(_value.text, BuffRules.Fractional(channel), out var bits))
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
            Add(LibraryBuff.AddModifierEffect.Value, "登记修改器");
            Add(LibraryBuff.RequestCurrentValueEffect.Value, "改当前值");
            var current = new BuffEffectId(_effect.EffectId);
            if (_allowGrant() || current == LibraryBuff.GrantTagEffect)
            {
                Add(LibraryBuff.GrantTagEffect.Value, "授予标签");
            }

            Add(LibraryBuff.RemoveTagEffect.Value, "移除标签");
            var imported = new List<BuffEffectLibrary.EffectInfo>();
            BuffEffectLibrary.Collect(imported);
            var listed = false;
            for (var i = 0; i < imported.Count; i++)
            {
                Add(imported[i].Id, imported[i].Label);
                if (imported[i].Id == _effect.EffectId)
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
            else if (TryImported(out var importedAttribute, out var importedNumber, out _, out _))
            {
                bits = importedNumber;
                attribute = importedAttribute;
            }

            _value.text = BuffRules.FormatBits(bits, BuffRules.Fractional(channel));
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
            else
            {
                TryImported(out _, out _, out tag, out _);
            }

            _tag.text = BuffRules.Tag(tag);
        }

        void FillCustom()
        {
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
            else
            {
                var imported = BuffEffectLibrary.Find(id);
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
            if (imported == null || imported.Tools == null || imported.Tools.Length == 0)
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
            if (_formula == null)
            {
                return;
            }

            var text = LibraryFormula();
            if (text == null && TryImported(out _, out _, out _, out var formula))
            {
                text = formula ?? "";
            }

            text ??= "";

            _formula.text = text;
            ShowFormulaHint(text);
        }

        void OnFormula()
        {
            if (_suppress || _effect == null || _formula == null)
            {
                return;
            }

            if (FormulaValue() && TryModifier(out var modifier))
            {
                var modifierText = _formula.text ?? "";
                ShowFormulaHint(modifierText);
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
                var currentText = _formula.text ?? "";
                ShowFormulaHint(currentText);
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

            var text = _formula.text ?? "";
            ShowFormulaHint(text);
            if (text == (formula ?? ""))
            {
                return;
            }

            WriteImported(attribute, number, tag, text);
            _committed();
        }

        void ShowFormulaHint(string text)
        {
            if (_formulaHint == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                _formulaHint.text = "先写单位：目标或来源。层数、原层数、剩余、原剩余是这条 Buff 的数。";
                return;
            }

            _formulaHint.text = FormulaProgram.TryCompile(text, out _, out var error)
                ? "运行时按定点计算。"
                : error;
        }

        void InsertAttribute()
        {
            PickUnit(unit =>
            {
                BuffRules.CollectAttributes(_attributes);
                var items = new List<string>();
                var ids = new List<ulong>();
                for (var i = 0; i < _attributes.Count; i++)
                {
                    var id = _attributes[i].Id;
                    items.Add(BuffRules.Attribute(id));
                    ids.Add(id);
                }

                PanelPickList.Show(new PanelPickList.Request
                {
                    Title = "插入属性",
                    Hint = "插到公式光标处。",
                    Items = items,
                    OnPick = chosen =>
                    {
                        var index = items.IndexOf(chosen);
                        if (index < 0)
                        {
                            return;
                        }

                        InsertAttributeValue(unit, _attributes[index]);
                    },
                });
            });
        }

        void InsertAttributeValue(string unit, AttributeDefinitionConfig definition)
        {
            var id = new AttributeId(definition.Id);
            switch ((AttributeBehavior)definition.Behavior)
            {
                case AttributeBehavior.Resource:
                    PanelPickList.Show(new PanelPickList.Request
                    {
                        Title = "资源取值",
                        Hint = "当前值是现在的数量。最大值再选基础或最终。",
                        Items = new List<string> { "当前值", "最大值" },
                        OnPick = chosen =>
                        {
                            if (chosen == "最大值")
                            {
                                PickResourceMax(unit, id);
                                return;
                            }

                            Insert(AttributeToken(unit, id, "当前"));
                        },
                    });
                    return;
                case AttributeBehavior.Numeric:
                    PanelPickList.Show(new PanelPickList.Request
                    {
                        Title = "数值取值",
                        Hint = "基础值是基础阶段的结果，最终值是算完后的结果。",
                        Items = new List<string> { "基础值", "最终值" },
                        OnPick = chosen => Insert(AttributeToken(unit, id, chosen == "基础值" ? "基础" : "最终")),
                    });
                    return;
                default:
                    Insert(AttributeToken(unit, id, null));
                    return;
            }
        }

        void PickResourceMax(string unit, AttributeId id)
        {
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "最大值",
                Hint = "基础最大值是基础阶段，最终最大值是算完后的上限。",
                Items = new List<string> { "基础最大值", "最终最大值" },
                OnPick = chosen => Insert(AttributeToken(unit, id, chosen == "基础最大值" ? "基础最大" : "最终最大")),
            });
        }

        static string AttributeToken(string unit, AttributeId id, string mode)
        {
            var token = "属性(" + unit + ", " + id.AuthorId + ":" + id.LocalId;
            if (!string.IsNullOrEmpty(mode))
            {
                token += ", " + mode;
            }

            return token + ")";
        }

        void PickUnit(Action<string> next)
        {
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "选择单位",
                Hint = "目标是效果作用的单位，来源是给出这个 Buff 的单位。",
                Items = new List<string> { "目标", "来源" },
                OnPick = next,
            });
        }

        static void ShowFormulaSymbols()
        {
            PanelBlank.Show(
                "数学符号",
                "+ 加    - 减    * 乘    / 除\n( ) 括号里先算\n% 百分号，120% 是 1.2\n减号写在数字前面表示负数");
        }

        void InsertTag()
        {
            PickUnit(unit =>
            {
                PanelTagPick.Show(id =>
                {
                    var tag = new TagId(id);
                    Insert("标签(" + unit + ", " + tag.AuthorId + ":" + tag.LocalId + ")");
                });
            });
        }

        void InsertBuff()
        {
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "Buff 数值",
                Hint = "来自这次效果。剩余是剩余步数。",
                Items = new List<string> { "层数", "原层数", "剩余", "原剩余" },
                OnPick = Insert,
            });
        }

        void InsertElement()
        {
            FormulaElements.CollectLoaded();
            var names = new List<string>();
            FormulaElements.CopyNames(names);
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "插入元素",
                Hint = "项目里标了 FormulaElement 的静态方法。",
                Items = names,
                OnPick = chosen => Insert(chosen + "("),
            });
        }

        void Insert(string token)
        {
            if (_formula == null || string.IsNullOrEmpty(token))
            {
                return;
            }

            _formula.ReplaceSelection(token);
            OnFormula();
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

        void PlaceLibraryFormula()
        {
            if (!FormulaValue())
            {
                return;
            }

            var page = _kind.selectedIndex;
            if (page != 1 && page != 2)
            {
                return;
            }

            ShowChild("labelValue", false);
            ShowChild("bgValue", false);
            ShowChild("inputValue", false);
            ShowChild("valueHint", false);
            ShowChild("labelFormula", true);
            ShowChild("bgFormula", true);
            ShowChild("inputFormula", true);
            ShowChild("btnFormulaSymbols", true);
            ShowChild("btnFormulaAttribute", true);
            ShowChild("btnFormulaTag", true);
            ShowChild("btnFormulaElement", true);
            ShowChild("btnFormulaBuff", true);
            ShowChild("formulaHint", true);
            var y = page == 1 ? 238f : 164f;
            Place("labelFormula", 16f, y);
            Place("bgFormula", 16f, y + 26f);
            Place("inputFormula", 28f, y + 26f);
            Place("btnFormulaSymbols", 16f, y + 124f);
            Place("btnFormulaAttribute", 16f, y + 156f);
            Place("btnFormulaTag", 112f, y + 156f);
            Place("btnFormulaElement", 208f, y + 156f);
            Place("btnFormulaBuff", 304f, y + 156f);
            Place("formulaHint", 16f, y + 194f);
            if (page == 1)
            {
                Place("labelOrder", 16f, y + 250f);
                Place("bgOrder", 16f, y + 276f);
                Place("inputOrder", 28f, y + 276f);
            }
        }

        void ApplyTools()
        {
            if (_kind.selectedIndex != 6 || _effect == null)
            {
                return;
            }

            var imported = BuffEffectLibrary.Find(_effect.EffectId);
            var attribute = BuffEffectLibrary.HasTool(imported, EditorToolType.Attribute);
            var input = BuffEffectLibrary.HasTool(imported, EditorToolType.InputField);
            var tag = BuffEffectLibrary.HasTool(imported, EditorToolType.Tag);
            var formula = BuffEffectLibrary.HasTool(imported, EditorToolType.Formula);
            ShowChild("labelAttribute", attribute);
            ShowChild("comboAttribute", attribute);
            ShowChild("labelValue", input);
            ShowChild("bgValue", input);
            ShowChild("inputValue", input);
            ShowChild("valueHint", input);
            ShowChild("labelTag", tag);
            ShowChild("valueTag", tag);
            ShowChild("btnTag", tag);
            ShowChild("labelFormula", formula);
            ShowChild("bgFormula", formula);
            ShowChild("inputFormula", formula);
            ShowChild("btnFormulaSymbols", formula);
            ShowChild("btnFormulaAttribute", formula);
            ShowChild("btnFormulaTag", formula);
            ShowChild("btnFormulaElement", formula);
            ShowChild("btnFormulaBuff", formula);
            ShowChild("formulaHint", formula);
            var y = 90f;
            if (attribute)
            {
                Place("labelAttribute", 16f, y);
                Place("comboAttribute", 16f, y + 26f);
                y += 80f;
            }

            if (input)
            {
                Place("labelValue", 16f, y);
                Place("bgValue", 16f, y + 26f);
                Place("inputValue", 28f, y + 26f);
                Place("valueHint", 16f, y + 62f);
                y += 120f;
            }

            if (tag)
            {
                Place("labelTag", 16f, y);
                Place("valueTag", 16f, y + 26f);
                Place("btnTag", 416f, y + 26f);
                y += 80f;
            }

            if (formula)
            {
                Place("labelFormula", 16f, y);
                Place("bgFormula", 16f, y + 26f);
                Place("inputFormula", 28f, y + 26f);
                Place("btnFormulaSymbols", 16f, y + 124f);
                Place("btnFormulaAttribute", 16f, y + 156f);
                Place("btnFormulaTag", 112f, y + 156f);
                Place("btnFormulaElement", 208f, y + 156f);
                Place("btnFormulaBuff", 304f, y + 156f);
                Place("formulaHint", 16f, y + 194f);
            }
        }

        void ShowChild(string name, bool visible)
        {
            var child = _view.GetChild(name);
            if (child != null)
            {
                child.visible = visible;
            }
        }

        void Place(string name, float x, float y)
        {
            var child = _view.GetChild(name);
            if (child != null)
            {
                child.SetXY(x, y);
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
