/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_BtnFrameLast : GButton
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "BtnFrameLast";
        public GGraph m_bg;
        public GGraph m_arrow;
        public GGraph m_bar;
        public const string URL = "ui://skl4p8n2trn06";

        public static UI_BtnFrameLast CreateInstance()
        {
            return (UI_BtnFrameLast)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_arrow = (GGraph)GetChildAt(1);
            m_bar = (GGraph)GetChildAt(2);
        }
    }
}