/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffExclusive : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffExclusive";
        public GGraph m_card;
        public GGraph m_cardNote;
        public GTextField m_labelGroup;
        public GTextField m_valueGroup;
        public PackageAtrribute.UI_ButtonSecondary m_btnPick;
        public PackageAtrribute.UI_ButtonSecondary m_btnClear;
        public GTextField m_labelPriority;
        public GGraph m_bgPriority;
        public GTextInput m_inputPriority;
        public GTextField m_note;
        public const string URL = "ui://skl4p8n2cbf03";

        public static UI_ComBuffExclusive CreateInstance()
        {
            return (UI_ComBuffExclusive)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_card = (GGraph)GetChildAt(0);
            m_cardNote = (GGraph)GetChildAt(1);
            m_labelGroup = (GTextField)GetChildAt(2);
            m_valueGroup = (GTextField)GetChildAt(3);
            m_btnPick = (PackageAtrribute.UI_ButtonSecondary)GetChildAt(4);
            m_btnClear = (PackageAtrribute.UI_ButtonSecondary)GetChildAt(5);
            m_labelPriority = (GTextField)GetChildAt(6);
            m_bgPriority = (GGraph)GetChildAt(7);
            m_inputPriority = (GTextInput)GetChildAt(8);
            m_note = (GTextField)GetChildAt(9);
        }
    }
}