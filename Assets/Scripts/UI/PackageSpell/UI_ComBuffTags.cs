/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffTags : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffTags";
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

        public GGraph m_cardRequirement;
        public GGraph m_cardRequired;
        public GGraph m_cardImmunity;
        public GGraph m_cardGranted;
        public GGraph m_cardNote;
        public GTextField m_labelRequirement;
        public PackageResource.UI_ComboValue m_comboRequirement;
        public GTextField m_labelRequired;
        public PackageCommon.UI_ButtonSecondary m_btnAddRequired;
        public GList m_listRequired;
        public GTextField m_labelImmunity;
        public PackageCommon.UI_ButtonSecondary m_btnAddImmunity;
        public GList m_listImmunity;
        public GTextField m_labelGranted;
        public PackageCommon.UI_ButtonSecondary m_btnAddGranted;
        public GList m_listGranted;
        public GGroup m_granted;
        public GTextField m_note;
        public const string URL = "ui://skl4p8n2cbf04";

        public static UI_ComBuffTags CreateInstance()
        {
            return (UI_ComBuffTags)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cInstant = GetControllerAt(0);
            m_cardRequirement = (GGraph)GetChildAt(0);
            m_cardRequired = (GGraph)GetChildAt(1);
            m_cardImmunity = (GGraph)GetChildAt(2);
            m_cardGranted = (GGraph)GetChildAt(3);
            m_cardNote = (GGraph)GetChildAt(4);
            m_labelRequirement = (GTextField)GetChildAt(5);
            m_comboRequirement = (PackageResource.UI_ComboValue)GetChildAt(6);
            m_labelRequired = (GTextField)GetChildAt(7);
            m_btnAddRequired = (PackageCommon.UI_ButtonSecondary)GetChildAt(8);
            m_listRequired = (GList)GetChildAt(9);
            m_labelImmunity = (GTextField)GetChildAt(10);
            m_btnAddImmunity = (PackageCommon.UI_ButtonSecondary)GetChildAt(11);
            m_listImmunity = (GList)GetChildAt(12);
            m_labelGranted = (GTextField)GetChildAt(13);
            m_btnAddGranted = (PackageCommon.UI_ButtonSecondary)GetChildAt(14);
            m_listGranted = (GList)GetChildAt(15);
            m_granted = (GGroup)GetChildAt(16);
            m_note = (GTextField)GetChildAt(17);
        }
    }
}