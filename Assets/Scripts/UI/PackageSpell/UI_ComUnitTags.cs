/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComUnitTags : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComUnitTags";
        public GGraph m_cardTags;
        public GTextField m_labelTags;
        public PackageCommon.UI_ButtonSecondary m_btnAddTag;
        public GTextField m_empty;
        public GList m_tags;
        public const string URL = "ui://skl4p8n2utb01";

        public static UI_ComUnitTags CreateInstance()
        {
            return (UI_ComUnitTags)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardTags = (GGraph)GetChildAt(0);
            m_labelTags = (GTextField)GetChildAt(1);
            m_btnAddTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(2);
            m_empty = (GTextField)GetChildAt(3);
            m_tags = (GList)GetChildAt(4);
        }
    }
}