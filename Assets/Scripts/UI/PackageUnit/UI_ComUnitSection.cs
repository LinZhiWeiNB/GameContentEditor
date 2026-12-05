/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageUnit
{
    public partial class UI_ComUnitSection : GComponent
    {
        public const string PackageName = "PackageUnit";
        public const string ResName = "ComUnitSection";
        public GGraph m_bg;
        public GTextField m_title;
        public GTextField m_empty;
        public GList m_lines;
        public const string URL = "ui://unt4p8n2uls01";

        public static UI_ComUnitSection CreateInstance()
        {
            return (UI_ComUnitSection)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_title = (GTextField)GetChildAt(1);
            m_empty = (GTextField)GetChildAt(2);
            m_lines = (GList)GetChildAt(3);
        }
    }
}