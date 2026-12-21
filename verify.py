from pathlib import Path
import struct
raw=Path('BTC_Market_Monitor_v2.9.0.exe').read_bytes()
offset=struct.unpack_from('<I',raw,60)[0]
assert raw[:2]==b'MZ' and raw[offset:offset+6]==b'PE\0\0\x64\x86'
assert struct.unpack_from('<H',raw,offset+24+68)[0]==2
for name in ['BTCUSDC','btcusdc@forceOrder','@aggTrade','매수 우세','매도 우세','선물 추세','상단 저항','하단 지지','다시 위로 돌파 시도','다시 아래로 이탈 시도','지지선에서 반등','저항에 막혀 하락','단기만 과매도','둘 다 -50 아래','강한 하락','롱 위험','숏 위험','흡수 가능성']:
 assert name.encode('utf-16le') in raw,name
ui=Path('Overview.cs').read_text()+Path('App.cs').read_text()
for x in ['Page.','Btn(','중앙선','종가','상위 트레이더','CVD','정지','TabControl','DrawLines','TopSeries','롱 비중']:
 assert x not in ui,x
for x in ['topLongShortPositionRatio','globalLongShortAccountRatio','@depth20','/order?','powershell']:
 assert x.encode('utf-16le') not in raw,x
print('PASS single x64 window, compact controls, no tabs, portfolio or depth subscriptions')
assert 'Width=498,Height=974' in ui and 'FiveY=653,TenY=811' in ui
assert 'y<238||y>=274' in ui and 'AutoScrollPosition.Y' in ui and 'Box(card,14,61,470,213)' in ui
assert 61+213<282 and 282+32<320 and 320+209<538 and 538+105<653 and 653+148<811 and 811+148<974
assert 14+119*3+113==484 and 238+36==274 and 452+32<=484
assert 28+90<=119 and 119+111<239 and 239+231<=484
assert 'ZoneRow(y+71,guide.Resistance,1' in ui and 'ZoneRow(y+109,guide.Support,-1' in ui
print('PASS time strip, price levels, sound, guide rows and short monitor bounds')

assert 'SystemSounds' not in ui and 'SoundPlayer' not in ui and 'NoticeGate' not in Path('Advance.cs').read_text()
assert ui.count('Output.Play(')==1 and 'emergency.Update' in ui and 'Speaker(audible)' in ui
assert 'Rectangle(452,13,32,32)' in ui and 'Height=974' in ui and 'SND_MEMORY|SND_NODEFAULT' in Path('Emergency.cs').read_text()
assert Path('BTC_Chime.wav').read_bytes() in raw
plans=Path('ScenarioView.cs').read_text()
assert 'Card(14,sim.Long' in plans and 'Card(253,sim.Short' in plans and 14+231<253 and 253+231==484
assert 'Keys.F8' in ui and 'Output.Devices()' in Path('Options.cs').read_text()
assert 'waveOutWrite' in Path('Output.cs').read_text()
print('PASS readable side panels, audio test and device selector')
print('PASS embedded chime, unified gate and small speaker geometry')
