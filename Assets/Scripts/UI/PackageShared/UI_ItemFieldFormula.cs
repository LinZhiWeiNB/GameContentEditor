/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageShared
{
    public partial class UI_ItemFieldFormula : GComponent
    {
        public const string PackageName = "PackageShared";
        public const string ResName = "ItemFieldFormula";
        public GTextField m_title;
        public GGraph m_bg;
        public GTextInput m_input;
        public PackageCommon.UI_ButtonTip m_btnSymbols;
        public PackageCommon.UI_ButtonSecondary m_btnAttribute;
        public PackageCommon.UI_ButtonSecondary m_btnTag;
        public PackageCommon.UI_ButtonSecondary m_btnBuff;
        public PackageCommon.UI_ButtonSecondary m_btnElement;
        public GTextField m_hint;
        public const string URL = "ui://shr4p8n2fld05";

        public static UI_ItemFieldFormula CreateInstance()
        {
            return (UI_ItemFieldFormula)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_bg = (GGraph)GetChildAt(1);
            m_input = (GTextInput)GetChildAt(2);
            m_btnSymbols = (PackageCommon.UI_ButtonTip)GetChildAt(3);
            m_btnAttribute = (PackageCommon.UI_ButtonSecondary)GetChildAt(4);
            m_btnTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(5);
            m_btnBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(6);
            m_btnElement = (PackageCommon.UI_ButtonSecondary)GetChildAt(7);
            m_hint = (GTextField)GetChildAt(8);
        }
    }
}