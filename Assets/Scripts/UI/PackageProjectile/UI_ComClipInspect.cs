/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_ComClipInspect : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "ComClipInspect";
        public GGraph m_bg;
        public GTextField m_title;
        public GTextField m_kind;
        public GTextField m_empty;
        public const string URL = "ui://prj4p8n2prj05";

        public static UI_ComClipInspect CreateInstance()
        {
            return (UI_ComClipInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_title = (GTextField)GetChildAt(1);
            m_kind = (GTextField)GetChildAt(2);
            m_empty = (GTextField)GetChildAt(3);
        }
    }
}