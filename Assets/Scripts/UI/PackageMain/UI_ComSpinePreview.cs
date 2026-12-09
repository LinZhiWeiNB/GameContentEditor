/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageMain
{
    public partial class UI_ComSpinePreview : GComponent
    {
        public const string PackageName = "PackageMain";
        public const string ResName = "ComSpinePreview";
        public Controller m_cAuto;

        public enum EcAuto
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

        public EcAuto GetSelectedIndexEcAuto()
        {
            return (EcAuto)m_cAuto.selectedIndex;
        }

        public GTextField m_title;
        public PackageCommon.UI_ButtonCheck m_checkFace;
        public PackageCommon.UI_ButtonCheck m_checkIgnoreX;
        public PackageCommon.UI_ButtonCheck m_checkIgnoreY;
        public PackageCommon.UI_ButtonCheck m_checkIgnoreZ;
        public PackageCommon.UI_ButtonCheck m_checkAuto;
        public UI_ButtonHelp m_btnGroupHelp;
        public GTextField m_labelCount;
        public GGraph m_bgCount;
        public GTextInput m_inputCount;
        public GTextField m_labelOffset;
        public GGraph m_bgOffset;
        public GTextInput m_inputOffset;
        public GTextField m_offsetUnit;
        public GList m_directions;
        public const string URL = "ui://mov3ykknspv01";

        public static UI_ComSpinePreview CreateInstance()
        {
            return (UI_ComSpinePreview)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cAuto = GetControllerAt(0);
            m_title = (GTextField)GetChildAt(0);
            m_checkFace = (PackageCommon.UI_ButtonCheck)GetChildAt(1);
            m_checkIgnoreX = (PackageCommon.UI_ButtonCheck)GetChildAt(2);
            m_checkIgnoreY = (PackageCommon.UI_ButtonCheck)GetChildAt(3);
            m_checkIgnoreZ = (PackageCommon.UI_ButtonCheck)GetChildAt(4);
            m_checkAuto = (PackageCommon.UI_ButtonCheck)GetChildAt(5);
            m_btnGroupHelp = (UI_ButtonHelp)GetChildAt(6);
            m_labelCount = (GTextField)GetChildAt(7);
            m_bgCount = (GGraph)GetChildAt(8);
            m_inputCount = (GTextInput)GetChildAt(9);
            m_labelOffset = (GTextField)GetChildAt(10);
            m_bgOffset = (GGraph)GetChildAt(11);
            m_inputOffset = (GTextInput)GetChildAt(12);
            m_offsetUnit = (GTextField)GetChildAt(13);
            m_directions = (GList)GetChildAt(14);
        }
    }
}