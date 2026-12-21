using System;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Map=System.Collections.Generic.Dictionary<string,object>;
public class WallState{
 public long Time;public double Price;public int Refills;public bool Faded;public string Text;
}
public class Walls{
 public readonly Tape Future=new Tape(),Spot=new Tape();
 public readonly SpreadMeter Spread=new SpreadMeter();
 public readonly Focus FlowFocus=new Focus();
 long last,started,down,lastTrade;double price,baseQty,amount;
 List<long> hits=new List<long>();
 bool faded;
 public readonly Walls Bid;
 public Walls():this(true){}
 Walls(bool root){if(root)Bid=new Walls(false);}
 public Walls(CancellationToken t):this(){

  Task.Run(()=>Loop("spot",false,t));
  Task.Run(()=>Loop("market/ws/btcusdc@aggTrade",false,t));
 }
 void Reset(){price=baseQty=amount=0;down=lastTrade=started=0;hits.Clear();faded=false;}
 public void Trade(long t,double p,double q){
  lock(hits){if(p==price&&t>=started&&t>=last-2000){if(t-lastTrade>2000)amount=0;amount+=q;lastTrade=t;}}
 }
 public void Book(long t,Dictionary<double,double> asks){
  lock(hits){
   if(t<=last||asks.Count<3)return;
   if(t-last>2500)Reset();
   last=t;
   if(price>0&&(price>asks.Keys.Max()||price<asks.Keys.Min()||t-started>180000))Reset();
   if(price==0){
    var wall=asks.OrderByDescending(p=>p.Value).First();
    double med=asks.Values.OrderBy(x=>x).ElementAt(asks.Count/2);
    if(wall.Value<Math.Max(1,5*med))return;
    price=wall.Key;baseQty=wall.Value;started=t;return;
   }
   hits.RemoveAll(x=>t-x>120000);
   double size=asks.ContainsKey(price)?asks[price]:0;
   if(down==0){
    if(size>baseQty){baseQty=size;started=t;amount=0;}
    if(size<=baseQty*.4&&amount>=baseQty*.4&&t-lastTrade<=2000){down=t;amount=0;}
    else if(size<=baseQty*.4&&t-lastTrade>2000&&t-started>5000)Reset();
   }else if(size>=baseQty*.8){
    if(t-down<=5000)hits.Add(t);
    down=0;amount=0;faded=false;
   }else if(t-down>=5000){faded=true;if(t-down>20000)Reset();}
  }
 }
 public WallState State(long now){
  lock(hits){
   if(last==0||now-last>3000||last>now+2000)return new WallState{Text="호가 수신 대기"};
   string text=price<=0?"뚜렷한 벽 미감지":price.ToString("N1")+" · "+(faded?"5초 미보충":down!=0?"잔량 감소":hits.Count>0?"재보충 "+hits.Count+"회":"관찰 중");
   return new WallState{Text=text,Time=last,Price=price,Refills=hits.Count,Faded=faded};
  }
 }
 public void Dispatch(Map m,bool book,long t){
  if(book){
   var asks=((object[])m["a"]).Cast<object[]>().ToDictionary(x=>Read.D(x[0]),x=>Read.D(x[1]));
   var bids=((object[])m["b"]).Cast<object[]>().ToDictionary(x=>Read.D(x[0]),x=>Read.D(x[1]));
   if(asks.Count>0&&bids.Count>0)Spread.Update(t,asks.Keys.Min()-bids.Keys.Max());
   Book(t,asks);Bid.Book(t,bids);
  }else{
   // Buyer maker means the sell order took liquidity on the bid.
   var side=(bool)m["m"]?Bid:this;
   double p=Read.D(m["p"]),q=Read.D(m["q"]);
   side.Trade(t,p,q);
   if(m.ContainsKey("a"))Future.Push(Convert.ToInt64(m["a"]),t,p,q,!(bool)m["m"]);
   if(m.ContainsKey("a"))FlowFocus.Add(Convert.ToInt64(m["a"]),t,p,q,!(bool)m["m"]);
  }
 }
 void Clear(){lock(hits){last=0;Reset();}}
 async Task Loop(string path,bool book,CancellationToken stop){
  while(!stop.IsCancellationRequested){
   try{
    using(var ws=new ClientWebSocket())
    using(var c=CancellationTokenSource.CreateLinkedTokenSource(stop)){
     c.CancelAfter(12000);await ws.ConnectAsync(new Uri(path=="spot"?"wss://stream.binance.com:443/ws/btcusdc@aggTrade":"wss://fstream.binance.com/"+path),c.Token).ConfigureAwait(false);
     byte[] buf=new byte[32768];bool startup=true;
     while(!stop.IsCancellationRequested){
      WebSocketReceiveResult r;int n=0;c.CancelAfter(30000);
      do{r=await ws.ReceiveAsync(new ArraySegment<byte>(buf,n,buf.Length-n),c.Token).ConfigureAwait(false);
       n+=r.Count;if(n>=buf.Length||r.MessageType!=WebSocketMessageType.Text)throw new FormatException();
      }while(!r.EndOfMessage);
      var m=(Map)Read.Json(Encoding.UTF8.GetString(buf,0,n));
      if((string)m["s"]!="BTCUSDC")continue;
      long t=Convert.ToInt64(m["T"]);
      if(path=="spot")Spot.Push(Convert.ToInt64(m["a"]),t,Read.D(m["p"]),Read.D(m["q"]),!(bool)m["m"]);
      else Dispatch(m,book,t);
      if(startup&&!book){startup=false;(path=="spot"?Spot:Future).Preload(path=="spot",stop);}
     }
    }
   }catch(Exception){}finally{if(path=="spot")Spot.Reset();else{if(!book){FlowFocus.Reset();Future.Reset();}else Spread.Reset();Clear();Bid.Clear();}}
   try{await Task.Delay(10000,stop).ConfigureAwait(false);}catch(OperationCanceledException){return;}
  }
 }
}
