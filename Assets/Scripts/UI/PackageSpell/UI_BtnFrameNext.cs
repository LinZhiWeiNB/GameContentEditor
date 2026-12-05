/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_BtnFrameNext : GButton
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "BtnFrameNext";
        public GGraph m_bg;
        public GGraph m_arrow;
        public const string URL = "ui://skl4p8n2trn05";

        public static UI_BtnFrameNext CreateInstance()
        {
            return (UI_BtnFrameNext)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_arrow = (GGraph)GetChildAt(1);
        }
    }
}