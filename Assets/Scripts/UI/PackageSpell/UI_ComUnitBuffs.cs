/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComUnitBuffs : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComUnitBuffs";
        public GGraph m_cardBuffs;
        public GTextField m_labelBuffs;
        public GTextField m_buffEmpty;
        public GList m_buffs;
        public const string URL = "ui://skl4p8n2utb02";

        public static UI_ComUnitBuffs CreateInstance()
        {
            return (UI_ComUnitBuffs)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardBuffs = (GGraph)GetChildAt(0);
            m_labelBuffs = (GTextField)GetChildAt(1);
            m_buffEmpty = (GTextField)GetChildAt(2);
            m_buffs = (GList)GetChildAt(3);
        }
    }
}