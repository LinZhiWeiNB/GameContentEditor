/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageUnit
{
    public partial class UI_PanelUnitList : GComponent
    {
        public const string PackageName = "PackageUnit";
        public const string ResName = "PanelUnitList";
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

        public GGraph m_bg;
        public GGraph m_listPane;
        public GGraph m_split;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GGraph m_bgSearch;
        public GTextInput m_search;
        public GList m_units;
        public PackageCommon.UI_ButtonPrimary m_btnAdd;
        public PackageCommon.UI_ButtonSecondary m_btnDelete;
        public PackageCommon.UI_ButtonSecondary m_btnCopy;
        public GTextField m_emptyHint;
        public UI_ComUnitDetail m_detail;
        public const string URL = "ui://unt4p8n2mnu01";

        public static UI_PanelUnitList CreateInstance()
        {
            return (UI_PanelUnitList)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cDetail = GetControllerAt(0);
            m_cSpine = GetControllerAt(1);
            m_bg = (GGraph)GetChildAt(0);
            m_listPane = (GGraph)GetChildAt(1);
            m_split = (GGraph)GetChildAt(2);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(3);
            m_title = (GTextField)GetChildAt(4);
            m_bgSearch = (GGraph)GetChildAt(5);
            m_search = (GTextInput)GetChildAt(6);
            m_units = (GList)GetChildAt(7);
            m_btnAdd = (PackageCommon.UI_ButtonPrimary)GetChildAt(8);
            m_btnDelete = (PackageCommon.UI_ButtonSecondary)GetChildAt(9);
            m_btnCopy = (PackageCommon.UI_ButtonSecondary)GetChildAt(10);
            m_emptyHint = (GTextField)GetChildAt(11);
            m_detail = (UI_ComUnitDetail)GetChildAt(12);
        }
    }
}