/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffEffectForm : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffEffectForm";
        public Controller m_cKind;

        public enum EcKind
        {
            /// <summary>
            /// null
            /// <summary>
            未选 = 0,
            /// <summary>
            /// null
            /// <summary>
            已选 = 1,
        }

        public EcKind GetSelectedIndexEcKind()
        {
            return (EcKind)m_cKind.selectedIndex;
        }

        public GGraph m_card;
        public GTextField m_emptyHint;
        public GTextField m_labelKind;
        public PackageResource.UI_ComboValue m_comboKind;
        public GList m_fields;
        public const string URL = "ui://skl4p8n2cbf07";

        public static UI_ComBuffEffectForm CreateInstance()
        {
            return (UI_ComBuffEffectForm)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cKind = GetControllerAt(0);
            m_card = (GGraph)GetChildAt(0);
            m_emptyHint = (GTextField)GetChildAt(1);
            m_labelKind = (GTextField)GetChildAt(2);
            m_comboKind = (PackageResource.UI_ComboValue)GetChildAt(3);
            m_fields = (GList)GetChildAt(4);
        }
    }
}