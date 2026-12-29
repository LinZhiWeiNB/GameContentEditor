/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageBuff
{
    public partial class UI_ItemSpellLine : GComponent
    {
        public const string PackageName = "PackageBuff";
        public const string ResName = "ItemSpellLine";
        public GTextField m_title;
        public PackageCommon.UI_ButtonGhost m_btnRemove;
        public const string URL = "ui://buf4p8n2linr1";

        public static UI_ItemSpellLine CreateInstance()
        {
            return (UI_ItemSpellLine)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_title = (GTextField)GetChildAt(0);
            m_btnRemove = (PackageCommon.UI_ButtonGhost)GetChildAt(1);
        }
    }
}