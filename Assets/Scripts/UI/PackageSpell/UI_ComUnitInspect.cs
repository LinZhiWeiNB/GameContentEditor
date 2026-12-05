/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComUnitInspect : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComUnitInspect";
        public Controller m_cMode;

        public enum EcMode
        {
            /// <summary>
            /// null
            /// <summary>
            编辑 = 0,
            /// <summary>
            /// null
            /// <summary>
            预览 = 1,
        }

        public EcMode GetSelectedIndexEcMode()
        {
            return (EcMode)m_cMode.selectedIndex;
        }

        public UI_ComUnitTags m_tagsBlock;
        public UI_ComUnitBuffs m_buffsBlock;
        public UI_ComUnitValues m_valuesBlock;
        public UI_ComUnitSpine m_spineBlock;
        public const string URL = "ui://skl4p8n2unit1";

        public static UI_ComUnitInspect CreateInstance()
        {
            return (UI_ComUnitInspect)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cMode = GetControllerAt(0);
            m_tagsBlock = (UI_ComUnitTags)GetChildAt(0);
            m_buffsBlock = (UI_ComUnitBuffs)GetChildAt(1);
            m_valuesBlock = (UI_ComUnitValues)GetChildAt(2);
            m_spineBlock = (UI_ComUnitSpine)GetChildAt(3);
        }
    }
}