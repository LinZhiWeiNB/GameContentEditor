/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffDuration : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffDuration";
        public GGraph m_card;
        public GGraph m_cardNote;
        public GTextField m_labelSteps;
        public GGraph m_bgSteps;
        public GTextInput m_inputSteps;
        public GTextField m_labelScope;
        public PackageResource.UI_ComboValue m_comboScope;
        public GGraph m_bgClock;
        public GTextInput m_inputClock;
        public PackageCommon.UI_ButtonSecondary m_btnPickClock;
        public GTextField m_labelIterator;
        public PackageResource.UI_ComboValue m_comboIterator;
        public GTextField m_labelClock;
        public GTextField m_note;
        public const string URL = "ui://skl4p8n2cbf02";

        public static UI_ComBuffDuration CreateInstance()
        {
            return (UI_ComBuffDuration)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_card = (GGraph)GetChildAt(0);
            m_cardNote = (GGraph)GetChildAt(1);
            m_labelSteps = (GTextField)GetChildAt(2);
            m_bgSteps = (GGraph)GetChildAt(3);
            m_inputSteps = (GTextInput)GetChildAt(4);
            m_labelScope = (GTextField)GetChildAt(5);
            m_comboScope = (PackageResource.UI_ComboValue)GetChildAt(6);
            m_bgClock = (GGraph)GetChildAt(7);
            m_inputClock = (GTextInput)GetChildAt(8);
            m_btnPickClock = (PackageCommon.UI_ButtonSecondary)GetChildAt(9);
            m_labelIterator = (GTextField)GetChildAt(10);
            m_comboIterator = (PackageResource.UI_ComboValue)GetChildAt(11);
            m_labelClock = (GTextField)GetChildAt(12);
            m_note = (GTextField)GetChildAt(13);
        }
    }
}