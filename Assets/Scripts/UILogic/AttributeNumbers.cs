using System.Globalization;
using GameContentEditor;
using RebornFrame.Spell;

namespace UILogic
{
    /// <summary>
    /// 编辑器里的属性数。整数原样保存。定点用千分之一保存填写值，送进运行时再换成 Q32.32。
    /// </summary>
    static class AttributeNumbers
    {
        public struct Stored
        {
            public long Raw;
            public bool HasThousandths;
            public long Thousandths;
        }

        public static AttributeValueKind Kind(ulong id)
        {
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
            {
                if (TryKind(ProjectSession.Sources[i].Module, id, out var kind))
                    return kind;
            }

            if (TryKind(ProjectSession.OwnModule, id, out var own))
                return own;
            return AttributeValueKind.Int64;
        }

        public static string Restrict(AttributeValueKind kind)
        {
            return kind == AttributeValueKind.Fixed64 ? "[0-9.-]" : "[0-9-]";
        }

        public static bool TryParse(string text, AttributeValueKind kind, out Stored stored)
        {
            stored = default;
            if (kind != AttributeValueKind.Fixed64)
            {
                if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var raw))
                    return false;
                stored.Raw = raw;
                return true;
            }

            if (!TryParseMilli(text, out var milli))
                return false;
            stored.Raw = milli / 1000;
            stored.HasThousandths = milli % 1000 != 0;
            stored.Thousandths = milli;
            return true;
        }

        public static void ApplyCurrent(EditorUnitValue value, Stored stored)
        {
            value.Raw = stored.Raw;
            value.HasThousandths = stored.HasThousandths;
            value.Thousandths = stored.Thousandths;
        }

        public static void ApplyMax(EditorUnitValue value, Stored stored)
        {
            value.HasMax = true;
            value.Max = stored.Raw;
            value.HasMaxThousandths = stored.HasThousandths;
            value.MaxThousandths = stored.Thousandths;
        }

        public static bool SameCurrent(EditorUnitValue value, Stored stored)
        {
            return value.Raw == stored.Raw
                   && value.HasThousandths == stored.HasThousandths
                   && (!stored.HasThousandths || value.Thousandths == stored.Thousandths);
        }

        public static bool SameMax(EditorUnitValue value, Stored stored)
        {
            return value.HasMax
                   && value.Max == stored.Raw
                   && value.HasMaxThousandths == stored.HasThousandths
                   && (!stored.HasThousandths || value.MaxThousandths == stored.Thousandths);
        }

        public static string Format(EditorUnitValue value, AttributeValueKind kind, bool max)
        {
            if (value == null)
                return "0";
            if (kind != AttributeValueKind.Fixed64)
                return (max ? value.Max : value.Raw).ToString(CultureInfo.InvariantCulture);
            return FormatMilli(Milli(value, max));
        }

        public static string FormatUnit(EditorUnit unit, ulong id)
        {
            return Format(Find(unit, id), Kind(id), false);
        }

        public static string FormatDelta(long delta, bool fractional)
        {
            if (delta == 0)
                return "0";
            if (!fractional)
                return delta > 0 ? "+" + delta.ToString(CultureInfo.InvariantCulture) : delta.ToString(CultureInfo.InvariantCulture);
            var text = FormatMilli(delta);
            return delta > 0 ? "+" + text : text;
        }

        public static long Milli(EditorUnitValue value, bool max)
        {
            if (value == null)
                return 0;
            if (max)
                return value.HasMaxThousandths ? value.MaxThousandths : value.Max * 1000;
            return value.HasThousandths ? value.Thousandths : value.Raw * 1000;
        }

        public static long ToBits(EditorUnitValue value, bool max)
        {
            return MilliToBits(Milli(value, max));
        }

        public static Stored FromBits(long bits)
        {
            var milli = BitsToMilli(bits);
            return new Stored
            {
                Raw = milli / 1000,
                HasThousandths = milli % 1000 != 0,
                Thousandths = milli,
            };
        }

        public static EditorUnitValue Find(EditorUnit unit, ulong id)
        {
            if (unit == null)
                return null;
            for (var i = 0; i < unit.Values.Count; i++)
            {
                if (unit.Values[i].AttributeId == id)
                    return unit.Values[i];
            }

            return null;
        }

        public static void Set(EditorUnit unit, ulong id, Stored stored)
        {
            var value = Find(unit, id);
            if (value == null)
            {
                value = new EditorUnitValue { AttributeId = id };
                unit.Values.Add(value);
            }

            ApplyCurrent(value, stored);
        }

        public static string FormatMilli(long milli)
        {
            var negative = milli < 0;
            var abs = negative ? -milli : milli;
            var whole = abs / 1000;
            var frac = (int)(abs % 1000);
            var text = whole.ToString(CultureInfo.InvariantCulture);
            if (frac == 0)
                return negative ? "-" + text : text;
            var digits = frac.ToString("000", CultureInfo.InvariantCulture).TrimEnd('0');
            text = text + "." + digits;
            return negative ? "-" + text : text;
        }

        static bool TryParseMilli(string text, out long milli)
        {
            milli = 0;
            text = (text ?? "").Trim();
            if (text.Length == 0)
                return false;
            var index = 0;
            var negative = text[0] == '-';
            if (negative)
                index++;
            if (index >= text.Length)
                return false;

            long whole = 0;
            var frac = 0;
            var fracDigits = 0;
            var dot = false;
            var digits = false;
            for (; index < text.Length; index++)
            {
                var current = text[index];
                if (current == '.')
                {
                    if (dot)
                        return false;
                    dot = true;
                    continue;
                }

                if (current < '0' || current > '9')
                    return false;
                digits = true;
                var digit = current - '0';
                if (!dot)
                {
                    if (whole > (long.MaxValue - digit) / 10)
                        return false;
                    whole = whole * 10 + digit;
                    continue;
                }

                if (fracDigits >= 4)
                    continue;
                frac = frac * 10 + digit;
                fracDigits++;
            }

            if (!digits)
                return false;
            while (fracDigits < 4)
            {
                frac *= 10;
                fracDigits++;
            }

            var rounded = frac / 10 + (frac % 10 >= 5 ? 1 : 0);
            var value = whole * 1000 + rounded;
            if (value < 0)
                return false;
            milli = negative ? -value : value;
            return true;
        }

        static long MilliToBits(long milli)
        {
            var whole = milli / 1000;
            var frac = milli % 1000;
            if (whole > int.MaxValue || (whole == int.MaxValue && frac > 0))
                return long.MaxValue;
            if (whole < int.MinValue || (whole == int.MinValue && frac < 0))
                return long.MinValue;
            const long scale = 1L << 32;
            var fracBits = frac >= 0
                ? (frac * scale + 500) / 1000
                : (frac * scale - 500) / 1000;
            return (whole << 32) + fracBits;
        }

        static long BitsToMilli(long bits)
        {
            const long scale = 1L << 32;
            var whole = bits / scale;
            var frac = bits % scale;
            var negative = frac < 0;
            var absFrac = negative ? -(frac == long.MinValue ? long.MaxValue : frac) : frac;
            var absMilli = (absFrac * 1000 + scale / 2) / scale;
            var fracMilli = negative ? -absMilli : absMilli;
            return whole * 1000 + fracMilli;
        }

        static bool TryKind(SpellModuleData module, ulong id, out AttributeValueKind kind)
        {
            kind = AttributeValueKind.None;
            if (module == null)
                return false;
            for (var i = 0; i < module.Attributes.Count; i++)
            {
                var attribute = module.Attributes[i];
                if (attribute.Id != id)
                    continue;
                kind = (AttributeValueKind)attribute.ValueKind;
                return true;
            }

            return false;
        }
    }
}
