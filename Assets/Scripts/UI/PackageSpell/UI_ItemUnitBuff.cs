/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ItemUnitBuff : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ItemUnitBuff";
        public GTextField m_title;
        public GTextField m_detail;
        public const string URL = "ui://skl4p8n2ubuf1";

        public static UI_ItemUnitBuff CreateInstance()
        {
            return (UI_ItemUnitBuff)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_detail = (GTextField)GetChildAt(1);
        }
    }
}