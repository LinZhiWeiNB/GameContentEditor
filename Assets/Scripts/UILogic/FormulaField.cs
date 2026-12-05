using System;
using System.Collections.Generic;
using FairyGUI;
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

        public const string DefaultCondition = "1";

        public string Text => Input == null ? "" : Input.text ?? "";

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
            Input.text = text ?? "";
            ShowHint(Input.text);
            _suppress = false;
        }

        static void FitButtons(GComponent view)
        {
            var names = new[] { "btnAttribute", "btnTag", "btnBuff", "btnElement" };
            var x = 0f;
            for (var i = 0; i < names.Length; i++)
            {
                var button = view.GetChild(names[i]);
                if (button == null)
                {
                    continue;
                }

                button.SetXY(x, 128);
                button.SetSize(64, 32);
                x += 68;
            }

            var hint = view.GetChild("hint");
            if (hint != null)
            {
                hint.SetXY(0, 168);
                hint.SetSize(view.width, 72);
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
                Hint.text = EmptyHint;
                return;
            }

            Hint.text = FormulaProgram.TryCompile(text, out _, out var error)
                ? "运行时按定点计算。大于 0 算条件成立。"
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
            PickUnit(unit =>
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
                    Hint = "插到公式光标处。",
                    Items = items,
                    OnPick = chosen =>
                    {
                        var index = items.IndexOf(chosen);
                        if (index < 0)
                        {
                            return;
                        }

                        InsertAttributeValue(unit, attributes[index]);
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
            FormulaElements.CopyNames(names);
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "插入元素",
                Hint = "项目里标了 FormulaElement 的静态方法。",
                Items = names,
                OnPick = chosen => Insert(chosen + "("),
            });
        }

        static void PickUnit(Action<string> next)
        {
            PanelPickList.Show(new PanelPickList.Request
            {
                Title = "选择单位",
                Hint = "目标是正在筛选的单位，来源是给出效果或施放技能的单位。两者只能用 == 或 != 比较，缺一边算不相等。",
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
                + "目标 == 来源    目标 != 来源\n"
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
