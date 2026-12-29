/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_ComResourceClipInspect : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "ComResourceClipInspect";
        public GTextField m_labelStart;
        public GGraph m_bgStart;
        public GTextInput m_inputStart;
        public GTextField m_labelDuration;
        public GGraph m_bgDuration;
        public GTextInput m_inputDuration;
        public UI_ComResourceClip m_resourceClip;
        public const string URL = "ui://prj4p8n2prj09";

        public static UI_ComResourceClipInspect CreateInstance()
        {
            return (UI_ComResourceClipInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_labelStart = (GTextField)GetChildAt(0);
            m_bgStart = (GGraph)GetChildAt(1);
            m_inputStart = (GTextInput)GetChildAt(2);
            m_labelDuration = (GTextField)GetChildAt(3);
            m_bgDuration = (GGraph)GetChildAt(4);
            m_inputDuration = (GTextInput)GetChildAt(5);
            m_resourceClip = (UI_ComResourceClip)GetChildAt(6);
        }
    }
}