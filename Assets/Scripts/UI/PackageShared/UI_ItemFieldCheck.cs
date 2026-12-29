/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageShared
{
    public partial class UI_ItemFieldCheck : GComponent
    {
        public const string PackageName = "PackageShared";
        public const string ResName = "ItemFieldCheck";
        public PackageCommon.UI_ButtonCheck m_check;
        public const string URL = "ui://shr4p8n2fld03";

        public static UI_ItemFieldCheck CreateInstance()
        {
            return (UI_ItemFieldCheck)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_check = (PackageCommon.UI_ButtonCheck)GetChildAt(0);
        }
    }
}