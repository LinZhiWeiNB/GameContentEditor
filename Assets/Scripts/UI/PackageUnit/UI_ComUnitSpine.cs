/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageUnit
{
    public partial class UI_ComUnitSpine : GComponent
    {
        public const string PackageName = "PackageUnit";
        public const string ResName = "ComUnitSpine";
        public GGraph m_bg;
        public GTextField m_labelSpine;
        public GTextField m_valueSpine;
        public PackageCommon.UI_ButtonSecondary m_btnOpenResource;
        public GTextField m_previewLabel;
        public GGraph m_preview;
        public PackageResource.UI_SpinePreview m_spinePreview;
        public const string URL = "ui://unt4p8n2ulp01";

        public static UI_ComUnitSpine CreateInstance()
        {
            return (UI_ComUnitSpine)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_bg = (GGraph)GetChildAt(0);
            m_labelSpine = (GTextField)GetChildAt(1);
            m_valueSpine = (GTextField)GetChildAt(2);
            m_btnOpenResource = (PackageCommon.UI_ButtonSecondary)GetChildAt(3);
            m_previewLabel = (GTextField)GetChildAt(4);
            m_preview = (GGraph)GetChildAt(5);
            m_spinePreview = (PackageResource.UI_SpinePreview)GetChildAt(6);
        }
    }
}