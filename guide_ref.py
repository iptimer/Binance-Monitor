# Offline cross-check of the two latest confirmed zone anchors and their ATR widths.
import json,pandas as pd,numpy as np
from pathlib import Path
x=pd.DataFrame(json.loads(Path('samples/guide.json').read_text())).iloc[:,:6].astype(float)
x.columns=['time','open','high','low','close','volume']
x.index=pd.to_datetime(x.time,unit='ms',utc=True)
end=x.index[-1]
result=[]
for minutes in [5,10]:
 interval=str(minutes)+'min'
 t=end.floor(interval)
 q=x.loc[x.index<t].resample(interval).agg(dict(open='first',high='max',low='min',close='last',volume='sum')).tail(4800//minutes)
 tr=pd.concat([q.high-q.low,(q.high-q.close.shift()).abs(),(q.low-q.close.shift()).abs()],axis=1).max(axis=1)
 tr.iloc[199]=tr.iloc[:200].mean()
 atr=tr.iloc[199:].ewm(alpha=1/200,adjust=False).mean()
 vol=np.sign(q.close-q.open).replace(0,np.nan).ffill().fillna(1)*q.volume
 for kind in (1,-1):
  z=q.close*kind
  ok=(z.shift(20)==z.rolling(41).max())&(z.shift(20)>z.rolling(20).max())
  match=ok & ((-kind*vol) > ((-kind*vol).rolling(2).max()/2.5)) & q.index.isin(atr.index)
  t0=q[match].index[-1]
  result.append([minutes,kind,int(t.value//10**6),int(t0.value//10**6+minutes*60000),q.close.shift(20).at[t0],atr.at[t0]])
print(result)
Path('samples/zone_ref.json').write_text(json.dumps(result))
