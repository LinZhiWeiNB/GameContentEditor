/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageProjectile
{
    public partial class UI_ComResourceClip : GComponent
    {
        public const string PackageName = "PackageProjectile";
        public const string ResName = "ComResourceClip";
        public GGraph m_card;
        public GTextField m_labelKey;
        public GTextField m_valueKey;
        public PackageCommon.UI_ButtonSecondary m_btnPick;
        public GTextField m_labelVolume;
        public GGraph m_bgVolume;
        public GTextInput m_inputVolume;
        public const string URL = "ui://prj4p8n2prj06";

        public static UI_ComResourceClip CreateInstance()
        {
            return (UI_ComResourceClip)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_card = (GGraph)GetChildAt(0);
            m_labelKey = (GTextField)GetChildAt(1);
            m_valueKey = (GTextField)GetChildAt(2);
            m_btnPick = (PackageCommon.UI_ButtonSecondary)GetChildAt(3);
            m_labelVolume = (GTextField)GetChildAt(4);
            m_bgVolume = (GGraph)GetChildAt(5);
            m_inputVolume = (GTextInput)GetChildAt(6);
        }
    }
}