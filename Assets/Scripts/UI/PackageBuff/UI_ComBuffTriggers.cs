/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageBuff
{
    public partial class UI_ComBuffTriggers : GComponent
    {
        public const string PackageName = "PackageBuff";
        public const string ResName = "ComBuffTriggers";
        public Controller m_cPick;

        public enum EcPick
        {
            /// <summary>
            /// null
            /// <summary>
            未选 = 0,
            /// <summary>
            /// null
            /// <summary>
            周期 = 1,
            /// <summary>
            /// null
            /// <summary>
            事件 = 2,
        }

        public EcPick GetSelectedIndexEcPick()
        {
            return (EcPick)m_cPick.selectedIndex;
        }

        public GGraph m_cardPeriodic;
        public GGraph m_cardSignal;
        public GGraph m_cardPeriodicFields;
        public GGraph m_cardSignalFields;
        public GGraph m_cardEffects;
        public GTextField m_labelPeriodic;
        public PackageCommon.UI_ButtonPrimary m_btnAddPeriodic;
        public PackageCommon.UI_ButtonSecondary m_btnRemovePeriodic;
        public GList m_periodics;
        public GTextField m_labelSignal;
        public PackageCommon.UI_ButtonPrimary m_btnAddSignal;
        public PackageCommon.UI_ButtonSecondary m_btnRemoveSignal;
        public GList m_signals;
        public GTextField m_emptyHint;
        public GTextField m_labelScope;
        public PackageCommon.UI_ComboValue m_comboScope;
        public GTextField m_labelIterator;
        public PackageCommon.UI_ComboValue m_comboIterator;
        public GTextField m_labelClock;
        public GGraph m_bgClock;
        public GTextInput m_inputClock;
        public PackageCommon.UI_ButtonSecondary m_btnPickClock;
        public GTextField m_labelInterval;
        public GGraph m_bgInterval;
        public GTextInput m_inputInterval;
        public PackageCommon.UI_ButtonCheck m_toggleOnCreate;
        public GGroup m_periodic;
        public GTextField m_labelSignalId;
        public GGraph m_bgSignal;
        public GTextInput m_inputSignal;
        public GTextField m_labelCooldown;
        public GGraph m_bgCooldown;
        public GTextInput m_inputCooldown;
        public GTextField m_labelQuery;
        public PackageCommon.UI_ComboValue m_comboQuery;
        public GTextField m_labelTags;
        public PackageCommon.UI_ButtonSecondary m_btnAddTag;
        public GList m_tags;
        public PackageShared.UI_ItemFieldFormula m_signalCondition;
        public GGroup m_signal;
        public GTextField m_labelEffects;
        public PackageCommon.UI_ButtonPrimary m_btnAddEffect;
        public PackageCommon.UI_ButtonSecondary m_btnRemoveEffect;
        public PackageCommon.UI_ButtonGhost m_btnRemoveTrigger;
        public GList m_triggerEffects;
        public UI_ComBuffEffectForm m_form;
        public GGroup m_effectPane;
        public const string URL = "ui://buf4p8n2cbf06";

        public static UI_ComBuffTriggers CreateInstance()
        {
            return (UI_ComBuffTriggers)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cPick = GetControllerAt(0);
            m_cardPeriodic = (GGraph)GetChildAt(0);
            m_cardSignal = (GGraph)GetChildAt(1);
            m_cardPeriodicFields = (GGraph)GetChildAt(2);
            m_cardSignalFields = (GGraph)GetChildAt(3);
            m_cardEffects = (GGraph)GetChildAt(4);
            m_labelPeriodic = (GTextField)GetChildAt(5);
            m_btnAddPeriodic = (PackageCommon.UI_ButtonPrimary)GetChildAt(6);
            m_btnRemovePeriodic = (PackageCommon.UI_ButtonSecondary)GetChildAt(7);
            m_periodics = (GList)GetChildAt(8);
            m_labelSignal = (GTextField)GetChildAt(9);
            m_btnAddSignal = (PackageCommon.UI_ButtonPrimary)GetChildAt(10);
            m_btnRemoveSignal = (PackageCommon.UI_ButtonSecondary)GetChildAt(11);
            m_signals = (GList)GetChildAt(12);
            m_emptyHint = (GTextField)GetChildAt(13);
            m_labelScope = (GTextField)GetChildAt(14);
            m_comboScope = (PackageCommon.UI_ComboValue)GetChildAt(15);
            m_labelIterator = (GTextField)GetChildAt(16);
            m_comboIterator = (PackageCommon.UI_ComboValue)GetChildAt(17);
            m_labelClock = (GTextField)GetChildAt(18);
            m_bgClock = (GGraph)GetChildAt(19);
            m_inputClock = (GTextInput)GetChildAt(20);
            m_btnPickClock = (PackageCommon.UI_ButtonSecondary)GetChildAt(21);
            m_labelInterval = (GTextField)GetChildAt(22);
            m_bgInterval = (GGraph)GetChildAt(23);
            m_inputInterval = (GTextInput)GetChildAt(24);
            m_toggleOnCreate = (PackageCommon.UI_ButtonCheck)GetChildAt(25);
            m_periodic = (GGroup)GetChildAt(26);
            m_labelSignalId = (GTextField)GetChildAt(27);
            m_bgSignal = (GGraph)GetChildAt(28);
            m_inputSignal = (GTextInput)GetChildAt(29);
            m_labelCooldown = (GTextField)GetChildAt(30);
            m_bgCooldown = (GGraph)GetChildAt(31);
            m_inputCooldown = (GTextInput)GetChildAt(32);
            m_labelQuery = (GTextField)GetChildAt(33);
            m_comboQuery = (PackageCommon.UI_ComboValue)GetChildAt(34);
            m_labelTags = (GTextField)GetChildAt(35);
            m_btnAddTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(36);
            m_tags = (GList)GetChildAt(37);
            m_signalCondition = (PackageShared.UI_ItemFieldFormula)GetChildAt(38);
            m_signal = (GGroup)GetChildAt(39);
            m_labelEffects = (GTextField)GetChildAt(40);
            m_btnAddEffect = (PackageCommon.UI_ButtonPrimary)GetChildAt(41);
            m_btnRemoveEffect = (PackageCommon.UI_ButtonSecondary)GetChildAt(42);
            m_btnRemoveTrigger = (PackageCommon.UI_ButtonGhost)GetChildAt(43);
            m_triggerEffects = (GList)GetChildAt(44);
            m_form = (UI_ComBuffEffectForm)GetChildAt(45);
            m_effectPane = (GGroup)GetChildAt(46);
        }
    }
}