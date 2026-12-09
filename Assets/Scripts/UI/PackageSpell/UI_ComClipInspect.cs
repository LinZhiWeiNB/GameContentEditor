/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComClipInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComClipInspect";
        public Controller m_cClip;

        public enum EcClip
        {
            /// <summary>
            /// null
            /// <summary>
            空 = 0,
            /// <summary>
            /// null
            /// <summary>
            Spine = 1,
            /// <summary>
            /// null
            /// <summary>
            资源 = 2,
        }

        public EcClip GetSelectedIndexEcClip()
        {
            return (EcClip)m_cClip.selectedIndex;
        }

        public GGraph m_bg;
        public GTextField m_title;
        public GTextField m_kind;
        public GTextField m_empty;
        public GTextField m_labelStart;
        public GGraph m_bgStart;
        public GTextInput m_inputStart;
        public GTextField m_labelDuration;
        public GGraph m_bgDuration;
        public GTextInput m_inputDuration;
        public GTextField m_labelData;
        public GTextField m_valueData;
        public PackageCommon.UI_ButtonSecondary m_btnData;
        public UI_ComSpineInspect m_spineInspect;
        public UI_ComResourceClip m_resourceClip;
        public const string URL = "ui://skl4p8n2prj05";

        public static UI_ComClipInspect CreateInstance()
        {
            return (UI_ComClipInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cClip = GetControllerAt(0);
            m_bg = (GGraph)GetChildAt(0);
            m_title = (GTextField)GetChildAt(1);
            m_kind = (GTextField)GetChildAt(2);
            m_empty = (GTextField)GetChildAt(3);
            m_labelStart = (GTextField)GetChildAt(4);
            m_bgStart = (GGraph)GetChildAt(5);
            m_inputStart = (GTextInput)GetChildAt(6);
            m_labelDuration = (GTextField)GetChildAt(7);
            m_bgDuration = (GGraph)GetChildAt(8);
            m_inputDuration = (GTextInput)GetChildAt(9);
            m_labelData = (GTextField)GetChildAt(10);
            m_valueData = (GTextField)GetChildAt(11);
            m_btnData = (PackageCommon.UI_ButtonSecondary)GetChildAt(12);
            m_spineInspect = (UI_ComSpineInspect)GetChildAt(13);
            m_resourceClip = (UI_ComResourceClip)GetChildAt(14);
        }
    }
}