/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageCommon
{
    public partial class UI_ButtonPill : GButton
    {
        public const string PackageName = "PackageCommon";
        public const string ResName = "ButtonPill";
        public GGraph m_bgIdle;
        public GGraph m_bgOn;
        public const string URL = "ui://cmn4p8n2g8bt2";

        public static UI_ButtonPill CreateInstance()
        {
            return (UI_ButtonPill)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bgIdle = (GGraph)GetChildAt(0);
            m_bgOn = (GGraph)GetChildAt(1);
        }
    }
}