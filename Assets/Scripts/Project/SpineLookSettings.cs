using System.Collections.Generic;
using System.IO;
using Google.Protobuf;
using RebornFrame.GameData;

namespace GameContentEditor
{
    /// <summary>
    /// 项目里 Spine 预览怎么朝向摄像头、怎么按朝向选群组。
    /// 游戏开发者写在存档里，并随游戏数据包带给模组。
    /// </summary>
    public sealed class SpineLookSettings
    {
        public const string PackageKey = "spine-look";
        public const string PackageKind = "reborn.spine.look";
        public const int MaxDirections = 36;

        public bool FaceCamera;
        public bool IgnoreX;
        public bool IgnoreY;
        public bool IgnoreZ;
        public bool AutoGroup;

        /// <summary>第一格中心相对画面正上方的顺时针角度。0 是单位与摄像机同向，半格是 180° 除以朝向数量。</summary>
        public float GroupOffsetDegrees;

        public readonly List<string> Groups = new List<string>();
        public readonly List<bool> Mirrors = new List<bool>();

        public SpineLookSettings Copy()
        {
            var copy = new SpineLookSettings
            {
                FaceCamera = FaceCamera,
                IgnoreX = IgnoreX,
                IgnoreY = IgnoreY,
                IgnoreZ = IgnoreZ,
                AutoGroup = AutoGroup,
                GroupOffsetDegrees = GroupOffsetDegrees,
            };
            copy.Groups.AddRange(Groups);
            copy.Mirrors.AddRange(Mirrors);
            return copy;
        }

        public void Resize(int count)
        {
            if (count < 0)
                count = 0;
            if (count > MaxDirections)
                count = MaxDirections;
            while (Groups.Count < count)
                Groups.Add("");
            while (Mirrors.Count < count)
                Mirrors.Add(false);
            if (Groups.Count > count)
                Groups.RemoveRange(count, Groups.Count - count);
            if (Mirrors.Count > count)
                Mirrors.RemoveRange(count, Mirrors.Count - count);
        }

        public ByteString Write()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.Varint);
            output.WriteBool(FaceCamera);
            output.WriteTag(2, WireFormat.WireType.Varint);
            output.WriteUInt32(IgnoreMask());
            output.WriteTag(3, WireFormat.WireType.Varint);
            output.WriteBool(AutoGroup);
            for (var i = 0; i < Groups.Count; i++)
            {
                output.WriteTag(4, WireFormat.WireType.LengthDelimited);
                output.WriteString(Groups[i] ?? "");
            }

            for (var i = 0; i < Mirrors.Count; i++)
            {
                output.WriteTag(5, WireFormat.WireType.Varint);
                output.WriteBool(Mirrors[i]);
            }

            output.WriteTag(6, WireFormat.WireType.Fixed32);
            output.WriteFloat(GroupOffsetDegrees);
            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        public static SpineLookSettings Read(ByteString bytes)
        {
            var settings = new SpineLookSettings();
            if (bytes == null || bytes.Length == 0)
                return settings;
            var input = new CodedInputStream(bytes.ToByteArray());
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        settings.FaceCamera = input.ReadBool();
                        break;
                    case 2:
                        settings.ApplyIgnore(input.ReadUInt32());
                        break;
                    case 3:
                        settings.AutoGroup = input.ReadBool();
                        break;
                    case 4:
                        settings.Groups.Add(input.ReadString() ?? "");
                        break;
                    case 5:
                        settings.Mirrors.Add(input.ReadBool());
                        break;
                    case 6:
                        settings.GroupOffsetDegrees = input.ReadFloat();
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            settings.Resize(settings.Groups.Count);
            return settings;
        }

        public static SpineLookSettings ReadPackage(string path)
        {
            if (string.IsNullOrEmpty(path) || !GameDataFile.TryReadEntry(path, PackageKey, out var data, out _))
                return new SpineLookSettings();
            return Read(ByteString.CopyFrom(data ?? System.Array.Empty<byte>()));
        }

        uint IgnoreMask()
        {
            uint mask = 0;
            if (IgnoreX)
                mask |= 1;
            if (IgnoreY)
                mask |= 2;
            if (IgnoreZ)
                mask |= 4;
            return mask;
        }

        void ApplyIgnore(uint mask)
        {
            IgnoreX = (mask & 1) != 0;
            IgnoreY = (mask & 2) != 0;
            IgnoreZ = (mask & 4) != 0;
        }
    }
}
