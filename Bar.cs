using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Windows.Forms;

partial class Desktop {
    const int W=586, Full=540, Small=66;
    ComboBox listening;
    CheckBox free;
    Button options;
    bool sticky,holding,releasing;
    DateTime wakeUntil=DateTime.MinValue;
    bool inTest;
    int autoScrolls;
    bool Smart {get{return mode.SelectedIndex==3;}}
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,string text);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll",EntryPoint="SendMessageW")] static extern IntPtr DragBar(IntPtr h,int msg,IntPtr w,IntPtr l);
    static bool ScrollWindow(IntPtr window,IntPtr child){
        return child!=IntPtr.Zero && GetAncestor(child,2)==window && Shortcut.Browser(AppName(window));
    }
    static bool Routine(Step step,int count){
        return count<2 && (step.action=="up" || step.action=="down");
    }
    bool CanScroll(Step step,IntPtr window,IntPtr child){
        return Routine(step,autoScrolls) && ScrollWindow(window,child);
    }
    bool Ready(){
        if(!Planner.ValidModel(provider.Text,model.Text.Trim())){
            output.Text="Select a supported local model. Cloud tags are disabled.";return false;
        }
        if(provider.Text=="Ollama")return true;
        if(secret.Text.Trim().Length==0){output.Text="Enter your Gemini API key beside the model. Offline commands work without one.";return false;}
        if(!free.Checked){output.Text="Confirm the key belongs to a project without billing in AI Studio. GlideDesk cannot check your billing status.";return false;}
        return true;
    }
    void Shape(){
        int d=Height==Small?64:38;
        using(var path=new GraphicsPath()){
            path.AddArc(0,0,d,d,180,90);path.AddArc(Width-d,0,d,d,270,90);
            path.AddArc(Width-d,Height-d,d,d,0,90);path.AddArc(0,Height-d,d,d,90,90);
            path.CloseFigure();
            var old=Region;Region=new Region(path);if(old!=null)old.Dispose();
        }
    }
    void LayoutBar(bool open){
        ClientSize=new Size(W,open?Full:Small);
        options.Text=open?"Fold":"Options";
        foreach(Control c in Controls)if(c.Top>=Small)c.Visible=open;
        var a=Screen.FromControl(this).WorkingArea;
        if(!inTest)Location=new Point(Math.Max(a.Left,Math.Min(Left,a.Right-Width)),Math.Max(a.Top,Math.Min(Top,a.Bottom-Height)));
        Shape();
    }
    void Expand(){if(Height!=Full)LayoutBar(true);}
    Label Caption(string title,int x,int y,int width){
        var label=Put(new Label(),title,x,y,width,24);
        label.Font=new Font("Segoe UI",9,FontStyle.Bold);label.BackColor=Ink;label.ForeColor=Mint;
        return label;
    }
    void BuildBar(Label brand,Label hint,Label help){
        DoubleBuffered=true;StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        Location=new Point(area.Left+(area.Width-W)/2,area.Top+16);
        BackColor=Ink;
        brand.Text="Glide";brand.SetBounds(16,16,65,35);
        brand.Font=new Font("Segoe UI",12,FontStyle.Bold);
        brand.TextAlign=ContentAlignment.MiddleCenter;brand.Cursor=Cursors.SizeAll;
        brand.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left){ReleaseCapture();DragBar(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}
        };
        input.SetBounds(89,18,232,30);input.BorderStyle=BorderStyle.FixedSingle;
        input.HandleCreated+=delegate {SendMessage(input.Handle,0x1501,new IntPtr(1),"Ask Glide or dictate");};
        mic.SetBounds(328,15,53,36);
        run.SetBounds(387,15,53,36);run.Text="Run";
        foreach(Control c in Controls){
            if(c is Button && c.Text=="Stop")c.SetBounds(446,15,53,36);
            if(c is Button && c.Text=="Demo")c.SetBounds(362,481,92,35);
        }
        options=Btn("Options",505,15,70,delegate {LayoutBar(Height==Small);input.Focus();});
        options.Font=new Font("Segoe UI",9);
        route.SetBounds(20,70,546,25);
        Caption("CONTROL",20,102,157);Caption("VOICE INPUT",190,102,190);Caption("VISION",398,102,170);
        mode.SetBounds(20,126,158,32);
        listening=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",190,126,195,32);
        listening.AccessibleName="Voice input";
        listening.Items.AddRange(new object[]{"Push to talk","Continuous","Hey Glide","Wispr Flow"});
        listening.SelectedIndex=0;
        listening.SelectedIndexChanged+=delegate {
            Stop(VoiceHelp());input.Focus();
        };
        provider.SetBounds(398,126,168,32);
        Caption("MODEL",20,166,215);Caption("SESSION API KEY",248,166,214);
        model.SetBounds(20,190,217,30);secret.SetBounds(248,190,218,30);check.SetBounds(478,187,88,35);
        free=Put(new CheckBox(),"I verified this Gemini project has no billing account",20,230,546,30);
        free.BackColor=Ink;
        secret.TextChanged+=delegate {free.Checked=false;};
        display.SetBounds(20,268,338,31);spoken.SetBounds(370,268,196,31);
        prefs.SetBounds(20,310,446,30);save.SetBounds(478,307,88,35);
        output.SetBounds(20,352,546,76);
        approve.SetBounds(20,438,221,35);
        hint.SetBounds(256,436,310,48);hint.Text="Ctrl+Alt+G   Focus task\r\nCtrl+Alt+S   Stop everything";
        help.SetBounds(20,485,334,40);help.Text="Ctrl+Alt+D   Voice    /    Enter   Run";
        Btn("Quit",466,481,100,delegate {Close();});
        mic.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(listening.SelectedIndex==0 && e.Button==MouseButtons.Left){
                holding=true;BeginVoice(0);
            }
        };
        mic.MouseUp+=delegate {if(holding)EndHold();};
        mic.MouseCaptureChanged+=delegate {if(holding && !mic.Capture)EndHold();};
        mic.Click+=delegate {if(listening.SelectedIndex!=0)ToggleMic();};
        LayoutBar(false);
        SizeChanged+=delegate {Shape();};
    }
    string VoiceHelp(){
        switch(listening.SelectedIndex){
            case 1:return "Mic toggles local listening. Say one request at a time. Say stop to mute. Smart can run browser shortcuts.";
            case 2:return "Select Mic, then say Hey Glide followed by a request in the same sentence. Say stop to mute.";
            case 3:return "Use your Wispr Flow shortcut in the task field, review the transcript, then press Enter. Flow runs separately.";
            default:return "Hold Mic while speaking, release to finish, then press Enter. Ctrl+Alt+D toggles one dictation.";
        }
    }
    void Silence(){
        sticky=false;holding=false;releasing=false;wakeUntil=DateTime.MinValue;
        var old=speech;speech=null;
        mic.Text="Mic";mic.BackColor=PanelColor;mic.ForeColor=Color.White;
        if(old!=null){
            try{old.RecognizeAsyncCancel();}catch(InvalidOperationException){}
            old.Dispose();
        }
    }
    internal static bool CheckSpeechEngine(){
        try{
            var list=SpeechRecognitionEngine.InstalledRecognizers();
            if(list.Count==0)return false;
            using(var r=new SpeechRecognitionEngine(list[0])){
                var phrase=new GrammarBuilder{Culture=list[0].Culture};
                phrase.Append("hey glide next tab");
                r.LoadGrammar(new Grammar(phrase));
                var result=r.EmulateRecognize("hey glide next tab");
                return result!=null && Interpret(result.Text,true,1)=="next tab";
            }
        }catch{return false;}
    }
    void EndHold(){
        holding=false;
        if(speech==null || releasing)return;
        releasing=true;
        try{speech.RecognizeAsyncStop();}catch(InvalidOperationException){Silence();}
    }
    void ToggleMic(){
        if(speech!=null){Stop("Microphone off.");return;}
        if(listening.SelectedIndex==3){Stop(VoiceHelp());input.Focus();input.SelectAll();return;}
        BeginVoice(listening.SelectedIndex);
    }
    internal static string Interpret(string phrase,bool wake,float confidence){
        string text=phrase.Trim().TrimEnd('.','!','?').Trim();
        if(text.Equals("stop",StringComparison.OrdinalIgnoreCase))return "stop";
        if(confidence<0.70f)return "";
        if(wake){
            var prefix=System.Text.RegularExpressions.Regex.Match(text,@"^hey[\s,]+glide[\s,:]+",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if(!prefix.Success)return "";
            text=text.Substring(prefix.Length).Trim();
        }
        return text;
    }
    void Heard(string phrase,float confidence,int channel){
        if(channel==2 && confidence>=0.70f && phrase.Trim().TrimEnd('.',',','!','?').Equals("hey glide",StringComparison.OrdinalIgnoreCase)){
            if(active==null && Enabled && (voice==null || voice.State!=System.Speech.Synthesis.SynthesizerState.Speaking)){
                Quiet();wakeUntil=DateTime.UtcNow.AddSeconds(6);
                output.Text="Listening for your next request for six seconds.";
            }
            return;
        }
        string text=Interpret(phrase,channel==2 && DateTime.UtcNow>=wakeUntil,confidence);
        if(text.Equals("stop",StringComparison.OrdinalIgnoreCase)){Stop("Stopped. Microphone off.");return;}
        if(text.Length==0 || active!=null || !Enabled || (channel!=0 && (secret.Focused || prefs.Focused || model.Focused)))return;
        if(voice!=null && voice.State==System.Speech.Synthesis.SynthesizerState.Speaking){
            return;
        }
        wakeUntil=DateTime.MinValue;
        input.Text=text;
        if(channel==0){output.Text="Review the transcript and press Enter.";input.Focus();return;}
        if(Shortcut.Match(text)!=null || (provider.Text=="Ollama" || (secret.Text.Length>0 && free.Checked))){
            StartTask();
        }else output.Text="Request captured. Set up vision or try a local shortcut. Say stop to mute.";
    }
    void BeginVoice(int channel){
        bool push=holding;
        Stop("");holding=push;
        if(!push)Expand();
        try{
            var available=SpeechRecognitionEngine.InstalledRecognizers();
            if(available.Count==0){
                Stop("Windows speech recognizer missing. Type here or use your Wispr Flow shortcut. Install Windows English speech support for voice modes.");
                input.Focus();input.SelectAll();return;
            }
            var recognizer=available[0];
            foreach(var r in available)if(r.Culture.TwoLetterISOLanguageName=="en"){recognizer=r;break;}
            var engine=speech=new SpeechRecognitionEngine(recognizer);
            sticky=channel!=0;
            engine.LoadGrammar(new DictationGrammar());
            if(channel!=0){
                var phrases=new Choices("scroll down","scroll up","next tab","previous tab","zoom in","zoom out","reset zoom","go to top","go to bottom","page up","page down","new tab","find on page","stop");
                var names=new GrammarBuilder{Culture=recognizer.Culture};
                if(channel==2)names.Append("hey glide");
                names.Append(phrases);
                engine.LoadGrammar(new Grammar(names));
                if(channel==2){
                    var wake=new GrammarBuilder{Culture=recognizer.Culture};
                    wake.Append("hey glide");engine.LoadGrammar(new Grammar(wake));
                }
            }
            engine.SetInputToDefaultAudioDevice();
            engine.SpeechRecognized+=delegate(object sender,SpeechRecognizedEventArgs e){
                if(IsDisposed || !IsHandleCreated || speech!=engine)return;
                BeginInvoke((Action)delegate {
                    if(speech==engine)Heard(e.Result.Text,e.Result.Confidence,channel);
                });
            };
            engine.RecognizeCompleted+=delegate(object sender,RecognizeCompletedEventArgs e){
                if(IsDisposed || !IsHandleCreated || speech!=engine)return;
                BeginInvoke((Action)delegate {
                    if(speech!=engine)return;
                    Silence();Expand();
                    if(e.Error!=null)output.Text="Recognition failed. Try Windows speech settings.";
                    else if(channel==0)output.Text="Microphone off. Check the text before pressing Enter.";
                    else output.Text="Listening ended.";
                });
            };
            mic.Text=sticky?"Live":"Talk";mic.BackColor=Color.LightSalmon;mic.ForeColor=Ink;
            output.Text=VoiceHelp();
            engine.RecognizeAsync(sticky?RecognizeMode.Multiple:RecognizeMode.Single);
        }catch(Exception ex){Stop("Voice unavailable. "+ex.Message);}
    }
}
