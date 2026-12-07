using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Google.Protobuf;
using Google.Protobuf.Reflection;
using RebornFrame.Spell;
using Unity.Entities;
using UnityEngine;

namespace GameContentEditor
{
    /// <summary>
    /// 项目里导入的自定义 Buff 效果程序集。当前运行时卸不掉已载入的程序集，更新后需要重启。
    /// </summary>
    public static class BuffEffectLibrary
    {
        public const string Kind = "reborn.buff.effect";
        public const string Folder = "BuffEffects";

        static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> LoadedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void LoadProject()
        {
            var root = Root();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
            {
                return;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(root, "*.dll", SearchOption.AllDirectories);
            }
            catch (Exception)
            {
                return;
            }

            for (var i = 0; i < files.Length; i++)
            {
                if (Loaded.ContainsKey(files[i]))
                {
                    continue;
                }

                if (!TryActivate(files[i], out var error))
                {
                    Debug.LogWarning(Path.GetFileName(files[i]) + " 没有载入：" + error);
                }
            }
        }

        public static bool TryReadName(string path, out string name, out string error)
        {
            name = "";
            error = null;
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                error = "找不到这个程序集。";
                return false;
            }

            try
            {
                name = AssemblyName.GetAssemblyName(path).Name;
            }
            catch (Exception)
            {
                error = "这不是一个能读取的程序集。";
                return false;
            }

            if (string.IsNullOrEmpty(name))
            {
                error = "这个文件没有程序集名。";
                return false;
            }

            return true;
        }

        public static List<string> SameNames(string assemblyName)
        {
            var names = new List<string>();
            var root = Root();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
            {
                return names;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(root, "*.dll", SearchOption.AllDirectories);
            }
            catch (Exception)
            {
                return names;
            }

            for (var i = 0; i < files.Length; i++)
            {
                if (!TryReadName(files[i], out var name, out _)
                    || !string.Equals(name, assemblyName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                names.Add(Path.GetFileNameWithoutExtension(files[i]));
            }

            names.Sort(StringComparer.OrdinalIgnoreCase);
            return names;
        }

        public static bool ValidStoreName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return false;
            }

            return name.IndexOf('/') < 0 && name.IndexOf('\\') < 0 && !name.Contains("..");
        }

        public static ResourceAsset Save(string source, string storeName, bool overwrite, out bool needRestart, out string error)
        {
            needRestart = false;
            error = null;
            if (!TryReadName(source, out _, out error))
            {
                return null;
            }

            if (!ValidStoreName(storeName))
            {
                error = "名称里不能有路径符号。";
                return null;
            }

            var root = Root();
            if (string.IsNullOrEmpty(root))
            {
                error = "还没有打开项目。";
                return null;
            }

            Directory.CreateDirectory(root);
            var destination = Path.Combine(root, storeName + ".dll");
            if (File.Exists(destination) && !overwrite)
            {
                error = "已经有同名文件。";
                return null;
            }

            byte[] bytes;
            try
            {
                bytes = File.ReadAllBytes(source);
                File.WriteAllBytes(destination, bytes);
            }
            catch (Exception)
            {
                error = "程序集没有写进项目目录。";
                return null;
            }

            if (!TryReadName(destination, out var loadedName, out _))
            {
                loadedName = "";
            }

            if (Loaded.ContainsKey(destination) || (!string.IsNullOrEmpty(loadedName) && LoadedNames.Contains(loadedName)))
            {
                needRestart = true;
                return AssetOf(destination, storeName);
            }

            if (!TryActivate(destination, out error))
            {
                needRestart = true;
                error = null;
            }

            return AssetOf(destination, storeName);
        }

        public static bool Release(string path)
        {
            if (string.IsNullOrEmpty(path) || !Loaded.ContainsKey(path))
            {
                return false;
            }

            Loaded.Remove(path);
            return true;
        }

        public sealed class StoredAssembly
        {
            public string Name;
            public string AssemblyName;
            public string Path;
        }

        public sealed class EffectInfo
        {
            public ulong Id;
            public ushort Version;
            public string Label;
            public EditorToolType[] Tools;
            public EditorSlot[] Slots;
            public bool Runtime;
            public Type EffectType;
        }

        public sealed class EditorSlot
        {
            public EditorToolType Type;
            public string Title;
            public Type EnumType;
            public Type ValueType;
            public string ValueField;
            public string NumberField;
            public string TextField;
        }

        public static void ListStored(List<StoredAssembly> into)
        {
            into.Clear();
            var root = Root();
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
            {
                return;
            }

            string[] files;
            try
            {
                files = Directory.GetFiles(root, "*.dll", SearchOption.AllDirectories);
            }
            catch (Exception)
            {
                return;
            }

            for (var i = 0; i < files.Length; i++)
            {
                TryReadName(files[i], out var assemblyName, out _);
                into.Add(new StoredAssembly
                {
                    Name = Path.GetFileNameWithoutExtension(files[i]),
                    AssemblyName = assemblyName ?? "",
                    Path = files[i],
                });
            }

            into.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        }

        public static bool Exists(string storeName)
        {
            var root = Root();
            return !string.IsNullOrEmpty(root)
                   && ValidStoreName(storeName)
                   && File.Exists(Path.Combine(root, storeName + ".dll"));
        }

        public static bool Delete(string storeName, out bool needRestart, out string error)
        {
            needRestart = false;
            error = null;
            var root = Root();
            if (string.IsNullOrEmpty(root))
            {
                error = "还没有打开项目。";
                return false;
            }

            if (!ValidStoreName(storeName))
            {
                error = "名称里不能有路径符号。";
                return false;
            }

            var path = Path.Combine(root, storeName + ".dll");
            if (!File.Exists(path))
            {
                error = "找不到这个程序集。";
                return false;
            }

            try
            {
                File.Delete(path);
            }
            catch (Exception)
            {
                error = "没有删掉。";
                return false;
            }

            needRestart = Release(path);
            return true;
        }

        public static void Collect(List<EffectInfo> into)
        {
            into.Clear();
            var seen = new HashSet<ulong>();
            CollectFrom(typeof(BuffEffectBase).Assembly, true, into, seen);
            foreach (var pair in Loaded)
            {
                CollectFrom(pair.Value, false, into, seen);
            }

            into.Sort((a, b) =>
            {
                if (a.Runtime != b.Runtime)
                {
                    return a.Runtime ? -1 : 1;
                }

                if (a.Runtime)
                {
                    return a.Id.CompareTo(b.Id);
                }

                return string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
            });
        }

        public static EffectInfo Find(ulong id)
        {
            var found = FindIn(typeof(BuffEffectBase).Assembly, true, id);
            if (found != null)
            {
                return found;
            }

            foreach (var pair in Loaded)
            {
                found = FindIn(pair.Value, false, id);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        public static IMessage LoadRuntime(EffectInfo info, ByteString parameters)
        {
            var configType = ConfigType(info);
            if (configType == null)
            {
                return null;
            }

            var message = (IMessage)Activator.CreateInstance(configType);
            if (parameters == null || parameters.IsEmpty)
            {
                return message;
            }

            try
            {
                message.MergeFrom(parameters.ToByteArray());
                return message;
            }
            catch (Exception)
            {
                return (IMessage)Activator.CreateInstance(configType);
            }
        }

        public static ulong ReadULong(IMessage message, string field)
        {
            var value = Read(message, field);
            if (value is ulong number)
            {
                return number;
            }

            if (value is long signed && signed >= 0)
            {
                return (ulong)signed;
            }

            if (value is int narrow && narrow >= 0)
            {
                return (ulong)narrow;
            }

            return 0;
        }

        public static long ReadNumber(IMessage message, string field)
        {
            var value = Read(message, field);
            if (value is long number)
            {
                return number;
            }

            if (value is int narrow)
            {
                return narrow;
            }

            if (value is ulong wide && wide <= long.MaxValue)
            {
                return (long)wide;
            }

            return 0;
        }

        public static int ReadInt(IMessage message, string field)
        {
            var value = Read(message, field);
            if (value is int number)
            {
                return number;
            }

            if (value is long wide)
            {
                return wide > int.MaxValue ? int.MaxValue : wide < int.MinValue ? int.MinValue : (int)wide;
            }

            return 0;
        }

        public static string ReadString(IMessage message, string field)
        {
            return Read(message, field) as string ?? "";
        }

        public static void WriteULong(IMessage message, string field, ulong value)
        {
            var descriptor = Field(message, field);
            if (descriptor == null)
            {
                return;
            }

            descriptor.Accessor.SetValue(message, value);
        }

        public static void WriteNumber(IMessage message, string field, long value)
        {
            var descriptor = Field(message, field);
            if (descriptor == null)
            {
                return;
            }

            if (descriptor.FieldType == FieldType.Int32 || descriptor.FieldType == FieldType.SInt32)
            {
                var narrow = value > int.MaxValue ? int.MaxValue : value < int.MinValue ? int.MinValue : (int)value;
                descriptor.Accessor.SetValue(message, narrow);
                return;
            }

            descriptor.Accessor.SetValue(message, value);
        }

        public static void WriteInt(IMessage message, string field, int value)
        {
            var descriptor = Field(message, field);
            if (descriptor == null)
            {
                return;
            }

            descriptor.Accessor.SetValue(message, value);
        }

        public static void WriteString(IMessage message, string field, string value)
        {
            var descriptor = Field(message, field);
            if (descriptor == null)
            {
                return;
            }

            descriptor.Accessor.SetValue(message, value ?? "");
        }

        static void CollectFrom(Assembly assembly, bool runtime, List<EffectInfo> into, HashSet<ulong> seen)
        {
            var types = TypesOf(assembly);
            if (types == null)
            {
                return;
            }

            for (var i = 0; i < types.Length; i++)
            {
                var info = Describe(types[i], runtime);
                if (info == null || !seen.Add(info.Id))
                {
                    continue;
                }

                into.Add(info);
            }
        }

        static EffectInfo FindIn(Assembly assembly, bool runtime, ulong id)
        {
            var types = TypesOf(assembly);
            if (types == null)
            {
                return null;
            }

            for (var i = 0; i < types.Length; i++)
            {
                var info = Describe(types[i], runtime);
                if (info != null && info.Id == id)
                {
                    return info;
                }
            }

            return null;
        }

        static EffectInfo Describe(Type type, bool runtime)
        {
            if (type == null || type.IsAbstract || !typeof(BuffEffectBase).IsAssignableFrom(type))
            {
                return null;
            }

            var declared = type.GetCustomAttribute<BuffEffectAttribute>();
            if (declared == null)
            {
                return null;
            }

            var slots = SlotsOf(type, runtime);
            var tools = new EditorToolType[slots.Length];
            for (var i = 0; i < slots.Length; i++)
            {
                tools[i] = slots[i].Type;
            }

            return new EffectInfo
            {
                Id = BuffEffectId.Combine(declared.AuthorId, declared.LocalId).Value,
                Version = declared.Version,
                Label = LabelOf(declared),
                Tools = runtime ? tools : ToolsOf(type),
                Slots = slots,
                Runtime = runtime,
                EffectType = type,
            };
        }

        public static bool HasTool(EffectInfo info, EditorToolType tool)
        {
            var tools = info == null ? null : info.Tools;
            if (tools == null)
            {
                return false;
            }

            for (var i = 0; i < tools.Length; i++)
            {
                if (tools[i] == tool)
                {
                    return true;
                }
            }

            return false;
        }

        public static ByteString WriteTools(
            EditorToolType[] tools,
            ulong attribute,
            long number,
            ulong tag,
            string formula)
        {
            if (tools == null || tools.Length == 0)
            {
                return ByteString.Empty;
            }

            var formulaBytes = Encoding.UTF8.GetBytes(formula ?? "");
            if (formulaBytes.Length > ushort.MaxValue)
            {
                formulaBytes = Encoding.UTF8.GetBytes(formula.Substring(0, 2000));
            }

            var size = 0;
            for (var i = 0; i < tools.Length; i++)
            {
                size += tools[i] == EditorToolType.Formula ? 2 + formulaBytes.Length : 8;
            }

            var bytes = new byte[size];
            var offset = 0;
            for (var i = 0; i < tools.Length; i++)
            {
                if (tools[i] == EditorToolType.Formula)
                {
                    var length = BitConverter.GetBytes((ushort)formulaBytes.Length);
                    Array.Copy(length, 0, bytes, offset, 2);
                    Array.Copy(formulaBytes, 0, bytes, offset + 2, formulaBytes.Length);
                    offset += 2 + formulaBytes.Length;
                    continue;
                }

                var chunk = tools[i] == EditorToolType.InputField
                    ? BitConverter.GetBytes(number)
                    : BitConverter.GetBytes(tools[i] == EditorToolType.Tag ? tag : attribute);
                Array.Copy(chunk, 0, bytes, offset, 8);
                offset += 8;
            }

            return ByteString.CopyFrom(bytes);
        }

        public static void ReadTools(
            EditorToolType[] tools,
            ByteString parameters,
            out ulong attribute,
            out long number,
            out ulong tag,
            out string formula)
        {
            attribute = 0;
            number = 0;
            tag = 0;
            formula = "";
            var bytes = parameters == null || parameters.IsEmpty ? null : parameters.ToByteArray();
            if (tools == null || bytes == null)
            {
                return;
            }

            var offset = 0;
            for (var i = 0; i < tools.Length && offset < bytes.Length; i++)
            {
                if (tools[i] == EditorToolType.Formula)
                {
                    if (offset + 2 > bytes.Length)
                    {
                        return;
                    }

                    var length = BitConverter.ToUInt16(bytes, offset);
                    offset += 2;
                    if (offset + length > bytes.Length)
                    {
                        return;
                    }

                    formula = Encoding.UTF8.GetString(bytes, offset, length);
                    offset += length;
                    continue;
                }

                if (offset + 8 > bytes.Length)
                {
                    return;
                }

                if (tools[i] == EditorToolType.InputField)
                {
                    number = BitConverter.ToInt64(bytes, offset);
                }
                else if (tools[i] == EditorToolType.Tag)
                {
                    tag = BitConverter.ToUInt64(bytes, offset);
                }
                else if (tools[i] == EditorToolType.Attribute)
                {
                    attribute = BitConverter.ToUInt64(bytes, offset);
                }

                offset += 8;
            }
        }

        public static void TellRestart()
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.DisplayDialog(
                "自定义 Buff 效果",
                "这份程序集还留在当前进程里，卸不掉。请重启应用后再使用更新后的效果。",
                "确定");
#else
            Debug.LogWarning("自定义 Buff 效果还留在当前进程里，请重启应用。");
#endif
        }

        public static void Install(World world)
        {
            if (world == null || !world.IsCreated)
            {
                return;
            }

            var group = world.GetExistingSystemManaged<BuffEffectDispatchSystemGroup>();
            if (group == null)
            {
                return;
            }

            foreach (var pair in Loaded)
            {
                var assembly = pair.Value;
                if (assembly == null)
                {
                    continue;
                }

                Type[] types;
                try
                {
                    types = assembly.GetTypes();
                }
                catch (ReflectionTypeLoadException failure)
                {
                    types = failure.Types;
                }

                if (types == null || !ReferencesMatchEditor(assembly))
                {
                    continue;
                }

                for (var i = 0; i < types.Length; i++)
                {
                    var type = types[i];
                    if (type == null || type.IsAbstract || !typeof(ComponentSystemBase).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    var update = type.GetCustomAttribute<UpdateInGroupAttribute>();
                    if (update == null || update.GroupType != typeof(BuffEffectDispatchSystemGroup))
                    {
                        continue;
                    }

                    group.AddSystemToUpdateList(world.GetOrCreateSystemManaged(type));
                }
            }
        }

        static bool ReferencesMatchEditor(Assembly assembly)
        {
            var referenced = assembly.GetReferencedAssemblies();
            for (var i = 0; i < referenced.Length; i++)
            {
                var wanted = referenced[i];
                if (wanted.Name != "Google.Protobuf")
                {
                    continue;
                }

                var loaded = typeof(Google.Protobuf.IMessage).Assembly.GetName();
                if (wanted.Version == loaded.Version)
                {
                    return true;
                }

                Debug.LogWarning(
                    assembly.GetName().Name
                    + " 引用的 Google.Protobuf 是 "
                    + wanted.Version
                    + "，编辑器里的是 "
                    + loaded.Version
                    + "。演算对不上这份程序集，请重新导出后再导入。");
                return false;
            }

            return true;
        }

        static bool TryActivate(string path, out string error)
        {
            error = null;
            if (!TryReadName(path, out var name, out error))
            {
                return false;
            }

            if (LoadedNames.Contains(name))
            {
                error = "程序集 " + name + " 已经在这次运行里。";
                return false;
            }

            try
            {
                var assembly = Assembly.Load(File.ReadAllBytes(path));
                Loaded[path] = assembly;
                LoadedNames.Add(name);
                FormulaElements.Collect(assembly);
                BuffEvents.Collect(assembly);
                return true;
            }
            catch (Exception failure)
            {
                error = failure.Message;
                return false;
            }
        }

        static ResourceAsset AssetOf(string path, string storeName)
        {
            return new ResourceAsset
            {
                Key = storeName + ".dll",
                Name = storeName,
                Kind = Kind,
                KindLabel = "Buff 效果",
                Owned = true,
                SourceTitle = "本项目",
                FilePath = path,
                Length = new FileInfo(path).Length,
            };
        }

        static string Root()
        {
            if (!ProjectSession.IsOpen || string.IsNullOrEmpty(ProjectSession.ArchivePath))
            {
                return "";
            }

            var project = Path.GetDirectoryName(ProjectSession.ArchivePath);
            if (string.IsNullOrEmpty(project))
            {
                return "";
            }

            return Path.Combine(project, Folder);
        }

        static Type[] TypesOf(Assembly assembly)
        {
            if (assembly == null)
            {
                return null;
            }

            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException failure)
            {
                return failure.Types;
            }
        }

        static Type ConfigType(EffectInfo info)
        {
            var effect = info == null ? null : info.EffectType;
            if (effect == null)
            {
                return null;
            }

            return effect.Assembly.GetType(effect.Namespace + "." + effect.Name + "Config");
        }

        static object Read(IMessage message, string name)
        {
            var field = Field(message, name);
            return field == null ? null : field.Accessor.GetValue(message);
        }

        static FieldDescriptor Field(IMessage message, string name)
        {
            if (message == null || string.IsNullOrEmpty(name))
            {
                return null;
            }

            return message.Descriptor.FindFieldByName(name);
        }

        static EditorSlot[] SlotsOf(Type type, bool runtime)
        {
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public);
            Array.Sort(fields, (left, right) => left.MetadataToken.CompareTo(right.MetadataToken));
            var slots = new List<EditorSlot>();
            for (var i = 0; i < fields.Length; i++)
            {
                var declared = fields[i].GetCustomAttribute<EditorToolAttribute>();
                if (declared == null)
                {
                    continue;
                }

                Type enumType = null;
                if (declared.Type == EditorToolType.Dropdown && declared.Args != null && declared.Args.Length > 0)
                {
                    enumType = declared.Args[0] as Type;
                }

                slots.Add(new EditorSlot
                {
                    Type = declared.Type,
                    Title = TitleOf(fields[i].Name, declared.Type),
                    EnumType = enumType,
                    ValueType = fields[i].FieldType,
                });
            }

            if (runtime)
            {
                BindConfig(type, slots);
            }

            return slots.ToArray();
        }

        static void BindConfig(Type effectType, List<EditorSlot> slots)
        {
            var configType = effectType.Assembly.GetType(effectType.Namespace + "." + effectType.Name + "Config");
            var descriptor = configType == null
                ? null
                : configType.GetProperty("Descriptor", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as MessageDescriptor;
            if (descriptor == null)
            {
                return;
            }

            var unused = new List<FieldDescriptor>();
            foreach (var field in descriptor.Fields.InFieldNumberOrder())
            {
                unused.Add(field);
            }

            for (var i = 0; i < slots.Count; i++)
            {
                if (slots[i].Type == EditorToolType.Formula)
                {
                    continue;
                }

                if (slots[i].Type == EditorToolType.Party)
                {
                    var party = TakeKind(unused, FieldType.Int32) ?? TakeKind(unused, FieldType.SInt32);
                    slots[i].ValueField = party == null ? null : party.Name;
                    slots[i].TextField = PairPartyText(unused, party);
                    continue;
                }

                var field = Take(unused, slots[i]);
                if (field != null)
                {
                    slots[i].ValueField = field.Name;
                }
            }

            for (var i = 0; i < slots.Count; i++)
            {
                if (slots[i].Type != EditorToolType.Formula)
                {
                    continue;
                }

                var text = TakeKind(unused, FieldType.String);
                var number = TakeNumber(unused);
                slots[i].ValueField = text == null ? null : text.Name;
                slots[i].NumberField = number == null ? null : number.Name;
            }
        }

        static string PairPartyText(List<FieldDescriptor> unused, FieldDescriptor party)
        {
            if (party == null || string.IsNullOrEmpty(party.Name))
            {
                return null;
            }

            var name = party.Name;
            const string suffix = "_party";
            if (name.EndsWith(suffix, StringComparison.Ordinal))
            {
                name = name.Substring(0, name.Length - suffix.Length);
            }

            for (var i = 0; i < unused.Count; i++)
            {
                if (unused[i].FieldType != FieldType.String || unused[i].Name != name)
                {
                    continue;
                }

                var field = unused[i];
                unused.RemoveAt(i);
                return field.Name;
            }

            return null;
        }

        static FieldDescriptor Take(List<FieldDescriptor> unused, EditorSlot slot)
        {
            for (var i = 0; i < unused.Count; i++)
            {
                if (!Matches(slot, unused[i]))
                {
                    continue;
                }

                var field = unused[i];
                unused.RemoveAt(i);
                return field;
            }

            return null;
        }

        static FieldDescriptor TakeKind(List<FieldDescriptor> unused, FieldType kind)
        {
            for (var i = 0; i < unused.Count; i++)
            {
                if (unused[i].FieldType != kind)
                {
                    continue;
                }

                var field = unused[i];
                unused.RemoveAt(i);
                return field;
            }

            return null;
        }

        static FieldDescriptor TakeNumber(List<FieldDescriptor> unused)
        {
            for (var i = 0; i < unused.Count; i++)
            {
                var kind = unused[i].FieldType;
                if (kind != FieldType.Int32 && kind != FieldType.SInt32 && kind != FieldType.Int64 && kind != FieldType.SInt64)
                {
                    continue;
                }

                var field = unused[i];
                unused.RemoveAt(i);
                return field;
            }

            return null;
        }

        static bool Matches(EditorSlot slot, FieldDescriptor field)
        {
            switch (slot.Type)
            {
                case EditorToolType.Attribute:
                case EditorToolType.Tag:
                case EditorToolType.Buff:
                    return field.FieldType == FieldType.UInt64 || field.FieldType == FieldType.Fixed64;
                case EditorToolType.Dropdown:
                    return field.FieldType == FieldType.Int32 || field.FieldType == FieldType.SInt32;
                case EditorToolType.CheckBox:
                    return field.FieldType == FieldType.Bool;
                case EditorToolType.InputField:
                    if (slot.ValueType == typeof(ulong) || slot.ValueType == typeof(BuffId) || slot.ValueType == typeof(SpellId))
                    {
                        return field.FieldType == FieldType.UInt64 || field.FieldType == FieldType.Fixed64;
                    }

                    return field.FieldType == FieldType.Int32
                        || field.FieldType == FieldType.SInt32
                        || field.FieldType == FieldType.Int64
                        || field.FieldType == FieldType.SInt64;
                default:
                    return false;
            }
        }

        static string TitleOf(string field, EditorToolType type)
        {
            switch (field)
            {
                case "Attribute": return "属性";
                case "Value":
                case "Delta":
                case "Count": return "数值";
                case "Buff": return "Buff";
                case "Spell": return "技能";
                case "Unit": return "单位";
                case "Tag": return "标签";
                case "Target": return "目标";
                case "Source": return "来源";
                case "Subject": return "对象";
                case "Limit": return "上限";
                case "Owner": return "归属";
                case "Anchor": return "锚点";
                case "Caster": return "施法者";
                case "Aim": return "施法目标";
                default:
                    return type == EditorToolType.Formula ? "公式" : field;
            }
        }

        static string LabelOf(BuffEffectAttribute declared)
        {
            if (!string.IsNullOrEmpty(declared.Name))
            {
                return declared.Name;
            }

            if (!string.IsNullOrEmpty(declared.DisplayKey))
            {
                return declared.DisplayKey;
            }

            return declared.AuthorId + ":" + declared.LocalId;
        }

        static EditorToolType[] ToolsOf(Type type)
        {
            var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public);
            Array.Sort(fields, (left, right) => left.MetadataToken.CompareTo(right.MetadataToken));
            var tools = new List<EditorToolType>();
            var attribute = false;
            var input = false;
            var tag = false;
            var formula = false;
            for (var i = 0; i < fields.Length; i++)
            {
                var declared = fields[i].GetCustomAttribute<EditorToolAttribute>();
                if (declared == null)
                {
                    continue;
                }

                if (declared.Type == EditorToolType.Attribute && !attribute)
                {
                    tools.Add(EditorToolType.Attribute);
                    attribute = true;
                }
                else if (declared.Type == EditorToolType.InputField && !input)
                {
                    tools.Add(EditorToolType.InputField);
                    input = true;
                }
                else if (declared.Type == EditorToolType.Tag && !tag)
                {
                    tools.Add(EditorToolType.Tag);
                    tag = true;
                }
                else if (declared.Type == EditorToolType.Formula && !formula)
                {
                    tools.Add(EditorToolType.Formula);
                    formula = true;
                }
            }

            return tools.ToArray();
        }
    }
}
