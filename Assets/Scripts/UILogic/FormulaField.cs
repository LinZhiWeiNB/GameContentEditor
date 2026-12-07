using System;
using System.Collections.Generic;
using System.Text;
using FairyGUI;
using GameContentEditor;
using RebornFrame.Spell;

namespace UILogic
{
    /// <summary>
    /// 一条公式输入。效果数值和技能帧条件都绑这个已发布的 ItemFieldFormula。
    /// </summary>
    sealed class FormulaField
    {
        const string EmptyHint =
            "比较 > >= < <= == !=。& | ! 组合，大于 0 算成立。单位只用于 == 和 !=。标签匹配可写精确、向上、向下、任意，不写按向下。";

        static readonly Dictionary<string, FormulaField> Live = new Dictionary<string, FormulaField>();
        static readonly Dictionary<string, int> Carets = new Dictionary<string, int>();

        readonly string _key;
        bool _placingCaret;
        bool _focusClick;
        bool _suppress;

        FormulaField(string key, GComponent view)
        {
            _key = key ?? "";
            View = view;
            Input = view.GetChild("input") as GTextInput;
            Hint = view.GetChild("hint") as GTextField;
            FitButtons(view);
            if (Input == null)
            {
                return;
            }

            Input.onFocusOut.Add(OnBlur);
            Input.onFocusIn.Add(OnFocus);
            Input.onTouchBegin.Add(OnPointer);
            Bind("btnAttribute", InsertAttribute);
            Bind("btnTag", InsertTag);
            Bind("btnBuff", InsertBuff);
            Bind("btnElement", InsertElement);
            var symbols = view.GetChild("btnSymbols") as GButton;
            if (symbols != null)
            {
                symbols.onClick.Set(ShowSymbols);
            }

            if (!string.IsNullOrEmpty(_key))
            {
                Live[_key] = this;
            }
        }

        public GComponent View { get; }

        public GTextInput Input { get; }

        public GTextField Hint { get; }

        public Action Changed;

        public string EmptyHintText = EmptyHint;

        public string ReadyHint = "运行时按定点计算。大于 0 算条件成立。";

        public const string DefaultCondition = "1";

        /// <summary>当前正在编辑的事件字段。只出现在元素列表里。</summary>
        public static string[] EventFields;

        public string Text => Canonical(Input == null ? "" : Input.text ?? "");

        public static string Shown(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? DefaultCondition : value;
        }

        public static FormulaField Bind(GComponent view, string key)
        {
            if (view == null)
            {
                return null;
            }

            return new FormulaField(key, view);
        }

        public static void ForgetPrefix(string prefix)
        {
            if (string.IsNullOrEmpty(prefix))
            {
                return;
            }

            var gone = new List<string>();
            foreach (var pair in Carets)
            {
                if (pair.Key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    gone.Add(pair.Key);
                }
            }

            for (var i = 0; i < gone.Count; i++)
            {
                Carets.Remove(gone[i]);
                Live.Remove(gone[i]);
            }
        }

        public void SetTitle(string title)
        {
            var caption = View == null ? null : View.GetChild("title") as GTextField;
            if (caption != null && title != null)
            {
                caption.text = title;
            }

            PlaceTip(View);
        }

        static void PlaceTip(GComponent view)
        {
            if (view == null)
            {
                return;
            }

            var title = view.GetChild("title") as GTextField;
            var button = view.GetChild("btnSymbols");
            if (title == null || button == null)
            {
                return;
            }

            var width = title.width;
            var height = title.height;
            var sizing = title.autoSize;
            title.autoSize = AutoSizeType.Both;
            var textWidth = title.textWidth;
            title.autoSize = sizing;
            title.SetSize(width, height);
            if (textWidth < 8f)
            {
                var length = string.IsNullOrEmpty(title.text) ? 1 : title.text.Length;
                textWidth = title.textFormat.size * length;
            }

            var x = title.x + textWidth + 6f;
            var limit = view.width - button.width;
            if (x > limit)
            {
                x = limit;
            }

            button.SetXY(x, button.y);
        }

        public void SetPrompt(string prompt)
        {
            if (Input != null && prompt != null)
            {
                Input.promptText = prompt;
            }
        }

        public void SetText(string text)
        {
            if (Input == null)
            {
                return;
            }

            _suppress = true;
            Input.text = Canonical(text ?? "");
            ShowHint(Input.text);
            _suppress = false;
        }

        static void FitButtons(GComponent view)
        {
            var width = view.width;
            var height = view.height < 240f ? 240f : view.height;
            const float hintH = 72f;
            const float buttonH = 32f;
            var hintY = height - hintH;
            var buttonY = hintY - 8f - buttonH;
            const float inputY = 26f;
            var inputH = buttonY - 8f - inputY;
            if (inputH < 96f)
            {
                inputH = 96f;
                buttonY = inputY + inputH + 8f;
                hintY = buttonY + buttonH + 8f;
            }

            var title = view.GetChild("title");
            if (title != null)
                title.SetSize(width, 22);
            PlaceTip(view);

            var bg = view.GetChild("bg");
            if (bg != null)
            {
                bg.SetXY(0, inputY);
                bg.SetSize(width, inputH);
            }

            var input = view.GetChild("input");
            if (input != null)
            {
                input.SetXY(12, inputY);
                input.SetSize(width - 24f, inputH);
            }

            var names = new[] { "btnAttribute", "btnTag", "btnBuff", "btnElement" };
            var x = 0f;
            for (var i = 0; i < names.Length; i++)
            {
                var button = view.GetChild(names[i]);
                if (button == null)
                    continue;

                button.SetSize(64, 32, true);
                button.SetXY(x, buttonY);
                x += 68;
            }

            var hint = view.GetChild("hint");
            if (hint != null)
            {
                hint.SetXY(0, hintY);
                hint.SetSize(width, hintH);
            }
        }

        void Bind(string name, Action insert)
        {
            var button = View.GetChild(name) as GButton;
            if (button == null)
            {
                return;
            }

            button.onClick.Set(() => insert());
        }

        void OnBlur()
        {
            var current = Current();
            if (current == null || current.Input == null)
            {
                return;
            }

            var text = current.Input.text ?? "";
            Carets[current._key] = Clamp(current.Input.caretPosition, text.Length);
            current.ShowHint(text);
            current.Notify();
        }

        void OnFocus()
        {
            var current = Current();
            if (current == null)
            {
                return;
            }

            current._focusClick = true;
            current.PlaceCaret();
            Timers.inst.CallLater(_ =>
            {
                if (current != null)
                {
                    current._focusClick = false;
                }
            });
        }

        void OnPointer()
        {
            var current = Current();
            if (current == null || !current._focusClick)
            {
                return;
            }

            current._focusClick = false;
            current.PlaceCaret();
        }

        void Notify()
        {
            if (_suppress)
            {
                return;
            }

            Changed?.Invoke();
        }

        void ShowHint(string text)
        {
            if (Hint == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                Hint.text = EmptyHintText ?? EmptyHint;
                return;
            }

            Hint.text = FormulaProgram.TryCompile(Canonical(text), EventFields, out _, out var error)
                ? ReadyHint
                : error;
        }

        FormulaField Current()
        {
            if (Input != null && !Input.isDisposed)
            {
                return this;
            }

            if (!string.IsNullOrEmpty(_key)
                && Live.TryGetValue(_key, out var live)
                && live.Input != null
                && !live.Input.isDisposed)
            {
                return live;
            }

            return null;
        }

        void PlaceCaret()
        {
            var current = Current();
            if (current == null || current._placingCaret || current.Input == null)
            {
                return;
            }

            if (!Carets.TryGetValue(current._key, out var caret))
            {
                return;
            }

            var text = current.Input.text ?? "";
            caret = Clamp(caret, text.Length);
            if (current.Input.caretPosition == caret)
            {
                return;
            }

            current._placingCaret = true;
            current.Input.caretPosition = caret;
            current._placingCaret = false;
        }

        int RecordedCaret(string text)
        {
            var length = text == null ? 0 : text.Length;
            if (Carets.TryGetValue(_key, out var caret))
            {
                return Clamp(caret, length);
            }

            return length;
        }

        void Insert(string token)
        {
            var current = Current();
            if (current == null || current.Input == null || string.IsNullOrEmpty(token))
            {
                return;
            }

            var text = current.Input.text ?? "";
            var index = current.RecordedCaret(text);
            current.Input.text = text.Insert(index, token);
            Carets[current._key] = index + token.Length;
            current.ShowHint(current.Input.text);
            current.Notify();
            var live = current.Current();
            if (live == null || live.Input == null)
            {
                return;
            }

            live.Input.RequestFocus();
            live.PlaceCaret();
        }

        void InsertAttribute()
        {
            var attributes = new List<AttributeDefinitionConfig>();
            BuffRules.CollectAttributes(attributes);
            var items = new List<string>();
            for (var i = 0; i < attributes.Count; i++)
            {
                items.Add(BuffRules.Attribute(attributes[i].Id));
            }

            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "插入属性",
                Hint = "先选属性，再选目标、来源或编号。",
                Items = items,
                OnPick = chosen =>
                {
                    var index = items.IndexOf(chosen);
                    if (index < 0)
                    {
                        return;
                    }

                    PickAttributeUse(attributes[index]);
                },
            });
        }

        void PickAttributeUse(AttributeDefinitionConfig definition)
        {
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "读取方式",
                Hint = "目标、来源接着选怎么取值。编号直接插入属性标识。",
                Items = new List<string> { "目标", "来源", "编号" },
                OnPick = chosen =>
                {
                    if (chosen == "编号")
                    {
                        InsertAttributeId(definition);
                        return;
                    }

                    InsertAttributeValue(chosen, definition);
                },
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

        void InsertAttributeId(AttributeDefinitionConfig definition)
        {
            var id = new AttributeId(definition.Id);
            Insert("属性编号(" + id.AuthorId + ":" + id.LocalId + ")");
        }

        /// <summary>把编辑器里看到的属性名字换回编译用的模组:本地。</summary>
        public static string Canonical(string text)
        {
            return RewriteAttributeIds(text);
        }

        static string RewriteAttributeIds(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text ?? "";
            }

            const string head = "属性编号(";
            var result = new StringBuilder();
            var index = 0;
            while (index < text.Length)
            {
                var at = text.IndexOf(head, index, StringComparison.Ordinal);
                if (at < 0)
                {
                    result.Append(text, index, text.Length - index);
                    break;
                }

                result.Append(text, index, at - index);
                var bodyStart = at + head.Length;
                var end = text.IndexOf(')', bodyStart);
                if (end < 0)
                {
                    result.Append(text, at, text.Length - at);
                    break;
                }

                var body = text.Substring(bodyStart, end - bodyStart);
                result.Append(head);
                result.Append(ToAttributeId(body));
                result.Append(')');
                index = end + 1;
            }

            return result.ToString();
        }

        static string ToAttributeId(string body)
        {
            if (TrySplitId(body, out _, out _))
            {
                return body;
            }

            var attributes = new List<AttributeDefinitionConfig>();
            BuffRules.CollectAttributes(attributes);
            AttributeId found = default;
            var count = 0;
            for (var index = 0; index < attributes.Count; index++)
            {
                var id = new AttributeId(attributes[index].Id);
                if (ProjectSession.AttributeName(attributes[index].Id, id.LocalId) != body)
                {
                    continue;
                }

                found = id;
                count++;
            }

            return count == 1 ? found.AuthorId + ":" + found.LocalId : body;
        }

        static bool TrySplitId(string body, out uint author, out uint local)
        {
            author = 0;
            local = 0;
            var split = (body ?? "").IndexOf(':');
            if (split <= 0 || split >= body.Length - 1)
            {
                return false;
            }

            return uint.TryParse(body.Substring(0, split), out author)
                   && uint.TryParse(body.Substring(split + 1), out local);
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

        void InsertTag()
        {
            PickUnit(unit =>
            {
                PanelTagPick.Show(id =>
                {
                    var tag = new TagId(id);
                    PanelPickList.Show(new PanelPickList.Request
                    {
                        Title = "匹配方式",
                        Hint = "不写时按向下。精确、向上、向下、任意也可以写英文 exact、upward、downward、any。",
                        Items = new List<string> { "向下（不写）", "精确", "向上", "向下", "任意" },
                        OnPick = chosen =>
                        {
                            var token = "标签(" + unit + ", " + tag.AuthorId + ":" + tag.LocalId;
                            if (chosen != "向下（不写）")
                            {
                                token += ", " + chosen;
                            }

                            Insert(token + ")");
                        },
                    });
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
                OnPick = chosen => Insert(chosen),
            });
        }

        void InsertElement()
        {
            FormulaElements.CollectLoaded();
            var names = new List<string>();
            if (EventFields != null)
            {
                for (var index = 0; index < EventFields.Length; index++)
                    names.Add("事件." + EventFields[index]);
            }

            FormulaElements.CopyNames(names);
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "插入元素",
                Hint = "事件字段，以及项目里标了 FormulaElement 的静态方法。",
                Items = names,
                OnPick = chosen => Insert(chosen.StartsWith("事件.") ? chosen : chosen + "("),
            });
        }

        static void PickUnit(Action<string> next)
        {
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "选择单位",
                Hint = "目标或来源。",
                Items = new List<string> { "目标", "来源" },
                OnPick = next,
            });
        }

        static void ShowSymbols()
        {
            PanelBlank.Show(
                "公式",
                "+ 加    - 减    * 乘    / 除\n"
                + "( ) 括号里先算\n"
                + "% 百分号，120% 是 1.2\n"
                + "减号写在数字前面表示负数\n"
                + ">  >=  <  <=  ==  !=\n"
                + "& 并且    | 或者    ! 否定\n"
                + "大于 0 算成立\n"
                + "目标：此buff的目标\n"
                + "来源：此buff的来源\n"
                + "目标 == 来源    目标 != 来源\n"
                + "属性(事件.字段, 1:2, 当前)  字段的原始位是稳定编号\n"
                + "标签(目标, 8:1) 默认向下\n"
                + "标签(目标, 8:1, 精确) 还可写向上、向下、任意");
        }

        static int Clamp(int caret, int length)
        {
            if (caret < 0)
            {
                return 0;
            }

            if (caret > length)
            {
                return length;
            }

            return caret;
        }
    }
}
