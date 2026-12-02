using System.Collections.Generic;
using FairyGUI;
using GameContentEditor;

namespace UILogic
{
    public class PanelBuffEffects : FguiPanelBase
    {
        readonly List<BuffEffectLibrary.StoredAssembly> _items = new List<BuffEffectLibrary.StoredAssembly>();
        GComponent _view;
        GList _list;
        GTextField _message;
        string _pending = "";

        public override void Start(object[] data)
        {
            _view = FGUIComponent;
            _list = (GList)_view.GetChild("list");
            _message = (GTextField)_view.GetChild("message");
            _view.GetChild("btnBack").onClick.Set(() => FGUIPanelManager.Instance.Back());
            _view.GetChild("btnImport").onClick.Set(Import);
            _view.GetChild("btnDelete").onClick.Set(Delete);
            DeleteGesture.Bind(this, Delete);
            _list.itemRenderer = RenderItem;
            _list.onClickItem.Set(() => _message.text = "");
            Refresh("");
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, Delete);
        }

        public override void OnClose()
        {
            DeleteGesture.Unbind(this);
        }

        void Import()
        {
            var file = EditorDialog.OpenEffectAssembly("选择 Buff 效果程序集");
            if (string.IsNullOrEmpty(file))
            {
                return;
            }

            if (!BuffEffectLibrary.TryReadName(file, out var assemblyName, out var error))
            {
                Say(error ?? "没有导入。", true);
                return;
            }

            var existing = BuffEffectLibrary.SameNames(assemblyName);
            if (existing.Count == 0)
            {
                Finish(file, assemblyName, false);
                return;
            }

            _pending = file;
            if (!PanelPickName.Show(new PanelPickName.Request
            {
                Title = "同名程序集 " + assemblyName,
                Hint = "点已有名称就覆盖那一份。填写新名称则另外保存，程序集内部的名字不变。",
                Items = existing,
                Path = "",
                Prompt = "新的文件名",
                Confirm = "另存",
                OnPick = name => Finish(_pending, name, true),
                OnPlace = Place,
                OnCancel = () => _pending = "",
            }))
            {
                Say("请重新发布 PackageResource 后再导入。", true);
            }
        }

        string Place(string name)
        {
            var source = _pending;
            if (string.IsNullOrEmpty(source))
            {
                return "这一份已经不在导入队列里。";
            }

            if (!BuffEffectLibrary.ValidStoreName(name))
            {
                return "名称里不能有路径符号。";
            }

            if (BuffEffectLibrary.SameNames(name).Count > 0 || BuffEffectLibrary.Exists(name))
            {
                return "已经有这个名称。点列表里的那一条可以覆盖。";
            }

            Finish(source, name, false);
            return null;
        }

        void Finish(string source, string storeName, bool overwrite)
        {
            _pending = "";
            var asset = BuffEffectLibrary.Save(source, storeName, overwrite, out var restart, out var error);
            if (asset == null)
            {
                Say(error ?? "没有导入。", true);
                return;
            }

            Refresh(asset.Name);
            Say(restart
                ? "已保存 " + asset.Name + "。旧程序集还在这次运行里，请重启应用。"
                : "已导入 " + asset.Name + "。", restart);
            if (restart)
            {
                BuffEffectLibrary.TellRestart();
            }
        }

        void Delete()
        {
            var index = _list.selectedIndex;
            if (index < 0 || index >= _items.Count)
            {
                Say("先选一个程序集。", true);
                return;
            }

            var item = _items[index];
            if (!BuffEffectLibrary.Delete(item.Name, out var restart, out var error))
            {
                Say(error ?? "没有删除。", true);
                return;
            }

            Refresh("");
            Say(restart
                ? "已删除 " + item.Name + "。旧程序集还在这次运行里，请重启应用。"
                : "已删除 " + item.Name + "。", restart);
            if (restart)
            {
                BuffEffectLibrary.TellRestart();
            }
        }

        void Refresh(string selectName)
        {
            BuffEffectLibrary.ListStored(_items);
            _list.numItems = _items.Count;
            var selected = -1;
            for (var i = 0; i < _items.Count; i++)
            {
                if (_items[i].Name == selectName)
                {
                    selected = i;
                }
            }

            _list.selectedIndex = selected;
        }

        void RenderItem(int index, GObject obj)
        {
            var item = _items[index];
            var row = (GComponent)obj;
            ((GTextField)row.GetChild("title")).text = item.Name;
            ((GTextField)row.GetChild("meta")).text = string.IsNullOrEmpty(item.AssemblyName)
                ? "程序集"
                : item.AssemblyName;
        }

        void Say(string text, bool warning)
        {
            _message.text = text ?? "";
            _message.color = warning
                ? new UnityEngine.Color32(0xc4, 0x6b, 0x5a, 0xff)
                : new UnityEngine.Color32(0x8d, 0x88, 0x7e, 0xff);
        }
    }
}
