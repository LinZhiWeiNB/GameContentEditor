/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_ComSpineClipInspect : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "ComSpineClipInspect";
        public GTextField m_labelStart;
        public GGraph m_bgStart;
        public GTextInput m_inputStart;
        public GTextField m_labelDuration;
        public GGraph m_bgDuration;
        public GTextInput m_inputDuration;
        public GTextField m_labelData;
        public GTextField m_valueData;
        public PackageCommon.UI_ButtonSecondary m_btnData;
        public PackageSpell.UI_ComSpineInspect m_spineInspect;
        public const string URL = "ui://prj4p8n2prj08";

        public static UI_ComSpineClipInspect CreateInstance()
        {
            return (UI_ComSpineClipInspect)UIPackage.CreateObject(PackageName, ResName);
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
            m_labelData = (GTextField)GetChildAt(6);
            m_valueData = (GTextField)GetChildAt(7);
            m_btnData = (PackageCommon.UI_ButtonSecondary)GetChildAt(8);
            m_spineInspect = (PackageSpell.UI_ComSpineInspect)GetChildAt(9);
        }
    }
}