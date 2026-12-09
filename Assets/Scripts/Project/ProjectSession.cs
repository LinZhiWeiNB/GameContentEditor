using System;
using System.Collections.Generic;
using System.IO;
using Google.Protobuf.Collections;
using RebornFrame.GameData;
using RebornFrame.Spell;

namespace GameContentEditor
{
    public sealed class LoadedSource
    {
        public string AbsolutePath;
        public string RelativePath;
        public string Title;
        public uint AuthorId;
        public bool AuthorKnown;
        public bool IsGame;
        public SpellModuleData Module;
        public string EditorVersion;
        public bool VersionMismatch;
        public string ParseWarning;
        public string ExportLocation;
        public string ModDirectory;
        public uint RenderPlugins;
        public uint GameKind;
        public SpineLookSettings SpineLook = new SpineLookSettings();
    }

    /// <summary>
    /// 当前打开的编辑器项目。运行时模块在 OwnModule，备注名和载入列表在存档里。
    /// </summary>
    public static class ProjectSession
    {
        public const string RuntimeVersion = "1.5.0";
        public const uint DefaultLogicFrameRate = 30;

        public static uint LogicFrameRate
        {
            get
            {
                var rate = Archive == null ? 0u : Archive.LogicFrameRate;
                return rate == 0 ? DefaultLogicFrameRate : rate;
            }
        }

        /// <summary>
        /// 当前项目的摆放方式。游戏开发者用存档里的选择，模组用已载入的游戏数据包。
        /// </summary>
        public static uint GameKind
        {
            get
            {
                if (Archive == null)
                {
                    return (uint)GameDataGameKind.Free;
                }

                if (AuthorId != 0)
                {
                    for (int i = 0; i < Sources.Count; i++)
                    {
                        if (Sources[i].IsGame)
                        {
                            return Sources[i].GameKind;
                        }
                    }

                    return (uint)GameDataGameKind.Free;
                }

                return Archive.GameKind;
            }
        }

        public static bool SquareGrid => GameKind == (uint)GameDataGameKind.SquareGrid;

        /// <summary>技能预览在每帧结束为逻辑帧时钟提交一次步进。整个项目共用。</summary>
        public static bool LiveFrameStep => Archive != null && Archive.LiveFrameStep != 0;

        public static ProjectArchiveFile Archive { get; private set; }
        public static string ArchivePath { get; private set; }
        public static SpellModuleData OwnModule { get; private set; }
        public static readonly List<LoadedSource> Sources = new List<LoadedSource>();

        public static uint AuthorId => Archive == null ? 0u : Archive.AuthorId;

        public static bool IsOpen => Archive != null && !string.IsNullOrEmpty(ArchivePath);

        public static string Create(string name, string folder, uint authorId, List<string> sourcePaths, out string error)
        {
            error = null;
            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                error = "先填写项目名称。";
                return null;
            }

            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                error = "先选择一个存在的文件夹。";
                return null;
            }

            var fileName = SanitizeFileName(name);
            if (fileName.Length == 0)
            {
                error = "项目名称不能作为文件名。";
                return null;
            }

            var archivePath = Path.Combine(folder, fileName + ".byte");
            if (File.Exists(archivePath))
            {
                error = "这个文件夹里已经有同名的 .byte 存档。";
                return null;
            }

            if (sourcePaths == null)
            {
                sourcePaths = new List<string>();
            }

            if (authorId != 0 && !HasGameSource(sourcePaths, out error))
            {
                return null;
            }

            var archive = new ProjectArchiveFile
            {
                Format = ProjectArchiveFile.CurrentFormat,
                Name = name,
                AuthorId = authorId,
                RuntimeVersion = RuntimeVersion,
                Module = new SpellModuleData(),
                RenderPlugins = authorId == 0 ? GameDataRenderPlugins.All : 0,
                LogicFrameRate = DefaultLogicFrameRate,
            };
            for (int i = 0; i < sourcePaths.Count; i++)
            {
                archive.LoadedSources.Add(ToRelative(folder, sourcePaths[i]));
            }

            File.WriteAllBytes(archivePath, archive.Write());
            return Open(archivePath, out error) ? archivePath : null;
        }

        public static bool Open(string path, out string error)
        {
            error = null;
            Archive = null;
            ArchivePath = null;
            OwnModule = null;
            Sources.Clear();
            ResourceReferences.Forget();
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                error = "找不到这个存档。";
                return false;
            }

            ProjectArchiveFile archive;
            try
            {
                archive = ProjectArchiveFile.Read(File.ReadAllBytes(path));
            }
            catch (Exception)
            {
                error = "这个文件不是当前编辑器能读的存档。";
                return false;
            }

            if (archive.Format != ProjectArchiveFile.CurrentFormat)
            {
                error = "这个存档的格式版本编辑器还不认识。";
                return false;
            }

            Archive = archive;
            ArchivePath = Path.GetFullPath(path);
            OwnModule = archive.Module ?? new SpellModuleData();
            archive.Module = OwnModule;
            var directory = Path.GetDirectoryName(ArchivePath);
            for (int i = 0; i < archive.LoadedSources.Count; i++)
            {
                var relative = archive.LoadedSources[i];
                var absolute = Resolve(directory, relative);
                if (!TryLoadSource(absolute, relative, out var source))
                {
                    continue;
                }

                Sources.Add(source);
            }

            RecentProjects.Touch(ArchivePath, archive.Name, archive.AuthorId);
            BuffEffectLibrary.LoadProject();
            return true;
        }

        public static void Save()
        {
            if (!IsOpen)
            {
                return;
            }

            Archive.Module = OwnModule;
            File.WriteAllBytes(ArchivePath, Archive.Write());
        }

        public static uint GameRenderPlugins()
        {
            for (int i = 0; i < Sources.Count; i++)
            {
                if (Sources[i].IsGame)
                {
                    return Sources[i].RenderPlugins;
                }
            }

            return 0;
        }

        public static SpineLookSettings CurrentSpineLook()
        {
            if (AuthorId != 0)
            {
                for (var i = 0; i < Sources.Count; i++)
                {
                    if (Sources[i].IsGame && Sources[i].SpineLook != null)
                        return Sources[i].SpineLook;
                }

                return new SpineLookSettings();
            }

            if (Archive == null)
                return new SpineLookSettings();
            if (Archive.SpineLook == null)
                Archive.SpineLook = new SpineLookSettings();
            return Archive.SpineLook;
        }

        public static bool UpdateSettings(string name, string folder, uint renderPlugins, uint logicFrameRate, uint gameKind, out string error)
        {
            error = null;
            if (!IsOpen)
            {
                error = "还没有打开项目。";
                return false;
            }

            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                error = "先填写项目名称。";
                return false;
            }

            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
            {
                error = "先选择一个存在的文件夹。";
                return false;
            }

            var fileName = SanitizeFileName(name);
            if (fileName.Length == 0)
            {
                error = "项目名称不能作为文件名。";
                return false;
            }

            if (logicFrameRate < 1 || logicFrameRate > 240)
            {
                error = "逻辑帧率要填 1 到 240 的整数。";
                return false;
            }

            string newPath;
            try
            {
                newPath = Path.GetFullPath(Path.Combine(folder, fileName + ".byte"));
                folder = Path.GetFullPath(folder);
            }
            catch (Exception)
            {
                error = "先选择一个存在的文件夹。";
                return false;
            }

            var oldPath = ArchivePath;
            if (!SamePath(newPath, oldPath) && File.Exists(newPath))
            {
                error = "这个文件夹里已经有同名的 .byte 存档。";
                return false;
            }

            var oldDir = Path.GetDirectoryName(oldPath);
            var previousSources = new List<string>(Archive.LoadedSources);
            var previousName = Archive.Name;
            var previousPlugins = Archive.RenderPlugins;
            var previousRate = Archive.LogicFrameRate;
            var previousKind = Archive.GameKind;
            if (!SamePath(oldDir, folder))
            {
                for (int i = 0; i < Archive.LoadedSources.Count; i++)
                {
                    var absolute = Resolve(oldDir, Archive.LoadedSources[i]);
                    Archive.LoadedSources[i] = ToRelative(folder, absolute);
                }
            }

            Archive.Name = name;
            Archive.LogicFrameRate = logicFrameRate;
            if (AuthorId == 0)
            {
                Archive.RenderPlugins = renderPlugins;
                Archive.GameKind = gameKind;
            }

            try
            {
                Archive.Module = OwnModule;
                File.WriteAllBytes(newPath, Archive.Write());
            }
            catch (Exception)
            {
                Archive.Name = previousName;
                Archive.RenderPlugins = previousPlugins;
                Archive.LogicFrameRate = previousRate;
                Archive.GameKind = previousKind;
                Archive.LoadedSources.Clear();
                Archive.LoadedSources.AddRange(previousSources);
                error = "存档没有写出去。";
                return false;
            }

            ArchivePath = newPath;
            for (int i = 0; i < Sources.Count; i++)
            {
                Sources[i].RelativePath = ToRelative(folder, Sources[i].AbsolutePath);
            }

            if (!SamePath(oldDir, folder) && !ResourceLibrary.MoveStorage(oldDir, folder, out error))
            {
                RecentProjects.Touch(newPath, name, AuthorId);
                return false;
            }

            if (!SamePath(oldPath, newPath))
            {
                RecentProjects.Forget(oldPath);
                try
                {
                    File.Delete(oldPath);
                }
                catch (Exception)
                {
                    RecentProjects.Touch(newPath, name, AuthorId);
                    error = "新存档已经写好，原来的文件还在。";
                    return false;
                }
            }

            RecentProjects.Touch(newPath, name, AuthorId);
            return true;
        }

        public static bool TryAddSource(string absolutePath, out string error)
        {
            error = null;
            if (!IsOpen || AuthorId == 0)
            {
                error = "还没有打开项目。";
                return false;
            }

            if (!TryLoadSource(absolutePath, absolutePath, out var source))
            {
                error = "请选择数据包。";
                return false;
            }

            var directory = Path.GetDirectoryName(ArchivePath);
            var relative = ToRelative(directory, absolutePath);
            for (int i = 0; i < Sources.Count; i++)
            {
                if (SamePath(Sources[i].AbsolutePath, absolutePath))
                {
                    return true;
                }
            }

            source.RelativePath = relative;
            Archive.LoadedSources.Add(relative);
            Sources.Add(source);
            Save();
            return true;
        }

        public static bool TryRemoveSource(string absolutePath, out string error)
        {
            error = null;
            if (!IsOpen)
            {
                error = "还没有打开项目。";
                return false;
            }

            var index = -1;
            for (int i = 0; i < Sources.Count; i++)
            {
                if (SamePath(Sources[i].AbsolutePath, absolutePath))
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
            {
                return true;
            }

            if (AuthorId != 0 && Sources[index].IsGame && Sources[index].Module != null && GameSourceCount() == 1)
            {
                error = "模组需要一份游戏数据源。";
                return false;
            }

            var relative = Sources[index].RelativePath;
            Sources.RemoveAt(index);
            for (int i = Archive.LoadedSources.Count - 1; i >= 0; i--)
            {
                if (Archive.LoadedSources[i] == relative)
                {
                    Archive.LoadedSources.RemoveAt(i);
                }
            }

            Save();
            return true;
        }

        static int GameSourceCount()
        {
            var count = 0;
            for (int i = 0; i < Sources.Count; i++)
            {
                if (Sources[i].IsGame && Sources[i].Module != null)
                {
                    count++;
                }
            }

            return count;
        }

        static bool SamePath(string left, string right)
        {
            if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right))
            {
                return false;
            }

            try
            {
                return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string AttributeName(ulong id, uint localId)
        {
            if (Archive != null && Archive.AttributeNames.TryGetValue(id, out var name) && !string.IsNullOrEmpty(name))
            {
                return name;
            }

            return "属性 " + localId;
        }

        public static void SetAttributeName(ulong id, string name)
        {
            if (!IsOpen)
            {
                return;
            }

            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                Archive.AttributeNames.Remove(id);
            }
            else
            {
                Archive.AttributeNames[id] = name;
            }

            Save();
        }

        public static void MoveAttributeName(ulong fromId, ulong toId)
        {
            if (Archive == null || fromId == toId)
            {
                return;
            }

            if (Archive.AttributeNames.TryGetValue(fromId, out var name))
            {
                Archive.AttributeNames.Remove(fromId);
                Archive.AttributeNames[toId] = name;
            }
        }

        public static string TagName(ulong id, uint localId)
        {
            if (Archive != null && Archive.TagNames.TryGetValue(id, out var name) && !string.IsNullOrEmpty(name))
            {
                return name;
            }

            return "标签 " + localId;
        }

        public static void SetTagName(ulong id, string name)
        {
            if (!IsOpen)
            {
                return;
            }

            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                Archive.TagNames.Remove(id);
            }
            else
            {
                Archive.TagNames[id] = name;
            }

            Save();
        }

        public static void MoveTagName(ulong fromId, ulong toId)
        {
            if (Archive == null || fromId == toId)
            {
                return;
            }

            if (Archive.TagNames.TryGetValue(fromId, out var name))
            {
                Archive.TagNames.Remove(fromId);
                Archive.TagNames[toId] = name;
            }
        }

        public static string UnitName(ulong id)
        {
            return Remark(Archive == null ? null : Archive.UnitNames, id, new SpellId(id).LocalId, "单位");
        }

        public static string UnitRemark(ulong id)
        {
            return StoredRemark(Archive == null ? null : Archive.UnitNames, id);
        }

        public static void SetUnitName(ulong id, string name)
        {
            SetRemark(Archive == null ? null : Archive.UnitNames, id, name);
        }

        public static void CarryUnitName(ulong fromId, ulong toId)
        {
            CarryRemark(Archive == null ? null : Archive.UnitNames, fromId, toId);
        }

        public static void ForgetUnitName(ulong id)
        {
            if (Archive != null)
            {
                Archive.UnitNames.Remove(id);
            }
        }

        public static string BuffName(ulong id)
        {
            return Remark(Archive == null ? null : Archive.BuffNames, id, new BuffId(id).LocalId, "Buff");
        }

        public static string BuffRemark(ulong id)
        {
            return StoredRemark(Archive == null ? null : Archive.BuffNames, id);
        }

        public static void SetBuffName(ulong id, string name)
        {
            SetRemark(Archive == null ? null : Archive.BuffNames, id, name);
        }

        public static void CarryBuffName(ulong fromId, ulong toId)
        {
            CarryRemark(Archive == null ? null : Archive.BuffNames, fromId, toId);
        }

        public static void ForgetBuffName(ulong id)
        {
            if (Archive != null)
            {
                Archive.BuffNames.Remove(id);
            }
        }

        public static string SpellName(ulong id)
        {
            return Remark(Archive == null ? null : Archive.SpellNames, id, new SpellId(id).LocalId, "技能");
        }

        public static string SpellRemark(ulong id)
        {
            return StoredRemark(Archive == null ? null : Archive.SpellNames, id);
        }

        public static void SetSpellName(ulong id, string name)
        {
            SetRemark(Archive == null ? null : Archive.SpellNames, id, name);
        }

        public static void CarrySpellName(ulong fromId, ulong toId)
        {
            CarryRemark(Archive == null ? null : Archive.SpellNames, fromId, toId);
        }

        public static void ForgetSpellName(ulong id)
        {
            if (Archive != null)
            {
                Archive.SpellNames.Remove(id);
            }
        }

        static string Remark(Dictionary<ulong, string> names, ulong id, uint localId, string kind)
        {
            if (names != null && names.TryGetValue(id, out var name) && !string.IsNullOrEmpty(name))
            {
                return name;
            }

            return kind + " " + localId;
        }

        static string StoredRemark(Dictionary<ulong, string> names, ulong id)
        {
            if (names != null && names.TryGetValue(id, out var name) && name != null)
            {
                return name;
            }

            return "";
        }

        static void SetRemark(Dictionary<ulong, string> names, ulong id, string name)
        {
            if (!IsOpen || names == null)
            {
                return;
            }

            name = (name ?? "").Trim();
            if (name.Length == 0)
            {
                names.Remove(id);
            }
            else
            {
                names[id] = name;
            }

            Save();
        }

        static void CarryRemark(Dictionary<ulong, string> names, ulong fromId, ulong toId)
        {
            if (names == null || fromId == toId)
            {
                return;
            }

            if (names.TryGetValue(fromId, out var name) && !string.IsNullOrEmpty(name))
            {
                names[toId] = name;
            }
        }

        public static bool TryChangeLocalId(AttributeDefinitionConfig definition, uint localId, out string error)
        {
            error = null;
            var next = AttributeId.Combine(AuthorId, localId).Value;
            if (definition.Id == next)
            {
                return true;
            }

            var attributes = OwnModule.Attributes;
            for (int i = 0; i < attributes.Count; i++)
            {
                if (!ReferenceEquals(attributes[i], definition) && attributes[i].Id == next)
                {
                    error = "当前数据源里已经有这个属性 ID。";
                    return false;
                }
            }

            MoveAttributeName(definition.Id, next);
            definition.Id = next;
            Save();
            return true;
        }

        public static void DeleteAttribute(AttributeDefinitionConfig definition)
        {
            if (!IsOpen || definition == null)
            {
                return;
            }

            OwnModule.Attributes.Remove(definition);
            Archive.AttributeNames.Remove(definition.Id);
            Save();
        }

        /// <summary>
        /// 编辑其他数据源里的技能时，在本项目放一份相同标识的备份。
        /// 游戏实际采用哪一份，取决于载入数据源的顺序。
        /// </summary>
        public static SpellData EnsureOwnSpell(ulong id)
        {
            if (!IsOpen || OwnModule == null)
            {
                return null;
            }

            var own = FindSpell(OwnModule, id);
            if (own != null)
            {
                return own;
            }

            for (var i = 0; i < Sources.Count; i++)
            {
                var source = FindSpell(Sources[i].Module, id);
                if (source == null)
                {
                    continue;
                }

                return EnsureOwnSpell(source);
            }

            return null;
        }

        public static SpellData EnsureOwnSpell(SpellData source)
        {
            if (source == null || !IsOpen || OwnModule == null)
            {
                return null;
            }

            var existing = FindSpell(OwnModule, source.Id);
            if (existing != null)
            {
                return existing;
            }

            var copy = source.Clone();
            OwnModule.Spells.Add(copy);
            Save();
            return copy;
        }

        public static SpellData FindSpell(SpellModuleData module, ulong id)
        {
            if (module == null)
            {
                return null;
            }

            for (var i = 0; i < module.Spells.Count; i++)
            {
                var spell = module.Spells[i];
                if (spell != null && spell.Id == id)
                {
                    return spell;
                }
            }

            return null;
        }

        /// <summary>
        /// 编辑其他数据源里的 Buff 时，在本项目放一份相同标识的定义。
        /// 一起加载时，后加载的那份生效。
        /// </summary>
        public static BuffDefinitionConfig EnsureOwnBuff(ulong id)
        {
            if (!IsOpen || OwnModule == null)
            {
                return null;
            }

            var own = FindBuff(OwnModule, id);
            if (own != null)
            {
                return own;
            }

            for (var i = 0; i < Sources.Count; i++)
            {
                var source = FindBuff(Sources[i].Module, id);
                if (source == null)
                {
                    continue;
                }

                return EnsureOwnBuff(source);
            }

            return null;
        }

        public static BuffDefinitionConfig EnsureOwnBuff(BuffDefinitionConfig source)
        {
            if (source == null || !IsOpen || OwnModule == null)
            {
                return null;
            }

            var existing = FindBuff(OwnModule, source.Id);
            if (existing != null)
            {
                return existing;
            }

            var copy = source.Clone();
            OwnModule.Buffs.Add(copy);
            Save();
            return copy;
        }

        public static void DeleteBuff(BuffDefinitionConfig definition)
        {
            if (!IsOpen || definition == null || OwnModule == null)
            {
                return;
            }

            OwnModule.Buffs.Remove(definition);
            if (!BuffRemains(definition.Id))
            {
                ForgetBuffName(definition.Id);
            }

            Save();
        }

        static bool BuffRemains(ulong id)
        {
            if (FindBuff(OwnModule, id) != null)
            {
                return true;
            }

            for (var i = 0; i < Sources.Count; i++)
            {
                if (FindBuff(Sources[i].Module, id) != null)
                {
                    return true;
                }
            }

            return false;
        }

        public static BuffDefinitionConfig FindBuff(SpellModuleData module, ulong id)
        {
            if (module == null)
            {
                return null;
            }

            for (var i = 0; i < module.Buffs.Count; i++)
            {
                var buff = module.Buffs[i];
                if (buff != null && buff.Id == id)
                {
                    return buff;
                }
            }

            return null;
        }

        public static bool TryLoadSource(string absolutePath, string relativePath, out LoadedSource source)
        {
            source = null;
            if (string.IsNullOrEmpty(absolutePath) || !File.Exists(absolutePath))
            {
                return false;
            }

            if (!GameDataFile.TryReadInfo(absolutePath, out var info, out _))
            {
                return false;
            }

            SpellModuleData module = null;
            string parseWarning = null;
            if (!GameDataFile.TryReadSpellModule(absolutePath, out module, out var spellError))
            {
                parseWarning = spellError + "可能无法正常使用。";
            }

            var authorKnown = TryAuthorId(module, out var authorId);
            var isGame = (authorKnown && authorId == 0) || (!authorKnown && info.IsGame);
            source = new LoadedSource
            {
                AbsolutePath = absolutePath,
                RelativePath = string.IsNullOrEmpty(relativePath) ? absolutePath : relativePath,
                Title = SourceTitle(info, absolutePath),
                AuthorId = authorId,
                AuthorKnown = authorKnown,
                IsGame = isGame,
                Module = module,
                EditorVersion = info.EditorVersion ?? "",
                VersionMismatch = !EditorVersion.Matches(info.EditorVersion),
                ParseWarning = parseWarning,
                ExportLocation = info.ExportLocation ?? "",
                ModDirectory = !string.IsNullOrEmpty(info.ModDirectory)
                    ? info.ModDirectory
                    : info.DirectoryName ?? "",
                RenderPlugins = info.RenderPlugins,
                GameKind = info.GameKind,
                SpineLook = isGame ? SpineLookSettings.ReadPackage(absolutePath) : new SpineLookSettings(),
            };
            return true;
        }

        public static bool TryReadModule(string path, out SpellModuleData module, out string error)
        {
            module = null;
            error = null;
            try
            {
                module = SpellModuleData.Parser.ParseFrom(File.ReadAllBytes(path));
                return true;
            }
            catch (Exception)
            {
                error = "这个文件不是数据源。";
                return false;
            }
        }

        public static string KindLabel(LoadedSource source)
        {
            if (source.IsGame)
            {
                return "游戏数据源";
            }

            if (source.AuthorKnown)
            {
                return "模组数据源 · 模组 ID " + source.AuthorId;
            }

            return "模组数据源";
        }

        public static bool SameDefinition(AttributeDefinitionConfig left, AttributeDefinitionConfig right)
        {
            return left.ValueKind == right.ValueKind
                   && left.Behavior == right.Behavior
                   && left.NonNegative == right.NonNegative
                   && left.ScaleCurrentWithMax == right.ScaleCurrentWithMax;
        }

        static bool HasGameSource(List<string> sourcePaths, out string error)
        {
            error = "模组需要一份游戏数据源。";
            for (int i = 0; i < sourcePaths.Count; i++)
            {
                if (!TryLoadSource(sourcePaths[i], sourcePaths[i], out var source))
                {
                    continue;
                }

                if (source.IsGame && source.Module != null)
                {
                    error = null;
                    return true;
                }
            }

            return false;
        }

        static string SourceTitle(GameDataInfo info, string path)
        {
            if (!string.IsNullOrEmpty(info.Name))
            {
                return info.Name;
            }

            return Path.GetFileNameWithoutExtension(path);
        }

        static bool TryAuthorId(SpellModuleData module, out uint authorId)
        {
            authorId = 0;
            if (module == null)
            {
                return false;
            }

            if (FirstId(module.Attributes, out authorId)) return true;
            if (FirstId(module.Tags, out authorId)) return true;
            if (FirstId(module.Buffs, out authorId)) return true;
            if (FirstId(module.Spells, out authorId)) return true;
            return false;
        }

        static bool FirstId<T>(RepeatedField<T> items, out uint authorId) where T : class
        {
            authorId = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null)
                {
                    continue;
                }

                authorId = new AttributeId(ReadId(items[i])).AuthorId;
                return true;
            }

            return false;
        }

        static ulong ReadId(object item)
        {
            switch (item)
            {
                case AttributeDefinitionConfig attribute:
                    return attribute.Id;
                case TagDefinitionConfig tag:
                    return tag.Id;
                case BuffDefinitionConfig buff:
                    return buff.Id;
                case SpellData spell:
                    return spell.Id;
                default:
                    return 0;
            }
        }

        static AttributeDefinitionConfig FindAttribute(SpellModuleData module, ulong id)
        {
            if (module == null)
            {
                return null;
            }

            var attributes = module.Attributes;
            for (int i = 0; i < attributes.Count; i++)
            {
                if (attributes[i].Id == id)
                {
                    return attributes[i];
                }
            }

            return null;
        }

        static string SanitizeFileName(string name)
        {
            var invalid = Path.GetInvalidFileNameChars();
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                for (int j = 0; j < invalid.Length; j++)
                {
                    if (chars[i] == invalid[j])
                    {
                        chars[i] = '_';
                        break;
                    }
                }
            }

            return new string(chars).Trim();
        }

        public static string ToRelative(string directory, string absolutePath)
        {
            var from = Path.GetFullPath(directory);
            if (!from.EndsWith(Path.DirectorySeparatorChar.ToString()))
            {
                from += Path.DirectorySeparatorChar;
            }

            var relative = Uri.UnescapeDataString(new Uri(from).MakeRelativeUri(new Uri(Path.GetFullPath(absolutePath))).ToString());
            return relative.Replace('\\', '/');
        }

        public static string Resolve(string directory, string relative)
        {
            var parts = (relative ?? "").Replace('\\', '/');
            return Path.GetFullPath(Path.Combine(directory, parts));
        }
    }
}
