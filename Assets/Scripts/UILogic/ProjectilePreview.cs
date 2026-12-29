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
    /// 用面板上的运动数据和弹道片段时长，跑一遍运行时，记下每一帧的位置。
    /// </summary>
    public static class ProjectilePreview
    {
        public sealed class Sample
        {
            public int Phase;
            public float PhaseTime;
            public readonly List<SpellPreviewSim.Shot> Shots = new List<SpellPreviewSim.Shot>();
        }

        public static void Run(
            SpellProjectileLaunch launch,
            IReadOnlyList<SpellPreviewSim.Seed> seeds,
            ulong sourceId,
            List<Sample> into)
        {
            into.Clear();
            if (launch == null)
                return;

            var rate = ProjectSession.LogicFrameRate;
            if (rate == 0)
                rate = ProjectSession.DefaultLogicFrameRate;
            var world = new World("ProjectilePreview");
            var startup = new SpellStartup();
            var views = new List<ProjectileView>();
            try
            {
                ProjectileRuntime.PublishViews = true;
                startup.AddProjectileLaunches(null, 1f / rate);
                startup.Start(world);
                var manager = world.EntityManager;
                if (seeds != null)
                {
                    for (var i = 0; i < seeds.Count; i++)
                    {
                        var seed = seeds[i];
                        if (seed == null || seed.StableId == 0)
                            continue;
                        var entity = manager.CreateEntity();
                        var unit = new UnitCreateData
                        {
                            Entity = entity,
                            StableId = seed.StableId,
                            Position = new Vector3d((Fixed64)seed.Position.x, (Fixed64)seed.Position.y, (Fixed64)seed.Position.z),
                            Facing = new Vector3d((Fixed64)seed.Facing.x, (Fixed64)seed.Facing.y, (Fixed64)seed.Facing.z),
                            Radius = (Fixed64)Mathf.Max(0.05f, seed.Radius),
                        };
                        startup.TryRequestCreate(unit);
                    }
                }

                startup.Tick(0);
                ProjectileRuntime.SpawnPreview(manager, launch, sourceId, PreviewTarget(seeds, sourceId));
                Copy(views, into);
                var guard = Mathf.Max(8, Frames(launch, (int)rate) + 8);
                if (guard > 600)
                    guard = 600;
                for (var frame = 1; frame < guard; frame++)
                {
                    startup.Tick(frame);
                    Copy(views, into);
                    if (views.Count == 0)
                        break;
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning(error.Message);
                into.Clear();
            }
            finally
            {
                ProjectileRuntime.PublishViews = false;
                startup.Dispose();
                if (world.IsCreated)
                    world.Dispose();
            }
        }

        static ulong PreviewTarget(IReadOnlyList<SpellPreviewSim.Seed> seeds, ulong sourceId)
        {
            if (seeds == null)
                return 0;
            for (var i = 0; i < seeds.Count; i++)
            {
                var seed = seeds[i];
                if (seed == null || seed.StableId == 0 || seed.StableId == sourceId)
                    continue;
                return seed.StableId;
            }

            return 0;
        }

        static int Frames(SpellProjectileLaunch launch, int rate)
        {
            var step = 1f / rate;
            var speed = (float)launch.Speed;
            var travel = speed > 0.0001f ? (float)launch.Distance / speed : 30f;
            var seconds = Mathf.Max(0f, launch.StartSeconds)
                          + Mathf.Max(0f, travel * step)
                          + Mathf.Max(0f, launch.HitSeconds)
                          + Mathf.Max(0f, launch.DestroySeconds);
            return Mathf.CeilToInt(seconds / step) + 4;
        }

        static void Copy(List<ProjectileView> views, List<Sample> into)
        {
            ProjectileRuntime.CopyViews(views);
            var sample = new Sample();
            if (views.Count > 0)
            {
                sample.Phase = views[0].Phase;
                sample.PhaseTime = views[0].PhaseTime;
            }

            for (var i = 0; i < views.Count; i++)
            {
                var view = views[i];
                sample.Shots.Add(new SpellPreviewSim.Shot
                {
                    Id = view.Id,
                    Position = new Vector3(view.X, view.Y, view.Z),
                    Facing = new Vector3(view.ForwardX, view.ForwardY, view.ForwardZ),
                    Phase = view.Phase,
                });
            }

            into.Add(sample);
        }
    }
}
