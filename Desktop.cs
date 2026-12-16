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

partial class Desktop : Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags,int x,int y,int data,UIntPtr extra);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    static readonly Color Ink=Color.FromArgb(16,20,30), PanelColor=Color.FromArgb(34,40,55), Mint=Color.FromArgb(124,239,207);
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
        if(!spoken.Checked || (speech!=null && !sticky))return;
        try {
            if(voice==null)voice=new System.Speech.Synthesis.SpeechSynthesizer();
            voice.SpeakAsyncCancelAll();
            voice.SpeakAsync(text);
        }catch{spoken.Checked=false;output.AppendText("\r\nWindows voice unavailable.");}
    }
    void Quiet(){if(voice!=null)try{voice.SpeakAsyncCancelAll();}catch{}}
    void Finish(string text){Stop(text,true);Say(text);}
    void LockSetup(bool locked){
        free.Enabled=!locked && provider.Text=="Gemini";
        check.Enabled=save.Enabled=mode.Enabled=display.Enabled=provider.Enabled=model.Enabled=prefs.Enabled=!locked;
        secret.Enabled=!locked && provider.Text=="Gemini";
        model.ReadOnly=provider.Text!="Ollama";
        model.ForeColor=model.ReadOnly?Soft:Color.White;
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
        var b=Put(new ActionButton(),name,x,y,w,35);b.Click+=fn;return b;
    }
    Desktop(bool testing=false) {
        inTest=testing;
        Text="GlideDesk   /   Windows assistant"; TopMost=true;
        AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=false; BackColor=Ink; Font=Face(15);
        ClientSize=new Size(490,530);
        var brand=Put(new Label(),"GLIDE  /  DESK",18,14,165,28);
        brand.Font=new Font("Segoe UI",13,FontStyle.Bold);brand.ForeColor=Mint;brand.BackColor=Ink;
        mode=Put(new Picker{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",180,11,135,30);
        mode.Items.AddRange(new object[]{"Guide","Dry run","Supervised","Smart"});
        mode.SelectedIndex=0;mode.AccessibleName="Control mode";
        display=Put(new Picker{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",18,128,267,30);
        display.AccessibleName="Display to share";
        screens=Screen.AllScreens;
        foreach(var d in screens){
            int index=display.Items.Add("Display "+(display.Items.Count+1)+"  /  "+d.Bounds.Width+"x"+d.Bounds.Height+(d.Primary?"  Main":""));
            if(d.Primary)display.SelectedIndex=index;
        }
        spoken=Put(new Switch(),"Speak replies",295,128,176,30);
        spoken.CheckedChanged+=delegate {if(!spoken.Checked)Quiet();};
        route=Put(new Label(),"",18,164,453,28);
        route.BackColor=Ink;route.ForeColor=Mint;
        provider=Put(new Picker{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",325,11,146,30);
        provider.Items.AddRange(new object[]{"Gemini","Ollama"});
        provider.AccessibleName="Model provider";
        model=Put(new TextBox(),"",18,52,163,27);
        secret=Put(new TextBox(),"",190,52,190,27);secret.UseSystemPasswordChar=true;
        model.AccessibleName="Vision model";
        check=Btn("Test",390,49,81,delegate {TestProvider();});
        provider.SelectedIndexChanged+=delegate {
            string name=provider.Text;
            secret.Clear();free.Checked=false;
            secret.AccessibleName=name+" API key";
            model.Text=name=="Gemini"?"gemini-3.8-flash":"qwen3-vl:4b";
            LockSetup(false);
            output.Text=name=="Gemini"?"Use a Gemini key from an unbilled project. For a quick offline test, enter 'next tab' and press Enter.":"Start Ollama with a local vision model. Cloud model tags are blocked.";
        };
        prefs=Put(new TextBox(),!testing && File.Exists(config)?File.ReadAllText(config):"Give concise instructions in English.",18,88,366,26);
        prefs.AccessibleName="Custom instructions";
        save=Btn("Save",390,87,81,delegate {
            try {Directory.CreateDirectory(Path.GetDirectoryName(config));File.WriteAllText(config,prefs.Text);output.Text="Instructions saved locally.";}
            catch(Exception ex){output.Text=ex.Message;}
        });
        input=Put(new TextBox{Multiline=false},"",18,192,453,65);
        input.AccessibleName="Task or correction";
        input.TextChanged+=delegate {
            route.Text=String.IsNullOrWhiteSpace(input.Text)?"Ready for a task":
                Shortcut.Match(input.Text)!=null?"Offline   /   No screenshot needed":"Vision   /   Screen access required";
        };
        route.Text="Ready for a task";
        input.KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;StartTask();}
        }; input.TextChanged+=delegate {if(active!=null)Stop("Task edited. Press Run to re-plan.");};
        mic=Btn("Mic",18,269,99,delegate {});
        run=Btn("Start",125,269,130,delegate {StartTask();});run.BackColor=Mint;run.ForeColor=Ink;
        Btn("Stop",263,269,95,delegate {Stop("Stopped. No further steps.");}).ForeColor=Color.LightSalmon;
        Btn("Demo",366,269,105,delegate {Stop("Demo • This ring marks the Start button. No screen capture or model used.");Mark(run.PointToScreen(new Point(26,17)));});
        output=Put(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical},
            "Write a task above or select Dictate. Guide only shows where to act. Uncheck it to approve individual actions.\r\nLocal mode requires Ollama. Try Demo without a model.",18,317,453,114);
        approve=Btn("Approve step",18,444,214,delegate {Apply();});approve.Enabled=false;
        var hint=Put(new Label(),"Ctrl+Alt+G   Show\r\nCtrl+Alt+S   Stop",248,439,223,52);
        var help=Put(new Label(),"Ctrl+Enter   Start       Ctrl+Alt+D   Dictate",18,493,453,30);help.BackColor=Ink;help.ForeColor=Mint;hint.BackColor=Ink;hint.ForeColor=Mint;
        BuildBar(brand,hint,help);
        provider.SelectedIndex=0;
        mode.SelectedIndex=3;
        output.Text="Try a browser command like 'next tab' without an API key. For screen tasks, add a key or select Ollama.";
        mode.SelectedIndexChanged+=delegate {
            output.Text=Guide?"Follow the instructions yourself. GlideDesk will only point and explain.":
                Preview?"Preview one proposed action without sending any mouse or keyboard input. Vision tasks still share the selected display.":
                Smart?"Smart runs local browser navigation and limited scrolling. Review all clicks, text and other keys.":
                "Review the target and approve each step. Never approve sensitive actions.";
        };
        if(testing)return; Shown+=delegate {
            if(!RegisterHotKey(Handle,1,3,71) | !RegisterHotKey(Handle,2,3,83) | !RegisterHotKey(Handle,3,0x4003,68))
                {Expand();output.AppendText("\r\nShortcut conflict. Use the window buttons.");}
            input.Focus();
        };
        FormClosing+=delegate {Stop("");UnregisterHotKey(Handle,1);UnregisterHotKey(Handle,2);UnregisterHotKey(Handle,3);if(voice!=null)voice.Dispose();};
    }
    protected override void WndProc(ref Message m) {
        if(m.Msg==0x312) {
            if(m.WParam.ToInt32()==2) Stop("Stopped via shortcut.");
            else if(m.WParam.ToInt32()==3){Reveal();ToggleMic();}
            else {Stop("Ready. Enter a task.");Reveal();input.Focus();input.SelectAll();}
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
    int stopGeneration;
    void Stop(string msg,bool retainMic=false){
        stopGeneration++;
        if(active!=null){active.Cancel();active.Dispose();active=null;}
        Quiet();originalFrame=null;history=null;if(!retainMic || !sticky)Silence();ClearMark();pending=null;approve.Enabled=false;
        LockSetup(false);
        run.Text="Run";output.Text=msg;
        if(msg.Length>0 && !Disposing)Expand();
        if(!Visible && !Disposing && IsHandleCreated && !inTest)Reveal();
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
        Expand();if(!Ready())return;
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
            if(Smart && shortcut.Automatic(name)){
                if(window!=GetForegroundWindow() || ModifierHeld() || ct.IsCancellationRequested){
                    Stop("Input changed. Shortcut cancelled.");return;
                }
                SendKeys.SendWait(shortcut.Keys);
                if(!ct.IsCancellationRequested)Finish("Shortcut sent to "+name+".");
                return;
            }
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
        Stop("",true);
        Expand();
        if(String.IsNullOrWhiteSpace(input.Text)){output.Text="Describe the task first.";return;}
        var local=Shortcut.Match(input.Text);
        if(local!=null){Offline(local);return;}
        chosen=screens[display.SelectedIndex];
        if(!SameDisplay()){Stop("Display layout changed. Reopen GlideDesk.");return;}
        sessionProvider=provider.Text;
        if(!Ready())return;
        int generation=stopGeneration;
        if(MessageBox.Show(this,"Each step sends the entire selected display ("+display.Text+"), your instructions and step history to "+
            (sessionProvider=="Ollama"?"Ollama on this PC":"Google Gemini using the project you confirmed is unbilled")+". Close private content first. Up to 8 steps. Continue?",
            "Screen access",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK || generation!=stopGeneration)return;
        active=new CancellationTokenSource();turns=0;history="";
        LockSetup(true);
        run.Text="Run"; autoScrolls=0; Observe(active.Token);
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
            if(++turns>8){Stop("8-step limit reached. Review and restart if needed.");return;}
            ClearMark();Hide();await Task.Delay(550,ct);
            if(!SameDisplay()){Stop("Display layout changed. Reopen GlideDesk.");return;}
            focus=GetForegroundWindow();screen=chosen.Bounds;
            if(!Guide && !Preview && Screen.FromHandle(focus).DeviceName!=chosen.DeviceName){
                Stop("Bring the target window to the selected display first.");return;
            }
            string image=Snapshot(screen);
            if(image==originalFrame){Finish("Screen unchanged. Stopped before sending a duplicate image.");return;}
            originalFrame=image;
            Reveal();output.Text=sessionProvider+"   Step "+turns+"   /   8    Reading the screen…";
            string prompt=input.Text;
            string request=prefs.Text+"\nTask: "+prompt+"\nHistory: "+history;
            Step s;
            try{
                s=await Planner.Next(sessionProvider=="Ollama" && provider.Text=="Gemini"?"qwen3-vl:4b":model.Text.Trim(),
                    request,image,Guide,sessionProvider,sessionProvider=="Gemini"?secret.Text.Trim():"",ct);
            }catch(QuotaException){
                if(ct.IsCancellationRequested)return;
                if(sessionProvider!="Gemini")throw;
                var choice=MessageBox.Show(this,"Gemini quota reached. Use local Ollama (qwen3-vl:4b) for this screen and the rest of this task? Only choose Yes if you installed the local model.",
                    "Local fallback",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
                if(ct.IsCancellationRequested)return;
                if(choice!=DialogResult.Yes){Stop("Quota reached. No further requests.");return;}
                sessionProvider="Ollama";
                s=null;
            }
            if(s==null)s=await Planner.Next("qwen3-vl:4b",request,image,Guide,sessionProvider,"",ct);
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
                Stop("Dry run | "+s,true);
                if(highlight)Mark(point);
                Say(s.reason);return;
            }
            pending=s;output.Text=s.ToString();
            if(Smart && CanScroll(s,focus,target)){
                output.Text="Smart scroll in 1.2 seconds. Move the mouse or press Stop to cancel.";
                var start=Cursor.Position;
                await Task.Delay(1200,ct);
                if(ct.IsCancellationRequested)return;
                if(start!=Cursor.Position){Stop("Pointer moved. Scroll cancelled.");return;}
                autoScrolls++;
                Apply(true);return;
            }
            Say(s.reason);
            approve.Text=s.action=="point"?"I did it • Next":"Review and apply";approve.Enabled=true;
        } catch(Exception ex){if(!ct.IsCancellationRequested)Stop("Cannot continue. "+ex.GetBaseException().Message+" Check the model and connection.");}
    }
    async void Apply(bool automatic=false){
        if(pending==null || active==null || Preview || (Guide && pending.action!="point"))return;
        Quiet();
        var ct=active.Token;var s=pending;approve.Enabled=false;pending=null;ClearMark();
        try{
            if(s.action!="point"){
                if(automatic && (!Smart || (s.action!="up" && s.action!="down"))){Stop("Approval required.");return;}
                var confirm=automatic?DialogResult.Yes:MessageBox.Show(this,s+"\n\nApply this one step?","Check the target and full text",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2);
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
                    if(automatic && !ScrollWindow(focus,target)){Stop("Browser target changed.");return;}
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
    void Render(string path){
        using(var image=new Bitmap(Width,Height)){
            DrawToBitmap(image,ClientRectangle);
            image.Save(path,ImageFormat.Png);
        }
    }
    bool CheckLayout(){
        foreach(Control c in Controls){
            if(!c.Visible)continue;
            if(!ClientRectangle.Contains(c.Bounds))return false;
            foreach(Control other in Controls)
                if(other!=c && other.Visible && other.Bounds.IntersectsWith(c.Bounds))return false;
        }
        return true;
    }
    bool CheckModes(){
        mode.SelectedIndex=0;
        Heard("next tab",1,2);
        if(input.Text!="")return false;
        Heard("Hey Glide",1,2);Heard("next tab",1,2);
        if(!output.Text.Contains("Ctrl + Tab"))return false;
        Heard("stop",1,2);
        if(!output.Text.Contains("Microphone off"))return false;
        foreach(int index in new[]{0,1}){
            mode.SelectedIndex=index;
            input.Text="next tab";
            StartTask();
            if(!output.Text.Contains("Ctrl + Tab") || active!=null || pending!=null || approve.Enabled || originalFrame!=null)return false;
        }
        mode.SelectedIndex=3;
        if(!Smart || free.Checked || Ready())return false;
        secret.Text="test-only";
        if(Ready())return false;
        free.Checked=true;
        if(!Ready())return false;
        secret.Clear();
        if(free.Checked)return false;
        if(Routine(new Step{action="click"},0) || Routine(new Step{action="down"},2) || !Routine(new Step{action="up"},1))return false;
        mode.SelectedIndex=2;
        input.Text="Describe my screen";
        StartTask();
        return output.Text.Contains("API key") && active==null && !approve.Enabled;
    }
    [STAThread] static int Main(string[] args){
        try{if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}catch(EntryPointNotFoundException){SetProcessDPIAware();}Application.EnableVisualStyles();
        if(args.Length>0 && args[0]=="--speech-test")return CheckSpeechEngine()?0:18;
        if(args.Length>0 && args[0]=="--test"){
            using(var d=new Desktop(true)){
                d.ShowInTaskbar=false;
                d.Location=new Point(-20000,-20000);
                d.Show();d.Update();
                if(d.Height!=Small || d.secret.Visible || !d.input.Visible)return 19;
                if(args.Length>2)d.Render(args[2]);
                d.Expand();d.Update();
                if(!d.secret.Visible || !d.CheckLayout())return 20;
                if(args.Length>1)d.Render(args[1]);
                d.input.Text="Show me the next step";
                d.output.Text=new string('a',400);
                d.approve.Enabled=true;
                if(!d.approve.Visible || !d.CheckLayout() || d.output.ScrollBars!=ScrollBars.Vertical)return 21;
                d.LayoutBar(false);
                if(d.approve.Visible || !d.CheckLayout())return 22;
                d.Expand();
                if(!d.approve.Visible)return 23;
                d.approve.Enabled=false;d.input.Clear();
                if(!d.CheckModes())return 16;
            }
            return Tests.Run();
        }
        Application.Run(new Desktop());return 0;
    }
}
