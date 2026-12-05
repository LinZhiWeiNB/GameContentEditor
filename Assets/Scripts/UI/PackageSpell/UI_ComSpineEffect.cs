/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComSpineEffect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComSpineEffect";
        public Controller m_cEffect;

        public enum EcEffect
        {
            /// <summary>
            /// null
            /// <summary>
            更换群组 = 0,
            /// <summary>
            /// null
            /// <summary>
            更换皮肤 = 1,
        }

        public EcEffect GetSelectedIndexEcEffect()
        {
            return (EcEffect)m_cEffect.selectedIndex;
        }

        public GGraph m_cardGroup;
        public GTextField m_labelGroup;
        public GGraph m_bgGroup;
        public GTextInput m_inputGroup;
        public GGraph m_cardSkin;
        public GTextField m_labelPart;
        public GGraph m_bgPart;
        public GTextInput m_inputPart;
        public GTextField m_labelSkin;
        public GGraph m_bgSkin;
        public GTextInput m_inputSkin;
        public const string URL = "ui://skl4p8n2sfx01";

        public static UI_ComSpineEffect CreateInstance()
        {
            return (UI_ComSpineEffect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cEffect = GetControllerAt(0);
            m_cardGroup = (GGraph)GetChildAt(0);
            m_labelGroup = (GTextField)GetChildAt(1);
            m_bgGroup = (GGraph)GetChildAt(2);
            m_inputGroup = (GTextInput)GetChildAt(3);
            m_cardSkin = (GGraph)GetChildAt(4);
            m_labelPart = (GTextField)GetChildAt(5);
            m_bgPart = (GGraph)GetChildAt(6);
            m_inputPart = (GTextInput)GetChildAt(7);
            m_labelSkin = (GTextField)GetChildAt(8);
            m_bgSkin = (GGraph)GetChildAt(9);
            m_inputSkin = (GTextInput)GetChildAt(10);
        }
    }
}