/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComHomingShotInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComHomingShotInspect";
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
        public GGraph m_cardBuffs;
        public GTextField m_labelBuffs;
        public PackageCommon.UI_ButtonSecondary m_btnAddBuff;
        public GList m_buffs;
        public GTextField m_labelReadSlot;
        public GGraph m_bgReadSlot;
        public GTextInput m_inputReadSlot;
        public GGraph m_cardShot;
        public GTextField m_labelShot;
        public PackageCommon.UI_ButtonSecondary m_btnPickShot;
        public GTextField m_valueShot;
        public GTextField m_labelShotMotion;
        public PackageCommon.UI_ButtonSecondary m_btnShotMotion;
        public GTextField m_labelShotSpeed;
        public GGraph m_bgShotSpeed;
        public GTextInput m_inputShotSpeed;
        public GTextField m_labelShotTrack;
        public GTextField m_labelShotTrackTime;
        public GGraph m_bgShotTrack;
        public GGraph m_bgShotTrackTime;
        public GTextInput m_inputShotTrack;
        public GTextInput m_inputShotTrackTime;
        public GTextField m_labelShotRadius0;
        public GGraph m_bgShotRadius0;
        public GTextInput m_inputShotRadius0;
        public PackageCommon.UI_ButtonCheck m_shotDestroy;
        public PackageCommon.UI_ButtonCheck m_shotDodge;
        public GTextField m_labelShotOrigin;
        public GGraph m_bgShotX;
        public GGraph m_bgShotY;
        public GGraph m_bgShotZ;
        public GTextInput m_inputShotX;
        public GTextInput m_inputShotY;
        public GTextInput m_inputShotZ;
        public GTextField m_shotNote;
        public const string URL = "ui://skl4p8n2shot2";

        public static UI_ComHomingShotInspect CreateInstance()
        {
            return (UI_ComHomingShotInspect)UIPackage.CreateObject(PackageName, ResName);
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
            m_cardBuffs = (GGraph)GetChildAt(10);
            m_labelBuffs = (GTextField)GetChildAt(11);
            m_btnAddBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(12);
            m_buffs = (GList)GetChildAt(13);
            m_labelReadSlot = (GTextField)GetChildAt(14);
            m_bgReadSlot = (GGraph)GetChildAt(15);
            m_inputReadSlot = (GTextInput)GetChildAt(16);
            m_cardShot = (GGraph)GetChildAt(17);
            m_labelShot = (GTextField)GetChildAt(18);
            m_btnPickShot = (PackageCommon.UI_ButtonSecondary)GetChildAt(19);
            m_valueShot = (GTextField)GetChildAt(20);
            m_labelShotMotion = (GTextField)GetChildAt(21);
            m_btnShotMotion = (PackageCommon.UI_ButtonSecondary)GetChildAt(22);
            m_labelShotSpeed = (GTextField)GetChildAt(23);
            m_bgShotSpeed = (GGraph)GetChildAt(24);
            m_inputShotSpeed = (GTextInput)GetChildAt(25);
            m_labelShotTrack = (GTextField)GetChildAt(26);
            m_labelShotTrackTime = (GTextField)GetChildAt(27);
            m_bgShotTrack = (GGraph)GetChildAt(28);
            m_bgShotTrackTime = (GGraph)GetChildAt(29);
            m_inputShotTrack = (GTextInput)GetChildAt(30);
            m_inputShotTrackTime = (GTextInput)GetChildAt(31);
            m_labelShotRadius0 = (GTextField)GetChildAt(32);
            m_bgShotRadius0 = (GGraph)GetChildAt(33);
            m_inputShotRadius0 = (GTextInput)GetChildAt(34);
            m_shotDestroy = (PackageCommon.UI_ButtonCheck)GetChildAt(35);
            m_shotDodge = (PackageCommon.UI_ButtonCheck)GetChildAt(36);
            m_labelShotOrigin = (GTextField)GetChildAt(37);
            m_bgShotX = (GGraph)GetChildAt(38);
            m_bgShotY = (GGraph)GetChildAt(39);
            m_bgShotZ = (GGraph)GetChildAt(40);
            m_inputShotX = (GTextInput)GetChildAt(41);
            m_inputShotY = (GTextInput)GetChildAt(42);
            m_inputShotZ = (GTextInput)GetChildAt(43);
            m_shotNote = (GTextField)GetChildAt(44);
        }
    }
}