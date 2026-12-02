/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;

namespace PackageLaunch
{
    public class PackageLaunchBinder
    {
        public static void BindAll()
        {
            UIObjectFactory.SetPackageItemExtension(UI_ItemRecent.URL, typeof(UI_ItemRecent));
            UIObjectFactory.SetPackageItemExtension(UI_ItemRole.URL, typeof(UI_ItemRole));
            UIObjectFactory.SetPackageItemExtension(UI_ItemSource.URL, typeof(UI_ItemSource));
            UIObjectFactory.SetPackageItemExtension(UI_WindowLauncher.URL, typeof(UI_WindowLauncher));
            UIObjectFactory.SetPackageItemExtension(UI_WindowNewProject.URL, typeof(UI_WindowNewProject));
            UIObjectFactory.SetPackageItemExtension(UI_WindowOpenProject.URL, typeof(UI_WindowOpenProject));
        }
    }
}