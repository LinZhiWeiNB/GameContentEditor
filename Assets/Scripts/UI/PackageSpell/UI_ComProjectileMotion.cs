/** This is an automatically generated class by FairyGUI. Please do not modify it. **/

using FairyGUI;
using FairyGUI.Utils;

namespace PackageSpell
{
    public partial class UI_ComProjectileMotion : GComponent
    {
        public const string PackageName = "PackageSpell";
        public const string ResName = "ComProjectileMotion";
        public Controller m_cMotion;

        public enum EcMotion
        {
            /// <summary>
            /// null
            /// <summary>
            直线 = 0,
            /// <summary>
            /// null
            /// <summary>
            追踪 = 1,
        }

        public EcMotion GetSelectedIndexEcMotion()
        {
            return (EcMotion)m_cMotion.selectedIndex;
        }

        public GGraph m_bg;
        public PackageCommon.UI_ButtonGhost m_btnBack;
        public GTextField m_title;
        public GTextField m_labelName;
        public GGraph m_bgName;
        public GTextInput m_inputName;
        public GTextField m_identity;
        public GTextField m_labelMotion;
        public PackageCommon.UI_ButtonRadio m_motionLinear;
        public PackageCommon.UI_ButtonRadio m_motionHoming;
        public GTextField m_labelSpeed;
        public GGraph m_bgSpeed;
        public GTextInput m_inputSpeed;
        public GTextField m_labelDistance;
        public GGraph m_bgDistance;
        public GTextInput m_inputDistance;
        public GTextField m_labelTrack;
        public GTextField m_labelTrackTime;
        public GGraph m_bgTrack;
        public GGraph m_bgTrackTime;
        public GTextInput m_inputTrack;
        public GTextInput m_inputTrackTime;
        public GTextField m_labelRadius0;
        public GTextField m_labelRadius1;
        public GGraph m_bgRadius0;
        public GGraph m_bgRadius1;
        public GTextInput m_inputRadius0;
        public GTextInput m_inputRadius1;
        public PackageCommon.UI_ButtonCheck m_destroyHit;
        public PackageCommon.UI_ButtonCheck m_dodgeable;
        public GTextField m_labelAim;
        public GGraph m_bgPitch;
        public GGraph m_bgYaw;
        public GGraph m_bgRoll;
        public GTextInput m_inputPitch;
        public GTextInput m_inputYaw;
        public GTextInput m_inputRoll;
        public PackageCommon.UI_ButtonCheck m_aimRelative;
        public GTextField m_labelOrigin;
        public GGraph m_bgOriginX;
        public GGraph m_bgOriginY;
        public GGraph m_bgOriginZ;
        public GTextInput m_inputOriginX;
        public GTextInput m_inputOriginY;
        public GTextInput m_inputOriginZ;
        public GTextField m_motionNote;
        public const string URL = "ui://skl4p8n2prj03";

        public static UI_ComProjectileMotion CreateInstance()
        {
            return (UI_ComProjectileMotion)UIPackage.CreateObject(PackageName, ResName);
        }

        public override void ConstructFromXML(XML xml)
        {
            base.ConstructFromXML(xml);

            m_cMotion = GetControllerAt(0);
            m_bg = (GGraph)GetChildAt(0);
            m_btnBack = (PackageCommon.UI_ButtonGhost)GetChildAt(1);
            m_title = (GTextField)GetChildAt(2);
            m_labelName = (GTextField)GetChildAt(3);
            m_bgName = (GGraph)GetChildAt(4);
            m_inputName = (GTextInput)GetChildAt(5);
            m_identity = (GTextField)GetChildAt(6);
            m_labelMotion = (GTextField)GetChildAt(7);
            m_motionLinear = (PackageCommon.UI_ButtonRadio)GetChildAt(8);
            m_motionHoming = (PackageCommon.UI_ButtonRadio)GetChildAt(9);
            m_labelSpeed = (GTextField)GetChildAt(10);
            m_bgSpeed = (GGraph)GetChildAt(11);
            m_inputSpeed = (GTextInput)GetChildAt(12);
            m_labelDistance = (GTextField)GetChildAt(13);
            m_bgDistance = (GGraph)GetChildAt(14);
            m_inputDistance = (GTextInput)GetChildAt(15);
            m_labelTrack = (GTextField)GetChildAt(16);
            m_labelTrackTime = (GTextField)GetChildAt(17);
            m_bgTrack = (GGraph)GetChildAt(18);
            m_bgTrackTime = (GGraph)GetChildAt(19);
            m_inputTrack = (GTextInput)GetChildAt(20);
            m_inputTrackTime = (GTextInput)GetChildAt(21);
            m_labelRadius0 = (GTextField)GetChildAt(22);
            m_labelRadius1 = (GTextField)GetChildAt(23);
            m_bgRadius0 = (GGraph)GetChildAt(24);
            m_bgRadius1 = (GGraph)GetChildAt(25);
            m_inputRadius0 = (GTextInput)GetChildAt(26);
            m_inputRadius1 = (GTextInput)GetChildAt(27);
            m_destroyHit = (PackageCommon.UI_ButtonCheck)GetChildAt(28);
            m_dodgeable = (PackageCommon.UI_ButtonCheck)GetChildAt(29);
            m_labelAim = (GTextField)GetChildAt(30);
            m_bgPitch = (GGraph)GetChildAt(31);
            m_bgYaw = (GGraph)GetChildAt(32);
            m_bgRoll = (GGraph)GetChildAt(33);
            m_inputPitch = (GTextInput)GetChildAt(34);
            m_inputYaw = (GTextInput)GetChildAt(35);
            m_inputRoll = (GTextInput)GetChildAt(36);
            m_aimRelative = (PackageCommon.UI_ButtonCheck)GetChildAt(37);
            m_labelOrigin = (GTextField)GetChildAt(38);
            m_bgOriginX = (GGraph)GetChildAt(39);
            m_bgOriginY = (GGraph)GetChildAt(40);
            m_bgOriginZ = (GGraph)GetChildAt(41);
            m_inputOriginX = (GTextInput)GetChildAt(42);
            m_inputOriginY = (GTextInput)GetChildAt(43);
            m_inputOriginZ = (GTextInput)GetChildAt(44);
            m_motionNote = (GTextField)GetChildAt(45);
        }
    }
}