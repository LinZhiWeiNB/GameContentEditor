/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageShared
{
    public partial class UI_ItemFieldNote : GComponent
    {
        public const string PackageName = "PackageShared";
        public const string ResName = "ItemFieldNote";
        public GTextField m_title;
        public GTextField m_value;
        public const string URL = "ui://shr4p8n2fld06";

        public static UI_ItemFieldNote CreateInstance()
        {
            return (UI_ItemFieldNote)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_value = (GTextField)GetChildAt(1);
        }
    }
}