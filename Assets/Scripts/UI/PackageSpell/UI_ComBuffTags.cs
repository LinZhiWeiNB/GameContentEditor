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

        public UI_ComBuffGate m_requirement;
        public UI_ComBuffGate m_immunity;
        public UI_ComBuffGrant m_granted;
        public const string URL = "ui://skl4p8n2cbf04";

        public static UI_ComBuffTags CreateInstance()
        {
            return (UI_ComBuffTags)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cInstant = GetControllerAt(0);
            m_requirement = (UI_ComBuffGate)GetChildAt(0);
            m_immunity = (UI_ComBuffGate)GetChildAt(1);
            m_granted = (UI_ComBuffGrant)GetChildAt(2);
        }
    }
}