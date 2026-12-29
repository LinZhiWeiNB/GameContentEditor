/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_ComProjectilePhases : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "ComProjectilePhases";
        public Controller m_cPhase;

        public enum EcPhase
        {
            /// <summary>
            /// null
            /// <summary>
            创建 = 0,
            /// <summary>
            /// null
            /// <summary>
            移动 = 1,
            /// <summary>
            /// null
            /// <summary>
            命中 = 2,
            /// <summary>
            /// null
            /// <summary>
            销毁 = 3,
        }

        public EcPhase GetSelectedIndexEcPhase()
        {
            return (EcPhase)m_cPhase.selectedIndex;
        }

        public GGraph m_bar;
        public UI_ButtonPhaseTab m_phaseStart;
        public UI_ButtonPhaseTab m_phaseMove;
        public UI_ButtonPhaseTab m_phaseHit;
        public UI_ButtonPhaseTab m_phaseDestroy;
        public PackageCommon.UI_ButtonSecondary m_btnDeleteClip;
        public PackageCommon.UI_ButtonSecondary m_btnAddSpine;
        public PackageCommon.UI_ButtonSecondary m_btnAddVfx;
        public PackageCommon.UI_ButtonSecondary m_btnAddAudio;
        public const string URL = "ui://prj4p8n2prj04";

        public static UI_ComProjectilePhases CreateInstance()
        {
            return (UI_ComProjectilePhases)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cPhase = GetControllerAt(0);
            m_bar = (GGraph)GetChildAt(0);
            m_phaseStart = (UI_ButtonPhaseTab)GetChildAt(1);
            m_phaseMove = (UI_ButtonPhaseTab)GetChildAt(2);
            m_phaseHit = (UI_ButtonPhaseTab)GetChildAt(3);
            m_phaseDestroy = (UI_ButtonPhaseTab)GetChildAt(4);
            m_btnDeleteClip = (PackageCommon.UI_ButtonSecondary)GetChildAt(5);
            m_btnAddSpine = (PackageCommon.UI_ButtonSecondary)GetChildAt(6);
            m_btnAddVfx = (PackageCommon.UI_ButtonSecondary)GetChildAt(7);
            m_btnAddAudio = (PackageCommon.UI_ButtonSecondary)GetChildAt(8);
        }
    }
}