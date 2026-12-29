/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageShared
{
    public partial class UI_ItemFieldTag : GComponent
    {
        public const string PackageName = "PackageShared";
        public const string ResName = "ItemFieldTag";
        public GTextField m_title;
        public GTextField m_value;
        public PackageCommon.UI_ButtonSecondary m_btnPick;
        public const string URL = "ui://shr4p8n2fld04";

        public static UI_ItemFieldTag CreateInstance()
        {
            return (UI_ItemFieldTag)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_value = (GTextField)GetChildAt(1);
            m_btnPick = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
        }
    }
}