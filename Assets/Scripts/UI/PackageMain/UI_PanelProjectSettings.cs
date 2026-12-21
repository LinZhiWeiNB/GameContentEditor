/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_PanelProjectSettings : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "PanelProjectSettings";
        public Controller m_cMessage;

        public enum EcMessage
        {
            /// <summary>
            /// null
            /// <summary>
            空 = 0,
            /// <summary>
            /// null
            /// <summary>
            错误 = 1,
            /// <summary>
            /// null
            /// <summary>
            警告 = 2,
            /// <summary>
            /// null
            /// <summary>
            成功 = 3,
        }

        public EcMessage GetSelectedIndexEcMessage()
        {
            return (EcMessage)m_cMessage.selectedIndex;
        }

        public GGraph m_bg;
        public UI_ComProjectSettingsForm m_form;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GTextField m_message;
        public PackageCommon.UI_ButtonPrimary m_btnSave;
        public const string URL = "ui://mov3ykknmnp01";

        public static UI_PanelProjectSettings CreateInstance()
        {
            return (UI_PanelProjectSettings)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cMessage = GetControllerAt(0);
            m_bg = (GGraph)GetChildAt(0);
            m_form = (UI_ComProjectSettingsForm)GetChildAt(1);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(2);
            m_title = (GTextField)GetChildAt(3);
            m_message = (GTextField)GetChildAt(4);
            m_btnSave = (PackageCommon.UI_ButtonPrimary)GetChildAt(5);
        }
    }
}