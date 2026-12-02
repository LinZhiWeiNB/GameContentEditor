using System.Collections.Generic;
using System.Reflection;
using FairyGUI;

namespace UILogic
{
    /// <summary>弹出的面板盖在当前页上，关闭时回到原来的页。</summary>
    public static class PanelLayer
    {
        public static bool Published(string package, string component)
        {
            var found = Ensure(package);
            if (found != null && found.GetItemByName(component) != null)
            {
                return true;
            }

            if (found == null)
            {
                return false;
            }

            // 这次运行里载入的是发布前的包，按当前资源再载一次。
            Forget(package);
            UIPackage.RemovePackage(package);
            found = Ensure(package);
            return found != null && found.GetItemByName(component) != null;
        }

        static UIPackage Ensure(string package)
        {
            var found = UIPackage.GetByName(package);
            if (found != null)
            {
                return found;
            }

            FGUIPanelManager.Instance.LoadPackage(package);
            return UIPackage.GetByName(package);
        }

        static void Forget(string package)
        {
            var manager = FGUIPanelManager.Instance;
            var flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FGUIPanelManager);
            if (type.GetField("packageLoaded", flags)?.GetValue(manager) is Dictionary<string, int> loaded)
            {
                loaded.Remove(package);
            }

            if (type.GetField("packages", flags)?.GetValue(manager) is Dictionary<string, UIPackage> packages)
            {
                packages.Remove(package);
            }
        }

        public static void Dismiss<T>() where T : FguiPanelBase
        {
            if (FGUIPanelManager.Instance.GetCurrentPanel() is T)
            {
                FGUIPanelManager.Instance.Back();
            }
        }

        public static void Text(GComponent view, string name, string value)
        {
            if (view != null && view.GetChild(name) is GTextField field)
            {
                field.text = value ?? "";
            }
        }

        public static GGraph Mask(GComponent view, EventCallback0 onClick)
        {
            var mask = view.GetChild("mask") as GGraph;
            if (mask != null)
            {
                mask.touchable = true;
                mask.onClick.Set(onClick);
            }

            return mask;
        }
    }
}
