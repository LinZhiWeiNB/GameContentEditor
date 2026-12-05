/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffGrant : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffGrant";
        public GGraph m_card;
        public GTextField m_title;
        public PackageCommon.UI_ButtonSecondary m_btnAdd;
        public GList m_tags;
        public const string URL = "ui://skl4p8n2cbf09";

        public static UI_ComBuffGrant CreateInstance()
        {
            return (UI_ComBuffGrant)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_card = (GGraph)GetChildAt(0);
            m_title = (GTextField)GetChildAt(1);
            m_btnAdd = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_tags = (GList)GetChildAt(3);
        }
    }
}