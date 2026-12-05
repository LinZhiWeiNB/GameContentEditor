/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageUnit
{
    public partial class UI_ComUnitDetail : GComponent
    {
        public const string PackageName = "PackageUnit";
        public const string ResName = "ComUnitDetail";
        public UI_ComUnitBasic m_basic;
        public UI_ComUnitSection m_preset;
        public UI_ComUnitSection m_values;
        public UI_ComUnitSection m_active;
        public UI_ComUnitSection m_passive;
        public UI_ComUnitSpine m_spine;
        public const string URL = "ui://unt4p8n2uld01";

        public static UI_ComUnitDetail CreateInstance()
        {
            return (UI_ComUnitDetail)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_basic = (UI_ComUnitBasic)GetChildAt(0);
            m_preset = (UI_ComUnitSection)GetChildAt(1);
            m_values = (UI_ComUnitSection)GetChildAt(2);
            m_active = (UI_ComUnitSection)GetChildAt(3);
            m_passive = (UI_ComUnitSection)GetChildAt(4);
            m_spine = (UI_ComUnitSpine)GetChildAt(5);
        }
    }
}