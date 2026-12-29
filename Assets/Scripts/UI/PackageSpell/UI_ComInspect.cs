/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComInspect";
        public GGraph m_inspectPane;
        public GTextField m_inspectTitle;
        public GTextField m_inspectKind;
        public GGraph m_emptyCard;
        public GTextField m_inspectEmpty;
        public const string URL = "ui://skl4p8n2insp01";

        public static UI_ComInspect CreateInstance()
        {
            return (UI_ComInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_inspectPane = (GGraph)GetChildAt(0);
            m_inspectTitle = (GTextField)GetChildAt(1);
            m_inspectKind = (GTextField)GetChildAt(2);
            m_emptyCard = (GGraph)GetChildAt(3);
            m_inspectEmpty = (GTextField)GetChildAt(4);
        }
    }
}