using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Google.Protobuf;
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
            foreach (var pair in Loaded)
            {
                var types = TypesOf(pair.Value);
                if (types == null)
                {
                    continue;
                }

                for (var i = 0; i < types.Length; i++)
                {
                    var type = types[i];
                    if (type == null || type.IsAbstract || !typeof(BuffEffectBase).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    var declared = type.GetCustomAttribute<BuffEffectAttribute>();
                    if (declared == null)
                    {
                        continue;
                    }

                    var id = BuffEffectId.Combine(declared.AuthorId, declared.LocalId).Value;
                    if (!seen.Add(id))
                    {
                        continue;
                    }

                    into.Add(new EffectInfo
                    {
                        Id = id,
                        Version = declared.Version,
                        Label = LabelOf(declared),
                        Tools = ToolsOf(type),
                    });
                }
            }

            into.Sort((a, b) => string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase));
        }

        public static EffectInfo Find(ulong id)
        {
            foreach (var pair in Loaded)
            {
                var types = TypesOf(pair.Value);
                if (types == null)
                {
                    continue;
                }

                for (var i = 0; i < types.Length; i++)
                {
                    var type = types[i];
                    if (type == null || type.IsAbstract || !typeof(BuffEffectBase).IsAssignableFrom(type))
                    {
                        continue;
                    }

                    var declared = type.GetCustomAttribute<BuffEffectAttribute>();
                    if (declared == null || BuffEffectId.Combine(declared.AuthorId, declared.LocalId).Value != id)
                    {
                        continue;
                    }

                    return new EffectInfo
                    {
                        Id = id,
                        Version = declared.Version,
                        Label = LabelOf(declared),
                        Tools = ToolsOf(type),
                    };
                }
            }

            return null;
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
