/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageShared
{
    public partial class UI_ItemFieldCombo : GComponent
    {
        public const string PackageName = "PackageShared";
        public const string ResName = "ItemFieldCombo";
        public GTextField m_title;
        public PackageCommon.UI_ComboValue m_combo;
        public const string URL = "ui://shr4p8n2fld01";

        public static UI_ItemFieldCombo CreateInstance()
        {
            return (UI_ItemFieldCombo)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_combo = (PackageCommon.UI_ComboValue)GetChildAt(1);
        }
    }
}