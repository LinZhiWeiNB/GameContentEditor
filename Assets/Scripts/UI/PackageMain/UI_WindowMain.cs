/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_WindowMain : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "WindowMain";
        public Controller m_cExport;

        public enum EcExport
        {
            /// <summary>
            /// null
            /// <summary>
            空 = 0,
            /// <summary>
            /// null
            /// <summary>
            成功 = 1,
            /// <summary>
            /// null
            /// <summary>
            警告 = 2,
        }

        public EcExport GetSelectedIndexEcExport()
        {
            return (EcExport)m_cExport.selectedIndex;
        }

        public GGraph m_bg;
        public GGraph m_header;
        public GTextField m_brand;
        public GTextField m_projectName;
        public GGraph m_divUnit;
        public GTextField m_unitTitle;
        public PackageCommon.UI_ButtonSecondary m_btnUnit;
        public PackageCommon.UI_ButtonSecondary m_btnUnitPreset;
        public PackageCommon.UI_ButtonSecondary m_btnAttribute;
        public GGraph m_divSkill;
        public GTextField m_skillTitle;
        public PackageCommon.UI_ButtonSecondary m_btnTag;
        public PackageCommon.UI_ButtonSecondary m_btnSpell;
        public PackageCommon.UI_ButtonSecondary m_btnBuff;
        public PackageCommon.UI_ButtonSecondary m_btnProjectile;
        public GGraph m_divResource;
        public GTextField m_resourceTitle;
        public PackageCommon.UI_ButtonSecondary m_btnResources;
        public PackageCommon.UI_ButtonSecondary m_btnPlugins;
        public PackageCommon.UI_ButtonSecondary m_btnBuffEffects;
        public GGraph m_divProject;
        public GTextField m_projectTitle;
        public PackageCommon.UI_ButtonSecondary m_btnProject;
        public PackageCommon.UI_ButtonSecondary m_btnExportSettings;
        public PackageCommon.UI_ButtonPrimary m_btnExportAll;
        public GTextField m_exportStatus;
        public GGraph m_divEnd;
        public GGroup m_hub;
        public const string URL = "ui://mov3ykknmnw01";

        public static UI_WindowMain CreateInstance()
        {
            return (UI_WindowMain)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cExport = GetControllerAt(0);
            m_bg = (GGraph)GetChildAt(0);
            m_header = (GGraph)GetChildAt(1);
            m_brand = (GTextField)GetChildAt(2);
            m_projectName = (GTextField)GetChildAt(3);
            m_divUnit = (GGraph)GetChildAt(4);
            m_unitTitle = (GTextField)GetChildAt(5);
            m_btnUnit = (PackageCommon.UI_ButtonSecondary)GetChildAt(6);
            m_btnUnitPreset = (PackageCommon.UI_ButtonSecondary)GetChildAt(7);
            m_btnAttribute = (PackageCommon.UI_ButtonSecondary)GetChildAt(8);
            m_divSkill = (GGraph)GetChildAt(9);
            m_skillTitle = (GTextField)GetChildAt(10);
            m_btnTag = (PackageCommon.UI_ButtonSecondary)GetChildAt(11);
            m_btnSpell = (PackageCommon.UI_ButtonSecondary)GetChildAt(12);
            m_btnBuff = (PackageCommon.UI_ButtonSecondary)GetChildAt(13);
            m_btnProjectile = (PackageCommon.UI_ButtonSecondary)GetChildAt(14);
            m_divResource = (GGraph)GetChildAt(15);
            m_resourceTitle = (GTextField)GetChildAt(16);
            m_btnResources = (PackageCommon.UI_ButtonSecondary)GetChildAt(17);
            m_btnPlugins = (PackageCommon.UI_ButtonSecondary)GetChildAt(18);
            m_btnBuffEffects = (PackageCommon.UI_ButtonSecondary)GetChildAt(19);
            m_divProject = (GGraph)GetChildAt(20);
            m_projectTitle = (GTextField)GetChildAt(21);
            m_btnProject = (PackageCommon.UI_ButtonSecondary)GetChildAt(22);
            m_btnExportSettings = (PackageCommon.UI_ButtonSecondary)GetChildAt(23);
            m_btnExportAll = (PackageCommon.UI_ButtonPrimary)GetChildAt(24);
            m_exportStatus = (GTextField)GetChildAt(25);
            m_divEnd = (GGraph)GetChildAt(26);
            m_hub = (GGroup)GetChildAt(27);
        }
    }
}