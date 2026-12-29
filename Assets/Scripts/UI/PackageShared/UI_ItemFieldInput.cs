/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageShared
{
    public partial class UI_ItemFieldInput : GComponent
    {
        public const string PackageName = "PackageShared";
        public const string ResName = "ItemFieldInput";
        public GTextField m_title;
        public GGraph m_bg;
        public GTextInput m_input;
        public GTextField m_hint;
        public const string URL = "ui://shr4p8n2fld02";

        public static UI_ItemFieldInput CreateInstance()
        {
            return (UI_ItemFieldInput)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_bg = (GGraph)GetChildAt(1);
            m_input = (GTextInput)GetChildAt(2);
            m_hint = (GTextField)GetChildAt(3);
        }
    }
}