/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_PanelProjectile : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "PanelProjectile";
        public UI_ComProjectileMotion m_motion;
        public GGraph m_previewHit;
        public GTextField m_phaseNote;
        public GTextField m_previewNote;
        public PackageCommon.UI_ButtonSecondary m_btnAddDummy;
        public PackageCommon.UI_ButtonSecondary m_btnResetCamera;
        public UI_ComClipInspect m_inspect;
        public GGraph m_split;
        public UI_ComProjectilePhases m_phases;
        public PackageSpell.UI_ComTimeline m_timeline;
        public const string URL = "ui://prj4p8n2prj02";

        public static UI_PanelProjectile CreateInstance()
        {
            return (UI_PanelProjectile)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_motion = (UI_ComProjectileMotion)GetChildAt(0);
            m_previewHit = (GGraph)GetChildAt(1);
            m_phaseNote = (GTextField)GetChildAt(2);
            m_previewNote = (GTextField)GetChildAt(3);
            m_btnAddDummy = (PackageCommon.UI_ButtonSecondary)GetChildAt(4);
            m_btnResetCamera = (PackageCommon.UI_ButtonSecondary)GetChildAt(5);
            m_inspect = (UI_ComClipInspect)GetChildAt(6);
            m_split = (GGraph)GetChildAt(7);
            m_phases = (UI_ComProjectilePhases)GetChildAt(8);
            m_timeline = (PackageSpell.UI_ComTimeline)GetChildAt(9);
        }
    }
}