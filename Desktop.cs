using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;

class Desktop : Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,int x,int y,int data,UIntPtr extra);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    static readonly Color Ink=Color.FromArgb(21,25,37), PanelColor=Color.FromArgb(39,46,64), Mint=Color.FromArgb(117,234,198);
    TextBox input, output, model, secret, prefs;
    Button run, mic, approve;
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    ComboBox mode, display;
    CheckBox spoken;
    Screen[] screens;
    Screen chosen;
    System.Speech.Synthesis.SpeechSynthesizer voice;
    bool Guide {get{return mode.SelectedIndex==0;}}
    bool Preview {get{return mode.SelectedIndex==1;}}
    Label route;
    Button save;
    bool SameDisplay(){
        foreach(var d in Screen.AllScreens)
            if(d.DeviceName==chosen.DeviceName && d.Bounds==chosen.Bounds)return true;
        return false;
    }
    void Say(string text){
        if(!spoken.Checked || speech!=null)return;
        try {
            if(voice==null)voice=new System.Speech.Synthesis.SpeechSynthesizer();
            voice.SpeakAsyncCancelAll();
            voice.SpeakAsync(text);
        }catch{spoken.Checked=false;output.AppendText("\r\nWindows voice unavailable.");}
    }
    void Quiet(){if(voice!=null)try{voice.SpeakAsyncCancelAll();}catch{}}
    void Finish(string text){Stop(text);Say(text);}
    void LockSetup(bool locked){
        check.Enabled=save.Enabled=mode.Enabled=display.Enabled=provider.Enabled=model.Enabled=prefs.Enabled=!locked;
        secret.Enabled=!locked && provider.Text!="Ollama";
    }
    ComboBox provider;
    Button check;
    CancellationTokenSource active;
    SpeechRecognitionEngine speech;
    Form marker;
    Step pending;
    IntPtr focus, target;
    Rectangle screen;
    Point spot;
    string history, originalFrame;
    int turns;
    string sessionProvider;
    readonly string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GlideDesk","preferences.txt");
    T Put<T>(T c,string label,int x,int y,int w,int h) where T:Control {
        c.Text=label; c.SetBounds(x,y,w,h);
        c.BackColor=PanelColor; c.ForeColor=Color.White;
        if(c is Button) {var b=(Button)(object)c;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;}
        if(c is TextBox) ((TextBox)(object)c).BorderStyle=BorderStyle.FixedSingle;
        Controls.Add(c);return c;
    }
    Button Btn(string name,int x,int y,int w,EventHandler fn) {
        var b=Put(new Button(),name,x,y,w,35);b.Click+=fn;return b;
    }
    Desktop(bool testing=false) {
        Text="GlideDesk   /   Windows assistant"; TopMost=true;
        AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false; BackColor=Ink; Font=new Font("Segoe UI",10);
        ClientSize=new Size(490,530);
        var brand=Put(new Label(),"GLIDE  /  DESK",18,14,165,28);
        brand.Font=new Font("Segoe UI",13,FontStyle.Bold);brand.ForeColor=Mint;brand.BackColor=Ink;
        mode=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",180,11,135,30);
        mode.Items.AddRange(new object[]{"Guide","Dry run","Supervised"});
        mode.SelectedIndex=0;mode.AccessibleName="Control mode";
        display=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",18,128,267,30);
        display.AccessibleName="Display to share";
        screens=Screen.AllScreens;
        foreach(var d in screens){
            int index=display.Items.Add("Display "+(display.Items.Count+1)+"  /  "+d.Bounds.Width+"x"+d.Bounds.Height+(d.Primary?"  Main":""));
            if(d.Primary)display.SelectedIndex=index;
        }
        spoken=Put(new CheckBox(),"Speak replies",295,128,176,30);
        spoken.CheckedChanged+=delegate {if(!spoken.Checked)Quiet();};
        route=Put(new Label(),"",18,164,453,28);
        route.BackColor=Ink;route.ForeColor=Mint;
        provider=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",325,11,146,30);
        provider.Items.AddRange(new object[]{"Gemini","Ollama","OpenAI"});
        provider.AccessibleName="Model provider";
        model=Put(new TextBox(),"",18,52,163,27);
        secret=Put(new TextBox(),"",190,52,190,27);secret.UseSystemPasswordChar=true;
        model.AccessibleName="Vision model";
        check=Btn("Test",390,49,81,delegate {TestProvider();});
        provider.SelectedIndexChanged+=delegate {
            string name=provider.Text;
            secret.Clear();secret.Enabled=name!="Ollama";
            secret.AccessibleName=name+" API key";
            model.Text=name=="Gemini"?"gemini-3.8-flash":name=="OpenAI"?"gpt-4o-mini":"qwen3-vl:4b";
            output.Text=secret.Enabled?"Enter your "+name+" API key beside the model. Test sends a sample image only. API charges may apply.\r\nType a task or use Dictate. Demo works offline.":"Start Ollama with a vision model. Select Test to send a sample image to this PC.";
        };
        prefs=Put(new TextBox(),!testing && File.Exists(config)?File.ReadAllText(config):"Give concise instructions in English.",18,88,366,26);
        prefs.AccessibleName="Custom instructions";
        save=Btn("Save",390,87,81,delegate {
            try {Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,prefs.Text);output.Text="Instructions saved locally.";}
            catch(Exception ex){output.Text=ex.Message;}
        });
        input=Put(new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical},"",18,192,453,65);
        input.AccessibleName="Task or correction";
        input.TextChanged+=delegate {
            route.Text=String.IsNullOrWhiteSpace(input.Text)?"Try 'next tab' or 'scroll down' offline":
                Shortcut.Match(input.Text)!=null?"OFFLINE   /   No screen or API needed":"VISION   /   Screen access requested on Start";
        };
        route.Text="Try 'next tab' or 'scroll down' offline";
        input.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Control && e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;StartTask();}
        }; input.TextChanged+=delegate {if(active!=null)Stop("Task edited. Press Start to re-plan.");};
        mic=Btn("Dictate",18,269,99,delegate {Dictate();});
        run=Btn("Start",125,269,130,delegate {StartTask();});run.BackColor=Mint;run.ForeColor=Ink;
        Btn("Stop",263,269,95,delegate {Stop("Stopped. No further steps.");}).ForeColor=Color.LightSalmon;
        Btn("Demo",366,269,105,delegate {Stop("Demo • This ring marks the Start button. No screen capture or model used.");Mark(run.PointToScreen(new Point(65,17)));});
        output=Put(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical},
            "Write a task above or select Dictate. Guide only shows where to act. Uncheck it to approve individual actions.\r\nLocal mode requires Ollama. Try Demo without a model.",18,317,453,114);
        approve=Btn("Approve step",18,444,214,delegate {Apply();});approve.Enabled=false;
        var hint=Put(new Label(),"Ctrl+Alt+G   Show\r\nCtrl+Alt+S   Stop",248,439,223,52);
        var help=Put(new Label(),"Ctrl+Enter   Start       Ctrl+Alt+D   Dictate",18,493,453,30);help.BackColor=Ink;help.ForeColor=Mint;hint.BackColor=Ink;hint.ForeColor=Mint;
        provider.SelectedIndex=0;
        mode.SelectedIndexChanged+=delegate {
            output.Text=Guide?"Follow the instructions yourself. GlideDesk will only point and explain.":
                Preview?"Preview one proposed action without sending any mouse or keyboard input. Vision tasks still share the selected display.":
                "Review the target and approve each step. Never approve sensitive actions.";
        };
        if(testing)return; Shown+=delegate {
            if(!RegisterHotKey(Handle,1,3,71) | !RegisterHotKey(Handle,2,3,83) | !RegisterHotKey(Handle,3,0x4003,68))
                output.AppendText("\r\nShortcut conflict. Use the window buttons.");
            input.Focus();
        };
        FormClosing+=delegate {Stop("");UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);UnregisterHotKey(Handle,3);if(voice!=null)voice.Dispose();};
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x312) {
            if(m.WParam.ToInt32()==2) Stop("Stopped via shortcut.");
            else if(m.WParam.ToInt32()==3){Reveal();Dictate();}
            else {Stop("Paused. Edit your task and start again.");Reveal();}
        }
        base.WndProc(ref m);
    }
    void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();}
    void ClearMark(){if(marker!=null){marker.Close();marker=null;}}
    void Mark(Point p){
        ClearMark();
        marker=new Form{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,TopMost=true,
            StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(p.X-22,p.Y-22,45,45),
            BackColor=Color.Magenta,TransparencyKey=Color.Magenta};
        marker.Paint+=delegate(object o,PaintEventArgs e){using(var pen=new Pen(Mint,5))e.Graphics.DrawEllipse(pen,4,4,36,36);};
        marker.Show();Activate();
        var current=marker;
        var timer=new System.Windows.Forms.Timer{Interval=3200};
        timer.Tick+=delegate {timer.Dispose();if(marker==current)ClearMark();};timer.Start();
    }
    void Silence(){
        if(speech==null)return;
        var s=speech;speech=null;s.RecognizeAsyncCancel();s.Dispose();mic.Text="Dictate";
    }
    void Dictate(){
        if(speech!=null){Silence();return;}
        Stop("Listening for one sentence. Review the transcript before starting.");
        try {
            var s=speech=new SpeechRecognitionEngine();
            s.LoadGrammar(new DictationGrammar()); s.SetInputToDefaultAudioDevice();
            s.RecognizeCompleted+=delegate(object sender,RecognizeCompletedEventArgs e){
                if(speech!=s || IsDisposed)return;
                BeginInvoke((Action)delegate {
                    if(speech!=s)return;
                    if(e.Error==null && !e.Cancelled && e.Result!=null)input.AppendText(" "+e.Result.Text);
                    Silence();output.Text="Review your request, then press Start.";
                });
            };
            s.RecognizeAsync(RecognizeMode.Single);mic.Text="Mute";
        }catch(Exception ex){Silence();output.Text="Windows speech unavailable. "+ex.Message;}
    }
    void Stop(string msg){
        if(active!=null){active.Cancel();active.Dispose();active=null;}
        Quiet();originalFrame=null;history=null;Silence();ClearMark();pending=null;approve.Enabled=false;
        LockSetup(false);
        run.Text="Start";output.Text=msg;
        if(!Visible && !Disposing && IsHandleCreated)Reveal();
    }
    internal static string Sample(){
        using(var b=new Bitmap(256,256))
        using(var g=Graphics.FromImage(b))
        using(var stream=new MemoryStream()){
            g.Clear(Color.White);
            g.FillEllipse(Brushes.Blue,48,48,160,160);
            b.Save(stream,ImageFormat.Jpeg);
            return Convert.ToBase64String(stream.ToArray());
        }
    }
    async void TestProvider(){
        Stop("");
        active=new CancellationTokenSource();
        var ct=active.Token;
        LockSetup(true);
        output.Text="Testing with a sample image. Your desktop is not captured.";
        try {
            var s=await Planner.Next(model.Text.Trim(),"Identify the color and shape in the image. Use action done and give just the English color and shape in reason.",Sample(),true,provider.Text,secret.Text.Trim(),ct);
            if(ct.IsCancellationRequested)return;
            string answer=s.reason.ToLowerInvariant();
            Stop(answer.Contains("blue") && answer.Contains("circle")?"Connected. Model recognized the blue circle. Ready for a task.":"Connected, but the image check was inconclusive. Try another vision model.");
        }catch(Exception ex){if(!ct.IsCancellationRequested)Stop(ex.GetBaseException().Message);}
    }
    static string AppName(IntPtr handle){
        uint id;
        if(GetWindowThreadProcessId(handle,out id)==0 || id==0)throw new Exception("No foreground target.");
        using(var app=Process.GetProcessById((int)id)){
            if(app.Id==Process.GetCurrentProcess().Id)throw new Exception("Select another window first.");
            return app.ProcessName;
        }
    }
    static bool ModifierHeld(){
        foreach(int key in new[]{16,17,18,91,92})if((GetAsyncKeyState(key)&0x8000)!=0)return true;
        return false;
    }
    async void Offline(Shortcut shortcut){
        if(Guide || Preview){Finish((Guide?"Offline guide. ":"Dry run. ")+shortcut.Hint);return;}
        active=new CancellationTokenSource();
        var ct=active.Token;
        LockSetup(true);
        try{
            Hide();await Task.Delay(250,ct);
            var window=GetForegroundWindow();
            string name=AppName(window);
            Reveal();
            if(!shortcut.Allowed(name)){Stop("This shortcut needs a supported browser in front.");return;}
            var answer=MessageBox.Show(this,shortcut.Hint+"\nTarget application: "+name+"\nNo screenshot or network request. Continue?",
                "Offline shortcut",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
            if(ct.IsCancellationRequested)return;
            if(answer!=DialogResult.Yes){Stop("Shortcut cancelled.");return;}
            Hide();await Task.Delay(250,ct);
            if(window!=GetForegroundWindow() || name!=AppName(window) || ModifierHeld()){
                Stop("Target or keyboard state changed. Shortcut cancelled.");return;
            }
            SendKeys.SendWait(shortcut.Keys);
            if(!ct.IsCancellationRequested)Finish("Shortcut sent to "+name+".");
        }catch(Exception ex){if(!ct.IsCancellationRequested)Stop(ex.Message);}
    }
    void StartTask(){
        Stop("");
        if(String.IsNullOrWhiteSpace(input.Text)){output.Text="Describe the task first.";return;}
        var local=Shortcut.Match(input.Text);
        if(local!=null){Offline(local);return;}
        chosen=screens[display.SelectedIndex];
        if(!SameDisplay()){Stop("Display layout changed. Reopen GlideDesk.");return;}
        sessionProvider=provider.Text;
        if(sessionProvider!="Ollama" && secret.Text.Trim()==""){output.Text="Enter your "+sessionProvider+" API key beside the model.";return;}
        if(MessageBox.Show(this,"Each step sends the entire selected display ("+display.Text+"), your instructions and step history to "+
            (sessionProvider=="Ollama"?"Ollama on this PC":sessionProvider+" (cloud API, charges may apply)")+". Close private content first. Up to 12 steps. Continue?",
            "Screen access",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
        active=new CancellationTokenSource();turns=0;history="";
        LockSetup(true);
        run.Text="Restart"; Observe(active.Token);
    }
    static string Snapshot(Rectangle r){
        using(var b=new Bitmap(r.Width,r.Height))
        using(var g=Graphics.FromImage(b))
        using(var stream=new MemoryStream()){
            g.CopyFromScreen(r.Location,Point.Empty,r.Size);
            int w=Math.Min(1600,r.Width);
            using(var small=new Bitmap(b,w,Math.Max(1,w*r.Height/r.Width)))small.Save(stream,ImageFormat.Jpeg);
            return Convert.ToBase64String(stream.ToArray());
        }
    }
    static bool MatchesTarget(string frame,Point p,Rectangle r){
        using(var stream=new MemoryStream(Convert.FromBase64String(frame)))
        using(var old=new Bitmap(stream))
        using(var latest=new MemoryStream(Convert.FromBase64String(Snapshot(r))))
        using(var now=new Bitmap(latest)){
            int px=(p.X-r.Left)*old.Width/r.Width, py=(p.Y-r.Top)*old.Height/r.Height;
            int count=0,changed=0;
            for(int x=Math.Max(px-20,0);x<Math.Min(px+21,old.Width);x++)
            for(int y=Math.Max(py-20,0);y<Math.Min(py+21,old.Height);y++){
                Color a=old.GetPixel(x,y),b=now.GetPixel(x,y);
                if(Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)>90)changed++;
                count++;
            }
            return changed*10<count;
        }
    }
    async void Observe(CancellationToken ct){
        try{
            if(++turns>12){Stop("12-step limit reached. Review and restart if needed.");return;}
            ClearMark();Hide();await Task.Delay(550,ct);
            if(!SameDisplay()){Stop("Display layout changed. Reopen GlideDesk.");return;}
            focus=GetForegroundWindow();screen=chosen.Bounds;
            if(!Guide && !Preview && Screen.FromHandle(focus).DeviceName!=chosen.DeviceName){
                Stop("Bring the target window to the selected display first.");return;
            }
            string image=Snapshot(screen);
            if(image==originalFrame){Finish("Screen unchanged. Stopped before sending a duplicate image.");return;}
            originalFrame=image;
            Reveal();output.Text="Step "+turns+"   /   12    Reading the screen…";
            string prompt=input.Text;
            var s=await Planner.Next(model.Text.Trim(),prefs.Text+"\nTask: "+prompt+"\nHistory: "+history,image,Guide,sessionProvider,secret.Text.Trim(),ct);
            if(ct.IsCancellationRequested)return;
            if(prompt!=input.Text){Stop("Request edited. Start again to use your correction.");return;}
            if(s.action=="done" || s.action=="ask"){Finish(s.reason);return;}
            if(Guide && s.action!="point"){Stop("Guide blocked a control action. "+s.reason);return;}
            if(s.x.HasValue && s.action!="type" && s.action!="key"){
                spot=s.Target(screen);
                Hide();await Task.Delay(180,ct);if(focus!=GetForegroundWindow()){Stop("Active window changed. Restart to refresh.");return;}target=WindowFromPoint(spot);Reveal();
                if(Bounds.Contains(spot))Location=new Point(spot.X>screen.Left+screen.Width/2?screen.Left+8:screen.Right-Width-8,screen.Top+8);
                Mark(spot);
            }else target=IntPtr.Zero;
            if(Preview){
                var point=spot;
                bool highlight=s.x.HasValue && s.action!="type" && s.action!="key";
                Stop("Dry run | "+s);
                if(highlight)Mark(point);
                Say(s.reason);return;
            }
            pending=s;output.Text=s.ToString();Say(s.reason);
            approve.Text=s.action=="point"?"I did it • Next":"Review and apply";approve.Enabled=true;
        } catch(Exception ex){if(!ct.IsCancellationRequested)Stop("Cannot continue. "+ex.GetBaseException().Message+" Check the model and connection.");}
    }
    async void Apply(){
        if(pending==null || active==null || Preview || (Guide && pending.action!="point"))return;
        Quiet();
        var ct=active.Token;var s=pending;approve.Enabled=false;pending=null;ClearMark();
        try{
            if(s.action!="point"){
                var confirm=MessageBox.Show(this,s+"\n\nApply this one step?","Check the target and full text",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if(ct.IsCancellationRequested)return;
                if(confirm!=DialogResult.Yes){Stop("Step declined.");return;}
                var cursor=Cursor.Position;
                Hide();await Task.Delay(400,ct);
                if(cursor!=Cursor.Position){Stop("Pointer moved. Step cancelled.");return;}
                if(focus==IntPtr.Zero || focus!=GetForegroundWindow() || !SameDisplay() ||
                    (target!=IntPtr.Zero && target!=WindowFromPoint(spot)) || ModifierHeld()){
                    Stop("Window or modifier changed. Review and restart.");return;
                }
                if(target!=IntPtr.Zero && !MatchesTarget(originalFrame,spot,screen)){Stop("Target changed. Restart to refresh.");return;}
                if(cursor!=Cursor.Position || focus!=GetForegroundWindow() || ModifierHeld()){Stop("Input changed. Step cancelled.");return;}
                if(s.action=="type"){
                    foreach(char c in s.value){
                        ct.ThrowIfCancellationRequested();
                        if(focus!=GetForegroundWindow() || ModifierHeld() || cursor!=Cursor.Position)throw new Exception("Focus changed.");
                        SendKeys.SendWait("+-^%~(){}[]".IndexOf(c)>=0?"{"+c+"}":c.ToString());
                        await Task.Delay(8,ct);
                    }
                } else if(s.action=="key") SendKeys.SendWait(s.value=="space"?" ":"{"+s.value.ToUpperInvariant()+"}");
                else {
                    if(target==IntPtr.Zero)throw new Exception("No target window.");
                    Cursor.Position=spot;
                    if(s.action=="up" || s.action=="down")mouse_event(0x800,0,0,s.action=="up"?360:-360,UIntPtr.Zero);
                    else for(int i=0;i<(s.action=="double"?2:1);i++){
                        mouse_event(s.action=="right"?8u:2u,0,0,0,UIntPtr.Zero);
                        mouse_event(s.action=="right"?16u:4u,0,0,0,UIntPtr.Zero);
                    }
                }
            }
            if(ct.IsCancellationRequested)return;
            history+="\n"+s;Observe(ct);
        }catch(Exception ex){if(!ct.IsCancellationRequested)Stop(ex.Message);}
    }
    bool CheckModes(){
        foreach(int index in new[]{0,1}){
            mode.SelectedIndex=index;
            input.Text="next tab";
            StartTask();
            if(!output.Text.Contains("Ctrl + Tab") || active!=null || pending!=null || approve.Enabled || originalFrame!=null)return false;
        }
        mode.SelectedIndex=2;
        input.Text="Describe my screen";
        StartTask();
        return output.Text.Contains("API key") && active==null && !approve.Enabled;
    }
    [STAThread] static int Main(string[] args){
        try{if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}catch(EntryPointNotFoundException){SetProcessDPIAware();}Application.EnableVisualStyles();
        if(args.Length>0 && args[0]=="--test"){using(var d=new Desktop(true))using(var b=new Bitmap(d.Width,d.Height)){d.ShowInTaskbar=false;d.StartPosition=FormStartPosition.Manual;d.Location=new Point(-20000,-20000);d.Show();d.Update();d.DrawToBitmap(b,new Rectangle(0,0,d.Width,d.Height));if(args.Length>1)b.Save(args[1],ImageFormat.Png);if(!d.CheckModes())return 16;}return Tests.Run();}
        Application.Run(new Desktop());return 0;
    }
}






