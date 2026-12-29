/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComScanInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComScanInspect";
        public GGraph m_cardTags;
        public GTextField m_labelTags;
        public PackageCommon.UI_ButtonSecondary m_btnAddTag;
        public PackageCommon.UI_ButtonCheck m_castLink;
        public PackageCommon.UI_ButtonTip m_btnCastTip;
        public GTextField m_labelMatch;
        public PackageCommon.UI_ComboValue m_comboMatch;
        public GList m_tags;
        public GGraph m_cardConditions;
        public PackageShared.UI_ItemFieldFormula m_condition;
        public GGraph m_cardScan;
        public GTextField m_labelWriteSlot;
        public GGraph m_bgWriteSlot;
        public GTextInput m_inputWriteSlot;
        public GTextField m_labelScanMode;
        public PackageCommon.UI_ComboValue m_comboScanMode;
        public GTextField m_labelCenterSlot;
        public GGraph m_bgCenterSlot;
        public GTextInput m_inputCenterSlot;
        public GTextField m_labelScanRadius;
        public GTextField m_labelScanAngle;
        public GTextField m_labelScanDist;
        public GGraph m_bgScanRadius;
        public GGraph m_bgScanAngle;
        public GGraph m_bgScanDist;
        public GTextInput m_inputScanRadius;
        public GTextInput m_inputScanAngle;
        public GTextInput m_inputScanDist;
        public GTextField m_labelWriteMode;
        public PackageCommon.UI_ComboValue m_comboWriteMode;
        public PackageCommon.UI_ButtonCheck m_scanInterrupt;
        public const string URL = "ui://skl4p8n2scan1";

        public static UI_ComScanInspect CreateInstance()
        {
            return (UI_ComScanInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardTags = (GGraph)GetChildAt(0);
            m_labelTags = (GTextField)GetChildAt(1);
            m_btnAddTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_castLink = (PackageCommon.UI_ButtonCheck)GetChildAt(3);
            m_btnCastTip = (PackageCommon.UI_ButtonTip)GetChildAt(4);
            m_labelMatch = (GTextField)GetChildAt(5);
            m_comboMatch = (PackageCommon.UI_ComboValue)GetChildAt(6);
            m_tags = (GList)GetChildAt(7);
            m_cardConditions = (GGraph)GetChildAt(8);
            m_condition = (PackageShared.UI_ItemFieldFormula)GetChildAt(9);
            m_cardScan = (GGraph)GetChildAt(10);
            m_labelWriteSlot = (GTextField)GetChildAt(11);
            m_bgWriteSlot = (GGraph)GetChildAt(12);
            m_inputWriteSlot = (GTextInput)GetChildAt(13);
            m_labelScanMode = (GTextField)GetChildAt(14);
            m_comboScanMode = (PackageCommon.UI_ComboValue)GetChildAt(15);
            m_labelCenterSlot = (GTextField)GetChildAt(16);
            m_bgCenterSlot = (GGraph)GetChildAt(17);
            m_inputCenterSlot = (GTextInput)GetChildAt(18);
            m_labelScanRadius = (GTextField)GetChildAt(19);
            m_labelScanAngle = (GTextField)GetChildAt(20);
            m_labelScanDist = (GTextField)GetChildAt(21);
            m_bgScanRadius = (GGraph)GetChildAt(22);
            m_bgScanAngle = (GGraph)GetChildAt(23);
            m_bgScanDist = (GGraph)GetChildAt(24);
            m_inputScanRadius = (GTextInput)GetChildAt(25);
            m_inputScanAngle = (GTextInput)GetChildAt(26);
            m_inputScanDist = (GTextInput)GetChildAt(27);
            m_labelWriteMode = (GTextField)GetChildAt(28);
            m_comboWriteMode = (PackageCommon.UI_ComboValue)GetChildAt(29);
            m_scanInterrupt = (PackageCommon.UI_ButtonCheck)GetChildAt(30);
        }
    }
}