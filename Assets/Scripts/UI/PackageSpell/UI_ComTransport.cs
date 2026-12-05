/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComTransport : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComTransport";
        public UI_BtnFrameFirst m_btnFirst;
        public UI_BtnFramePrev m_btnPrev;
        public UI_BtnFramePlay m_btnPlay;
        public UI_BtnFrameNext m_btnNext;
        public UI_BtnFrameLast m_btnLast;
        public const string URL = "ui://skl4p8n2trn01";

        public static UI_ComTransport CreateInstance()
        {
            return (UI_ComTransport)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_btnFirst = (UI_BtnFrameFirst)GetChildAt(0);
            m_btnPrev = (UI_BtnFramePrev)GetChildAt(1);
            m_btnPlay = (UI_BtnFramePlay)GetChildAt(2);
            m_btnNext = (UI_BtnFrameNext)GetChildAt(3);
            m_btnLast = (UI_BtnFrameLast)GetChildAt(4);
        }
    }
}