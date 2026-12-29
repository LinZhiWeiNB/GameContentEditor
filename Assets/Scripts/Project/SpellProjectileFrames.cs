using System.Collections.Generic;
using System.IO;
using FixedMathSharp;
using Google.Protobuf;
using RebornFrame.Spell;

namespace GameContentEditor
{
    /// <summary>
    /// 技能弹道帧。运动数值写在这里，弹道定义上的预览数值不会被读进来。
    /// 创建、命中、销毁的秒数来自弹道定义对应阶段的轨道。
    /// </summary>
    public sealed class SpellProjectileFrame
    {
        public ulong SpellId;
        public int EventIndex;
        public ulong ProjectileId;
        public int Motion = SpellProjectileLaunch.Linear;
        public Fixed64 Speed = (Fixed64)8;
        public Fixed64 Distance = (Fixed64)12;
        public Fixed64 RadiusStart = (Fixed64)1 / (Fixed64)2;
        public Fixed64 RadiusEnd = (Fixed64)1 / (Fixed64)2;
        public bool DestroyOnHit;
        public bool Dodgeable;
        public float StartSeconds;
        public float HitSeconds;
        public float DestroySeconds;
        public Fixed64 OffsetX;
        public Fixed64 OffsetY;
        public Fixed64 OffsetZ;
        public Fixed64 Pitch;
        public Fixed64 Yaw;
        public Fixed64 Roll;
        public bool AimRelative = true;
        public Fixed64 TrackDistance;
        public float TrackSeconds;
        public string TrackSlot = "";

        public ByteString Write()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.Varint);
            output.WriteUInt64(SpellId);
            output.WriteTag(2, WireFormat.WireType.Varint);
            output.WriteInt32(EventIndex);
            output.WriteTag(3, WireFormat.WireType.Varint);
            output.WriteUInt64(ProjectileId);
            output.WriteTag(4, WireFormat.WireType.Varint);
            output.WriteInt32(Motion);
            WriteRaw(output, 17, Speed);
            WriteRaw(output, 18, Distance);
            WriteRaw(output, 19, RadiusStart);
            WriteRaw(output, 20, RadiusEnd);
            output.WriteTag(9, WireFormat.WireType.Varint);
            output.WriteBool(DestroyOnHit);
            output.WriteTag(10, WireFormat.WireType.Varint);
            output.WriteBool(Dodgeable);
            output.WriteTag(11, WireFormat.WireType.Fixed32);
            output.WriteFloat(StartSeconds);
            output.WriteTag(12, WireFormat.WireType.Fixed32);
            output.WriteFloat(HitSeconds);
            output.WriteTag(13, WireFormat.WireType.Fixed32);
            output.WriteFloat(DestroySeconds);
            WriteRaw(output, 21, OffsetX);
            WriteRaw(output, 22, OffsetY);
            WriteRaw(output, 23, OffsetZ);
            WriteRaw(output, 24, TrackDistance);
            output.WriteTag(25, WireFormat.WireType.Fixed32);
            output.WriteFloat(TrackSeconds);
            WriteRaw(output, 29, Pitch);
            WriteRaw(output, 30, Yaw);
            WriteRaw(output, 31, Roll);
            output.WriteTag(32, WireFormat.WireType.Varint);
            output.WriteBool(AimRelative);
            if (!string.IsNullOrEmpty(TrackSlot))
            {
                output.WriteTag(33, WireFormat.WireType.LengthDelimited);
                output.WriteString(TrackSlot);
            }
            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        public static SpellProjectileFrame Read(ByteString bytes)
        {
            var item = new SpellProjectileFrame();
            var input = bytes.CreateCodedInput();
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        item.SpellId = input.ReadUInt64();
                        break;
                    case 2:
                        item.EventIndex = input.ReadInt32();
                        break;
                    case 3:
                        item.ProjectileId = input.ReadUInt64();
                        break;
                    case 4:
                        item.Motion = input.ReadInt32();
                        break;
                    case 5:
                        item.Speed = (Fixed64)input.ReadFloat();
                        break;
                    case 6:
                        item.Distance = (Fixed64)input.ReadFloat();
                        break;
                    case 7:
                        item.RadiusStart = (Fixed64)input.ReadFloat();
                        break;
                    case 8:
                        item.RadiusEnd = (Fixed64)input.ReadFloat();
                        break;
                    case 9:
                        item.DestroyOnHit = input.ReadBool();
                        break;
                    case 10:
                        item.Dodgeable = input.ReadBool();
                        break;
                    case 11:
                        item.StartSeconds = input.ReadFloat();
                        break;
                    case 12:
                        item.HitSeconds = input.ReadFloat();
                        break;
                    case 13:
                        item.DestroySeconds = input.ReadFloat();
                        break;
                    case 14:
                        item.OffsetX = (Fixed64)input.ReadFloat();
                        break;
                    case 15:
                        item.OffsetY = (Fixed64)input.ReadFloat();
                        break;
                    case 16:
                        item.OffsetZ = (Fixed64)input.ReadFloat();
                        break;
                    case 17:
                        item.Speed = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 18:
                        item.Distance = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 19:
                        item.RadiusStart = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 20:
                        item.RadiusEnd = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 21:
                        item.OffsetX = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 22:
                        item.OffsetY = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 23:
                        item.OffsetZ = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 24:
                        item.TrackDistance = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 25:
                        item.TrackSeconds = input.ReadFloat();
                        break;
                    case 29:
                        item.Pitch = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 30:
                        item.Yaw = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 31:
                        item.Roll = Fixed64.FromRaw(input.ReadSFixed64());
                        break;
                    case 32:
                        item.AimRelative = input.ReadBool();
                        break;
                    case 33:
                        item.TrackSlot = input.ReadString();
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            return item;
        }

        static void WriteRaw(CodedOutputStream output, int field, Fixed64 value)
        {
            output.WriteTag(field, WireFormat.WireType.Fixed64);
            output.WriteSFixed64(value.m_rawValue);
        }
    }

    /// <summary>项目存档里的技能弹道帧，以及给运行时用的发射表。</summary>
    public static class SpellProjectileFrames
    {
        public static SpellProjectileFrame Find(ulong spellId, int eventIndex)
        {
            var frames = Rows();
            for (var i = 0; i < frames.Count; i++)
            {
                var frame = frames[i];
                if (frame != null && frame.SpellId == spellId && frame.EventIndex == eventIndex)
                    return frame;
            }

            return null;
        }

        public static void Replace(ulong spellId, List<SpellProjectileFrame> next)
        {
            if (ProjectSession.Archive == null)
                return;
            var frames = Rows();
            for (var i = frames.Count - 1; i >= 0; i--)
            {
                if (frames[i] != null && frames[i].SpellId == spellId)
                    frames.RemoveAt(i);
            }

            if (next != null)
            {
                for (var i = 0; i < next.Count; i++)
                {
                    if (next[i] != null)
                        frames.Add(next[i]);
                }
            }
        }

        public static List<SpellProjectileLaunch> Launches()
        {
            var result = new List<SpellProjectileLaunch>();
            var frames = Rows();
            for (var i = 0; i < frames.Count; i++)
            {
                var frame = frames[i];
                if (frame == null || frame.SpellId == 0)
                    continue;
                var record = ProjectileLibrary.Find(frame.ProjectileId);
                result.Add(new SpellProjectileLaunch
                {
                    Spell = new SpellId(frame.SpellId),
                    EventIndex = frame.EventIndex,
                    ProjectileId = frame.ProjectileId,
                    Motion = frame.Motion == SpellProjectileLaunch.Homing
                        ? SpellProjectileLaunch.Homing
                        : SpellProjectileLaunch.Linear,
                    Speed = frame.Speed,
                    Distance = frame.Distance,
                    RadiusStart = frame.RadiusStart,
                    RadiusEnd = frame.RadiusEnd,
                    DestroyOnHit = frame.DestroyOnHit,
                    Dodgeable = frame.Dodgeable,
                    OffsetX = frame.OffsetX,
                    OffsetY = frame.OffsetY,
                    OffsetZ = frame.OffsetZ,
                    Pitch = frame.Pitch,
                    Yaw = frame.Yaw,
                    Roll = frame.Roll,
                    AimRelative = frame.AimRelative,
                    TrackDistance = frame.TrackDistance,
                    TrackSeconds = frame.TrackSeconds,
                    TrackSlot = frame.TrackSlot ?? "",
                    StartSeconds = record == null ? frame.StartSeconds : PhaseEnd(record.Start),
                    HitSeconds = record == null ? frame.HitSeconds : PhaseEnd(record.Hit),
                    DestroySeconds = record == null ? frame.DestroySeconds : PhaseEnd(record.Destroy),
                });
            }

            return result;
        }

        public static float PhaseEnd(List<SpellPresentationTrack> tracks)
        {
            var end = 0f;
            if (tracks == null)
                return end;
            for (var i = 0; i < tracks.Count; i++)
            {
                var track = tracks[i];
                if (track == null)
                    continue;
                var value = track.StartSeconds + track.DurationSeconds;
                if (value > end)
                    end = value;
            }

            return end;
        }

        static List<SpellProjectileFrame> Rows()
        {
            if (ProjectSession.Archive == null)
                return new List<SpellProjectileFrame>();
            return ProjectSession.Archive.SpellProjectileFrames;
        }
    }
}
