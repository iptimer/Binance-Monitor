set -eu
ref=build/.NETFramework/v4.8
app=BTC_Market_Monitor_v2.9.0.exe
test -f "$ref/mscorlib.dll"
compile48(){
 mcs -noconfig -nostdlib -r:"$ref/mscorlib.dll,$ref/System.dll,$ref/System.Core.dll,$ref/System.Drawing.dll,$ref/System.Windows.Forms.dll,$ref/System.Xml.dll,$ref/System.Web.Extensions.dll" "$@"
}
compile48 -resource:BTC_Chime.wav,BTC_Chime.wav -optimize+ -platform:x64 -target:winexe -out:"$app" App.cs Feed.cs Analysis.cs Structure.cs Walls.cs Focus.cs Live.cs Signals.cs Reaction.cs Panel.cs Preload.cs Overview.cs Exhaustion.cs Advance.cs Emergency.cs Scenario.cs ScenarioView.cs Output.cs Options.cs 
python3 verify.py
mcs -r:Mono.Cecil.dll CheckRefs.cs
mono CheckRefs.exe "$app" "$ref"
compile48 -out:tests.exe -r:"$app" Tests.cs ExtraTests.cs OverviewTests.cs ExhaustionTests.cs AdvanceTests.cs EmergencyTests.cs ScenarioTests.cs
mono tests.exe
