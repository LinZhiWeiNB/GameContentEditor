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
            修改器 = 1,
            /// <summary>
            /// null
            /// <summary>
            当前值 = 2,
            /// <summary>
            /// null
            /// <summary>
            授予 = 3,
            /// <summary>
            /// null
            /// <summary>
            移除 = 4,
            /// <summary>
            /// null
            /// <summary>
            自定义 = 5,
            /// <summary>
            /// null
            /// <summary>
            项目 = 6,
            /// <summary>
            /// null
            /// <summary>
            标签 = 7,
        }

        public EcKind GetSelectedIndexEcKind()
        {
            return (EcKind)m_cKind.selectedIndex;
        }

        public GGraph m_card;
        public GTextField m_emptyHint;
        public GTextField m_labelKind;
        public PackageResource.UI_ComboValue m_comboKind;
        public GTextField m_labelAttribute;
        public PackageResource.UI_ComboValue m_comboAttribute;
        public GTextField m_labelChannel;
        public PackageResource.UI_ComboValue m_comboChannel;
        public GTextField m_labelValue;
        public GGraph m_bgValue;
        public GTextInput m_inputValue;
        public GTextField m_valueHint;
        public GTextField m_labelOrder;
        public GGraph m_bgOrder;
        public GTextInput m_inputOrder;
        public GTextField m_labelTag;
        public GTextField m_valueTag;
        public PackageCommon.UI_ButtonSecondary m_btnTag;
        public GTextField m_labelCustom;
        public GTextField m_valueCustom;
        public GTextField m_labelFormula;
        public GGraph m_bgFormula;
        public GTextInput m_inputFormula;
        public UI_ButtonTip m_btnFormulaSymbols;
        public PackageCommon.UI_ButtonSecondary m_btnFormulaAttribute;
        public PackageCommon.UI_ButtonSecondary m_btnFormulaTag;
        public PackageCommon.UI_ButtonSecondary m_btnFormulaElement;
        public PackageCommon.UI_ButtonSecondary m_btnFormulaBuff;
        public GTextField m_formulaHint;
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
            m_labelAttribute = (GTextField)GetChildAt(4);
            m_comboAttribute = (PackageResource.UI_ComboValue)GetChildAt(5);
            m_labelChannel = (GTextField)GetChildAt(6);
            m_comboChannel = (PackageResource.UI_ComboValue)GetChildAt(7);
            m_labelValue = (GTextField)GetChildAt(8);
            m_bgValue = (GGraph)GetChildAt(9);
            m_inputValue = (GTextInput)GetChildAt(10);
            m_valueHint = (GTextField)GetChildAt(11);
            m_labelOrder = (GTextField)GetChildAt(12);
            m_bgOrder = (GGraph)GetChildAt(13);
            m_inputOrder = (GTextInput)GetChildAt(14);
            m_labelTag = (GTextField)GetChildAt(15);
            m_valueTag = (GTextField)GetChildAt(16);
            m_btnTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(17);
            m_labelCustom = (GTextField)GetChildAt(18);
            m_valueCustom = (GTextField)GetChildAt(19);
            m_labelFormula = (GTextField)GetChildAt(20);
            m_bgFormula = (GGraph)GetChildAt(21);
            m_inputFormula = (GTextInput)GetChildAt(22);
            m_btnFormulaSymbols = (UI_ButtonTip)GetChildAt(23);
            m_btnFormulaAttribute = (PackageCommon.UI_ButtonSecondary)GetChildAt(24);
            m_btnFormulaTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(25);
            m_btnFormulaElement = (PackageCommon.UI_ButtonSecondary)GetChildAt(26);
            m_btnFormulaBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(27);
            m_formulaHint = (GTextField)GetChildAt(28);
        }
    }
}