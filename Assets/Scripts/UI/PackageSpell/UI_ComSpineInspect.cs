/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComSpineInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComSpineInspect";
        public Controller m_cSpineEnd;

        public enum EcSpineEnd
        {
            /// <summary>
            /// null
            /// <summary>
            暂停 = 0,
            /// <summary>
            /// null
            /// <summary>
            无限循环 = 1,
        }

        public EcSpineEnd GetSelectedIndexEcSpineEnd()
        {
            return (EcSpineEnd)m_cSpineEnd.selectedIndex;
        }

        public Controller m_cClipName;

        public enum EcClipName
        {
            /// <summary>
            /// null
            /// <summary>
            动画名 = 0,
            /// <summary>
            /// null
            /// <summary>
            触发器名 = 1,
        }

        public EcClipName GetSelectedIndexEcClipName()
        {
            return (EcClipName)m_cClipName.selectedIndex;
        }

        public Controller m_cPauseAt;

        public enum EcPauseAt
        {
            /// <summary>
            /// null
            /// <summary>
            首帧 = 0,
            /// <summary>
            /// null
            /// <summary>
            末帧 = 1,
        }

        public EcPauseAt GetSelectedIndexEcPauseAt()
        {
            return (EcPauseAt)m_cPauseAt.selectedIndex;
        }

        public GGraph m_cardClip;
        public GTextField m_labelClip;
        public PackageCommon.UI_ButtonRadio m_clipByName;
        public PackageCommon.UI_ButtonRadio m_clipByTrigger;
        public GGroup m_clipNameGroup;
        public GTextField m_labelAnim;
        public GTextField m_labelTrigger;
        public GGraph m_cardSpeed;
        public GTextField m_labelSpeed;
        public GGraph m_bgSpeed;
        public GTextInput m_inputSpeed;
        public GGraph m_cardEnd;
        public GTextField m_labelEnd;
        public PackageCommon.UI_ButtonRadio m_endPause;
        public PackageCommon.UI_ButtonRadio m_endLoop;
        public GGroup m_endGroup;
        public PackageCommon.UI_ButtonRadio m_pauseFirst;
        public PackageCommon.UI_ButtonRadio m_pauseLast;
        public GGroup m_pauseAt;
        public PackageCommon.UI_ButtonCheck m_pingpong;
        public PackageCommon.UI_ComboValue m_comboAnim;
        public PackageCommon.UI_ComboValue m_comboTrigger;
        public const string URL = "ui://skl4p8n2spin1";

        public static UI_ComSpineInspect CreateInstance()
        {
            return (UI_ComSpineInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cSpineEnd = GetControllerAt(0);
            m_cClipName = GetControllerAt(1);
            m_cPauseAt = GetControllerAt(2);
            m_cardClip = (GGraph)GetChildAt(0);
            m_labelClip = (GTextField)GetChildAt(1);
            m_clipByName = (PackageCommon.UI_ButtonRadio)GetChildAt(2);
            m_clipByTrigger = (PackageCommon.UI_ButtonRadio)GetChildAt(3);
            m_clipNameGroup = (GGroup)GetChildAt(4);
            m_labelAnim = (GTextField)GetChildAt(5);
            m_labelTrigger = (GTextField)GetChildAt(6);
            m_cardSpeed = (GGraph)GetChildAt(7);
            m_labelSpeed = (GTextField)GetChildAt(8);
            m_bgSpeed = (GGraph)GetChildAt(9);
            m_inputSpeed = (GTextInput)GetChildAt(10);
            m_cardEnd = (GGraph)GetChildAt(11);
            m_labelEnd = (GTextField)GetChildAt(12);
            m_endPause = (PackageCommon.UI_ButtonRadio)GetChildAt(13);
            m_endLoop = (PackageCommon.UI_ButtonRadio)GetChildAt(14);
            m_endGroup = (GGroup)GetChildAt(15);
            m_pauseFirst = (PackageCommon.UI_ButtonRadio)GetChildAt(16);
            m_pauseLast = (PackageCommon.UI_ButtonRadio)GetChildAt(17);
            m_pauseAt = (GGroup)GetChildAt(18);
            m_pingpong = (PackageCommon.UI_ButtonCheck)GetChildAt(19);
            m_comboAnim = (PackageCommon.UI_ComboValue)GetChildAt(20);
            m_comboTrigger = (PackageCommon.UI_ComboValue)GetChildAt(21);
        }
    }
}