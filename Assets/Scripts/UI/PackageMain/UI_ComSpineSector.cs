/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_ComSpineSector : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "ComSpineSector";
        public GGraph m_hit;
        public GTextField m_title;
        public GTextField m_mirror;
        public const string URL = "ui://mov3ykknsps01";

        public static UI_ComSpineSector CreateInstance()
        {
            return (UI_ComSpineSector)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_hit = (GGraph)GetChildAt(0);
            m_title = (GTextField)GetChildAt(1);
            m_mirror = (GTextField)GetChildAt(2);
        }
    }
}