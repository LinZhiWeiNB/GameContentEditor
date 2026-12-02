/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffPolicy : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffPolicy";
        public Controller m_cInstant;

        public enum EcInstant
        {
            /// <summary>
            /// null
            /// <summary>
            否 = 0,
            /// <summary>
            /// null
            /// <summary>
            是 = 1,
        }

        public EcInstant GetSelectedIndexEcInstant()
        {
            return (EcInstant)m_cInstant.selectedIndex;
        }

        public GGraph m_cardStack;
        public GGraph m_cardTiming;
        public GGraph m_cardNote;
        public GTextField m_labelPolicy;
        public PackageResource.UI_ComboValue m_comboPolicy;
        public GTextField m_labelIdentity;
        public PackageResource.UI_ComboValue m_comboIdentity;
        public GTextField m_labelStacks;
        public GGraph m_bgStacks;
        public GTextInput m_inputStacks;
        public GTextField m_labelOverflow;
        public PackageResource.UI_ComboValue m_comboOverflow;
        public GTextField m_labelMode;
        public PackageResource.UI_ComboValue m_comboMode;
        public GTextField m_labelRefresh;
        public PackageResource.UI_ComboValue m_comboRefresh;
        public GTextField m_labelPeriod;
        public PackageResource.UI_ComboValue m_comboPeriod;
        public GGroup m_held;
        public GTextField m_note;
        public const string URL = "ui://skl4p8n2cbf01";

        public static UI_ComBuffPolicy CreateInstance()
        {
            return (UI_ComBuffPolicy)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cInstant = GetControllerAt(0);
            m_cardStack = (GGraph)GetChildAt(0);
            m_cardTiming = (GGraph)GetChildAt(1);
            m_cardNote = (GGraph)GetChildAt(2);
            m_labelPolicy = (GTextField)GetChildAt(3);
            m_comboPolicy = (PackageResource.UI_ComboValue)GetChildAt(4);
            m_labelIdentity = (GTextField)GetChildAt(5);
            m_comboIdentity = (PackageResource.UI_ComboValue)GetChildAt(6);
            m_labelStacks = (GTextField)GetChildAt(7);
            m_bgStacks = (GGraph)GetChildAt(8);
            m_inputStacks = (GTextInput)GetChildAt(9);
            m_labelOverflow = (GTextField)GetChildAt(10);
            m_comboOverflow = (PackageResource.UI_ComboValue)GetChildAt(11);
            m_labelMode = (GTextField)GetChildAt(12);
            m_comboMode = (PackageResource.UI_ComboValue)GetChildAt(13);
            m_labelRefresh = (GTextField)GetChildAt(14);
            m_comboRefresh = (PackageResource.UI_ComboValue)GetChildAt(15);
            m_labelPeriod = (GTextField)GetChildAt(16);
            m_comboPeriod = (PackageResource.UI_ComboValue)GetChildAt(17);
            m_held = (GGroup)GetChildAt(18);
            m_note = (GTextField)GetChildAt(19);
        }
    }
}