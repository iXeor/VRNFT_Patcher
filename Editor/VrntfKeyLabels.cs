using System;

namespace VRNFT_Patcher
{
    /// <summary>Human-readable, localized Face Tracking key labels for the Profile Generator.</summary>
    public static class VrntfKeyLabels
    {
        public static string Label(string key)
        {
            switch (key)
            {
                case "EyeLookOutRight": return VrntfUiLanguage.T("右眼向向外看", "右目を外側へ向ける", "Right eye look out") + " (" + key + ")";
                case "EyeLookInRight": return VrntfUiLanguage.T("右眼向向内看", "右目を内側へ向ける", "Right eye look in") + " (" + key + ")";
                case "EyeLookUpRight": return VrntfUiLanguage.T("右眼向向上看", "右目を上へ向ける", "Right eye look up") + " (" + key + ")";
                case "EyeLookDownRight": return VrntfUiLanguage.T("右眼向向下看", "右目を下へ向ける", "Right eye look down") + " (" + key + ")";
                case "EyeLookOutLeft": return VrntfUiLanguage.T("左眼向向外看", "左目を外側へ向ける", "Left eye look out") + " (" + key + ")";
                case "EyeLookInLeft": return VrntfUiLanguage.T("左眼向向内看", "左目を内側へ向ける", "Left eye look in") + " (" + key + ")";
                case "EyeLookUpLeft": return VrntfUiLanguage.T("左眼向向上看", "左目を上へ向ける", "Left eye look up") + " (" + key + ")";
                case "EyeLookDownLeft": return VrntfUiLanguage.T("左眼向向下看", "左目を下へ向ける", "Left eye look down") + " (" + key + ")";
                case "EyeClosedRight": return VrntfUiLanguage.T("右眼闭合", "右目を閉じる", "Right eye closed") + " (" + key + ")";
                case "EyeClosedLeft": return VrntfUiLanguage.T("左眼闭合", "左目を閉じる", "Left eye closed") + " (" + key + ")";
                case "EyeDilationRight": return VrntfUiLanguage.T("右眼瞳孔放大", "右目の瞳を広げる", "Right eye pupil dilate") + " (" + key + ")";
                case "EyeDilationLeft": return VrntfUiLanguage.T("左眼瞳孔放大", "左目の瞳を広げる", "Left eye pupil dilate") + " (" + key + ")";
                case "EyeConstrictRight": return VrntfUiLanguage.T("右眼瞳孔收缩", "右目の瞳を縮める", "Right eye pupil constrict") + " (" + key + ")";
                case "EyeConstrictLeft": return VrntfUiLanguage.T("左眼瞳孔收缩", "左目の瞳を縮める", "Left eye pupil constrict") + " (" + key + ")";
                case "EyeSquintRight": return VrntfUiLanguage.T("右眼眯起", "右目を細める", "Right eye squint") + " (" + key + ")";
                case "EyeSquintLeft": return VrntfUiLanguage.T("左眼眯起", "左目を細める", "Left eye squint") + " (" + key + ")";
                case "EyeWideRight": return VrntfUiLanguage.T("右眼睁大", "右目を見開く", "Right eye wide") + " (" + key + ")";
                case "EyeWideLeft": return VrntfUiLanguage.T("左眼睁大", "左目を見開く", "Left eye wide") + " (" + key + ")";
                case "BrowPinchRight": return VrntfUiLanguage.T("右眼眉头收紧", "右目の眉を寄せる", "Right eye brow pinch") + " (" + key + ")";
                case "BrowPinchLeft": return VrntfUiLanguage.T("左眼眉头收紧", "左目の眉を寄せる", "Left eye brow pinch") + " (" + key + ")";
                case "BrowLowererRight": return VrntfUiLanguage.T("右眼眉毛下压", "右目の眉を下げる", "Right eye brow lower") + " (" + key + ")";
                case "BrowLowererLeft": return VrntfUiLanguage.T("左眼眉毛下压", "左目の眉を下げる", "Left eye brow lower") + " (" + key + ")";
                case "BrowInnerUpRight": return VrntfUiLanguage.T("右眼眉内侧上抬", "右目の眉内側を上げる", "Right eye inner brow up") + " (" + key + ")";
                case "BrowInnerUpLeft": return VrntfUiLanguage.T("左眼眉内侧上抬", "左目の眉内側を上げる", "Left eye inner brow up") + " (" + key + ")";
                case "BrowOuterUpRight": return VrntfUiLanguage.T("右眼眉外侧上抬", "右目の眉外側を上げる", "Right eye outer brow up") + " (" + key + ")";
                case "BrowOuterUpLeft": return VrntfUiLanguage.T("左眼眉外侧上抬", "左目の眉外側を上げる", "Left eye outer brow up") + " (" + key + ")";
                case "NasalDilationRight": return VrntfUiLanguage.T("右眼鼻翼扩张", "右目の小鼻を広げる", "Right eye nostril dilate") + " (" + key + ")";
                case "NasalDilationLeft": return VrntfUiLanguage.T("左眼鼻翼扩张", "左目の小鼻を広げる", "Left eye nostril dilate") + " (" + key + ")";
                case "NasalConstrictRight": return VrntfUiLanguage.T("右眼鼻翼收缩", "右目の小鼻を狭める", "Right eye nostril constrict") + " (" + key + ")";
                case "NasalConstrictLeft": return VrntfUiLanguage.T("左眼鼻翼收缩", "左目の小鼻を狭める", "Left eye nostril constrict") + " (" + key + ")";
                case "CheekSquintRight": return VrntfUiLanguage.T("右眼脸颊眯起", "右目の頬を上げる", "Right eye cheek squint") + " (" + key + ")";
                case "CheekSquintLeft": return VrntfUiLanguage.T("左眼脸颊眯起", "左目の頬を上げる", "Left eye cheek squint") + " (" + key + ")";
                case "CheekPuffRight": return VrntfUiLanguage.T("右眼脸颊鼓起", "右目の頬を膨らませる", "Right eye cheek puff") + " (" + key + ")";
                case "CheekPuffLeft": return VrntfUiLanguage.T("左眼脸颊鼓起", "左目の頬を膨らませる", "Left eye cheek puff") + " (" + key + ")";
                case "CheekSuckRight": return VrntfUiLanguage.T("右眼脸颊内吸", "右目の頬を吸い込む", "Right eye cheek suck") + " (" + key + ")";
                case "CheekSuckLeft": return VrntfUiLanguage.T("左眼脸颊内吸", "左目の頬を吸い込む", "Left eye cheek suck") + " (" + key + ")";
                case "JawOpen": return VrntfUiLanguage.T("下颌张开（张嘴）", "顎を開く", "Jaw open") + " (" + key + ")";
                case "JawRight": return VrntfUiLanguage.T("下颌向右", "顎を右へ", "Jaw right") + " (" + key + ")";
                case "JawLeft": return VrntfUiLanguage.T("下颌向左", "顎を左へ", "Jaw left") + " (" + key + ")";
                case "JawForward": return VrntfUiLanguage.T("下颌向前", "顎を前へ", "Jaw forward") + " (" + key + ")";
                case "JawBackward": return VrntfUiLanguage.T("下颌向后", "顎を後ろへ", "Jaw backward") + " (" + key + ")";
                case "JawClench": return VrntfUiLanguage.T("咬紧牙关", "歯を食いしばる", "Jaw clench") + " (" + key + ")";
                case "JawMandibleRaise": return VrntfUiLanguage.T("下颌上提", "下顎を上げる", "Jaw mandible raise") + " (" + key + ")";
                case "MouthClosed": return VrntfUiLanguage.T("闭嘴", "口を閉じる", "Mouth closed") + " (" + key + ")";
                case "LipSuckUpperRight": return VrntfUiLanguage.T("右眼上唇内吸", "右目の上唇を吸い込む", "Right eye Upper lip suck") + " (" + key + ")";
                case "LipSuckUpperLeft": return VrntfUiLanguage.T("左眼上唇内吸", "左目の上唇を吸い込む", "Left eye Upper lip suck") + " (" + key + ")";
                case "LipSuckLowerRight": return VrntfUiLanguage.T("右眼下唇内吸", "右目の下唇を吸い込む", "Right eye Lower lip suck") + " (" + key + ")";
                case "LipSuckLowerLeft": return VrntfUiLanguage.T("左眼下唇内吸", "左目の下唇を吸い込む", "Left eye Lower lip suck") + " (" + key + ")";
                case "LipSuckCornerRight": return VrntfUiLanguage.T("右眼嘴角内吸", "右目の口角を吸い込む", "Right eye Corner lip suck") + " (" + key + ")";
                case "LipSuckCornerLeft": return VrntfUiLanguage.T("左眼嘴角内吸", "左目の口角を吸い込む", "Left eye Corner lip suck") + " (" + key + ")";
                case "LipFunnelUpperRight": return VrntfUiLanguage.T("右眼上唇收成漏斗形", "右目の上唇を漏斗形にする", "Right eye Upper lip funnel") + " (" + key + ")";
                case "LipFunnelUpperLeft": return VrntfUiLanguage.T("左眼上唇收成漏斗形", "左目の上唇を漏斗形にする", "Left eye Upper lip funnel") + " (" + key + ")";
                case "LipFunnelLowerRight": return VrntfUiLanguage.T("右眼下唇收成漏斗形", "右目の下唇を漏斗形にする", "Right eye Lower lip funnel") + " (" + key + ")";
                case "LipFunnelLowerLeft": return VrntfUiLanguage.T("左眼下唇收成漏斗形", "左目の下唇を漏斗形にする", "Left eye Lower lip funnel") + " (" + key + ")";
                case "LipPuckerUpperRight": return VrntfUiLanguage.T("右眼上唇嘟起", "右目の上唇をすぼめる", "Right eye Upper lip pucker") + " (" + key + ")";
                case "LipPuckerUpperLeft": return VrntfUiLanguage.T("左眼上唇嘟起", "左目の上唇をすぼめる", "Left eye Upper lip pucker") + " (" + key + ")";
                case "LipPuckerLowerRight": return VrntfUiLanguage.T("右眼下唇嘟起", "右目の下唇をすぼめる", "Right eye Lower lip pucker") + " (" + key + ")";
                case "LipPuckerLowerLeft": return VrntfUiLanguage.T("左眼下唇嘟起", "左目の下唇をすぼめる", "Left eye Lower lip pucker") + " (" + key + ")";
                case "MouthUpperUpRight": return VrntfUiLanguage.T("右眼上唇上提", "右目の上唇を上げる", "Right eye upper lip up") + " (" + key + ")";
                case "MouthUpperUpLeft": return VrntfUiLanguage.T("左眼上唇上提", "左目の上唇を上げる", "Left eye upper lip up") + " (" + key + ")";
                case "MouthUpperDeepenRight": return VrntfUiLanguage.T("右眼上唇上提加深", "右目の上唇を深く上げる", "Right eye upper lip deepen") + " (" + key + ")";
                case "MouthUpperDeepenLeft": return VrntfUiLanguage.T("左眼上唇上提加深", "左目の上唇を深く上げる", "Left eye upper lip deepen") + " (" + key + ")";
                case "NoseSneerRight": return VrntfUiLanguage.T("右眼鼻梁皱起", "右目の小鼻にしわを寄せる", "Right eye nose sneer") + " (" + key + ")";
                case "NoseSneerLeft": return VrntfUiLanguage.T("左眼鼻梁皱起", "左目の小鼻にしわを寄せる", "Left eye nose sneer") + " (" + key + ")";
                case "MouthLowerDownRight": return VrntfUiLanguage.T("右眼下唇下拉", "右目の下唇を下げる", "Right eye lower lip down") + " (" + key + ")";
                case "MouthLowerDownLeft": return VrntfUiLanguage.T("左眼下唇下拉", "左目の下唇を下げる", "Left eye lower lip down") + " (" + key + ")";
                case "MouthUpperRight": return VrntfUiLanguage.T("右眼上唇角上提", "右目の上口角を上げる", "Right eye upper mouth corner up") + " (" + key + ")";
                case "MouthUpperLeft": return VrntfUiLanguage.T("左眼上唇角上提", "左目の上口角を上げる", "Left eye upper mouth corner up") + " (" + key + ")";
                case "MouthLowerRight": return VrntfUiLanguage.T("右眼下唇角下拉", "右目の下口角を下げる", "Right eye lower mouth corner down") + " (" + key + ")";
                case "MouthLowerLeft": return VrntfUiLanguage.T("左眼下唇角下拉", "左目の下口角を下げる", "Left eye lower mouth corner down") + " (" + key + ")";
                case "MouthCornerPullRight": return VrntfUiLanguage.T("右眼嘴角向后拉（微笑）", "右目の口角を引く（微笑み）", "Right eye smile corner pull") + " (" + key + ")";
                case "MouthCornerPullLeft": return VrntfUiLanguage.T("左眼嘴角向后拉（微笑）", "左目の口角を引く（微笑み）", "Left eye smile corner pull") + " (" + key + ")";
                case "MouthCornerSlantRight": return VrntfUiLanguage.T("右眼嘴角斜向上扬", "右目の口角を斜め上へ", "Right eye slanted smile") + " (" + key + ")";
                case "MouthCornerSlantLeft": return VrntfUiLanguage.T("左眼嘴角斜向上扬", "左目の口角を斜め上へ", "Left eye slanted smile") + " (" + key + ")";
                case "MouthFrownRight": return VrntfUiLanguage.T("右眼嘴角下撇", "右目の口角を下げる", "Right eye frown") + " (" + key + ")";
                case "MouthFrownLeft": return VrntfUiLanguage.T("左眼嘴角下撇", "左目の口角を下げる", "Left eye frown") + " (" + key + ")";
                case "MouthStretchRight": return VrntfUiLanguage.T("右眼嘴角横向拉宽", "右目の口角を横に広げる", "Right eye mouth stretch") + " (" + key + ")";
                case "MouthStretchLeft": return VrntfUiLanguage.T("左眼嘴角横向拉宽", "左目の口角を横に広げる", "Left eye mouth stretch") + " (" + key + ")";
                case "MouthDimpleRight": return VrntfUiLanguage.T("右眼嘴角酒窝", "右目の口角にえくぼ", "Right eye mouth dimple") + " (" + key + ")";
                case "MouthDimpleLeft": return VrntfUiLanguage.T("左眼嘴角酒窝", "左目の口角にえくぼ", "Left eye mouth dimple") + " (" + key + ")";
                case "MouthRaiserUpper": return VrntfUiLanguage.T("上唇上提", "上唇を上げる", "Upper lip raiser") + " (" + key + ")";
                case "MouthRaiserLower": return VrntfUiLanguage.T("下唇下拉", "下唇を下げる", "Lower lip raiser") + " (" + key + ")";
                case "MouthPressRight": return VrntfUiLanguage.T("右眼嘴角压紧", "右目の口角を押し付ける", "Right eye mouth press") + " (" + key + ")";
                case "MouthPressLeft": return VrntfUiLanguage.T("左眼嘴角压紧", "左目の口角を押し付ける", "Left eye mouth press") + " (" + key + ")";
                case "MouthTightenerRight": return VrntfUiLanguage.T("右眼嘴角收紧", "右目の口角を締める", "Right eye mouth tightener") + " (" + key + ")";
                case "MouthTightenerLeft": return VrntfUiLanguage.T("左眼嘴角收紧", "左目の口角を締める", "Left eye mouth tightener") + " (" + key + ")";
                case "TongueOut": return VrntfUiLanguage.T("吐舌", "舌を出す", "Tongue out") + " (" + key + ")";
                case "TongueUp": return VrntfUiLanguage.T("舌尖向上", "舌先を上へ", "Tongue up") + " (" + key + ")";
                case "TongueDown": return VrntfUiLanguage.T("舌尖向下", "舌先を下へ", "Tongue down") + " (" + key + ")";
                case "TongueRight": return VrntfUiLanguage.T("舌头向右", "舌を右へ", "Tongue right") + " (" + key + ")";
                case "TongueLeft": return VrntfUiLanguage.T("舌头向左", "舌を左へ", "Tongue left") + " (" + key + ")";
                case "TongueRoll": return VrntfUiLanguage.T("卷舌", "舌を丸める", "Tongue roll") + " (" + key + ")";
                case "TongueBendDown": return VrntfUiLanguage.T("舌尖向下弯", "舌先を下へ曲げる", "Tongue bend down") + " (" + key + ")";
                case "TongueCurlUp": return VrntfUiLanguage.T("舌尖向上卷", "舌先を上へ巻く", "Tongue curl up") + " (" + key + ")";
                case "TongueSquish": return VrntfUiLanguage.T("舌头压扁", "舌を平たくする", "Tongue squish") + " (" + key + ")";
                case "TongueFlat": return VrntfUiLanguage.T("舌头放平", "舌を平らにする", "Tongue flat") + " (" + key + ")";
                case "TongueTwistRight": return VrntfUiLanguage.T("舌头向右扭转", "舌を右にひねる", "Tongue twist right") + " (" + key + ")";
                case "TongueTwistLeft": return VrntfUiLanguage.T("舌头向左扭转", "舌を左にひねる", "Tongue twist left") + " (" + key + ")";
                case "SoftPalateClose": return VrntfUiLanguage.T("软腭闭合", "軟口蓋を閉じる", "Soft palate close") + " (" + key + ")";
                case "ThroatSwallow": return VrntfUiLanguage.T("吞咽", "飲み込む", "Throat swallow") + " (" + key + ")";
                case "NeckFlexRight": return VrntfUiLanguage.T("右侧颈部弯曲", "右首を曲げる", "Neck flex right") + " (" + key + ")";
                case "NeckFlexLeft": return VrntfUiLanguage.T("左侧颈部弯曲", "左首を曲げる", "Neck flex left") + " (" + key + ")";
                default: return key;
            }
        }
    }
}
