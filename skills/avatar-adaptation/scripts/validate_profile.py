#!/usr/bin/env python3
"""Validate a VRNFT_Patcher avatar profile JSON.

Usage:
    python validate_profile.py --profile Profiles/Eku.json --shapes shape_names.txt
    python validate_profile.py --profile Profiles/NewAvatar.json --allow-null

shape_names.txt must contain one exact Body Mesh blend-shape name per line.
Do not strip trailing spaces when checking: names such as "MT_HEAD_MTH_bee " are significant.
"""
from __future__ import annotations
import argparse, json, sys
from pathlib import Path

CANONICAL = [
    'EyeLookOutRight',
    'EyeLookInRight',
    'EyeLookUpRight',
    'EyeLookDownRight',
    'EyeLookOutLeft',
    'EyeLookInLeft',
    'EyeLookUpLeft',
    'EyeLookDownLeft',
    'EyeClosedRight',
    'EyeClosedLeft',
    'EyeDilationRight',
    'EyeDilationLeft',
    'EyeConstrictRight',
    'EyeConstrictLeft',
    'EyeSquintRight',
    'EyeSquintLeft',
    'EyeWideRight',
    'EyeWideLeft',
    'BrowPinchRight',
    'BrowPinchLeft',
    'BrowLowererRight',
    'BrowLowererLeft',
    'BrowInnerUpRight',
    'BrowInnerUpLeft',
    'BrowOuterUpRight',
    'BrowOuterUpLeft',
    'NasalDilationRight',
    'NasalDilationLeft',
    'NasalConstrictRight',
    'NasalConstrictLeft',
    'CheekSquintRight',
    'CheekSquintLeft',
    'CheekPuffRight',
    'CheekPuffLeft',
    'CheekSuckRight',
    'CheekSuckLeft',
    'JawOpen',
    'JawRight',
    'JawLeft',
    'JawForward',
    'JawBackward',
    'JawClench',
    'JawMandibleRaise',
    'MouthClosed',
    'LipSuckUpperRight',
    'LipSuckUpperLeft',
    'LipSuckLowerRight',
    'LipSuckLowerLeft',
    'LipSuckCornerRight',
    'LipSuckCornerLeft',
    'LipFunnelUpperRight',
    'LipFunnelUpperLeft',
    'LipFunnelLowerRight',
    'LipFunnelLowerLeft',
    'LipPuckerUpperRight',
    'LipPuckerUpperLeft',
    'LipPuckerLowerRight',
    'LipPuckerLowerLeft',
    'MouthUpperUpRight',
    'MouthUpperUpLeft',
    'MouthUpperDeepenRight',
    'MouthUpperDeepenLeft',
    'NoseSneerRight',
    'NoseSneerLeft',
    'MouthLowerDownRight',
    'MouthLowerDownLeft',
    'MouthUpperRight',
    'MouthUpperLeft',
    'MouthLowerRight',
    'MouthLowerLeft',
    'MouthCornerPullRight',
    'MouthCornerPullLeft',
    'MouthCornerSlantRight',
    'MouthCornerSlantLeft',
    'MouthFrownRight',
    'MouthFrownLeft',
    'MouthStretchRight',
    'MouthStretchLeft',
    'MouthDimpleRight',
    'MouthDimpleLeft',
    'MouthRaiserUpper',
    'MouthRaiserLower',
    'MouthPressRight',
    'MouthPressLeft',
    'MouthTightenerRight',
    'MouthTightenerLeft',
    'TongueOut',
    'TongueUp',
    'TongueDown',
    'TongueRight',
    'TongueLeft',
    'TongueRoll',
    'TongueBendDown',
    'TongueCurlUp',
    'TongueSquish',
    'TongueFlat',
    'TongueTwistRight',
    'TongueTwistLeft',
    'SoftPalateClose',
    'ThroatSwallow',
    'NeckFlexRight',
    'NeckFlexLeft'
]

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('--profile', required=True)
    ap.add_argument('--shapes', help='UTF-8 text file, one exact blend-shape name per line')
    ap.add_argument('--allow-null', action='store_true')
    args=ap.parse_args()
    p=Path(args.profile)
    try: data=json.loads(p.read_text(encoding='utf-8-sig'))
    except Exception as e: print('ERROR reading JSON:',e); return 1
    errors=[]
    if not isinstance(data,dict): errors.append('root must be an object')
    for k in ('id','displayName','match','mappings'):
        if k not in data: errors.append('missing field: '+k)
    m=data.get('mappings',{})
    if not isinstance(m,dict): errors.append('mappings must be an object'); m={}
    missing=[k for k in CANONICAL if k not in m]
    extra=[k for k in m if k not in CANONICAL]
    if missing: errors.append('missing canonical keys: '+', '.join(missing))
    if extra: errors.append('non-canonical keys: '+', '.join(extra))
    nonnull=0; nulls=[]; bad=[]
    for k in CANONICAL:
        if k not in m: continue
        v=m[k]
        if v is None or v=='':
            nulls.append(k)
            if not args.allow_null: errors.append('null mapping not allowed: '+k)
        elif not isinstance(v,str): errors.append('mapping must be string or null: '+k)
        else: nonnull+=1
    if args.shapes:
        names=set(Path(args.shapes).read_text(encoding='utf-8-sig').splitlines())
        for k in CANONICAL:
            v=m.get(k)
            if isinstance(v,str) and v and v not in names: bad.append((k,v))
        if bad:
            for k,v in bad: errors.append('target shape missing on Body: %s -> %r'%(k,v))
    print('profile:',p)
    print('canonical:',len(CANONICAL),'present:',sum(k in m for k in CANONICAL),'non-null:',nonnull,'null:',len(nulls))
    if args.shapes: print('distinct real targets:',len({m[k] for k in CANONICAL if isinstance(m.get(k),str) and m[k]}))
    if nulls: print('null keys:',', '.join(nulls))
    if errors:
        print('INVALID'); [print(' -',e) for e in errors]; return 1
    print('VALID')
    return 0

if __name__=='__main__': sys.exit(main())
