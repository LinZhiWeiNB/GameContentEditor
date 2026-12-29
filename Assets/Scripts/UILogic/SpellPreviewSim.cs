using System;
using System.Collections.Generic;
using FixedMathSharp;
using GameContentEditor;
using RebornFrame.Spell;
using Unity.Entities;
using UnityEngine;

namespace UILogic
{
    /// <summary>
    /// 用一份临时世界把技能逻辑跑完，记下每一帧的单位状态，然后丢掉这个世界。
    /// </summary>
    public static class SpellPreviewSim
    {
        public sealed class Seed
        {
            public ulong StableId;
            public ulong PresetId;
            public Vector3 Position;
            public Vector3 Facing;
            public float Radius;
            public readonly List<ulong> Tags = new List<ulong>();
            public readonly List<ulong> CastTags = new List<ulong>();
            public readonly List<EditorUnitValue> Values = new List<EditorUnitValue>();
            public readonly List<EditorUnitValue> PreviewValues = new List<EditorUnitValue>();
            public readonly List<ulong> HiddenAttributes = new List<ulong>();
            public readonly List<ulong> TrackedAttributes = new List<ulong>();
        }

        public struct Pick
        {
            public ulong StableId;
            public bool Passed;
        }

        public sealed class Frame
        {
            public readonly List<Unit> Units = new List<Unit>();
            public readonly List<Pick> Picks = new List<Pick>();
            public readonly List<Shot> Projectiles = new List<Shot>();
        }

        public sealed class Shot
        {
            public ulong Id;
            public ulong ProjectileId;
            public Vector3 Position;
            public Vector3 Facing;
            public int Phase;
            public float PhaseTime;
        }

        public sealed class Unit
        {
            public ulong StableId;
            public Vector3 Position;
            public Vector3 Facing;
            public readonly List<ulong> Tags = new List<ulong>();
            public readonly List<EditorUnitValue> Attributes = new List<EditorUnitValue>();
            public readonly List<SpellBuffSample> Buffs = new List<SpellBuffSample>();
            public readonly List<string> Slots = new List<string>();
        }

        public static List<Frame> Run(ulong spellId, int frames, IReadOnlyList<Seed> seeds)
        {
            var samples = new List<Frame>();
            if (spellId == 0 || frames < 1 || seeds == null || seeds.Count == 0)
                return samples;

            var own = ProjectSession.OwnModule;
            if (own == null)
                return samples;

            var world = new World("SpellPreview");
            var startup = new SpellStartup();
            var previous = SpellDebug.Listener;
            var picks = new Dictionary<int, Dictionary<ulong, bool>>();
            SpellDebug.Listener = notice =>
            {
                if (notice.Step != SpellDebugStep.TagHit || notice.TargetId == 0)
                    return;
                if (!picks.TryGetValue(notice.Tick, out var map))
                {
                    map = new Dictionary<ulong, bool>();
                    picks[notice.Tick] = map;
                }

                if (notice.Passed != 0)
                    map[notice.TargetId] = true;
                else if (!map.ContainsKey(notice.TargetId))
                    map[notice.TargetId] = false;
            };
            try
            {
                ProjectileRuntime.PublishViews = true;
                for (var i = 0; i < ProjectSession.Sources.Count; i++)
                {
                    var module = ProjectSession.Sources[i].Module;
                    if (module != null)
                        startup.AddModuleData(WithoutPresentation(module));
                }

                startup.AddModuleData(WithoutPresentation(own));
                AddMissingLayout(startup, seeds);
                var rate = ProjectSession.LogicFrameRate;
                if (rate == 0)
                    rate = ProjectSession.DefaultLogicFrameRate;
                startup.AddProjectileLaunches(SpellProjectileFrames.Launches(), 1f / rate);
                startup.Start(world);
                BuffEffectLibrary.Install(world);

                var manager = world.EntityManager;
                var castMark = 0L;
                if (NeedsCastMark(seeds))
                    SpellAccess.TryAllocateCastMark(manager, out castMark);
                var entities = new List<Entity>(seeds.Count);
                var owner = 0UL;
                for (var i = 0; i < seeds.Count; i++)
                {
                    var seed = seeds[i];
                    if (seed.StableId == 0)
                        continue;
                    var entity = manager.CreateEntity();
                    var unit = new UnitCreateData
                    {
                        Entity = entity,
                        StableId = seed.StableId,
                        Position = ToFixed(seed.Position),
                        Facing = ToFixed(seed.Facing),
                        Radius = (Fixed64)seed.Radius,
                    };
                    AppendAttributes(manager, ref unit, Initials(seed));
                    AppendTags(manager, ref unit, seed, castMark);

                    if (!startup.TryRequestCreate(unit))
                        continue;

                    entities.Add(entity);
                    if (owner == 0)
                        owner = seed.StableId;
                }

                if (owner != 0)
                {
                    var spell = new SpellId(spellId);
                    var passive = false;
                    var data = ProjectSession.EnsureOwnSpell(spellId);
                    if (data != null && data.Activation == (int)SpellActivation.Passive)
                        passive = true;
                    var targets = CastTargets(seeds);
                    if (passive)
                        SpellAccess.TryGrant(manager, spell, owner, castMark);
                    else if (castMark > 0)
                        SpellAccess.TryBeginCast(manager, spell, owner, castMark, targets);
                    else
                        SpellAccess.TryBeginCast(manager, spell, owner, 0, targets);
                }

                var tags = new List<ulong>();
                var attributes = new List<AttributeSnapshot>();
                var buffs = new List<SpellBuffSample>();
                var views = new List<ProjectileView>();
                for (var frame = 0; frame < frames; frame++)
                {
                    startup.Tick(frame);
                    var sample = new Frame();
                    for (var i = 0; i < entities.Count; i++)
                    {
                        var entity = entities[i];
                        if (!manager.Exists(entity) || !manager.HasComponent<SpellStableId>(entity))
                            continue;
                        var stableId = manager.GetComponentData<SpellStableId>(entity).Value;
                        var position = Vector3.zero;
                        var facing = Vector3.zero;
                        if (SpellSpaceAccess.TryGetPose(
                                manager,
                                stableId,
                                out var fixedPosition,
                                out var fixedFacing,
                                out _))
                        {
                            position = ToFloat(fixedPosition);
                            facing = ToFloat(fixedFacing);
                        }

                        var unit = new Unit
                        {
                            StableId = stableId,
                            Position = position,
                            Facing = facing,
                        };
                        SpellUnitSnapshot.CopyTags(manager, entity, tags);
                        SpellUnitSnapshot.CopyAttributes(manager, entity, attributes);
                        SpellUnitSnapshot.CopyBuffs(manager, entity, buffs);
                        unit.Tags.AddRange(tags);
                        for (var a = 0; a < attributes.Count; a++)
                        {
                            var attribute = attributes[a];
                            if (attribute.ValueKind == AttributeValueKind.Fixed64)
                            {
                                var current = AttributeNumbers.FromBits(attribute.CurrentBits);
                                var max = AttributeNumbers.FromBits(attribute.MaxBits);
                                var editorUnitValue = new EditorUnitValue { AttributeId = attribute.Id.Value };
                                AttributeNumbers.ApplyCurrent(editorUnitValue, current);
                                AttributeNumbers.ApplyMax(editorUnitValue, max);
                                unit.Attributes.Add(editorUnitValue);
                                continue;
                            }

                            unit.Attributes.Add(new EditorUnitValue
                            {
                                AttributeId = attribute.Id.Value,
                                Raw = attribute.CurrentBits,
                                Max = attribute.MaxBits,
                            });
                        }

                        for (var b = 0; b < buffs.Count; b++)
                            unit.Buffs.Add(buffs[b]);
                        SpellAccess.CopySlotNames(manager, stableId, unit.Slots);
                        sample.Units.Add(unit);
                    }

                    ProjectileRuntime.CopyViews(views);
                    for (var i = 0; i < views.Count; i++)
                    {
                        var view = views[i];
                        sample.Projectiles.Add(new Shot
                        {
                            Id = view.Id,
                            ProjectileId = view.ProjectileId,
                            Position = new Vector3(view.X, view.Y, view.Z),
                            Facing = new Vector3(view.ForwardX, view.ForwardY, view.ForwardZ),
                            Phase = view.Phase,
                            PhaseTime = view.PhaseTime,
                        });
                    }

                    if (picks.TryGetValue(frame, out var map))
                    {
                        foreach (var pair in map)
                        {
                            sample.Picks.Add(new Pick
                            {
                                StableId = pair.Key,
                                Passed = pair.Value,
                            });
                        }
                    }

                    samples.Add(sample);
                    if (ProjectSession.LiveFrameStep)
                        StepPeriodicClocks(manager, seeds);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                samples.Clear();
            }
            finally
            {
                ProjectileRuntime.PublishViews = false;
                SpellDebug.Listener = previous;
                startup.Dispose();
                if (world.IsCreated)
                    world.Dispose();
            }

            return samples;
        }

        static void StepPeriodicClocks(EntityManager manager, IReadOnlyList<Seed> seeds)
        {
            var clocks = new HashSet<ulong>();
            CollectClocks(ProjectSession.OwnModule, clocks);
            for (var i = 0; i < ProjectSession.Sources.Count; i++)
                CollectClocks(ProjectSession.Sources[i].Module, clocks);
            foreach (var clock in clocks)
            {
                if (clock == 0)
                    continue;
                var tag = new TagId(clock);
                for (var i = 0; i < seeds.Count; i++)
                    BuffAccess.TryIterate(manager, tag, 1, seeds[i].StableId);
            }
        }

        static void CollectClocks(SpellModuleData module, HashSet<ulong> clocks)
        {
            if (module == null)
                return;
            for (var i = 0; i < module.Spells.Count; i++)
                clocks.Add(module.Spells[i].CooldownClockTag);
            for (var i = 0; i < module.Buffs.Count; i++)
            {
                clocks.Add(module.Buffs[i].DurationClockTag);
                var triggers = module.Buffs[i].PeriodicTriggers;
                for (var t = 0; t < triggers.Count; t++)
                    clocks.Add(triggers[t].ClockTag);
            }
        }

        static SpellModuleData WithoutPresentation(SpellModuleData source)
        {
            var copy = source.Clone();
            for (var i = 0; i < copy.Spells.Count; i++)
                copy.Spells[i].PresentationTracks.Clear();
            return copy;
        }

        static void AddMissingLayout(SpellStartup startup, IReadOnlyList<Seed> seeds)
        {
            var extra = new List<UnitAttributePresetEntry>();
            var seen = new HashSet<ulong>();
            for (var i = 0; i < seeds.Count; i++)
            {
                var values = seeds[i].Values;
                for (var v = 0; v < values.Count; v++)
                {
                    var id = values[v].AttributeId;
                    if (id == 0 || !seen.Add(id) || InLayout(id))
                        continue;
                    if (!TryDefined(id))
                        continue;
                    extra.Add(new UnitAttributePresetEntry { Id = new AttributeId(id) });
                }
            }

            if (extra.Count > 0)
                startup.AddAttributeLayout(extra);
        }

        static List<UnitAttributeInitial> Initials(Seed seed)
        {
            var list = new List<UnitAttributeInitial>(seed.Values.Count);
            for (var i = 0; i < seed.Values.Count; i++)
            {
                var value = seed.Values[i];
                if (!TryDefined(value.AttributeId))
                    continue;
                var kind = AttributeNumbers.Kind(value.AttributeId);
                list.Add(new UnitAttributeInitial
                {
                    Id = new AttributeId(value.AttributeId),
                    Raw = kind == AttributeValueKind.Fixed64
                        ? AttributeNumbers.ToBits(value, false)
                        : ToStored(kind, value.Raw),
                    HasMax = value.HasMax,
                    Max = !value.HasMax
                        ? value.Max
                        : kind == AttributeValueKind.Fixed64
                            ? AttributeNumbers.ToBits(value, true)
                            : ToStored(kind, value.Max),
                });
            }

            return list;
        }

        static long ToStored(AttributeValueKind kind, long human)
        {
            switch (kind)
            {
                case AttributeValueKind.Int32:
                    if (human > int.MaxValue)
                        return int.MaxValue;
                    if (human < int.MinValue)
                        return int.MinValue;
                    return human;
                case AttributeValueKind.Bool:
                    return human == 0 ? 0L : 1L;
                default:
                    return human;
            }
        }

        static bool TryDefined(ulong id)
        {
            if (id == 0)
                return false;
            for (var s = 0; s < ProjectSession.Sources.Count; s++)
            {
                if (Defines(ProjectSession.Sources[s].Module, id))
                    return true;
            }

            return Defines(ProjectSession.OwnModule, id);
        }

        static bool Defines(SpellModuleData module, ulong id)
        {
            if (module == null)
                return false;
            for (var i = 0; i < module.Attributes.Count; i++)
            {
                if (module.Attributes[i].Id == id)
                    return true;
            }

            return false;
        }

        static List<ulong> CastTargets(IReadOnlyList<Seed> seeds)
        {
            var targets = new List<ulong>();
            if (seeds == null)
                return targets;
            for (var i = 0; i < seeds.Count; i++)
            {
                var seed = seeds[i];
                if (seed == null || seed.StableId == 0 || seed.CastTags.Count == 0)
                    continue;
                if (!targets.Contains(seed.StableId))
                    targets.Add(seed.StableId);
            }

            return targets;
        }

        static bool NeedsCastMark(IReadOnlyList<Seed> seeds)
        {
            for (var i = 0; i < seeds.Count; i++)
            {
                var seed = seeds[i];
                for (var t = 0; t < seed.Tags.Count; t++)
                {
                    if (seed.CastTags.Contains(seed.Tags[t]))
                        return true;
                }
            }

            return false;
        }

        static bool InLayout(ulong id)
        {
            for (var s = 0; s < ProjectSession.Sources.Count; s++)
            {
                if (HasLayout(ProjectSession.Sources[s].Module, id))
                    return true;
            }

            return HasLayout(ProjectSession.OwnModule, id);
        }

        static bool HasLayout(SpellModuleData module, ulong id)
        {
            if (module == null)
                return false;
            for (var i = 0; i < module.AttributeLayout.Count; i++)
            {
                if (module.AttributeLayout[i].AttributeId == id)
                    return true;
            }

            return false;
        }

        static void AppendAttributes(
            EntityManager manager,
            ref UnitCreateData unit,
            List<UnitAttributeInitial> initials)
        {
            if (initials.Count == 0 || !UnitAccess.TryGetCreateAttributes(manager, out var attributes))
                return;
            unit.AttributeIndex = attributes.Length;
            for (var i = 0; i < initials.Count; i++)
            {
                var initial = initials[i];
                attributes.Add(new UnitCreateAttribute
                {
                    Id = initial.Id,
                    Raw = initial.Raw,
                    HasMax = initial.HasMax,
                    Max = initial.Max,
                });
            }

            unit.AttributeCount = initials.Count;
        }

        static void AppendTags(EntityManager manager, ref UnitCreateData unit, Seed seed, long castMark)
        {
            if (seed.Tags.Count == 0 || !UnitAccess.TryGetCreateTags(manager, out var tags))
                return;
            unit.TagIndex = tags.Length;
            for (var i = 0; i < seed.Tags.Count; i++)
            {
                var tag = seed.Tags[i];
                var cast = castMark > 0 && seed.CastTags.Contains(tag);
                tags.Add(new UnitCreateTag
                {
                    Id = new TagId(tag),
                    SourceKind = cast ? GameplayTagSourceKind.SpellCast : GameplayTagSourceKind.Intrinsic,
                    SourceId = cast ? castMark : 0,
                });
            }

            unit.TagCount = seed.Tags.Count;
        }

        static Vector3d ToFixed(Vector3 value)
        {
            return new Vector3d((Fixed64)value.x, (Fixed64)value.y, (Fixed64)value.z);
        }

        static Vector3 ToFloat(Vector3d value)
        {
            return new Vector3((float)value.X, (float)value.Y, (float)value.Z);
        }
    }
}
