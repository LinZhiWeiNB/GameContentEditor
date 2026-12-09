/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ButtonPhaseTab : GButton
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ButtonPhaseTab";
        public GGraph m_line;
        public const string URL = "ui://skl4p8n2prj07";

        public static UI_ButtonPhaseTab CreateInstance()
        {
            return (UI_ButtonPhaseTab)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_line = (GGraph)GetChildAt(1);
        }
    }
}