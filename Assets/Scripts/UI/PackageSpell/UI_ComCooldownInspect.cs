/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComCooldownInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComCooldownInspect";
        public GGraph m_cardCooldown;
        public PackageShared.UI_ItemFieldFormula m_cooldownFormula;
        public PackageCommon.UI_ButtonSecondary m_btnCooldownClock;
        public PackageCommon.UI_ComboValue m_comboClock;
        public GGraph m_cardBuffs;
        public GTextField m_labelBuffs;
        public PackageCommon.UI_ButtonSecondary m_btnAddBuff;
        public GList m_buffs;
        public GTextField m_labelReadSlot;
        public GGraph m_bgReadSlot;
        public GTextInput m_inputReadSlot;
        public const string URL = "ui://skl4p8n2cool1";

        public static UI_ComCooldownInspect CreateInstance()
        {
            return (UI_ComCooldownInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardCooldown = (GGraph)GetChildAt(0);
            m_cooldownFormula = (PackageShared.UI_ItemFieldFormula)GetChildAt(1);
            m_btnCooldownClock = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_comboClock = (PackageCommon.UI_ComboValue)GetChildAt(3);
            m_cardBuffs = (GGraph)GetChildAt(4);
            m_labelBuffs = (GTextField)GetChildAt(5);
            m_btnAddBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(6);
            m_buffs = (GList)GetChildAt(7);
            m_labelReadSlot = (GTextField)GetChildAt(8);
            m_bgReadSlot = (GGraph)GetChildAt(9);
            m_inputReadSlot = (GTextInput)GetChildAt(10);
        }
    }
}