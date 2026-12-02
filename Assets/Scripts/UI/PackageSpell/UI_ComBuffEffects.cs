/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComBuffEffects : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComBuffEffects";
        public Controller m_cPhase;

        public enum EcPhase
        {
            /// <summary>
            /// null
            /// <summary>
            创建 = 0,
            /// <summary>
            /// null
            /// <summary>
            更新 = 1,
            /// <summary>
            /// null
            /// <summary>
            结束 = 2,
        }

        public EcPhase GetSelectedIndexEcPhase()
        {
            return (EcPhase)m_cPhase.selectedIndex;
        }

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

        public GGraph m_cardList;
        public PackageCommon.UI_ButtonPill m_tabCreate;
        public PackageCommon.UI_ButtonPill m_tabUpdate;
        public PackageCommon.UI_ButtonPill m_tabRemove;
        public PackageCommon.UI_ButtonPrimary m_btnAdd;
        public PackageCommon.UI_ButtonSecondary m_btnRemove;
        public GList m_effects;
        public UI_ComBuffEffectForm m_form;
        public GTextField m_note;
        public const string URL = "ui://skl4p8n2cbf05";

        public static UI_ComBuffEffects CreateInstance()
        {
            return (UI_ComBuffEffects)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cPhase = GetControllerAt(0);
            m_cInstant = GetControllerAt(1);
            m_cardList = (GGraph)GetChildAt(0);
            m_tabCreate = (PackageCommon.UI_ButtonPill)GetChildAt(1);
            m_tabUpdate = (PackageCommon.UI_ButtonPill)GetChildAt(2);
            m_tabRemove = (PackageCommon.UI_ButtonPill)GetChildAt(3);
            m_btnAdd = (PackageCommon.UI_ButtonPrimary)GetChildAt(4);
            m_btnRemove = (PackageCommon.UI_ButtonSecondary)GetChildAt(5);
            m_effects = (GList)GetChildAt(6);
            m_form = (UI_ComBuffEffectForm)GetChildAt(7);
            m_note = (GTextField)GetChildAt(8);
        }
    }
}