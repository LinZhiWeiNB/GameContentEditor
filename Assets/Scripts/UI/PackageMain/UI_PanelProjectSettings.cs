/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_PanelProjectSettings : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "PanelProjectSettings";
        public Controller m_cRole;

        public enum EcRole
        {
            /// <summary>
            /// null
            /// <summary>
            游戏开发者 = 0,
            /// <summary>
            /// null
            /// <summary>
            模组作者 = 1,
        }

        public EcRole GetSelectedIndexEcRole()
        {
            return (EcRole)m_cRole.selectedIndex;
        }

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

        public Controller m_cSpine;

        public enum EcSpine
        {
            /// <summary>
            /// null
            /// <summary>
            关 = 0,
            /// <summary>
            /// null
            /// <summary>
            开 = 1,
        }

        public EcSpine GetSelectedIndexEcSpine()
        {
            return (EcSpine)m_cSpine.selectedIndex;
        }

        public GGraph m_bg;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GTextField m_message;
        public GGraph m_cardProject;
        public GGraph m_cardLogic;
        public GGraph m_cardGame;
        public GGraph m_cardPlugins;
        public GGraph m_cardSources;
        public GTextField m_labelName;
        public GGraph m_bgName;
        public GTextInput m_inputName;
        public GTextField m_labelFolder;
        public GGraph m_bgFolder;
        public GTextField m_folder;
        public PackageCommon.UI_ButtonSecondary m_btnMigrate;
        public GTextField m_folderHint;
        public GTextField m_labelLogic;
        public GGraph m_bgLogic;
        public GTextInput m_inputLogicFps;
        public GTextField m_logicHint;
        public GTextField m_labelGame;
        public PackageResource.UI_ComboValue m_comboGame;
        public GTextField m_gameHint;
        public GTextField m_pluginTitle;
        public GTextField m_pluginHint;
        public PackageCommon.UI_ButtonCheck m_checkParticles;
        public PackageCommon.UI_ButtonCheck m_checkVfx;
        public PackageCommon.UI_ButtonCheck m_checkSpine;
        public PackageCommon.UI_ButtonCheck m_checkAnimation;
        public GGraph m_cardSpine;
        public UI_ComSpinePreview m_spinePreview;
        public GTextField m_labelSources;
        public PackageCommon.UI_ButtonSecondary m_btnAddSource;
        public GTextField m_sourceHint;
        public GList m_sources;
        public GGroup m_modFields;
        public PackageCommon.UI_ButtonPrimary m_btnSave;
        public const string URL = "ui://mov3ykknmnp01";

        public static UI_PanelProjectSettings CreateInstance()
        {
            return (UI_PanelProjectSettings)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cRole = GetControllerAt(0);
            m_cMessage = GetControllerAt(1);
            m_cSpine = GetControllerAt(2);
            m_bg = (GGraph)GetChildAt(0);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(1);
            m_title = (GTextField)GetChildAt(2);
            m_message = (GTextField)GetChildAt(3);
            m_cardProject = (GGraph)GetChildAt(4);
            m_cardLogic = (GGraph)GetChildAt(5);
            m_cardGame = (GGraph)GetChildAt(6);
            m_cardPlugins = (GGraph)GetChildAt(7);
            m_cardSources = (GGraph)GetChildAt(8);
            m_labelName = (GTextField)GetChildAt(9);
            m_bgName = (GGraph)GetChildAt(10);
            m_inputName = (GTextInput)GetChildAt(11);
            m_labelFolder = (GTextField)GetChildAt(12);
            m_bgFolder = (GGraph)GetChildAt(13);
            m_folder = (GTextField)GetChildAt(14);
            m_btnMigrate = (PackageCommon.UI_ButtonSecondary)GetChildAt(15);
            m_folderHint = (GTextField)GetChildAt(16);
            m_labelLogic = (GTextField)GetChildAt(17);
            m_bgLogic = (GGraph)GetChildAt(18);
            m_inputLogicFps = (GTextInput)GetChildAt(19);
            m_logicHint = (GTextField)GetChildAt(20);
            m_labelGame = (GTextField)GetChildAt(21);
            m_comboGame = (PackageResource.UI_ComboValue)GetChildAt(22);
            m_gameHint = (GTextField)GetChildAt(23);
            m_pluginTitle = (GTextField)GetChildAt(24);
            m_pluginHint = (GTextField)GetChildAt(25);
            m_checkParticles = (PackageCommon.UI_ButtonCheck)GetChildAt(26);
            m_checkVfx = (PackageCommon.UI_ButtonCheck)GetChildAt(27);
            m_checkSpine = (PackageCommon.UI_ButtonCheck)GetChildAt(28);
            m_checkAnimation = (PackageCommon.UI_ButtonCheck)GetChildAt(29);
            m_cardSpine = (GGraph)GetChildAt(30);
            m_spinePreview = (UI_ComSpinePreview)GetChildAt(31);
            m_labelSources = (GTextField)GetChildAt(32);
            m_btnAddSource = (PackageCommon.UI_ButtonSecondary)GetChildAt(33);
            m_sourceHint = (GTextField)GetChildAt(34);
            m_sources = (GList)GetChildAt(35);
            m_modFields = (GGroup)GetChildAt(36);
            m_btnSave = (PackageCommon.UI_ButtonPrimary)GetChildAt(37);
        }
    }
}