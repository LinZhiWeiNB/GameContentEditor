/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComApplyInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComApplyInspect";
        public GGraph m_cardBuffs;
        public GTextField m_labelBuffs;
        public PackageCommon.UI_ButtonSecondary m_btnAddBuff;
        public GList m_buffs;
        public GTextField m_labelReadSlot;
        public GGraph m_bgReadSlot;
        public GTextInput m_inputReadSlot;
        public const string URL = "ui://skl4p8n2aply1";

        public static UI_ComApplyInspect CreateInstance()
        {
            return (UI_ComApplyInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardBuffs = (GGraph)GetChildAt(0);
            m_labelBuffs = (GTextField)GetChildAt(1);
            m_btnAddBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_buffs = (GList)GetChildAt(3);
            m_labelReadSlot = (GTextField)GetChildAt(4);
            m_bgReadSlot = (GGraph)GetChildAt(5);
            m_inputReadSlot = (GTextInput)GetChildAt(6);
        }
    }
}