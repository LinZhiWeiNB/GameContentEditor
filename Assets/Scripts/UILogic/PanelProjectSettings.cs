using System;
using System.IO;
using FairyGUI;
using PackageLaunch;
using PackageMain;
using RebornFrame.GameData;
using GameContentEditor;
using UnityEngine;

namespace UILogic
{
    public class PanelProjectSettings : FguiPanelBase
    {
        UI_PanelProjectSettings view;
        GComponent _body;
        bool _mod;
        uint _plugins;
        uint _gameKind;
        string _pendingFolder;
        readonly SpineDirectionWheel _directions = new SpineDirectionWheel();

        public override void Start(object[] data)
        {
            view = (UI_PanelProjectSettings)FGUIComponent;
            _body = view.GetChild("form") as GComponent;
            if (_body == null)
                _body = view;
            _mod = ProjectSession.AuthorId != 0;
            _plugins = _mod ? ProjectSession.GameRenderPlugins() : ProjectSession.Archive.RenderPlugins;
            _pendingFolder = Path.GetDirectoryName(ProjectSession.ArchivePath) ?? "";
            _body.GetController("cRole").selectedIndex = _mod ? 1 : 0;
            ((GTextInput)_body.GetChild("inputName")).text = ProjectSession.Archive.Name ?? "";
            ((GTextField)_body.GetChild("folder")).text = _pendingFolder;
            var fps = _body.GetChild("inputLogicFps") as GTextInput;
            if (fps != null)
            {
                fps.text = ProjectSession.LogicFrameRate.ToString();
            }
            view.m_cMessage.selectedIndex = (int)UI_PanelProjectSettings.EcMessage.空;
            view.m_message.text = "";
            BindGameKind();
            BindCheck((GButton)_body.GetChild("checkParticles"), GameDataRenderPlugins.Particles);
            BindCheck((GButton)_body.GetChild("checkVfx"), GameDataRenderPlugins.Vfx);
            BindCheck((GButton)_body.GetChild("checkSpine"), GameDataRenderPlugins.Spine);
            BindCheck((GButton)_body.GetChild("checkAnimation"), GameDataRenderPlugins.Animation);
            ((GButton)_body.GetChild("checkSpine")).onChanged.Add(RefreshSpine);
            BindSpine();
            view.m_btnBack.onClick.Set(RequestClose);
            view.m_btnSave.onClick.Add(Save);
            ((GButton)_body.GetChild("btnMigrate")).onClick.Add(PickFolder);
            if (_mod)
            {
                ((GButton)_body.GetChild("btnAddSource")).onClick.Add(AddSource);
                var sources = (GList)_body.GetChild("sources");
                sources.itemRenderer = RenderSource;
                sources.numItems = ProjectSession.Sources.Count;
            }
        }

        void BindGameKind()
        {
            _gameKind = ProjectSession.Archive == null ? 0u : ProjectSession.Archive.GameKind;
            var box = _body.GetChild("comboGame") as GComboBox;
            if (box == null)
            {
                return;
            }

            box.items = new[] { "自由移动", "四边形战棋" };
            box.values = new[] { "0", "1" };
            var shown = ProjectSession.SquareGrid
                ? (uint)GameDataGameKind.SquareGrid
                : (uint)GameDataGameKind.Free;
            box.value = shown.ToString();
            if (_mod)
            {
                return;
            }

            _gameKind = shown;
            box.onChanged.Add(() =>
            {
                _gameKind = box.value == "1"
                    ? (uint)GameDataGameKind.SquareGrid
                    : (uint)GameDataGameKind.Free;
            });
        }

        void RefreshSpine()
        {
            var controller = _body.GetController("cSpine");
            if (controller != null)
                controller.selectedIndex = (_plugins & GameDataRenderPlugins.Spine) != 0 ? 1 : 0;
            var root = _body.GetChild("spinePreview") as GComponent;
            var auto = root == null ? null : root.GetController("cAuto");
            if (auto != null)
                auto.selectedIndex = ProjectSession.CurrentSpineLook().AutoGroup ? 1 : 0;
        }

        void BindSpine()
        {
            RefreshSpine();
            var root = _body.GetChild("spinePreview") as GComponent;
            if (root == null)
                return;
            var settings = ProjectSession.CurrentSpineLook();
            var editable = !_mod;
            BindLook(root, "checkFace", settings.FaceCamera, editable, value =>
            {
                settings.FaceCamera = value;
                ShowFaceAxes(root, value);
            });
            ShowFaceAxes(root, settings.FaceCamera);
            BindLook(root, "checkIgnoreX", settings.IgnoreX, editable, value => settings.IgnoreX = value);
            BindLook(root, "checkIgnoreY", settings.IgnoreY, editable, value => settings.IgnoreY = value);
            BindLook(root, "checkIgnoreZ", settings.IgnoreZ, editable, value => settings.IgnoreZ = value);
            BindLook(root, "checkAuto", settings.AutoGroup, editable, value =>
            {
                settings.AutoGroup = value;
                RefreshSpine();
            });
            var help = root.GetChild("btnGroupHelp") as GButton;
            if (help != null)
            {
                help.onClick.Set(() => PanelBlank.Show(
                    "自动判断群组",
                    "如果 Spine 动画统一使用正反面或 n 方向设计，可以根据单位朝向和摄像机朝向在水平面上的夹角选出群组。两者同向时是画面正上方，圆的上方就是这个方向，其余格子按画面顺时针排开。点一格，在圆心填写群组名，需要翻面的勾上镜像反转。起始偏移选第一格朝上时，第一格的中心在正上方。选错开半格时，整圈按当前朝向数量错开半格，正上方落在两格分界上：两格是 90°，四格是 45°，八格是 22.5°。改朝向数量或起始偏移时，圆会立刻转过去。只做了一半方向时，另一半勾选镜像反转，播放时会把骨架水平翻过来。"));
            }

            var count = root.GetChild("inputCount") as GTextInput;
            if (count != null)
            {
                count.text = settings.Groups.Count.ToString();
                count.touchable = editable;
                if (editable)
                    count.onChanged.Set(() =>
                    {
                        ResizeDirections(root, settings, count);
                        RefreshDirections(root);
                    });
            }

            var offset = root.GetChild("inputOffset") as GTextInput;
            var offsetBox = root.GetChild("comboOffset") as GComboBox;
            if (offsetBox != null)
            {
                offsetBox.items = new[] { "第一格朝上", "错开半格", "自定义" };
                offsetBox.values = new[] { "center", "half", "custom" };
                var page = OffsetPage(settings.GroupOffsetDegrees, settings.Groups.Count);
                offsetBox.value = page == 0 ? "center" : page == 1 ? "half" : "custom";
                offsetBox.touchable = editable;
                ShowOffset(root, page);
                if (editable)
                {
                    offsetBox.onChanged.Set(() =>
                    {
                        var next = offsetBox.value == "half" ? 1 : offsetBox.value == "custom" ? 2 : 0;
                        if (next == 0)
                            settings.GroupOffsetDegrees = 0f;
                        else if (next == 1)
                            settings.GroupOffsetDegrees = HalfSector(settings.Groups.Count);
                        if (offset != null && next != 2)
                            offset.text = settings.GroupOffsetDegrees.ToString("0.##");
                        ShowOffset(root, next);
                        RefreshDirections(root);
                    });
                }
            }

            if (offset != null)
            {
                offset.text = settings.GroupOffsetDegrees.ToString("0.##");
                offset.touchable = editable;
                if (offsetBox == null)
                    ShowOffset(root, 2);
                if (editable)
                {
                    offset.onChanged.Set(() =>
                    {
                        var text = (offset.text ?? "").Trim();
                        if (text.Length == 0 || text == "-" || text == "." || text == "-.")
                            return;
                        if (!float.TryParse(text, out var degrees))
                            return;
                        settings.GroupOffsetDegrees = degrees;
                        RefreshDirections(root);
                    });
                }
            }

            var wheel = root.GetChild("wheel") as GComponent;
            if (wheel != null)
                _directions.Show(wheel, settings, editable);
            var list = root.GetChild("directions") as GList;
            if (list == null || wheel != null)
                return;
            list.itemRenderer = (index, obj) => RenderDirection(settings, index, obj, editable);
            list.numItems = settings.Groups.Count;
        }

        static void ShowFaceAxes(GComponent root, bool face)
        {
            var controller = root.GetController("cFace");
            if (controller != null)
            {
                controller.selectedIndex = face ? 1 : 0;
                return;
            }

            SetShown(root, "checkIgnoreX", face);
            SetShown(root, "checkIgnoreY", face);
            SetShown(root, "checkIgnoreZ", face);
        }

        static void ShowOffset(GComponent root, int page)
        {
            var controller = root.GetController("cOffset");
            if (controller != null)
            {
                controller.selectedIndex = page;
                return;
            }

            var custom = page == 2;
            SetShown(root, "bgOffset", custom);
            SetShown(root, "inputOffset", custom);
            SetShown(root, "offsetUnit", custom);
        }

        static int OffsetPage(float degrees, int count)
        {
            if (Mathf.Abs(degrees) < 0.5f)
                return 0;
            var half = HalfSector(count);
            if (half > 0.5f && Mathf.Abs(degrees - half) < 0.5f)
                return 1;
            return 2;
        }

        static float HalfSector(int count)
        {
            if (count < 2)
                return 0f;
            return 180f / count;
        }

        void RefreshDirections(GComponent root)
        {
            RefreshDirectionTitles(root);
            _directions.Refresh();
        }

        static void RefreshDirectionTitles(GComponent root)
        {
            var list = root.GetChild("directions") as GList;
            if (list != null)
                list.numItems = list.numItems;
        }

        static string DirectionTitle(SpineLookSettings settings, int index)
        {
            if (index != 0)
                return "顺时针 " + index;
            if (Mathf.Abs(settings.GroupOffsetDegrees) < 0.5f)
                return "正上方";
            var half = HalfSector(settings.Groups.Count);
            if (half > 0.5f && Mathf.Abs(settings.GroupOffsetDegrees - half) < 0.5f)
                return "半格处";
            return "起始";
        }

        static void SetShown(GComponent root, string name, bool shown)
        {
            var child = root.GetChild(name);
            if (child != null)
                child.visible = shown;
        }

        static void BindLook(GComponent root, string name, bool selected, bool editable, Action<bool> assign)
        {
            var check = root.GetChild(name) as GButton;
            if (check == null)
                return;
            check.selected = selected;
            check.touchable = editable;
            if (editable)
                check.onChanged.Set(() => assign(check.selected));
        }

        static void ResizeDirections(GComponent root, SpineLookSettings settings, GTextInput count)
        {
            var text = (count.text ?? "").Trim();
            var value = 0;
            if (text.Length > 0 && !int.TryParse(text, out value))
                return;
            settings.Resize(value);
            var box = root.GetChild("comboOffset") as GComboBox;
            if (box != null && box.value == "half")
            {
                settings.GroupOffsetDegrees = HalfSector(settings.Groups.Count);
                var offset = root.GetChild("inputOffset") as GTextInput;
                if (offset != null)
                    offset.text = settings.GroupOffsetDegrees.ToString("0.##");
            }

            var list = root.GetChild("directions") as GList;
            if (list != null)
                list.numItems = settings.Groups.Count;
        }

        static void RenderDirection(SpineLookSettings settings, int index, GObject item, bool editable)
        {
            var row = item.asCom;
            if (row == null)
                return;
            if (row.GetChild("title") is GTextField title)
                title.text = DirectionTitle(settings, index);
            if (row.GetChild("input") is GTextInput input)
            {
                input.touchable = editable;
                input.text = index < settings.Groups.Count ? settings.Groups[index] ?? "" : "";
                if (editable)
                {
                    input.onChanged.Set(() =>
                    {
                        if (index < settings.Groups.Count)
                            settings.Groups[index] = input.text ?? "";
                    });
                }
            }

            if (!(row.GetChild("checkMirror") is GButton mirror))
                return;
            mirror.selected = index < settings.Mirrors.Count && settings.Mirrors[index];
            mirror.touchable = editable;
            if (!editable)
                return;
            mirror.onChanged.Set(() =>
            {
                while (settings.Mirrors.Count <= index)
                    settings.Mirrors.Add(false);
                settings.Mirrors[index] = mirror.selected;
            });
        }

        void BindCheck(GButton check, uint bit)
        {
            check.selected = (_plugins & bit) != 0;
            if (_mod)
            {
                return;
            }

            check.onChanged.Add(() =>
            {
                if (check.selected)
                {
                    _plugins |= bit;
                }
                else
                {
                    _plugins &= ~bit;
                }
            });
        }

        void PickFolder()
        {
            var folder = EditorDialog.OpenFolder("迁移目录");
            if (string.IsNullOrEmpty(folder))
            {
                return;
            }

            _pendingFolder = folder;
            ((GTextField)_body.GetChild("folder")).text = folder;
            view.m_cMessage.selectedIndex = (int)UI_PanelProjectSettings.EcMessage.空;
            view.m_message.text = "";
        }

        void Save()
        {
            if (!Apply(out var error))
            {
                Show(error);
                return;
            }

            view.m_cMessage.selectedIndex = (int)UI_PanelProjectSettings.EcMessage.成功;
            view.m_message.text = "已保存。";
        }

        void RequestClose()
        {
            if (!Apply(out var error))
            {
                Show(error);
                return;
            }

            FGUIPanelManager.Instance.Back();
        }

        bool Apply(out string error)
        {
            var rate = ProjectSession.LogicFrameRate;
            var fps = _body.GetChild("inputLogicFps") as GTextInput;
            if (fps != null && (!uint.TryParse((fps.text ?? "").Trim(), out rate) || rate < 1 || rate > 240))
            {
                error = "逻辑帧率要填 1 到 240 的整数。";
                return false;
            }

            var ok = ProjectSession.UpdateSettings(((GTextInput)_body.GetChild("inputName")).text, _pendingFolder, _plugins, rate, _gameKind, out error);
            if (ok || error == "新存档已经写好，原来的文件还在。")
            {
                _pendingFolder = Path.GetDirectoryName(ProjectSession.ArchivePath) ?? _pendingFolder;
                ((GTextField)_body.GetChild("folder")).text = _pendingFolder;
                SpellPreviewStage.ApplyGameKind();
            }

            return ok;
        }

        void Show(string error)
        {
            view.m_cMessage.selectedIndex = error == "新存档已经写好，原来的文件还在。"
                ? (int)UI_PanelProjectSettings.EcMessage.警告
                : (int)UI_PanelProjectSettings.EcMessage.错误;
            view.m_message.text = error ?? "";
        }

        void AddSource()
        {
            var path = EditorDialog.OpenDataPackage("添加数据源");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            if (!ProjectSession.TryAddSource(path, out var error))
            {
                Show(error);
                return;
            }

            view.m_cMessage.selectedIndex = (int)UI_PanelProjectSettings.EcMessage.空;
            view.m_message.text = "";
            ((GList)_body.GetChild("sources")).numItems = ProjectSession.Sources.Count;
        }

        void RenderSource(int index, GObject item)
        {
            var source = ProjectSession.Sources[index];
            var row = (UI_ItemSource)item;
            row.m_title.text = source.Title;
            row.m_kind.text = ProjectSession.KindLabel(source);
            row.m_path.onClick.Clear();
            var warned = source.VersionMismatch || !string.IsNullOrEmpty(source.ParseWarning);
            row.m_cState.selectedIndex = source.VersionMismatch
                ? (int)UI_ItemSource.EcState.版本不符
                : warned
                    ? (int)UI_ItemSource.EcState.警告
                    : (int)UI_ItemSource.EcState.正常;
            if (source.VersionMismatch)
            {
                row.m_kind.text += " · 版本不符";
            }

            row.m_path.text = warned ? WarningText(source) : source.AbsolutePath;
            if (source.VersionMismatch)
            {
                var version = source.EditorVersion;
                row.m_path.onClick.Set(() => Application.OpenURL(EditorVersion.ReleasePage(version)));
            }

            row.height = Mathf.Max(52, row.m_path.y + row.m_path.height + 8);

            var path = source.AbsolutePath;
            row.m_remove.onClick.Set(() => RemoveSource(path));
        }

        void RemoveSource(string path)
        {
            if (!ProjectSession.TryRemoveSource(path, out var error))
            {
                Show(error);
                return;
            }

            view.m_cMessage.selectedIndex = (int)UI_PanelProjectSettings.EcMessage.空;
            view.m_message.text = "";
            ((GList)_body.GetChild("sources")).numItems = ProjectSession.Sources.Count;
        }

        static string WarningText(LoadedSource source)
        {
            var text = "";
            if (source.VersionMismatch)
            {
                var found = string.IsNullOrEmpty(source.EditorVersion) ? "未知" : source.EditorVersion;
                text = "编辑器版本 " + found + " 与当前 " + EditorVersion.Current
                       + " 不一致，可能无法正常解析。建议下载对应版本的编辑器。";
            }

            if (!string.IsNullOrEmpty(source.ParseWarning))
            {
                if (text.Length > 0)
                {
                    text += " ";
                }

                text += source.ParseWarning;
            }

            return text;
        }
    }
}
