/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageUnit
{
    public partial class UI_ComUnitBasic : GComponent
    {
        public const string PackageName = "PackageUnit";
        public const string ResName = "ComUnitBasic";
        public GGraph m_bg;
        public GTextField m_basicTitle;
        public GTextField m_labelName;
        public GGraph m_bgName;
        public GTextInput m_inputName;
        public PackageCommon.UI_ButtonSecondary m_btnEdit;
        public GTextField m_labelId;
        public GTextField m_valueId;
        public GTextField m_valueSource;
        public const string URL = "ui://unt4p8n2ulb01";

        public static UI_ComUnitBasic CreateInstance()
        {
            return (UI_ComUnitBasic)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_basicTitle = (GTextField)GetChildAt(1);
            m_labelName = (GTextField)GetChildAt(2);
            m_bgName = (GGraph)GetChildAt(3);
            m_inputName = (GTextInput)GetChildAt(4);
            m_btnEdit = (PackageCommon.UI_ButtonSecondary)GetChildAt(5);
            m_labelId = (GTextField)GetChildAt(6);
            m_valueId = (GTextField)GetChildAt(7);
            m_valueSource = (GTextField)GetChildAt(8);
        }
    }
}