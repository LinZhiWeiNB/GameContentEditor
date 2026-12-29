/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComFunc : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComFunc";
        public Controller m_cSpine;

        public enum EcSpine
        {
            /// <summary>
            /// null
            /// <summary>
            关 = 0,
            /// <summary>
            /// null
            /// <summary>
            开 = 1,
        }

        public EcSpine GetSelectedIndexEcSpine()
        {
            return (EcSpine)m_cSpine.selectedIndex;
        }

        public GGraph m_funcPane;
        public GGraph m_cardUnit;
        public GGraph m_cardSkill;
        public GGraph m_cardSpine;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GTextField m_funcUnit;
        public GGraph m_bgUnit;
        public GTextField m_unitName;
        public PackageCommon.UI_ButtonSecondary m_btnSwitchUnit;
        public PackageCommon.UI_ButtonSecondary m_btnAddDummy;
        public PackageCommon.UI_ButtonCheck m_toggleLiveStep;
        public PackageCommon.UI_ButtonTip m_btnLiveStepTip;
        public GTextField m_funcSkill;
        public PackageCommon.UI_ButtonSecondary m_btnAddKey;
        public PackageCommon.UI_ButtonSecondary m_btnDeleteKey;
        public PackageCommon.UI_ButtonSecondary m_btnAddCooldown;
        public PackageCommon.UI_ButtonSecondary m_btnAdmission;
        public PackageCommon.UI_ButtonSecondary m_btnAddProjectile;
        public PackageCommon.UI_ButtonSecondary m_btnAddScan;
        public GTextField m_funcSpine;
        public PackageCommon.UI_ButtonSecondary m_btnAddClip;
        public PackageCommon.UI_ButtonSecondary m_btnAddGroup;
        public PackageCommon.UI_ButtonSecondary m_btnAddSkin;
        public GGroup m_spineBlock;
        public const string URL = "ui://skl4p8n2func01";

        public static UI_ComFunc CreateInstance()
        {
            return (UI_ComFunc)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cSpine = GetControllerAt(0);
            m_funcPane = (GGraph)GetChildAt(0);
            m_cardUnit = (GGraph)GetChildAt(1);
            m_cardSkill = (GGraph)GetChildAt(2);
            m_cardSpine = (GGraph)GetChildAt(3);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(4);
            m_title = (GTextField)GetChildAt(5);
            m_funcUnit = (GTextField)GetChildAt(6);
            m_bgUnit = (GGraph)GetChildAt(7);
            m_unitName = (GTextField)GetChildAt(8);
            m_btnSwitchUnit = (PackageCommon.UI_ButtonSecondary)GetChildAt(9);
            m_btnAddDummy = (PackageCommon.UI_ButtonSecondary)GetChildAt(10);
            m_toggleLiveStep = (PackageCommon.UI_ButtonCheck)GetChildAt(11);
            m_btnLiveStepTip = (PackageCommon.UI_ButtonTip)GetChildAt(12);
            m_funcSkill = (GTextField)GetChildAt(13);
            m_btnAddKey = (PackageCommon.UI_ButtonSecondary)GetChildAt(14);
            m_btnDeleteKey = (PackageCommon.UI_ButtonSecondary)GetChildAt(15);
            m_btnAddCooldown = (PackageCommon.UI_ButtonSecondary)GetChildAt(16);
            m_btnAdmission = (PackageCommon.UI_ButtonSecondary)GetChildAt(17);
            m_btnAddProjectile = (PackageCommon.UI_ButtonSecondary)GetChildAt(18);
            m_btnAddScan = (PackageCommon.UI_ButtonSecondary)GetChildAt(19);
            m_funcSpine = (GTextField)GetChildAt(20);
            m_btnAddClip = (PackageCommon.UI_ButtonSecondary)GetChildAt(21);
            m_btnAddGroup = (PackageCommon.UI_ButtonSecondary)GetChildAt(22);
            m_btnAddSkin = (PackageCommon.UI_ButtonSecondary)GetChildAt(23);
            m_spineBlock = (GGroup)GetChildAt(24);
        }
    }
}