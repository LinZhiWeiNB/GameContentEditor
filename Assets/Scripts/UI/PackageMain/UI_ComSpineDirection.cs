/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_ComSpineDirection : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "ComSpineDirection";
        public GTextField m_title;
        public GGraph m_bg;
        public GTextInput m_input;
        public PackageCommon.UI_ButtonCheck m_checkMirror;
        public const string URL = "ui://mov3ykknspd01";

        public static UI_ComSpineDirection CreateInstance()
        {
            return (UI_ComSpineDirection)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_bg = (GGraph)GetChildAt(1);
            m_input = (GTextInput)GetChildAt(2);
            m_checkMirror = (PackageCommon.UI_ButtonCheck)GetChildAt(3);
        }
    }
}