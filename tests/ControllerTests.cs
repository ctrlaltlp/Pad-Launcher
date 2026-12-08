using System;
using System.Collections.Generic;
using System.Windows.Interop;
using PadLauncher;

public static class ControllerTests {
    static int checks;
    static void Check(bool ok,string name) { if(!ok) throw new Exception("FAILED: "+name); checks++; Console.WriteLine("PASS "+name); }
    static byte[] Report(int length,int id,int axes,int buttons) {
        var report=new byte[length]; report[0]=(byte)id;
        for(int i=0;i<4;i++) report[axes+i]=128;
        report[buttons]=8; return report;
    }
    [STAThread] public static int Main() {
        Launcher window=null;
        var reader=new PlayStationInput();
        try {
            var inputFlags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var sampleType=typeof(PlayStationInput).GetNestedType("Sample",System.Reflection.BindingFlags.NonPublic);
            var sample=Activator.CreateInstance(sampleType,true);
            sampleType.GetField("State").SetValue(sample,new PadState {LX=32767});
            var samples=(System.Collections.IDictionary)typeof(PlayStationInput).GetField("pads",inputFlags).GetValue(reader);
            var device=new IntPtr(123); samples.Add(device,sample);
            System.Threading.Thread.Sleep(1100);
            Check(reader.ReadAll().Count==1 && reader.ReadAll()[0].Value.LX==32767,"Unchanged held PlayStation input remains valid beyond one second");
            var messageArguments=new object[]{IntPtr.Zero,0x00fe,new IntPtr(2),device,false};
            typeof(PlayStationInput).GetMethod("OnMessage",inputFlags).Invoke(reader,messageArguments);
            Check(reader.ReadAll().Count==0,"PlayStation disconnect notification immediately clears held input");
#if NAVIGATION_DIAGNOSTICS
            var trace=new ControllerNavigationTrace();
            trace.Poll(1,true,true,new PadState {LX=32767},"fixture");
            trace.Frame(260,3,400,500); trace.Poll(270,false,false,new PadState(),null);
            var history=(System.Collections.ICollection)typeof(ControllerNavigationTrace).GetField("history",inputFlags).GetValue(trace);
            int traceCount=history.Count;
            for(int tick=300;tick<10000;tick+=250) trace.Poll(tick,false,false,new PadState(),null);
            Check(traceCount==3 && history.Count==traceCount,"Reporting a pause from another window preserves input and displayed-panel history");
#endif
            var repeat=new NavigationRepeat();
            Check(repeat.Update(1,false,0),"First navigation press responds immediately");
            repeat.CompleteMove(450);
            Check(!repeat.Update(1,false,466) && !repeat.Update(1,false,779),"Slow initial artwork rendering cannot cause an immediate second step");
            Check(repeat.Update(1,false,780),"A held direction repeats after the full initial delay");
            repeat.CompleteMove(1100);
            Check(!repeat.Update(1,false,1116) && repeat.Update(1,false,1225),"A delayed repeat frame does not produce catch-up steps");
            Check(!repeat.Update(0,false,1230) && repeat.Update(1,false,1240),"Release and a fresh press still respond immediately");
            repeat.CompleteMove(1240);
            Check(repeat.Update(-1,false,1250),"Changing direction responds immediately");
            repeat.Reset();
            Check(repeat.Update(1,true,0),"Fast stick responds immediately after reopening");
            repeat.CompleteMove(200);
            Check(!repeat.Update(1,true,309) && repeat.Update(1,true,310),"Fast stick preserves its three-times-faster initial repeat delay");
            repeat.CompleteMove(310);
            Check(!repeat.Update(1,true,351) && repeat.Update(1,true,352),"Fast stick preserves its three-times-faster held repeat rate");
            repeat.Reset(); repeat.Update(1,true,0,1); repeat.CompleteMove(0);
            Check(!repeat.Update(1,true,329,1) && repeat.Update(1,true,330,1),"User-selected 1x right stick speed matches normal repeat delay");
            repeat.Reset(); repeat.Update(1,true,0,5); repeat.CompleteMove(0);
            Check(!repeat.Update(1,true,65,5) && repeat.Update(1,true,66,5),"User-selected 5x right stick speed changes repeat timing");
            repeat.Reset(); repeat.Update(1,false,0,10); repeat.CompleteMove(0);
            Check(!repeat.Update(1,false,329,10) && repeat.Update(1,false,330,10),"Right-stick setting does not change d-pad speed");
            var speeds=new Settings {LeftStickSpeed=4,RightStickSpeed=7};
            Check(ControllerNavigation.NormalSpeed(new PadState {LX=25000},1,false,4,speeds)==4,"Left stick uses its own configured speed");
            Check(ControllerNavigation.NormalSpeed(new PadState {Buttons=0x0008},1,false,4,speeds)==1,"D-pad stays at normal speed when left stick speed changes");
            Check(ControllerNavigation.NormalSpeed(new PadState {LY=25000},-4,true,4,speeds)==4 && ControllerNavigation.NormalSpeed(new PadState {Buttons=0x0001},-4,true,4,speeds)==1,"Grid row navigation distinguishes left stick from d-pad");
            repeat.Reset(); repeat.Update(1,false,0,7,4); repeat.CompleteMove(0);
            Check(!repeat.Update(1,false,82,7,4) && repeat.Update(1,false,83,7,4),"Configured left stick multiplier changes repeat timing");
            repeat.Reset(); repeat.Update(1,true,0,7,4); repeat.CompleteMove(0);
            Check(!repeat.Update(1,true,47,7,4) && repeat.Update(1,true,48,7,4),"Right stick timing remains independent from the left stick multiplier");
            Check(new Settings().LeftStickSpeed==5 && new Settings().RightStickSpeed==5,"Both sticks default to 5x speed");
            var savedSpeeds=Storage.Json().Deserialize<Settings>("{\"LeftStickSpeed\":2,\"RightStickSpeed\":3}");
            Check(savedSpeeds.LeftStickSpeed==2 && savedSpeeds.RightStickSpeed==3,"Explicitly saved stick speeds survive the default change");
            var listSettings=new Settings();
            Check(ControllerNavigation.ListSwitchEnabled(listSettings),"Vertical list switching is always enabled outside Grid");
            Check(ControllerNavigation.ListDirection(new PadState {Buttons=1},listSettings)==1 && ControllerNavigation.ListDirection(new PadState {Buttons=2},listSettings)==-1,"D-pad up selects next list and down selects previous");
            Check(ControllerNavigation.ListDirection(new PadState {LY=25000},listSettings)==1 && ControllerNavigation.ListDirection(new PadState {LY=-25000},listSettings)==-1,"Left stick up/down selects lists");
            Check(ControllerNavigation.ListDirection(new PadState {Buttons=1},listSettings)==1 && ControllerNavigation.ListDirection(new PadState {LY=-25000},listSettings)==-1,"Both mode accepts either input");
            Check(ControllerNavigation.ListDirection(new PadState {Buttons=3},listSettings)==0 && ControllerNavigation.ListDirection(new PadState {LY=16000},listSettings)==0,"Opposed buttons and stick dead zone cannot change lists");
            bool listFast;
            Check(ControllerNavigation.InputDirection(new PadState {LX=25000,LY=25000},listSettings,5,out listFast)==1,"Horizontal browsing takes priority over diagonal list switching");
            Check(ControllerNavigation.InputDirection(new PadState {LY=-25000},listSettings,5,out listFast)==-ControllerNavigation.ListStep && !listFast,"List changes have a separate repeat action from game moves");
            Check(ControllerNavigation.InputDirection(new PadState {RY=25000},listSettings,5,out listFast)==0,"Right stick never switches lists vertically");
            listSettings.CarouselLayout="grid";
            Check(ControllerNavigation.ListDirection(new PadState {Buttons=1},listSettings)==0 && ControllerNavigation.InputDirection(new PadState {Buttons=1},listSettings,5,out listFast)==-5,"Grid retains row navigation even with list switching enabled");
            Check(ControllerNavigation.KeyDirection(System.Windows.Input.Key.Up,false,5,true)==ControllerNavigation.ListStep && ControllerNavigation.KeyDirection(System.Windows.Input.Key.Down,true,5,true)==5,"Mapped arrows distinguish list switches from Grid rows");
            var router=new ControllerRouter(); PadState routed; string routedSource;
            var pads=new List<KeyValuePair<string,PadState>> {new KeyValuePair<string,PadState>("pad0",new PadState()),new KeyValuePair<string,PadState>("pad1",new PadState {Buttons=0x1000})};
            Check(router.Select(pads,out routed,out routedSource) && routedSource=="pad1" && routed.Buttons==0x1000,"An idle first controller does not block a second controller");
            pads[0]=new KeyValuePair<string,PadState>("pad0",new PadState {Buttons=0x4000});
            Check(router.Select(pads,out routed,out routedSource) && routedSource=="pad1","Simultaneous input keeps the current controller until it releases");
            pads[1]=new KeyValuePair<string,PadState>("pad1",new PadState());
            Check(router.Select(pads,out routed,out routedSource) && routedSource=="pad0","Another controller takes over when the current controller releases");
            pads.RemoveAt(0);
            Check(router.Select(pads,out routed,out routedSource) && routedSource=="pad1","Disconnecting the current controller leaves other controllers usable");
            pads.Clear();
            Check(!router.Select(pads,out routed,out routedSource) && routedSource==null,"Disconnecting every controller clears input");
            Check(SonyReports.Model(0x054c,0x05c4)==SonyPadModel.DualShock4 && SonyReports.Model(0x054c,0x09cc)==SonyPadModel.DualShock4,"Identify both DualShock 4 revisions");
            Check(SonyReports.Model(0x054c,0x0ce6)==SonyPadModel.DualSense && SonyReports.Model(0x054c,0x0df2)==SonyPadModel.DualSense,"Identify DualSense and DualSense Edge");
            Check(SonyReports.Model(0x1234,0x05c4)==SonyPadModel.Unknown && SonyReports.Model(0x054c,0xffff)==SonyPadModel.Unknown,"Unrecognised HID devices are not interpreted as Sony controllers");
            PadState state;
            var ds4=Report(64,1,1,5);
            Check(SonyReports.Decode(SonyPadModel.DualShock4,ds4,out state) && state.Buttons==0 && state.LX==0 && state.RX==0,"Neutral DualShock 4 USB report");
            byte[] faces={0x20,0x40,0x10,0x80}; ushort[] expected={0x1000,0x2000,0x4000,0x8000};
            string[] labels={"Cross","Circle","Square","Triangle"};
            for(int i=0;i<faces.Length;i++) {
                ds4[5]=(byte)(faces[i]|8); SonyReports.Decode(SonyPadModel.DualShock4,ds4,out state);
                Check(state.Buttons==expected[i],labels[i]+" maps to its existing launcher action");
            }
            ushort[] hats={1,9,8,10,2,6,4,5,0};
            for(int i=0;i<hats.Length;i++) {
                ds4[5]=(byte)i; SonyReports.Decode(SonyPadModel.DualShock4,ds4,out state);
                Check((state.Buttons&15)==hats[i],"D-pad hat position "+i);
            }
            ds4[5]=8; ds4[6]=0x23; ds4[1]=0; ds4[2]=255; ds4[3]=255; ds4[4]=0;
            SonyReports.Decode(SonyPadModel.DualShock4,ds4,out state);
            Check(state.LX==Int16.MinValue && state.RX==Int16.MaxValue && state.LY==-32767 && state.RY==32767,"Both sticks preserve direction and full-scale values");
            Check(state.Buttons==0x0310,"L1, R1 and Options map to collections and hints");
            var ds4bt=Report(78,0x11,3,7); ds4bt[7]=0x28;
            Check(SonyReports.Decode(SonyPadModel.DualShock4,ds4bt,out state) && state.Buttons==0x1000 && state.LX==0,"DualShock 4 Bluetooth report header offset");
            var ds5=Report(64,1,1,8); ds5[8]=0x48; ds5[5]=37; ds5[6]=211;
            Check(SonyReports.Decode(SonyPadModel.DualSense,ds5,out state) && state.Buttons==0x2000 && state.LT==37 && state.RT==211,"DualSense USB buttons and trigger offsets");
            var ds5bt=Report(78,0x31,2,9); ds5bt[9]=0x18; ds5bt[4]=255;
            Check(SonyReports.Decode(SonyPadModel.DualSense,ds5bt,out state) && state.Buttons==0x4000 && state.RX==32767,"DualSense Bluetooth report header offset and right stick");
            var simple=Report(10,1,1,5); simple[5]=0x88;
            Check(SonyReports.Decode(SonyPadModel.DualSense,simple,out state) && state.Buttons==0x8000,"DualSense initial simple Bluetooth report");
            Check(!SonyReports.Decode(SonyPadModel.DualSense,new byte[9],out state) && !SonyReports.Decode(SonyPadModel.DualShock4,null,out state),"Truncated and null reports are rejected safely");
            Check(!SonyReports.Decode(SonyPadModel.DualSense,Report(64,0x31,2,9),out state) && !SonyReports.Decode(SonyPadModel.DualShock4,Report(64,0x11,3,7),out state),"Truncated extended Bluetooth reports are rejected");
            Check(!SonyReports.Decode(SonyPadModel.DualSense,new byte[78],out state),"Unrecognised report IDs cannot produce button actions");
            ds5[8]=8; ds5[10]=1;
            Check(SonyReports.Decode(SonyPadModel.DualSense,ds5,out state) && (state.Buttons&0x0400)!=0,"Native PS button report decodes correctly");
            window=new Launcher(true,true);
            var arcFlags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var arcPopupWindow=new System.Windows.Controls.Primitives.Popup();
            typeof(Launcher).GetField("arcOnly",arcFlags).SetValue(window,true);
            typeof(Launcher).GetField("arcPopup",arcFlags).SetValue(window,arcPopupWindow);
            typeof(Launcher).GetField("arcSlots",arcFlags).SetValue(window,new List<ArcSlot> {
                new ArcSlot {Kind="list",Target="one"},new ArcSlot {Kind="list",Target="two"},new ArcSlot {Kind="list",Target="three"}
            });
            typeof(Launcher).GetField("arcSelectedIndex",arcFlags).SetValue(window,0);
            var arcInput=typeof(Launcher).GetMethod("HandleArcInput",arcFlags);
            arcInput.Invoke(window,new object[]{new PadState {Buttons=1},100L});
            Check((int)typeof(Launcher).GetField("arcSelectedIndex",arcFlags).GetValue(window)==1,"Arc D-pad up selects the next list");
            arcInput.Invoke(window,new object[]{new PadState {Buttons=2},400L});
            Check((int)typeof(Launcher).GetField("arcSelectedIndex",arcFlags).GetValue(window)==0,"Arc D-pad down selects the previous list");
            arcInput.Invoke(window,new object[]{new PadState {LY=20000},800L});
            Check((int)typeof(Launcher).GetField("arcSelectedIndex",arcFlags).GetValue(window)==1,"Arc left stick up selects the next list");
            arcInput.Invoke(window,new object[]{new PadState {LY=-20000},1100L});
            Check((int)typeof(Launcher).GetField("arcSelectedIndex",arcFlags).GetValue(window)==0,"Arc left stick down selects the previous list");
            Check(Launcher.ArcVisualOffset(1,0,3)<0,"Arc draws the next list above the current list");
            Check(Launcher.ArcVisualOffset(2,0,3)>0,"Arc draws the previous list below the current list");
            arcPopupWindow.IsOpen=false;
            var handle=new WindowInteropHelper(window).EnsureHandle();
            Check(reader.Start(handle),"Register native gamepad input on an invisible launcher window");
            reader.Stop(); string identity;
            Check(!reader.Read(out state,out identity),"Stopping native input clears cached controller state");
            Check(!window.IsVisible,"Native controller registration does not display the overlay");
            Console.WriteLine(checks+" controller checks passed."); return 0;
        } catch(Exception e) { Console.Error.WriteLine(e); return 1; }
        finally { reader.Stop(); if(window!=null) window.ExitApp(); }
    }
}
