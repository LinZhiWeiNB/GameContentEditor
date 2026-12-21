using System;
using System.Collections.Generic;
using System.IO;
using Google.Protobuf;
using RebornFrame.Spell;
using RebornFrame.Spell.Audio;
using RebornFrame.Spell.Spine;
using RebornFrame.Spell.Vfx;

namespace GameContentEditor
{
    /// <summary>
    /// 一条弹道的表现和预览数据。写在项目存档里。
    /// 运动数值只给这个弹道的预览用，技能弹道帧要另外配置，不会读这里。
    /// </summary>
    public sealed class ProjectileRecord
    {
        public const int PhaseCount = 4;

        public ulong Id;
        public string Name = "";
        public readonly List<SpellPresentationTrack> Start = new List<SpellPresentationTrack>();
        public readonly List<SpellPresentationTrack> Move = new List<SpellPresentationTrack>();
        public readonly List<SpellPresentationTrack> Hit = new List<SpellPresentationTrack>();
        public readonly List<SpellPresentationTrack> Destroy = new List<SpellPresentationTrack>();
        public int Motion = 1;
        public float Speed = 1f;
        public float Distance = 10f;
        public float RadiusStart = 0.5f;
        public float RadiusEnd = 0.5f;
        public float TrackDistance;
        public float TrackSeconds;
        public bool DestroyOnHit;
        public bool Dodgeable;
        public float OriginX;
        public float OriginY;
        public float OriginZ;
        public float Pitch;
        public float Yaw;
        public float Roll;
        public bool AimRelative = true;
        public readonly List<SpellPreviewActorRecord> Actors = new List<SpellPreviewActorRecord>();

        public List<SpellPresentationTrack> Phase(int index)
        {
            switch (index)
            {
                case 1: return Move;
                case 2: return Hit;
                case 3: return Destroy;
                default: return Start;
            }
        }

        public ByteString Write()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.Varint);
            output.WriteUInt64(Id);
            output.WriteTag(2, WireFormat.WireType.LengthDelimited);
            output.WriteString(Name ?? "");
            WriteTracks(output, 3, Start);
            WriteTracks(output, 4, Move);
            WriteTracks(output, 5, Hit);
            WriteTracks(output, 6, Destroy);
            output.WriteTag(7, WireFormat.WireType.LengthDelimited);
            output.WriteBytes(WritePreview());
            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        public static ProjectileRecord Read(ByteString bytes)
        {
            var item = new ProjectileRecord();
            var input = bytes.CreateCodedInput();
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        item.Id = input.ReadUInt64();
                        break;
                    case 2:
                        item.Name = input.ReadString();
                        break;
                    case 3:
                        item.Start.Add(SpellPresentationTrack.Parser.ParseFrom(input.ReadBytes()));
                        break;
                    case 4:
                        item.Move.Add(SpellPresentationTrack.Parser.ParseFrom(input.ReadBytes()));
                        break;
                    case 5:
                        item.Hit.Add(SpellPresentationTrack.Parser.ParseFrom(input.ReadBytes()));
                        break;
                    case 6:
                        item.Destroy.Add(SpellPresentationTrack.Parser.ParseFrom(input.ReadBytes()));
                        break;
                    case 7:
                        ReadPreview(item, input.ReadBytes());
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }

            return item;
        }

        static void WriteTracks(CodedOutputStream output, int field, List<SpellPresentationTrack> tracks)
        {
            for (var i = 0; i < tracks.Count; i++)
            {
                if (tracks[i] == null)
                {
                    continue;
                }

                output.WriteTag(field, WireFormat.WireType.LengthDelimited);
                output.WriteBytes(tracks[i].ToByteString());
            }
        }

        ByteString WritePreview()
        {
            var stream = new MemoryStream();
            var output = new CodedOutputStream(stream);
            output.WriteTag(1, WireFormat.WireType.Varint);
            output.WriteInt32(Motion);
            output.WriteTag(2, WireFormat.WireType.Fixed32);
            output.WriteFloat(Speed);
            output.WriteTag(3, WireFormat.WireType.Fixed32);
            output.WriteFloat(Distance);
            output.WriteTag(4, WireFormat.WireType.Fixed32);
            output.WriteFloat(RadiusStart);
            output.WriteTag(5, WireFormat.WireType.Fixed32);
            output.WriteFloat(RadiusEnd);
            output.WriteTag(6, WireFormat.WireType.Varint);
            output.WriteBool(DestroyOnHit);
            output.WriteTag(7, WireFormat.WireType.Varint);
            output.WriteBool(Dodgeable);
            output.WriteTag(9, WireFormat.WireType.Fixed32);
            output.WriteFloat(OriginX);
            output.WriteTag(10, WireFormat.WireType.Fixed32);
            output.WriteFloat(OriginY);
            output.WriteTag(11, WireFormat.WireType.Fixed32);
            output.WriteFloat(OriginZ);
            output.WriteTag(12, WireFormat.WireType.Fixed32);
            output.WriteFloat(TrackDistance);
            output.WriteTag(13, WireFormat.WireType.Fixed32);
            output.WriteFloat(TrackSeconds);
            output.WriteTag(17, WireFormat.WireType.Fixed32);
            output.WriteFloat(Pitch);
            output.WriteTag(18, WireFormat.WireType.Fixed32);
            output.WriteFloat(Yaw);
            output.WriteTag(19, WireFormat.WireType.Fixed32);
            output.WriteFloat(Roll);
            output.WriteTag(20, WireFormat.WireType.Varint);
            output.WriteBool(AimRelative);
            for (var i = 0; i < Actors.Count; i++)
            {
                output.WriteTag(8, WireFormat.WireType.LengthDelimited);
                output.WriteBytes(Actors[i].Write());
            }

            output.Flush();
            return ByteString.CopyFrom(stream.ToArray());
        }

        static void ReadPreview(ProjectileRecord item, ByteString bytes)
        {
            var input = bytes.CreateCodedInput();
            uint tag;
            while ((tag = input.ReadTag()) != 0)
            {
                switch (WireFormat.GetTagFieldNumber(tag))
                {
                    case 1:
                        item.Motion = input.ReadInt32();
                        break;
                    case 2:
                        item.Speed = input.ReadFloat();
                        break;
                    case 3:
                        item.Distance = input.ReadFloat();
                        break;
                    case 4:
                        item.RadiusStart = input.ReadFloat();
                        break;
                    case 5:
                        item.RadiusEnd = input.ReadFloat();
                        break;
                    case 6:
                        item.DestroyOnHit = input.ReadBool();
                        break;
                    case 7:
                        item.Dodgeable = input.ReadBool();
                        break;
                    case 8:
                        item.Actors.Add(SpellPreviewActorRecord.Read(input.ReadBytes()));
                        break;
                    case 9:
                        item.OriginX = input.ReadFloat();
                        break;
                    case 10:
                        item.OriginY = input.ReadFloat();
                        break;
                    case 11:
                        item.OriginZ = input.ReadFloat();
                        break;
                    case 12:
                        item.TrackDistance = input.ReadFloat();
                        break;
                    case 13:
                        item.TrackSeconds = input.ReadFloat();
                        break;
                    case 17:
                        item.Pitch = input.ReadFloat();
                        break;
                    case 18:
                        item.Yaw = input.ReadFloat();
                        break;
                    case 19:
                        item.Roll = input.ReadFloat();
                        break;
                    case 20:
                        item.AimRelative = input.ReadBool();
                        break;
                    default:
                        input.SkipLastField();
                        break;
                }
            }
        }
    }

    /// <summary>
    /// 当前项目里的弹道。标识沿用作者编号加本地编号。
    /// </summary>
    public static class ProjectileLibrary
    {
        public const uint ReservedLocalIdCount = 100;

        public static readonly string[] PhaseNames = { "创建", "移动", "命中", "销毁" };

        public static string Title(ProjectileRecord item)
        {
            if (item == null)
            {
                return "";
            }

            if (!string.IsNullOrEmpty(item.Name))
            {
                return item.Name;
            }

            return "弹道 " + new ProjectileId(item.Id);
        }

        public static List<ProjectileRecord> CopySorted()
        {
            var list = new List<ProjectileRecord>();
            if (ProjectSession.Archive == null)
            {
                return list;
            }

            list.AddRange(ProjectSession.Archive.Projectiles);
            list.Sort((a, b) => a.Id.CompareTo(b.Id));
            return list;
        }

        public static ProjectileRecord Find(ulong id)
        {
            if (ProjectSession.Archive == null || id == 0)
            {
                return null;
            }

            var items = ProjectSession.Archive.Projectiles;
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i] != null && items[i].Id == id)
                {
                    return items[i];
                }
            }

            return null;
        }

        public static ProjectileRecord Create()
        {
            if (!ProjectSession.IsOpen || ProjectSession.Archive == null)
            {
                return null;
            }

            var item = new ProjectileRecord
            {
                Id = ProjectileId.Combine(ProjectSession.AuthorId, NextLocalId()).Value,
            };
            ProjectSession.Archive.Projectiles.Add(item);
            ProjectSession.Save();
            return item;
        }

        public static void Delete(ProjectileRecord item)
        {
            if (item == null || ProjectSession.Archive == null)
            {
                return;
            }

            ResourceReferences.ReplacePrefix(ResourceReferences.ProjectileClipPrefix(item.Id), null);
            ProjectSession.Archive.Projectiles.Remove(item);
            ProjectSession.Save();
        }

        public static List<string> UseLabels(ulong id)
        {
            return ResourceReferences.Labels(ResourceReferences.Projectile(id));
        }

        public static void SyncClipReferences(ProjectileRecord item)
        {
            if (item == null || item.Id == 0)
            {
                return;
            }

            var rows = new List<ResourceReferences.Binding>();
            var label = "弹道 " + new ProjectileId(item.Id);
            for (var phase = 0; phase < ProjectileRecord.PhaseCount; phase++)
            {
                var tracks = item.Phase(phase);
                var phaseName = phase < PhaseNames.Length ? PhaseNames[phase] : phase.ToString();
                for (var i = 0; i < tracks.Count; i++)
                {
                    var key = ClipKey(tracks[i]);
                    if (string.IsNullOrEmpty(key))
                    {
                        continue;
                    }

                    rows.Add(new ResourceReferences.Binding(
                        ResourceReferences.ProjectileClip(item.Id, phase, i),
                        key,
                        label + " " + phaseName));
                }
            }

            ResourceReferences.ReplacePrefix(ResourceReferences.ProjectileClipPrefix(item.Id), rows);
        }

        public static void CollectResourceUses(Action<string, string, string> add)
        {
            if (add == null || ProjectSession.Archive == null)
            {
                return;
            }

            var items = ProjectSession.Archive.Projectiles;
            for (var n = 0; n < items.Count; n++)
            {
                var item = items[n];
                if (item == null || item.Id == 0)
                {
                    continue;
                }

                var label = "弹道 " + new ProjectileId(item.Id);
                for (var phase = 0; phase < ProjectileRecord.PhaseCount; phase++)
                {
                    var tracks = item.Phase(phase);
                    var phaseName = phase < PhaseNames.Length ? PhaseNames[phase] : phase.ToString();
                    for (var i = 0; i < tracks.Count; i++)
                    {
                        var key = ClipKey(tracks[i]);
                        if (string.IsNullOrEmpty(key))
                        {
                            continue;
                        }

                        add(ResourceReferences.ProjectileClip(item.Id, phase, i), key, label + " " + phaseName);
                    }
                }
            }
        }

        public static void RetargetKeys(string oldKey, string newKey)
        {
            if (string.IsNullOrEmpty(oldKey) || oldKey == newKey || ProjectSession.Archive == null)
            {
                return;
            }

            var items = ProjectSession.Archive.Projectiles;
            for (var n = 0; n < items.Count; n++)
            {
                var item = items[n];
                if (item == null)
                {
                    continue;
                }

                for (var phase = 0; phase < ProjectileRecord.PhaseCount; phase++)
                {
                    var tracks = item.Phase(phase);
                    for (var i = 0; i < tracks.Count; i++)
                    {
                        Rewrite(tracks[i], oldKey, newKey);
                    }
                }
            }
        }

        public static string ClipKey(SpellPresentationTrack track)
        {
            if (track == null || track.Parameters == null || track.Parameters.Length == 0)
            {
                return "";
            }

            try
            {
                if (track.TypeId == SpineSpellTracks.TypeId.Value)
                {
                    return SpineSpellTrackConfig.Parser.ParseFrom(track.Parameters).DataKey ?? "";
                }

                if (track.TypeId == VfxSpellTracks.TypeId.Value)
                {
                    return VfxSpellTrackConfig.Parser.ParseFrom(track.Parameters).PrefabKey ?? "";
                }

                if (track.TypeId == AudioSpellTracks.TypeId.Value)
                {
                    return AudioSpellTrackConfig.Parser.ParseFrom(track.Parameters).ClipKey ?? "";
                }
            }
            catch (Exception)
            {
            }

            return "";
        }

        public static uint NextLocalId()
        {
            var author = ProjectSession.AuthorId;
            var floor = author == 0 ? ReservedLocalIdCount : 1u;
            var used = new HashSet<uint>();
            if (ProjectSession.Archive != null)
            {
                var items = ProjectSession.Archive.Projectiles;
                for (var i = 0; i < items.Count; i++)
                {
                    if (items[i] == null)
                    {
                        continue;
                    }

                    var id = new ProjectileId(items[i].Id);
                    if (id.AuthorId == author)
                    {
                        used.Add(id.LocalId);
                    }
                }
            }

            var candidate = floor;
            while (used.Contains(candidate) && candidate < uint.MaxValue)
            {
                candidate++;
            }

            return candidate;
        }

        static void Rewrite(SpellPresentationTrack track, string oldKey, string newKey)
        {
            if (track == null || ClipKey(track) != oldKey)
            {
                return;
            }

            try
            {
                if (track.TypeId == SpineSpellTracks.TypeId.Value)
                {
                    var config = SpineSpellTrackConfig.Parser.ParseFrom(track.Parameters);
                    config.DataKey = newKey ?? "";
                    track.Parameters = config.ToByteString();
                }
                else if (track.TypeId == VfxSpellTracks.TypeId.Value)
                {
                    var config = VfxSpellTrackConfig.Parser.ParseFrom(track.Parameters);
                    config.PrefabKey = newKey ?? "";
                    track.Parameters = config.ToByteString();
                }
                else if (track.TypeId == AudioSpellTracks.TypeId.Value)
                {
                    var config = AudioSpellTrackConfig.Parser.ParseFrom(track.Parameters);
                    config.ClipKey = newKey ?? "";
                    track.Parameters = config.ToByteString();
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
