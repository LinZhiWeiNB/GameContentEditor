/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_PanelBuffEffects : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "PanelBuffEffects";
        public GGraph m_bg;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GTextField m_message;
        public GGraph m_cardList;
        public GList m_list;
        public GTextField m_hint;
        public PackageCommon.UI_ButtonPrimary m_btnImport;
        public PackageCommon.UI_ButtonSecondary m_btnDelete;
        public const string URL = "ui://mov3ykknbfx01";

        public static UI_PanelBuffEffects CreateInstance()
        {
            return (UI_PanelBuffEffects)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(1);
            m_title = (GTextField)GetChildAt(2);
            m_message = (GTextField)GetChildAt(3);
            m_cardList = (GGraph)GetChildAt(4);
            m_list = (GList)GetChildAt(5);
            m_hint = (GTextField)GetChildAt(6);
            m_btnImport = (PackageCommon.UI_ButtonPrimary)GetChildAt(7);
            m_btnDelete = (PackageCommon.UI_ButtonSecondary)GetChildAt(8);
        }
    }
}