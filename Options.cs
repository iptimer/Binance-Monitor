using System;
using System.Windows.Forms;
using System.Drawing;
sealed class Options:Form{
 public Assumptions Value;
 readonly NumericUpDown qty,feeIn,feeOut,minutes;
 readonly ComboBox devices;
 readonly Label result;
 Color ink=Color.FromArgb(237,245,255),card=Color.FromArgb(28,43,64);
 Label TextAt(string str,int x,int y,int w,int h){
  var label=new Label{Text=str,ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft};
  label.SetBounds(x,y,w,h);Controls.Add(label);return label;
 }
 NumericUpDown Field(string name,int y,int places,decimal min,decimal max,decimal step,decimal value){
  TextAt(name,18,y,209,31);
  var field=new NumericUpDown{DecimalPlaces=places,Minimum=min,Maximum=max,Increment=step,Value=value,
   BackColor=card,ForeColor=ink,TextAlign=HorizontalAlignment.Right};
  field.SetBounds(232,y+3,147,30);Controls.Add(field);return field;
 }
 Button ActionButton(string label,int x,int y,int width){
  var button=new Button{Text=label,BackColor=card,ForeColor=ink,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
  button.FlatAppearance.BorderSize=0;button.SetBounds(x,y,width,36);Controls.Add(button);return button;
 }
 public Options(Assumptions c){
  Text="모의 손익과 소리 설정";BackColor=Color.FromArgb(11,16,26);
  Font=new Font("Malgun Gothic",15,FontStyle.Regular,GraphicsUnit.Pixel);
  StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;AutoScaleMode=AutoScaleMode.None;
  MaximizeBox=MinimizeBox=false;ClientSize=new Size(400,449);
  TextAt("모의 계산에만 적용됩니다. 주문은 전송하지 않습니다.",18,8,375,30).ForeColor=Color.LightSkyBlue;
  qty=Field("가정 수량 (BTC)",46,3,.001m,1000,.001m,c.Quantity);
  feeIn=Field("진입 수수료율 (%)",84,4,0,1,.005m,c.FeeIn);
  feeOut=Field("청산 수수료율 (%)",122,4,0,1,.005m,c.FeeOut);
  minutes=Field("최대 보유 시간 (분)",160,0,1,60,5,c.Minutes);
  TextAt("펀딩비와 체결가 차이는 제외합니다.\n수량·비용·시간을 바꾸면 모의 추적이 초기화됩니다.",18,194,375,51).ForeColor=Color.LightSteelBlue;
  TextAt("알림음 출력 장치",18,251,370,26);
  devices=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,BackColor=card,ForeColor=ink};
  devices.Items.AddRange(Output.Devices());devices.SelectedIndex=Math.Max(0,devices.Items.IndexOf(c.Device));
  devices.SetBounds(18,282,361,30);Controls.Add(devices);
  var test=ActionButton("소리 테스트",18,321,109);
  result=TextAt("음소거 중에도 테스트할 수 있습니다.",137,314,252,50);
  test.Click+=(s,e)=>{
   result.Text="전송 중";
   Output.Play(devices.Text,msg=>{
    try{BeginInvoke((Action)(()=>{if(!IsDisposed)result.Text=msg;}));}catch(InvalidOperationException){}
   });
  };
  TextAt("안 들리면 장치와 Windows 볼륨 믹서를 확인하세요.",18,362,375,27).ForeColor=Color.LightSteelBlue;
  var cancel=ActionButton("취소",18,399,110);cancel.DialogResult=DialogResult.Cancel;CancelButton=cancel;
  var save=ActionButton("저장",248,399,131);save.BackColor=Color.FromArgb(35,89,147);AcceptButton=save;
  save.Click+=(s,e)=>{
   Value=new Assumptions{Quantity=qty.Value,FeeIn=feeIn.Value,FeeOut=feeOut.Value,Minutes=(int)minutes.Value,Device=devices.SelectedIndex==0?"":devices.Text};
   DialogResult=DialogResult.OK;
  };
 }
}
