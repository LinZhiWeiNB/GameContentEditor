/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ItemFieldCombo : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ItemFieldCombo";
        public GTextField m_title;
        public PackageResource.UI_ComboValue m_combo;
        public const string URL = "ui://skl4p8n2fld01";

        public static UI_ItemFieldCombo CreateInstance()
        {
            return (UI_ItemFieldCombo)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_combo = (PackageResource.UI_ComboValue)GetChildAt(1);
        }
    }
}