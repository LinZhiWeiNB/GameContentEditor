/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_ComProjectSettingsForm : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "ComProjectSettingsForm";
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
        public const string URL = "ui://mov3ykknfrm01";

        public static UI_ComProjectSettingsForm CreateInstance()
        {
            return (UI_ComProjectSettingsForm)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cRole = GetControllerAt(0);
            m_cSpine = GetControllerAt(1);
            m_cardProject = (GGraph)GetChildAt(0);
            m_cardLogic = (GGraph)GetChildAt(1);
            m_cardGame = (GGraph)GetChildAt(2);
            m_cardPlugins = (GGraph)GetChildAt(3);
            m_cardSources = (GGraph)GetChildAt(4);
            m_labelName = (GTextField)GetChildAt(5);
            m_bgName = (GGraph)GetChildAt(6);
            m_inputName = (GTextInput)GetChildAt(7);
            m_labelFolder = (GTextField)GetChildAt(8);
            m_bgFolder = (GGraph)GetChildAt(9);
            m_folder = (GTextField)GetChildAt(10);
            m_btnMigrate = (PackageCommon.UI_ButtonSecondary)GetChildAt(11);
            m_folderHint = (GTextField)GetChildAt(12);
            m_labelLogic = (GTextField)GetChildAt(13);
            m_bgLogic = (GGraph)GetChildAt(14);
            m_inputLogicFps = (GTextInput)GetChildAt(15);
            m_logicHint = (GTextField)GetChildAt(16);
            m_labelGame = (GTextField)GetChildAt(17);
            m_comboGame = (PackageResource.UI_ComboValue)GetChildAt(18);
            m_gameHint = (GTextField)GetChildAt(19);
            m_pluginTitle = (GTextField)GetChildAt(20);
            m_pluginHint = (GTextField)GetChildAt(21);
            m_checkParticles = (PackageCommon.UI_ButtonCheck)GetChildAt(22);
            m_checkVfx = (PackageCommon.UI_ButtonCheck)GetChildAt(23);
            m_checkSpine = (PackageCommon.UI_ButtonCheck)GetChildAt(24);
            m_checkAnimation = (PackageCommon.UI_ButtonCheck)GetChildAt(25);
            m_cardSpine = (GGraph)GetChildAt(26);
            m_spinePreview = (UI_ComSpinePreview)GetChildAt(27);
            m_labelSources = (GTextField)GetChildAt(28);
            m_btnAddSource = (PackageCommon.UI_ButtonSecondary)GetChildAt(29);
            m_sourceHint = (GTextField)GetChildAt(30);
            m_sources = (GList)GetChildAt(31);
            m_modFields = (GGroup)GetChildAt(32);
        }
    }
}