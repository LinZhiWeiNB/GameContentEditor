using System.Collections.Generic;
using FairyGUI;
using PackageSpell;
using GameContentEditor;

namespace UILogic
{
    /// <summary>
    /// 弹道列表。新建、删除和进入表现编辑。
    /// </summary>
    public class PanelProjectileList : FguiPanelBase
    {
        GComponent _view;
        GList _list;
        GTextInput _name;
        Controller _detail;
        readonly List<ProjectileRecord> _shown = new List<ProjectileRecord>();
        ulong _selectedId;
        bool _filling;

        public override void Start(object[] data)
        {
            _view = FGUIComponent;
            _list = (GList)_view.GetChild("items");
            _name = (GTextInput)_view.GetChild("inputName");
            _detail = _view.GetController("cDetail");
            ((GButton)_view.GetChild("btnBack")).onClick.Set(() => FGUIPanelManager.Instance.Back());
            var search = (GTextInput)_view.GetChild("search");
            search.text = "";
            search.onChanged.Add(Reload);
            _list.itemRenderer = Render;
            _list.onClickItem.Add(OnClick);
            ((GButton)_view.GetChild("btnAdd")).onClick.Set(Add);
            ((GButton)_view.GetChild("btnDelete")).onClick.Set(Delete);
            ((GButton)_view.GetChild("btnEdit")).onClick.Set(Edit);
            _name.onChanged.Add(Rename);
            DeleteGesture.Bind(this, Delete);
            Reload();
        }

        public override void OnShow()
        {
            DeleteGesture.Bind(this, Delete);
            if (_view != null)
            {
                Reload();
            }
        }

        public override void OnClose()
        {
            DeleteGesture.Unbind(this);
        }

        void Reload()
        {
            var query = (((GTextInput)_view.GetChild("search")).text ?? "").Trim();
            _shown.Clear();
            var all = ProjectileLibrary.CopySorted();
            for (var i = 0; i < all.Count; i++)
            {
                var item = all[i];
                if (item == null)
                {
                    continue;
                }

                if (query.Length > 0 && !Matches(item, query))
                {
                    continue;
                }

                _shown.Add(item);
            }

            _list.numItems = _shown.Count;
            var selected = Selected();
            if (_detail != null)
            {
                _detail.selectedIndex = selected == null ? 0 : 1;
            }

            Fill(selected);
        }

        static bool Matches(ProjectileRecord item, string query)
        {
            if ((item.Name ?? "").IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return new ProjectileId(item.Id).ToString().IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        void Render(int index, GObject obj)
        {
            var row = _shown[index];
            var item = obj as GButton;
            if (item == null)
                return;
            item.title = ProjectileLibrary.Title(row);
            var meta = item.GetChild("meta") as GTextField;
            if (meta != null)
                meta.text = new ProjectileId(row.Id).ToString();
            item.selected = row.Id == _selectedId;
        }

        void OnClick(EventContext context)
        {
            var index = _list.GetChildIndex((GObject)context.data);
            if (index < 0 || index >= _shown.Count)
            {
                return;
            }

            _selectedId = _shown[index].Id;
            Reload();
        }

        ProjectileRecord Selected()
        {
            if (_selectedId == 0)
            {
                return null;
            }

            for (var i = 0; i < _shown.Count; i++)
            {
                if (_shown[i].Id == _selectedId)
                {
                    return _shown[i];
                }
            }

            _selectedId = 0;
            return null;
        }

        void Fill(ProjectileRecord item)
        {
            _filling = true;
            PanelLayer.Text(_view, "valueId", item == null ? "" : new ProjectileId(item.Id).ToString());
            if (_name != null)
            {
                _name.text = item == null ? "" : item.Name ?? "";
            }

            PanelLayer.Text(_view, "valueRefs", item == null ? "" : ReferenceText(item.Id));
            _filling = false;
        }

        static string ReferenceText(ulong id)
        {
            var labels = ProjectileLibrary.UseLabels(id);
            if (labels.Count == 0)
            {
                return "还没有技能弹道帧引用它。";
            }

            return string.Join("\n", labels);
        }

        void Rename()
        {
            if (_filling)
            {
                return;
            }

            var item = Selected();
            if (item == null)
            {
                return;
            }

            item.Name = _name.text ?? "";
            ProjectSession.Save();
            _list.numItems = _shown.Count;
        }

        void Add()
        {
            var item = ProjectileLibrary.Create();
            if (item == null)
            {
                return;
            }

            _selectedId = item.Id;
            Reload();
            Edit();
        }

        void Edit()
        {
            var item = Selected();
            if (item == null)
            {
                return;
            }

            if (!PanelLayer.Published("PackageProjectile", "PanelProjectile"))
            {
                UnityEngine.Debug.LogWarning("PackageProjectile 里还没有 PanelProjectile，先在 FairyGUI 发布弹道包。");
                return;
            }

            FGUIPanelManager.Instance.ShowPanel<PanelProjectile>(
                "PackageProjectile",
                "PanelProjectile",
                new object[] { item.Id },
                ShowTypeEnum.HideCurrent);
        }

        void Delete()
        {
            var item = Selected();
            if (item == null)
            {
                return;
            }

            var labels = ProjectileLibrary.UseLabels(item.Id);
            if (labels.Count == 0)
            {
                Remove(item);
                return;
            }

            var hint = "这个弹道还有 " + labels.Count + " 处引用。\n" + string.Join("\n", labels);
            var shown = PanelPickConfirm.Show(new PanelPickConfirm.Request
            {
                Title = "删除弹道",
                Hint = hint,
                Confirm = "删除",
                Commit = () =>
                {
                    Remove(item);
                    return null;
                },
            });
            if (!shown)
            {
                UnityEngine.Debug.LogWarning(hint);
            }
        }

        void Remove(ProjectileRecord item)
        {
            ProjectileLibrary.Delete(item);
            _selectedId = 0;
            Reload();
        }
    }
}
