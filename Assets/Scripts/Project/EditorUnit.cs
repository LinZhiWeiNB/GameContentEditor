using System.Collections.Generic;
using System.IO;
using Google.Protobuf;

namespace GameContentEditor
{
    /// <summary>
    /// 编辑器存档里的一条单位。字段与 ProjectArchive.proto 的 EditorUnit 一致。
    /// </summary>
    public sealed class EditorUnit
    {
        public ulong Id;
        public ulong PresetId;
        public readonly List<EditorUnitValue> Values = new List<EditorUnitValue>();
        public readonly List<ulong> ActiveSpells = new List<ulong>();
        public readonly List<ulong> PassiveSpells = new List<ulong>();
        public string SpineKey = "";
        public string SpineGroup = "";
        public readonly List<EditorUnitSkin> SpineSkins = new List<EditorUnitSkin>();

        public string SkinOf(string part)
        {
            if (string.IsNullOrEmpty(part))
                return "";
            for (var i = 0; i < SpineSkins.Count; i++)
            {
                if (SpineSkins[i].Part == part)
                    return SpineSkins[i].Skin ?? "";
            }

            return "";
        }

        public bool SetSkin(string part, string skin)
        {
            if (string.IsNullOrEmpty(part))
                return false;
            var next = skin ?? "";
            for (var i = 0; i < SpineSkins.Count; i++)
            {
                if (SpineSkins[i].Part != part)
                    continue;
                if ((SpineSkins[i].Skin ?? "") == next)
                    return false;
                SpineSkins[i].Skin = next;
                return true;
            }

            SpineSkins.Add(new EditorUnitSkin { Part = part, Skin = next });
            return true;
        }

        public EditorUnit Clone(ulong id)
        {
            var copy = new EditorUnit
            {
                Id = id,
                PresetId = PresetId,
                SpineKey = SpineKey ?? "",
                SpineGroup = SpineGroup ?? "",
            };
            copy.ActiveSpells.AddRange(ActiveSpells);
            copy.PassiveSpells.AddRange(PassiveSpells);
            for (var i = 0; i < Values.Count; i++)
            {
                copy.Values.Add(Values[i].Copy());
            }

            for (var i = 0; i < SpineSkins.Count; i++)
            {
                copy.SpineSkins.Add(new EditorUnitSkin
                {
                    Part = SpineSkins[i].Part ?? "",
                    Skin = SpineSkins[i].Skin ?? "",
                });
            }

            return copy;
        }

        public ByteString Write()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.Varint);
            output.WriteUInt64(Id);
            for (var i = 0; i < Values.Count; i++)
            {
                output.WriteTag(3, WireFormat.WireType.LengthDelimited);
                output.WriteBytes(Values[i].Write());
            }

            for (var i = 0; i < ActiveSpells.Count; i++)
            {
                output.WriteTag(4, WireFormat.WireType.Varint);
                output.WriteUInt64(ActiveSpells[i]);
            }

            for (var i = 0; i < PassiveSpells.Count; i++)
            {
                output.WriteTag(5, WireFormat.WireType.Varint);
                output.WriteUInt64(PassiveSpells[i]);
            }

            output.WriteTag(6, WireFormat.WireType.LengthDelimited);
            output.WriteString(SpineKey ?? "");
            output.WriteTag(7, WireFormat.WireType.Varint);
            output.WriteUInt64(PresetId);
            if (!string.IsNullOrEmpty(SpineGroup))
            {
                output.WriteTag(8, WireFormat.WireType.LengthDelimited);
                output.WriteString(SpineGroup);
            }

            for (var i = 0; i < SpineSkins.Count; i++)
            {
                var skin = SpineSkins[i];
                if (skin == null || string.IsNullOrEmpty(skin.Part))
                    continue;
                output.WriteTag(9, WireFormat.WireType.LengthDelimited);
                output.WriteBytes(skin.Write());
            }

            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        public static EditorUnit Read(ByteString bytes)
        {
            var unit = new EditorUnit();
            var input = bytes.CreateCodedInput();
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        unit.Id = input.ReadUInt64();
                        break;
                    case 2:
                        input.SkipLastField();
                        break;
                    case 7:
                        unit.PresetId = input.ReadUInt64();
                        break;
                    case 3:
                        unit.Values.Add(EditorUnitValue.Read(input.ReadBytes()));
                        break;
                    case 4:
                        unit.ActiveSpells.Add(input.ReadUInt64());
                        break;
                    case 5:
                        unit.PassiveSpells.Add(input.ReadUInt64());
                        break;
                    case 6:
                        unit.SpineKey = input.ReadString();
                        break;
                    case 8:
                        unit.SpineGroup = input.ReadString();
                        break;
                    case 9:
                        unit.SpineSkins.Add(EditorUnitSkin.Read(input.ReadBytes()));
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            return unit;
        }
    }

    public sealed class EditorUnitSkin
    {
        public string Part = "";
        public string Skin = "";

        public ByteString Write()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.LengthDelimited);
            output.WriteString(Part ?? "");
            output.WriteTag(2, WireFormat.WireType.LengthDelimited);
            output.WriteString(Skin ?? "");
            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        public static EditorUnitSkin Read(ByteString bytes)
        {
            var skin = new EditorUnitSkin();
            var input = bytes.CreateCodedInput();
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        skin.Part = input.ReadString();
                        break;
                    case 2:
                        skin.Skin = input.ReadString();
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            return skin;
        }
    }

    public sealed class EditorUnitValue
    {
        public ulong AttributeId;
        public long Raw;
        public long Max;
        public bool HasMax;

        /// <summary>为 true 时当前值用 <see cref="Thousandths" />，单位是千分之一。</summary>
        public bool HasThousandths;

        public long Thousandths;

        /// <summary>为 true 时最大值用 <see cref="MaxThousandths" />。</summary>
        public bool HasMaxThousandths;

        public long MaxThousandths;

        public EditorUnitValue Copy()
        {
            return new EditorUnitValue
            {
                AttributeId = AttributeId,
                Raw = Raw,
                Max = Max,
                HasMax = HasMax,
                HasThousandths = HasThousandths,
                Thousandths = Thousandths,
                HasMaxThousandths = HasMaxThousandths,
                MaxThousandths = MaxThousandths,
            };
        }

        public ByteString Write()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.Varint);
            output.WriteUInt64(AttributeId);
            output.WriteTag(2, WireFormat.WireType.Varint);
            output.WriteInt64(Raw);
            if (HasMax)
            {
                output.WriteTag(3, WireFormat.WireType.Varint);
                output.WriteInt64(Max);
            }

            if (HasThousandths)
            {
                output.WriteTag(4, WireFormat.WireType.Varint);
                output.WriteInt64(Thousandths);
            }

            if (HasMaxThousandths)
            {
                output.WriteTag(5, WireFormat.WireType.Varint);
                output.WriteInt64(MaxThousandths);
            }

            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        public static EditorUnitValue Read(ByteString bytes)
        {
            var value = new EditorUnitValue();
            var input = bytes.CreateCodedInput();
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        value.AttributeId = input.ReadUInt64();
                        break;
                    case 2:
                        value.Raw = input.ReadInt64();
                        break;
                    case 3:
                        value.Max = input.ReadInt64();
                        value.HasMax = true;
                        break;
                    case 4:
                        value.Thousandths = input.ReadInt64();
                        value.HasThousandths = true;
                        break;
                    case 5:
                        value.MaxThousandths = input.ReadInt64();
                        value.HasMaxThousandths = true;
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            return value;
        }
    }
}
