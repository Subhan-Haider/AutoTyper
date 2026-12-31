using System;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Threading;
using System.Windows.Interop;

class Ghost {
    [StructLayout(LayoutKind.Explicit, Size=40)]
    struct Input {
        [FieldOffset(0)] public int type;
        [FieldOffset(8)] public ushort key;
        [FieldOffset(10)] public ushort scan;
        [FieldOffset(12)] public int flags;
    }
    [DllImport("user32.dll")] static extern uint SendInput(uint n, Input[] data, int size);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    void Tap(int key, char ch='\0', bool ctrl=false) {
        var down=new Input{type=1,key=(ushort)key,scan=ch,flags=key==0?4:0};
        var up=down; up.flags|=2;
        var c=new Input{type=1,key=17};
        var release=c; release.flags=2;
        var inputs=ctrl?new[]{c,down,up,release}:new[]{down,up};
        if(target==IntPtr.Zero || GetForegroundWindow()!=target) throw new InvalidOperationException();
        if(SendInput((uint)inputs.Length,inputs,40)!=inputs.Length) throw new InvalidOperationException();
    }
    Window window;
    RichTextBox editor;
    DispatcherTimer timer=new DispatcherTimer();
    Random random=new Random();
    List<Tuple<char,int>> text=new List<Tuple<char,int>>();
    int speed,accuracy,repeats,index,style;
    bool erase,loop;
    DateTime due;
    IntPtr target;
    T Find<T>(string name) where T:class {return (T)window.FindName(name);}
    void Status(string value){Find<TextBlock>("Status").Text=value;}
    const int CountdownSeconds=3, RepeatGapSeconds=1;
    static double IntervalMs(int wpm){return 12000.0/wpm;}
    int characters, letters;
    void UpdateCount(){
        string raw=new TextRange(editor.Document.ContentStart,editor.Document.ContentEnd).Text.Replace("\r\n","\n");
        characters=raw.Length-(raw.EndsWith("\n")?1:0);
        letters=0;
        foreach(char ch in raw)if(char.IsLetter(ch))letters++;
        UpdateEstimate();
    }
    void UpdateEstimate(){
        var label=Find<TextBlock>("Count");
        label.Text=characters+(characters==1?" character":" characters");
        if(characters==0)return;
        int wpm,percent,rounds;
        if(!Number("Speed",600,out wpm)||!Number("Accuracy",100,out percent))return;
        if(Find<CheckBox>("Loop").IsChecked==true){
            label.Text+="  •  Continuous";
            return;
        }
        if(!Number("Repeat",9999,out rounds))return;
        // The first character is immediate. Each simulated typo adds one interval.
        double intervals=characters-1+letters*((100-percent)/100.0);
        long seconds=(long)Math.Ceiling(CountdownSeconds+(rounds-1)*RepeatGapSeconds+
                                       rounds*intervals*IntervalMs(wpm)/1000);
        string duration=seconds<60?seconds+"s":seconds<3600?
            seconds/60+"m "+seconds%60+"s":seconds/3600+"h "+seconds/60%60+"m";
        label.Text+="  •  Est. "+duration;
    }
    void ReadText(){
        text.Clear();
        for(var p=editor.Document.ContentStart;p!=null;p=p.GetNextContextPosition(LogicalDirection.Forward)){
            var context=p.GetPointerContext(LogicalDirection.Forward);
            if(context==TextPointerContext.Text){
                int mask=0;
                if((FontWeight)p.Parent.GetValue(TextElement.FontWeightProperty)>=FontWeights.SemiBold)mask|=1;
                if((FontStyle)p.Parent.GetValue(TextElement.FontStyleProperty)==FontStyles.Italic)mask|=2;
                var lines=p.Parent.GetValue(Inline.TextDecorationsProperty) as TextDecorationCollection;
                if(lines!=null)foreach(var line in lines)if(line.Location==TextDecorationLocation.Underline)mask|=4;
                foreach(char ch in p.GetTextInRun(LogicalDirection.Forward))text.Add(Tuple.Create(ch,mask));
            }else if(context==TextPointerContext.ElementEnd && (p.Parent is Paragraph || p.Parent is LineBreak))
                text.Add(Tuple.Create('\n',0));
        }
        if(text.Count>0 && text[text.Count-1].Item1=='\n')text.RemoveAt(text.Count-1);
    }
    void Format(int next){
        for(int i=0;i<3;i++)if(((style^next)&(1<<i))!=0)Tap("BIU"[i],'\0',true);
        style=next;
    }
    bool Number(string name,int max,out int value){
        return int.TryParse(Find<TextBox>(name).Text,out value)&&value>0&&value<=max;
    }
    bool countingDown;
    void Start(IntPtr initialWindow){
        if(timer.IsEnabled)return;
        if(!Number("Speed",600,out speed)){Status("Use 1–600 WPM");return;}
        if(!Number("Accuracy",100,out accuracy)){Status("Use 1–100%");return;}
        loop=Find<CheckBox>("Loop").IsChecked==true;
        if(!loop&&!Number("Repeat",9999,out repeats)){Status("Use 1–9999 repeats");return;}
        ReadText();
        if(text.Count==0){Status("Enter text first");editor.Focus();return;}
        target=initialWindow;index=style=0;erase=false;
        countingDown=true;
        Find<Button>("Start").Content="Stop (Esc)";
        Find<UniformGrid>("Settings").IsEnabled=false;
        editor.IsReadOnly=true;
        Find<Button>("Clear").IsEnabled=Find<Button>("Paste").IsEnabled=false;
        due=DateTime.UtcNow.AddSeconds(CountdownSeconds);
        Status("Starting in 3s");
        timer.Start();
    }
    void Stop(string reason){
        timer.Stop();
        if(target!=IntPtr.Zero && target==GetForegroundWindow()){
            try{Format(0);}catch(InvalidOperationException){reason="Input blocked";}
        }
        Status(reason);
        Find<Button>("Start").Content="Start typing";
        Find<UniformGrid>("Settings").IsEnabled=true;
        editor.IsReadOnly=false;
        Find<Button>("Clear").IsEnabled=Find<Button>("Paste").IsEnabled=true;
    }
    bool CheckTarget(IntPtr active, IntPtr own, bool beforeDeadline){
        if(target!=IntPtr.Zero){
            if(active==target)return true;
            Stop("Focus changed");
            return false;
        }
        if(!beforeDeadline){
            Stop("Select a window sooner");
            return false;
        }
        if(active!=IntPtr.Zero && active!=own)target=active;
        return true;
    }
    void Tick(){
        if(GetAsyncKeyState(27)<0){Stop("Stopped");return;}
        var now=DateTime.UtcNow;
        if(!CheckTarget(GetForegroundWindow(),new WindowInteropHelper(window).Handle,countingDown && now<due))return;
        if(countingDown){
            if(now<due){Status("Starting in "+Math.Ceiling((due-now).TotalSeconds)+"s");return;}
            countingDown=false;
            Status("Typing");
        }
        if(now<due)return;
        if(GetAsyncKeyState(17)<0 || GetAsyncKeyState(18)<0 ||
           GetAsyncKeyState(91)<0 || GetAsyncKeyState(92)<0)return;
        try{
            var item=text[index];
            Format(item.Item2);
            char ch=item.Item1;
            if(!erase && char.IsLetter(ch) && random.Next(100)>=accuracy){
                Tap(0,(char)random.Next(97,123));erase=true;
            }else{
                if(erase){Tap(8);erase=false;}
                if(ch=='\n')Tap(13);
                else if(ch=='\t')Tap(9);
                else Tap(0,ch);
                if(++index==text.Count){
                    if(!loop && --repeats==0){Stop("Done");return;}
                    index=0;due=now.AddSeconds(RepeatGapSeconds);return;
                }
            }
            due=now.AddMilliseconds(IntervalMs(speed));
        }catch(InvalidOperationException){Stop("Input blocked");}
    }
    const int StartId=1, WM_HOTKEY=0x312;
    const uint Alt=1, Control=2, NoRepeat=0x4000;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    IntPtr OnMessage(IntPtr hwnd,int message,IntPtr id,IntPtr data,ref bool handled){
        if(message==WM_HOTKEY && id.ToInt32()==StartId){
            handled=true;
            if(!timer.IsEnabled){
                var active=GetForegroundWindow();
                if(active==IntPtr.Zero || active==hwnd)Status("Focus the destination first");
                else Start(active);
            }
        }
        return IntPtr.Zero;
    }
    void RegisterShortcut(){
        var hwnd=new WindowInteropHelper(window).Handle;
        var source=HwndSource.FromHwnd(hwnd);
        if(!RegisterHotKey(hwnd,StartId,Control|Alt|NoRepeat,'S')){
            Find<TextBlock>("Hint").Text="Ctrl+Alt+S unavailable. Click Start typing. Esc stops typing.";
            return;
        }
        source.AddHook(OnMessage);
        Find<TextBlock>("Hint").Text="Ctrl+Alt+S in the destination window   •   3-second delay   •   Esc to stop";
        window.Closing+=delegate{
            UnregisterHotKey(hwnd,StartId);
            source.RemoveHook(OnMessage);
        };
    }
    void PasteTextOnly(object sender, DataObjectPastingEventArgs e){
        // Rich clipboard formats can contain images even without a bitmap format.
        foreach(string format in new[]{DataFormats.UnicodeText,DataFormats.Text}){
            if(!e.SourceDataObject.GetDataPresent(format,false))continue;
            e.FormatToApply=format;
            Status("Ready");
            return;
        }
        e.CancelCommand();
        Status("Text only");
    }
    void Run(){
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("ui"))
            window=(Window)XamlReader.Load(stream);
        editor=Find<RichTextBox>("Editor");
        DataObject.AddPastingHandler(editor,PasteTextOnly);
        editor.TextChanged+=delegate{UpdateCount();};
        foreach(string field in new[]{"Speed","Accuracy","Repeat"})
            Find<TextBox>(field).TextChanged+=delegate{UpdateEstimate();};
        UpdateCount();
        Find<Button>("Clear").Click+=delegate{editor.Document.Blocks.Clear();editor.Focus();};
        Find<Button>("Paste").Click+=delegate{editor.Focus();editor.Paste();};
        Find<Button>("Start").Click+=delegate(object sender,RoutedEventArgs e){
            if(!timer.IsEnabled)Start(IntPtr.Zero);
            else if(!countingDown || DateTime.UtcNow>=due.AddSeconds(-CountdownSeconds).AddMilliseconds(500))
                Stop("Stopped");
        };
        var loopBox=Find<CheckBox>("Loop");
        loopBox.Click+=delegate{
            Find<TextBox>("Repeat").IsEnabled=loopBox.IsChecked!=true;
            UpdateEstimate();
        };
        timer.Interval=TimeSpan.FromMilliseconds(10);
        timer.Tick+=delegate{Tick();};
        window.SourceInitialized+=delegate{RegisterShortcut();};
        window.Closed+=delegate{timer.Stop();};
        new Application().Run(window);
    }
    [STAThread] static void Main(){new Ghost().Run();}
}


