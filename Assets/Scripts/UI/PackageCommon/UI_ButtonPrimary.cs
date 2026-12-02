/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageCommon
{
    public partial class UI_ButtonPrimary : GButton
    {
        public const string PackageName = "PackageCommon";
        public const string ResName = "ButtonPrimary";
        public GGraph m_bg;
        public const string URL = "ui://cmn4p8n2g8bt3";

        public static UI_ButtonPrimary CreateInstance()
        {
            return (UI_ButtonPrimary)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
        }
    }
}