/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_BtnFramePlay : GButton
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "BtnFramePlay";
        public Controller m_cState;

        public enum EcState
        {
            /// <summary>
            /// null
            /// <summary>
            播放 = 0,
            /// <summary>
            /// null
            /// <summary>
            暂停 = 1,
        }

        public EcState GetSelectedIndexEcState()
        {
            return (EcState)m_cState.selectedIndex;
        }

        public GGraph m_bg;
        public GGraph m_play;
        public GGraph m_pause0;
        public GGraph m_pause1;
        public const string URL = "ui://skl4p8n2trn04";

        public static UI_BtnFramePlay CreateInstance()
        {
            return (UI_BtnFramePlay)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cState = GetControllerAt(1);
            m_bg = (GGraph)GetChildAt(0);
            m_play = (GGraph)GetChildAt(1);
            m_pause0 = (GGraph)GetChildAt(2);
            m_pause1 = (GGraph)GetChildAt(3);
        }
    }
}