"""Original two-note pluck for BTC Monitor. No external audio required."""
from math import sin,cos,pi,exp
import wave,struct
rate=44100
def pluck(t,f):
 if t<=0:return 0.
 phase=2*pi*f*t
 return (1-exp(-720*t))*exp(-8.5*t)*(sin(phase)+.21*exp(-14*t)*sin(2.001*phase)+.095*exp(-21*t)*sin(3.002*phase)+.09*sin(.5*phase))
samples=[]
for i in range(round(.70*rate)):
 t=i/rate
 value=.53*(pluck(t,783.991)+.90*pluck(t-.148,1174.659))
 value*=min(1,max(0,(.70-t)/.038))**2
 samples.extend([round(value*32767)]*2)
with wave.open('BTC_Chime.wav','wb') as out:
 out.setparams((2,2,rate,len(samples)//2,'NONE','not compressed'))
 out.writeframes(struct.pack('<%dh'%len(samples),*samples))
