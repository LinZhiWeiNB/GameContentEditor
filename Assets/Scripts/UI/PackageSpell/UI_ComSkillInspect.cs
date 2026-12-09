/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComSkillInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComSkillInspect";
        public GGraph m_cardTags;
        public GTextField m_labelTags;
        public PackageCommon.UI_ButtonSecondary m_btnAddTag;
        public PackageCommon.UI_ButtonCheck m_castLink;
        public UI_ButtonTip m_btnCastTip;
        public GTextField m_labelMatch;
        public PackageResource.UI_ComboValue m_comboMatch;
        public GList m_tags;
        public GGraph m_cardConditions;
        public UI_ItemFieldFormula m_ownerCondition;
        public UI_ItemFieldFormula m_condition;
        public GGraph m_cardBuffs;
        public GTextField m_labelBuffs;
        public PackageCommon.UI_ButtonSecondary m_btnAddBuff;
        public GList m_buffs;
        public GGraph m_cardShot;
        public GTextField m_labelShot;
        public PackageCommon.UI_ButtonSecondary m_btnPickShot;
        public GTextField m_valueShot;
        public GTextField m_labelShotMotion;
        public PackageCommon.UI_ButtonSecondary m_btnShotMotion;
        public GTextField m_labelShotSpeed;
        public GGraph m_bgShotSpeed;
        public GTextInput m_inputShotSpeed;
        public GTextField m_labelShotDistance;
        public GGraph m_bgShotDistance;
        public GTextInput m_inputShotDistance;
        public GTextField m_labelShotRadius0;
        public GTextField m_labelShotRadius1;
        public GGraph m_bgShotRadius0;
        public GGraph m_bgShotRadius1;
        public GTextInput m_inputShotRadius0;
        public GTextInput m_inputShotRadius1;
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
        public GGroup m_shot;
        public const string URL = "ui://skl4p8n2skin1";

        public static UI_ComSkillInspect CreateInstance()
        {
            return (UI_ComSkillInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardTags = (GGraph)GetChildAt(0);
            m_labelTags = (GTextField)GetChildAt(1);
            m_btnAddTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_castLink = (PackageCommon.UI_ButtonCheck)GetChildAt(3);
            m_btnCastTip = (UI_ButtonTip)GetChildAt(4);
            m_labelMatch = (GTextField)GetChildAt(5);
            m_comboMatch = (PackageResource.UI_ComboValue)GetChildAt(6);
            m_tags = (GList)GetChildAt(7);
            m_cardConditions = (GGraph)GetChildAt(8);
            m_ownerCondition = (UI_ItemFieldFormula)GetChildAt(9);
            m_condition = (UI_ItemFieldFormula)GetChildAt(10);
            m_cardBuffs = (GGraph)GetChildAt(11);
            m_labelBuffs = (GTextField)GetChildAt(12);
            m_btnAddBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(13);
            m_buffs = (GList)GetChildAt(14);
            m_cardShot = (GGraph)GetChildAt(15);
            m_labelShot = (GTextField)GetChildAt(16);
            m_btnPickShot = (PackageCommon.UI_ButtonSecondary)GetChildAt(17);
            m_valueShot = (GTextField)GetChildAt(18);
            m_labelShotMotion = (GTextField)GetChildAt(19);
            m_btnShotMotion = (PackageCommon.UI_ButtonSecondary)GetChildAt(20);
            m_labelShotSpeed = (GTextField)GetChildAt(21);
            m_bgShotSpeed = (GGraph)GetChildAt(22);
            m_inputShotSpeed = (GTextInput)GetChildAt(23);
            m_labelShotDistance = (GTextField)GetChildAt(24);
            m_bgShotDistance = (GGraph)GetChildAt(25);
            m_inputShotDistance = (GTextInput)GetChildAt(26);
            m_labelShotRadius0 = (GTextField)GetChildAt(27);
            m_labelShotRadius1 = (GTextField)GetChildAt(28);
            m_bgShotRadius0 = (GGraph)GetChildAt(29);
            m_bgShotRadius1 = (GGraph)GetChildAt(30);
            m_inputShotRadius0 = (GTextInput)GetChildAt(31);
            m_inputShotRadius1 = (GTextInput)GetChildAt(32);
            m_shotDestroy = (PackageCommon.UI_ButtonCheck)GetChildAt(33);
            m_shotDodge = (PackageCommon.UI_ButtonCheck)GetChildAt(34);
            m_labelShotOrigin = (GTextField)GetChildAt(35);
            m_bgShotX = (GGraph)GetChildAt(36);
            m_bgShotY = (GGraph)GetChildAt(37);
            m_bgShotZ = (GGraph)GetChildAt(38);
            m_inputShotX = (GTextInput)GetChildAt(39);
            m_inputShotY = (GTextInput)GetChildAt(40);
            m_inputShotZ = (GTextInput)GetChildAt(41);
            m_shotNote = (GTextField)GetChildAt(42);
            m_shot = (GGroup)GetChildAt(43);
        }
    }
}