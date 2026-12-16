using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Windows.Forms;

partial class Desktop {
    const int W=634, Full=624, Small=74;
    ComboBox listening;
    CheckBox free;
    Button options;
    bool sticky,holding,releasing;
    DateTime wakeUntil=DateTime.MinValue;
    bool inTest;
    int autoScrolls;
    bool Smart {get{return mode.SelectedIndex==3;}}
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd,uint flags);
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
    // Pixel fonts keep the command strip consistent with WinForms' fixed-size controls.
    static readonly Color Surface=Color.FromArgb(29,34,47), Line=Color.FromArgb(55,63,81),
        Soft=Color.FromArgb(179,191,214), Lilac=Color.FromArgb(181,169,255);
    static Font Face(int px,bool strong=false){
        return new Font(strong?"Segoe UI Semibold":"Segoe UI",px,FontStyle.Regular,GraphicsUnit.Pixel);
    }
    static GraphicsPath Round(Rectangle r,int radius){
        int d=radius*2;
        var p=new GraphicsPath();
        p.AddArc(r.Left,r.Top,d,d,180,90);p.AddArc(r.Right-d,r.Top,d,d,270,90);
        p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        p.CloseFigure();return p;
    }
    static void Box(Graphics g,Rectangle r,int radius,Color fill,Color edge){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=Round(r,radius))
        using(var brush=new SolidBrush(fill))
        using(var pen=new Pen(edge)){
            g.FillPath(brush,path);g.DrawPath(pen,path);
        }
    }
    static void LabelText(Graphics g,string text,Font font,Rectangle r,Color color,bool center){
        TextRenderer.DrawText(g,text,font,r,color,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|
            TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|(center?TextFormatFlags.HorizontalCenter:TextFormatFlags.Left));
    }
    class ActionButton:Button {
        bool over,down;
        public string Glyph="";
        public ActionButton(){DoubleBuffered=true;Font=Face(14,true);}
        protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){over=down=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnMouseDown(MouseEventArgs e){down=true;Invalidate();base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){down=false;Invalidate();base.OnMouseUp(e);}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;
            g.Clear(Parent.BackColor);
            Color fill=Enabled?BackColor:Surface;
            if(Enabled && over)fill=down?ControlPaint.Dark(fill,0.1f):Color.FromArgb(Math.Min(255,fill.R+15),Math.Min(255,fill.G+15),Math.Min(255,fill.B+15));
            var fg=Enabled?ForeColor:Soft;
            Box(g,new Rectangle(1,1,Width-3,Height-3),Math.Min(13,(Height-4)/2),fill,Focused&&ShowFocusCues?Lilac:fill);
            int x=Width/2,y=Height/2;
            using(var pen=new Pen(fg,1.9f)){
                pen.StartCap=pen.EndCap=LineCap.Round;
                if(Glyph=="voice" && Text=="Mic"){
                    using(var path=Round(new Rectangle(x-4,y-11,8,14),4))g.DrawPath(pen,path);
                    g.DrawArc(pen,x-8,y-9,16,16,0,180);g.DrawLine(pen,x,y+7,x,y+11);
                } else if(Glyph=="settings"){
                    for(int i=0;i<2;i++){
                        int cy=y-5+10*i,cx=x+(i==0?4:-4);
                        g.DrawLine(pen,x-10,cy,cx-4,cy);g.DrawLine(pen,cx+4,cy,x+10,cy);
                        g.DrawEllipse(pen,cx-3,cy-3,6,6);
                    }
                } else if(Glyph=="stop"){
                    using(var brush=new SolidBrush(fg))g.FillRectangle(brush,14,y-5,10,10);
                    LabelText(g,Text,Font,new Rectangle(26,0,Width-30,Height),fg,true);
                } else if(Glyph=="run"){
                    LabelText(g,Text,Font,new Rectangle(6,0,44,Height),fg,true);
                    g.DrawLine(pen,54,y,67,y);g.DrawLine(pen,62,y-5,67,y);g.DrawLine(pen,62,y+5,67,y);
                }else LabelText(g,Text,Font,ClientRectangle,fg,true);
            }
        }
    }
    class Switch:CheckBox {
        public Switch(){DoubleBuffered=true;Cursor=Cursors.Hand;Font=Face(14);}
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Ink);
            int y=Height/2;
            var fill=Checked?Mint:Line;
            Box(g,new Rectangle(1,y-9,34,18),9,fill,Focused&&ShowFocusCues?Lilac:fill);
            using(var b=new SolidBrush(Checked?Ink:Color.White))g.FillEllipse(b,Checked?19:4,y-6,12,12);
            LabelText(g,Text,Font,new Rectangle(43,0,Width-43,Height),Enabled?Color.White:Soft,false);
        }
    }
    class Picker:ComboBox {
        public Picker(){
            DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=30;Font=Face(15,true);
            SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer,true);
            Cursor=Cursors.Hand;
        }
        protected override void OnDrawItem(DrawItemEventArgs e){
            if(e.Index<0)return;
            using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Line:PanelColor))e.Graphics.FillRectangle(b,e.Bounds);
            var r=e.Bounds;r.Inflate(-7,0);LabelText(e.Graphics,Items[e.Index].ToString(),Font,r,Color.White,false);
        }
        protected override void OnPaint(PaintEventArgs e){
            var g=e.Graphics;g.Clear(Ink);
            Box(g,new Rectangle(1,1,Width-3,Height-3),10,PanelColor,Focused?Lilac:Line);
            LabelText(g,Text,Font,new Rectangle(10,0,Width-36,Height),Enabled?Color.White:Soft,false);
            int x=Width-18,y=Height/2;
            using(var p=new Pen(Soft,1.7f))g.DrawLines(p,new[]{new Point(x-4,y-2),new Point(x,y+2),new Point(x+4,y-2)});
        }
        protected override void OnSelectedIndexChanged(EventArgs e){base.OnSelectedIndexChanged(e);Invalidate();}
        protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left && !DroppedDown)DroppedDown=true;}
    }
    readonly ToolTip tips=new ToolTip();
    void Shape(){
        using(var path=Round(ClientRectangle,Height==Small?Small/2:24)){
            var old=Region;Region=new Region(path);if(old!=null)old.Dispose();
        }
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;
        int radius=Height==Small?Small/2:24;
        Box(g,new Rectangle(0,0,Width-1,Height-1),radius,Ink,Line);
        using(var brush=new LinearGradientBrush(new Rectangle(15,14,46,46),Mint,Lilac,45f))
            g.FillEllipse(brush,15,14,46,46);
        using(var pen=new Pen(Ink,3.4f)){
            pen.StartCap=pen.EndCap=LineCap.Round;
            int[] sizes={3,8,12,6,3};
            for(int i=0;i<5;i++)g.DrawLine(pen,26+i*6,37-sizes[i],26+i*6,37+sizes[i]);
        }
        if(Height==Small)return;
        using(var p=new Pen(Line)){
            g.DrawLine(p,22,74,W-22,74);
            g.DrawLine(p,22,568,W-22,568);
        }
        Box(g,new Rectangle(21,90,W-43,115),15,Surface,Line);
        using(var b=new SolidBrush(speech!=null?Color.LightSalmon:Mint))g.FillEllipse(b,37,108,8,8);
        foreach(var field in new[]{model,secret,prefs}){
            if(field==null)continue;
            Box(g,new Rectangle(field.Left-11,field.Top-9,field.Width+22,39),10,PanelColor,field.Focused?Lilac:Line);
        }
    }
    void LayoutBar(bool open){
        SuspendLayout();
        ClientSize=new Size(W,open?Full:Small);
        options.Text=open?"Fold":"Options";
        options.AccessibleName=options.Text;
        tips.SetToolTip(options,open?"Collapse settings":"Open settings");
        options.BackColor=open?Line:PanelColor;
        foreach(Control c in Controls)if(c.Top>=Small)c.Visible=open;
        approve.Visible=open && approve.Enabled;
        var a=Screen.FromControl(this).WorkingArea;
        if(!inTest)Location=new Point(Math.Max(a.Left,Math.Min(Left,a.Right-Width)),Math.Max(a.Top,Math.Min(Top,a.Bottom-Height)));
        ResumeLayout();Shape();Invalidate();
    }
    void Expand(){if(Height!=Full)LayoutBar(true);}
    void Caption(string title,int x,int y,int width){
        var label=Put(new Label(),title,x,y,width,20);
        label.Font=Face(13,true);label.BackColor=Ink;label.ForeColor=Soft;
    }
    void BuildBar(Label brand,Label hint,Label help){
        DoubleBuffered=true;StartPosition=FormStartPosition.Manual;
        var area=Screen.PrimaryScreen.WorkingArea;
        Location=new Point(area.Left+(area.Width-W)/2,area.Top+16);
        BackColor=Ink;
        brand.Text="Glide";brand.SetBounds(66,15,63,44);
        brand.Font=Face(21,true);brand.ForeColor=Color.White;
        brand.TextAlign=ContentAlignment.MiddleLeft;brand.Cursor=Cursors.SizeAll;
        MouseEventHandler move=delegate(object sender,MouseEventArgs e){
            if(e.Button==MouseButtons.Left){ReleaseCapture();DragBar(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}
        };
        brand.MouseDown+=move;MouseDown+=move;
        tips.SetToolTip(brand,"Drag to move GlideDesk");
        input.Font=Face(17);input.BorderStyle=BorderStyle.None;input.BackColor=Ink;
        input.SetBounds(137,25,2,24);
        var prompt=Put(new Label(),"What can I help with?",139,23,207,27);
        prompt.Font=input.Font;prompt.BackColor=Ink;prompt.ForeColor=Soft;
        prompt.TextAlign=ContentAlignment.MiddleLeft;prompt.Cursor=Cursors.IBeam;
        prompt.Click+=delegate {input.Focus();};
        prompt.BringToFront();
        input.TextChanged+=delegate {
            prompt.Visible=input.TextLength==0;
            input.Width=prompt.Visible?2:211;
        };
        mic.SetBounds(352,15,45,44);((ActionButton)mic).Glyph="voice";
        mic.AccessibleName="Microphone";tips.SetToolTip(mic,"Voice input  •  Ctrl+Alt+D");
        run.SetBounds(402,15,84,44);run.Text="Run";((ActionButton)run).Glyph="run";
        tips.SetToolTip(run,"Run task  •  Enter");
        foreach(Control c in Controls){
            if(c is Button && c.Text=="Stop"){
                c.SetBounds(491,15,77,44);((ActionButton)c).Glyph="stop";
                c.ForeColor=Color.FromArgb(255,159,165);c.BackColor=Color.FromArgb(56,35,46);
                tips.SetToolTip(c,"Stop task and microphone  •  Ctrl+Alt+S");
            }
            if(c is Button && c.Text=="Demo")c.SetBounds(451,579,74,34);
        }
        options=Btn("Options",573,15,45,delegate {LayoutBar(Height==Small);input.Focus();});
        options.Height=44;((ActionButton)options).Glyph="settings";
        route.SetBounds(52,101,371,24);route.Font=Face(13,true);route.BackColor=Surface;
        route.TextAlign=ContentAlignment.MiddleLeft;
        Caption("Control mode",22,222,172);Caption("Voice input",212,222,190);Caption("Vision provider",433,222,170);
        mode.SetBounds(21,245,180,38);
        listening=Put(new Picker{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat},"",211,245,210,38);
        listening.AccessibleName="Voice input";
        listening.Items.AddRange(new object[]{"Push to talk","Continuous","Hey Glide","Wispr Flow"});
        listening.SelectedIndex=0;
        listening.SelectedIndexChanged+=delegate {Stop(VoiceHelp());input.Focus();};
        provider.SetBounds(431,245,181,38);
        Caption("Model",22,300,200);Caption("API key for this session",280,300,215);
        foreach(var tb in new[]{model,secret,prefs}){
            tb.BorderStyle=BorderStyle.None;tb.Font=Face(15);
            tb.GotFocus+=delegate{Invalidate();};tb.LostFocus+=delegate{Invalidate();};
        }
        model.SetBounds(33,333,224,20);secret.SetBounds(291,333,203,20);
        check.SetBounds(515,323,96,41);
        free=Put(new Switch(),"I verified that this Gemini project has no billing account",22,373,590,31);
        secret.TextChanged+=delegate {free.Checked=false;};
        Caption("Shared display",22,415,270);
        display.SetBounds(21,438,376,38);spoken.SetBounds(419,439,193,34);
        Caption("Custom instructions",22,491,350);
        prefs.SetBounds(33,524,461,20);save.SetBounds(515,514,96,41);
        output.BorderStyle=BorderStyle.None;output.Font=Face(15);
        output.BackColor=Surface;output.ForeColor=Color.FromArgb(222,229,244);
        output.ScrollBars=ScrollBars.None;output.SetBounds(37,133,558,60);
        output.AccessibleName="Task updates";
        output.TextChanged+=delegate {
            var lines=TextRenderer.MeasureText(output.Text,output.Font,new Size(output.Width-4,int.MaxValue),
                TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix|TextFormatFlags.TextBoxControl);
            var scroll=lines.Height>output.Height || output.Text.Length>160?ScrollBars.Vertical:ScrollBars.None;
            if(output.ScrollBars!=scroll)output.ScrollBars=scroll;
            output.SelectionStart=0;
            output.ScrollToCaret();
        };
        approve.SetBounds(424,95,175,33);approve.BackColor=Mint;approve.ForeColor=Ink;
        approve.EnabledChanged+=delegate{approve.Visible=approve.Enabled && Height==Full;};
        hint.SetBounds(22,580,180,32);hint.Text="Ctrl+Alt+G   Focus";
        help.SetBounds(207,580,237,32);help.Text="Ctrl+Alt+S   Stop everything";
        foreach(var label in new[]{hint,help}){label.Font=Face(13);label.ForeColor=Soft;label.TextAlign=ContentAlignment.MiddleLeft;}
        Btn("Quit",534,579,78,delegate {Close();}).Height=34;
        mic.TextChanged+=delegate {Invalidate();};
        FormClosed+=delegate {tips.Dispose();};
        mic.MouseDown+=delegate(object sender,MouseEventArgs e){
            if(listening.SelectedIndex==0 && e.Button==MouseButtons.Left){
                holding=true;BeginVoice(0);
            }
        };
        mic.MouseUp+=delegate {if(holding)EndHold();};
        mic.MouseCaptureChanged+=delegate {if(holding && !mic.Capture)EndHold();};
        mic.Click+=delegate {if(listening.SelectedIndex!=0)ToggleMic();};
        var order=new Control[]{input,mic,run,options,approve,mode,listening,provider,model,secret,check,free,display,spoken,prefs,save};
        foreach(Control child in Controls)child.TabIndex=order.Length+1;
        for(int j=0;j<order.Length;j++)order[j].TabIndex=j;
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
