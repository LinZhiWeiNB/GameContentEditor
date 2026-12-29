/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_PanelProjectileList : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "PanelProjectileList";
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

        public GGraph m_bg;
        public GGraph m_listPane;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GGraph m_bgSearch;
        public GTextInput m_search;
        public GList m_items;
        public PackageCommon.UI_ButtonPrimary m_btnAdd;
        public PackageCommon.UI_ButtonSecondary m_btnDelete;
        public PackageCommon.UI_ButtonSecondary m_btnEdit;
        public GTextField m_emptyHint;
        public GTextField m_labelId;
        public GTextField m_valueId;
        public GTextField m_labelName;
        public GGraph m_bgName;
        public GTextInput m_inputName;
        public GTextField m_labelRefs;
        public GTextField m_valueRefs;
        public GTextField m_note;
        public GGroup m_detail;
        public const string URL = "ui://prj4p8n2prj01";

        public static UI_PanelProjectileList CreateInstance()
        {
            return (UI_PanelProjectileList)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cDetail = GetControllerAt(0);
            m_bg = (GGraph)GetChildAt(0);
            m_listPane = (GGraph)GetChildAt(1);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(2);
            m_title = (GTextField)GetChildAt(3);
            m_bgSearch = (GGraph)GetChildAt(4);
            m_search = (GTextInput)GetChildAt(5);
            m_items = (GList)GetChildAt(6);
            m_btnAdd = (PackageCommon.UI_ButtonPrimary)GetChildAt(7);
            m_btnDelete = (PackageCommon.UI_ButtonSecondary)GetChildAt(8);
            m_btnEdit = (PackageCommon.UI_ButtonSecondary)GetChildAt(9);
            m_emptyHint = (GTextField)GetChildAt(10);
            m_labelId = (GTextField)GetChildAt(11);
            m_valueId = (GTextField)GetChildAt(12);
            m_labelName = (GTextField)GetChildAt(13);
            m_bgName = (GGraph)GetChildAt(14);
            m_inputName = (GTextInput)GetChildAt(15);
            m_labelRefs = (GTextField)GetChildAt(16);
            m_valueRefs = (GTextField)GetChildAt(17);
            m_note = (GTextField)GetChildAt(18);
            m_detail = (GGroup)GetChildAt(19);
        }
    }
}