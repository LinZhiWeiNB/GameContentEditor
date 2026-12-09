using System.Collections.Generic;
using System.IO;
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
        public float Speed = 8f;
        public float Distance = 12f;
        public float RadiusStart = 0.5f;
        public float RadiusEnd = 0.5f;
        public bool DestroyOnHit;
        public bool Dodgeable;
        public float StartSeconds;
        public float HitSeconds;
        public float DestroySeconds;
        public float OffsetX;
        public float OffsetY;
        public float OffsetZ;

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
            output.WriteTag(5, WireFormat.WireType.Fixed32);
            output.WriteFloat(Speed);
            output.WriteTag(6, WireFormat.WireType.Fixed32);
            output.WriteFloat(Distance);
            output.WriteTag(7, WireFormat.WireType.Fixed32);
            output.WriteFloat(RadiusStart);
            output.WriteTag(8, WireFormat.WireType.Fixed32);
            output.WriteFloat(RadiusEnd);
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
            output.WriteTag(14, WireFormat.WireType.Fixed32);
            output.WriteFloat(OffsetX);
            output.WriteTag(15, WireFormat.WireType.Fixed32);
            output.WriteFloat(OffsetY);
            output.WriteTag(16, WireFormat.WireType.Fixed32);
            output.WriteFloat(OffsetZ);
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
                        item.Speed = input.ReadFloat();
                        break;
                    case 6:
                        item.Distance = input.ReadFloat();
                        break;
                    case 7:
                        item.RadiusStart = input.ReadFloat();
                        break;
                    case 8:
                        item.RadiusEnd = input.ReadFloat();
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
                        item.OffsetX = input.ReadFloat();
                        break;
                    case 15:
                        item.OffsetY = input.ReadFloat();
                        break;
                    case 16:
                        item.OffsetZ = input.ReadFloat();
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            return item;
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
