/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageBuff
{
    public partial class UI_ComBuffGate : GComponent
    {
        public const string PackageName = "PackageBuff";
        public const string ResName = "ComBuffGate";
        public GGraph m_card;
        public GTextField m_title;
        public PackageCommon.UI_ButtonSecondary m_btnAdd;
        public PackageCommon.UI_ComboValue m_combo;
        public GList m_tags;
        public PackageShared.UI_ItemFieldFormula m_formula;
        public const string URL = "ui://buf4p8n2cbf08";

        public static UI_ComBuffGate CreateInstance()
        {
            return (UI_ComBuffGate)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_card = (GGraph)GetChildAt(0);
            m_title = (GTextField)GetChildAt(1);
            m_btnAdd = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_combo = (PackageCommon.UI_ComboValue)GetChildAt(3);
            m_tags = (GList)GetChildAt(4);
            m_formula = (PackageShared.UI_ItemFieldFormula)GetChildAt(5);
        }
    }
}