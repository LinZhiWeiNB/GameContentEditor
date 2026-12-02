/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageCommon
{
    public partial class UI_ButtonRadio : GButton
    {
        public const string PackageName = "PackageCommon";
        public const string ResName = "ButtonRadio";
        public GGraph m_ring;
        public GGraph m_dot;
        public const string URL = "ui://cmn4p8n2g8bt4";

        public static UI_ButtonRadio CreateInstance()
        {
            return (UI_ButtonRadio)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_ring = (GGraph)GetChildAt(0);
            m_dot = (GGraph)GetChildAt(1);
        }
    }
}