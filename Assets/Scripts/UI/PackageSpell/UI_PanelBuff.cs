/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_PanelBuff : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "PanelBuff";
        public Controller m_cSection;

        public enum EcSection
        {
            /// <summary>
            /// null
            /// <summary>
            策略 = 0,
            /// <summary>
            /// null
            /// <summary>
            时长 = 1,
            /// <summary>
            /// null
            /// <summary>
            互斥 = 2,
            /// <summary>
            /// null
            /// <summary>
            标签 = 3,
            /// <summary>
            /// null
            /// <summary>
            效果 = 4,
            /// <summary>
            /// null
            /// <summary>
            触发 = 5,
        }

        public EcSection GetSelectedIndexEcSection()
        {
            return (EcSection)m_cSection.selectedIndex;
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

        public GGraph m_bg;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public PackageCommon.UI_ButtonPill m_tabPolicy;
        public PackageCommon.UI_ButtonPill m_tabDuration;
        public PackageCommon.UI_ButtonPill m_tabExclusive;
        public PackageCommon.UI_ButtonPill m_tabTags;
        public PackageCommon.UI_ButtonPill m_tabEffects;
        public PackageCommon.UI_ButtonPill m_tabTriggers;
        public UI_ComBuffPolicy m_policy;
        public UI_ComBuffDuration m_duration;
        public UI_ComBuffExclusive m_exclusive;
        public UI_ComBuffTags m_tags;
        public UI_ComBuffEffects m_effects;
        public UI_ComBuffTriggers m_triggers;
        public const string URL = "ui://skl4p8n2pbf02";

        public static UI_PanelBuff CreateInstance()
        {
            return (UI_PanelBuff)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cSection = GetControllerAt(0);
            m_cInstant = GetControllerAt(1);
            m_bg = (GGraph)GetChildAt(0);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(1);
            m_title = (GTextField)GetChildAt(2);
            m_tabPolicy = (PackageCommon.UI_ButtonPill)GetChildAt(3);
            m_tabDuration = (PackageCommon.UI_ButtonPill)GetChildAt(4);
            m_tabExclusive = (PackageCommon.UI_ButtonPill)GetChildAt(5);
            m_tabTags = (PackageCommon.UI_ButtonPill)GetChildAt(6);
            m_tabEffects = (PackageCommon.UI_ButtonPill)GetChildAt(7);
            m_tabTriggers = (PackageCommon.UI_ButtonPill)GetChildAt(8);
            m_policy = (UI_ComBuffPolicy)GetChildAt(9);
            m_duration = (UI_ComBuffDuration)GetChildAt(10);
            m_exclusive = (UI_ComBuffExclusive)GetChildAt(11);
            m_tags = (UI_ComBuffTags)GetChildAt(12);
            m_effects = (UI_ComBuffEffects)GetChildAt(13);
            m_triggers = (UI_ComBuffTriggers)GetChildAt(14);
        }
    }
}