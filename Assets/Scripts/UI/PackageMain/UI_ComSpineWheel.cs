/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_ComSpineWheel : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "ComSpineWheel";
        public GGraph m_disc;
        public GTextField m_front;
        public UI_ComSpineMarks m_marks;
        public GTextField m_picked;
        public GGraph m_bgGroup;
        public GTextInput m_inputGroup;
        public PackageCommon.UI_ButtonCheck m_checkMirror;
        public GGroup m_editor;
        public const string URL = "ui://mov3ykknspw01";

        public static UI_ComSpineWheel CreateInstance()
        {
            return (UI_ComSpineWheel)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_disc = (GGraph)GetChildAt(0);
            m_front = (GTextField)GetChildAt(1);
            m_marks = (UI_ComSpineMarks)GetChildAt(2);
            m_picked = (GTextField)GetChildAt(3);
            m_bgGroup = (GGraph)GetChildAt(4);
            m_inputGroup = (GTextInput)GetChildAt(5);
            m_checkMirror = (PackageCommon.UI_ButtonCheck)GetChildAt(6);
            m_editor = (GGroup)GetChildAt(7);
        }
    }
}