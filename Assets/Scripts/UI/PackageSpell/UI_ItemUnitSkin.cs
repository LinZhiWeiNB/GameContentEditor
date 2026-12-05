/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ItemUnitSkin : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ItemUnitSkin";
        public GTextField m_title;
        public PackageResource.UI_ComboValue m_value;
        public const string URL = "ui://skl4p8n2utsk1";

        public static UI_ItemUnitSkin CreateInstance()
        {
            return (UI_ItemUnitSkin)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_value = (PackageResource.UI_ComboValue)GetChildAt(1);
        }
    }
}