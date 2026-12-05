/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComUnitSpine : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComUnitSpine";
        public GGraph m_cardSpine;
        public GTextField m_labelSpine;
        public GTextField m_labelGroup;
        public PackageResource.UI_ComboValue m_comboGroup;
        public GTextField m_spineEmpty;
        public GList m_skins;
        public const string URL = "ui://skl4p8n2utb04";

        public static UI_ComUnitSpine CreateInstance()
        {
            return (UI_ComUnitSpine)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cardSpine = (GGraph)GetChildAt(0);
            m_labelSpine = (GTextField)GetChildAt(1);
            m_labelGroup = (GTextField)GetChildAt(2);
            m_comboGroup = (PackageResource.UI_ComboValue)GetChildAt(3);
            m_spineEmpty = (GTextField)GetChildAt(4);
            m_skins = (GList)GetChildAt(5);
        }
    }
}