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

        public Controller m_cFace;

        public enum EcFace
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

        public EcFace GetSelectedIndexEcFace()
        {
            return (EcFace)m_cFace.selectedIndex;
        }

        public Controller m_cOffset;

        public enum EcOffset
        {
            /// <summary>
            /// null
            /// <summary>
            朝前 = 0,
            /// <summary>
            /// null
            /// <summary>
            半格 = 1,
            /// <summary>
            /// null
            /// <summary>
            自定义 = 2,
        }

        public EcOffset GetSelectedIndexEcOffset()
        {
            return (EcOffset)m_cOffset.selectedIndex;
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
        public PackageResource.UI_ComboValue m_comboOffset;
        public GGraph m_bgOffset;
        public GTextInput m_inputOffset;
        public GTextField m_offsetUnit;
        public UI_ComSpineWheel m_wheel;
        public const string URL = "ui://mov3ykknspv01";

        public static UI_ComSpinePreview CreateInstance()
        {
            return (UI_ComSpinePreview)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cAuto = GetControllerAt(0);
            m_cFace = GetControllerAt(1);
            m_cOffset = GetControllerAt(2);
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
            m_comboOffset = (PackageResource.UI_ComboValue)GetChildAt(11);
            m_bgOffset = (GGraph)GetChildAt(12);
            m_inputOffset = (GTextInput)GetChildAt(13);
            m_offsetUnit = (GTextField)GetChildAt(14);
            m_wheel = (UI_ComSpineWheel)GetChildAt(15);
        }
    }
}