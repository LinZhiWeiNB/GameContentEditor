/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_PanelBuffList : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "PanelBuffList";
        public Controller m_cDetail;

        public enum EcDetail
        {
            /// <summary>
            /// null
            /// <summary>
            未选中 = 0,
            /// <summary>
            /// null
            /// <summary>
            已选中 = 1,
        }

        public EcDetail GetSelectedIndexEcDetail()
        {
            return (EcDetail)m_cDetail.selectedIndex;
        }

        public Controller m_cOwn;

        public enum EcOwn
        {
            /// <summary>
            /// null
            /// <summary>
            显示 = 0,
            /// <summary>
            /// null
            /// <summary>
            隐藏 = 1,
        }

        public EcOwn GetSelectedIndexEcOwn()
        {
            return (EcOwn)m_cOwn.selectedIndex;
        }

        public GGraph m_bg;
        public GGraph m_listPane;
        public GGraph m_split;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GGraph m_bgSearch;
        public GTextInput m_search;
        public PackageCommon.UI_ButtonCheck m_toggleOthers;
        public GTextField m_ownSection;
        public GList m_buffs;
        public GTextField m_otherSection;
        public GList m_others;
        public GGroup m_otherSources;
        public PackageCommon.UI_ButtonPrimary m_btnAdd;
        public PackageCommon.UI_ButtonSecondary m_btnDelete;
        public PackageCommon.UI_ButtonSecondary m_btnCopy;
        public GTextField m_emptyHint;
        public GGraph m_cardDetail;
        public GTextField m_basicTitle;
        public PackageCommon.UI_ButtonSecondary m_btnEdit;
        public GTextField m_labelName;
        public GGraph m_bgName;
        public GTextInput m_inputName;
        public GTextField m_note;
        public GTextField m_labelId;
        public GTextField m_valueId;
        public GTextField m_labelSource;
        public GTextField m_valueSource;
        public GTextField m_labelPolicy;
        public GTextField m_valuePolicy;
        public GTextField m_labelIdentity;
        public GTextField m_valueIdentity;
        public GTextField m_labelStacks;
        public GTextField m_valueStacks;
        public GTextField m_labelOverflow;
        public GTextField m_valueOverflow;
        public GTextField m_labelMode;
        public GTextField m_valueMode;
        public GTextField m_labelRefresh;
        public GTextField m_valueRefresh;
        public GTextField m_labelPeriod;
        public GTextField m_valuePeriod;
        public GTextField m_labelDuration;
        public GTextField m_valueDuration;
        public GTextField m_labelExclusive;
        public GTextField m_valueExclusive;
        public GTextField m_labelRequire;
        public GTextField m_valueRequire;
        public GTextField m_labelImmunity;
        public GTextField m_valueImmunity;
        public GTextField m_labelGranted;
        public GTextField m_valueGranted;
        public GTextField m_labelEffects;
        public GTextField m_valueEffects;
        public GTextField m_labelTriggers;
        public GTextField m_valueTriggers;
        public GGroup m_detail;
        public const string URL = "ui://skl4p8n2pbf01";

        public static UI_PanelBuffList CreateInstance()
        {
            return (UI_PanelBuffList)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cDetail = GetControllerAt(0);
            m_cOwn = GetControllerAt(1);
            m_bg = (GGraph)GetChildAt(0);
            m_listPane = (GGraph)GetChildAt(1);
            m_split = (GGraph)GetChildAt(2);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(3);
            m_title = (GTextField)GetChildAt(4);
            m_bgSearch = (GGraph)GetChildAt(5);
            m_search = (GTextInput)GetChildAt(6);
            m_toggleOthers = (PackageCommon.UI_ButtonCheck)GetChildAt(7);
            m_ownSection = (GTextField)GetChildAt(8);
            m_buffs = (GList)GetChildAt(9);
            m_otherSection = (GTextField)GetChildAt(10);
            m_others = (GList)GetChildAt(11);
            m_otherSources = (GGroup)GetChildAt(12);
            m_btnAdd = (PackageCommon.UI_ButtonPrimary)GetChildAt(13);
            m_btnDelete = (PackageCommon.UI_ButtonSecondary)GetChildAt(14);
            m_btnCopy = (PackageCommon.UI_ButtonSecondary)GetChildAt(15);
            m_emptyHint = (GTextField)GetChildAt(16);
            m_cardDetail = (GGraph)GetChildAt(17);
            m_basicTitle = (GTextField)GetChildAt(18);
            m_btnEdit = (PackageCommon.UI_ButtonSecondary)GetChildAt(19);
            m_labelName = (GTextField)GetChildAt(20);
            m_bgName = (GGraph)GetChildAt(21);
            m_inputName = (GTextInput)GetChildAt(22);
            m_note = (GTextField)GetChildAt(23);
            m_labelId = (GTextField)GetChildAt(24);
            m_valueId = (GTextField)GetChildAt(25);
            m_labelSource = (GTextField)GetChildAt(26);
            m_valueSource = (GTextField)GetChildAt(27);
            m_labelPolicy = (GTextField)GetChildAt(28);
            m_valuePolicy = (GTextField)GetChildAt(29);
            m_labelIdentity = (GTextField)GetChildAt(30);
            m_valueIdentity = (GTextField)GetChildAt(31);
            m_labelStacks = (GTextField)GetChildAt(32);
            m_valueStacks = (GTextField)GetChildAt(33);
            m_labelOverflow = (GTextField)GetChildAt(34);
            m_valueOverflow = (GTextField)GetChildAt(35);
            m_labelMode = (GTextField)GetChildAt(36);
            m_valueMode = (GTextField)GetChildAt(37);
            m_labelRefresh = (GTextField)GetChildAt(38);
            m_valueRefresh = (GTextField)GetChildAt(39);
            m_labelPeriod = (GTextField)GetChildAt(40);
            m_valuePeriod = (GTextField)GetChildAt(41);
            m_labelDuration = (GTextField)GetChildAt(42);
            m_valueDuration = (GTextField)GetChildAt(43);
            m_labelExclusive = (GTextField)GetChildAt(44);
            m_valueExclusive = (GTextField)GetChildAt(45);
            m_labelRequire = (GTextField)GetChildAt(46);
            m_valueRequire = (GTextField)GetChildAt(47);
            m_labelImmunity = (GTextField)GetChildAt(48);
            m_valueImmunity = (GTextField)GetChildAt(49);
            m_labelGranted = (GTextField)GetChildAt(50);
            m_valueGranted = (GTextField)GetChildAt(51);
            m_labelEffects = (GTextField)GetChildAt(52);
            m_valueEffects = (GTextField)GetChildAt(53);
            m_labelTriggers = (GTextField)GetChildAt(54);
            m_valueTriggers = (GTextField)GetChildAt(55);
            m_detail = (GGroup)GetChildAt(56);
        }
    }
}