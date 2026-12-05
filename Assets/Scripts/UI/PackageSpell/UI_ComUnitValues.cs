/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComUnitValues : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComUnitValues";
        public GGraph m_cardValues;
        public GTextField m_labelPreset;
        public PackageCommon.UI_ButtonSecondary m_btnPreset;
        public GTextField m_valueEmpty;
        public GList m_values;
        public GTextField m_report;
        public const string URL = "ui://skl4p8n2utb03";

        public static UI_ComUnitValues CreateInstance()
        {
            return (UI_ComUnitValues)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardValues = (GGraph)GetChildAt(0);
            m_labelPreset = (GTextField)GetChildAt(1);
            m_btnPreset = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_valueEmpty = (GTextField)GetChildAt(3);
            m_values = (GList)GetChildAt(4);
            m_report = (GTextField)GetChildAt(5);
        }
    }
}