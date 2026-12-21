import numpy as np,pandas as pd,json
df=pd.DataFrame(json.load(open('samples/percentR.json'))).iloc[:,[0,2,3,4]].astype(float)
df.columns=['t','high','low','close']
df.index=pd.to_datetime(df.t,unit="ms",utc=True)
df=df.iloc[:-1]
for m in (5,10):
 a=df.resample(str(m)+'min').agg({'high':'max','low':'min','close':'last'})
 if m==10:
  a=a.loc[df.resample('10min').size()==2]
 def calc(q,n,s):
  top=q.high.rolling(n).max()
  low=q.low.rolling(n).min()
  return ((q.close-top)/(top-low)*100).ewm(span=s,adjust=False).mean()
 results=[]
 for end in range(200,len(a)+1):
  b=a.iloc[end-200:end];f=calc(b,21,7);s=calc(b,112,3)
  z=((f>=-20)&(s>=-20)).astype(int)-((f<=-80)&(s<=-80)).astype(int)
  d=-z.iloc[-2] if z.iloc[-2]!=z.iloc[-1] else 0
  results.append([int(b.index[-1].value//10**6+m*60000),f.iloc[-1],s.iloc[-1],int(z.iloc[-1]),int(d)])
 print(m,len(results),results[-1],[(r[0],r[-1]) for r in results if r[-1]][-8:])
 with open('samples/ref'+str(m)+'.json','w') as file:json.dump(results,file)
