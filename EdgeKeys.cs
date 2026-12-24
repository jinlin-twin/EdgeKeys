using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Diagnostics;
using System.Collections.Generic;

[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.1.0")]
[assembly: System.Reflection.AssemblyProduct("EdgeKeys")]

static class Native {
    [DllImport("user32")] public static extern bool SetProcessDPIAware();
    [DllImport("user32")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32")] public static extern bool UpdateLayeredWindow(IntPtr w,IntPtr dest,ref Point pos,ref Size size,IntPtr src,ref Point origin,int key,ref int blend,int flags);
    [DllImport("gdi32")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
    [DllImport("gdi32")] public static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32")] public static extern bool DeleteDC(IntPtr dc);
    // Tail padding covers the larger MOUSEINPUT member of the native INPUT union.
    [StructLayout(LayoutKind.Sequential)]
    struct Input {
        public uint type;
        public Keyboard data;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Keyboard {
        public uint keyAndScan;
        public uint flags,time;
        public IntPtr extra;
        public int pad1,pad2;
    }
    [DllImport("user32")] static extern uint SendInput(uint n,Input[] inputs,int size);
    [DllImport("user32")] static extern uint MapVirtualKey(uint key,uint mode);
    static Input Event(Keys key,bool up){
        uint vk=(uint)key;
        bool extended=key==Keys.RControlKey||key==Keys.RMenu||key==Keys.RWin||key==Keys.LWin||
            (vk>=33&&vk<=46)||vk==111||(vk>=173&&vk<=179);
        uint scan=MapVirtualKey(vk,0)&255;
        bool sided=(vk>=160&&vk<=165)||vk==91||vk==92;
        return new Input{type=1,data=new Keyboard{
            keyAndScan=(scan<<16)|(sided?0:vk),
            flags=(sided?8u:0u)|(extended?1u:0u)|(up?2u:0u)}};
    }
    public static bool Release(Keys[] keys){
        var list=new Input[keys.Length];
        for(int i=0;i<keys.Length;i++)list[i]=Event(keys[keys.Length-1-i],true);
        return SendInput((uint)list.Length,list,Marshal.SizeOf(typeof(Input)))==list.Length;
    }
    public static bool Send(Keys[] keys,bool tap){
        var list=new Input[keys.Length*(tap?2:1)];
        for(int i=0;i<keys.Length;i++){
            list[i]=Event(keys[i],false);
            if(tap)list[list.Length-1-i]=Event(keys[i],true);
        }
        int sent=(int)SendInput((uint)list.Length,list,Marshal.SizeOf(typeof(Input)));
        if(sent==list.Length)return true;
        int down=Math.Min(sent,list.Length-sent);
        if(down>0)Release(new List<Keys>(keys).GetRange(0,down).ToArray());
        return false;
    }
}

enum Trigger { Tap, Hold, Lock }
static class Config {
    public static bool English=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName!="zh";
    public static string T(string zh,string en){return English?en:zh;}
    public static readonly Keys[] Mods={Keys.LControlKey,Keys.LMenu,Keys.LShiftKey,Keys.LWin,Keys.RControlKey,Keys.RMenu,Keys.RShiftKey,Keys.RWin};
    public static readonly string[] Names={"Ctrl","Alt","Shift","Win","RCtrl","RAlt","RShift","RWin"};
    public static Trigger[] Modes=new Trigger[5];
    public static string ModeName(Trigger mode){
        return mode==Trigger.Hold?T("长按","Hold"):mode==Trigger.Lock?T("锁定","Lock"):T("单击","Tap");
    }
    public static string ModifierName(int i){
        return (i<4?T("左","L "):T("右","R "))+Names[i%4];
    }
    public static readonly Dictionary<string,Keys> MainKeys=new Dictionary<string,Keys>();
    public static string[] Slots={"Ctrl+C","Ctrl+V","Ctrl+Z"};
    public static int Position=500,Edge=0;
    static readonly string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EdgeKeys","settings.txt");
    static Config(){
        for(int i=0;i<26;i++)MainKeys.Add(((char)('A'+i)).ToString(),Keys.A+i);
        for(int i=0;i<10;i++)MainKeys.Add(i.ToString(),Keys.D0+i);
        for(int i=0;i<24;i++)MainKeys.Add("F"+(i+1),Keys.F1+i);
        foreach(Keys k in new[]{Keys.Enter,Keys.Space,Keys.Tab,Keys.Escape,Keys.Back,Keys.Delete,Keys.Insert,Keys.Home,Keys.End,Keys.PageUp,Keys.PageDown,Keys.Left,Keys.Right,Keys.Up,Keys.Down,Keys.PrintScreen,Keys.CapsLock,Keys.VolumeUp,Keys.VolumeDown,Keys.VolumeMute,Keys.MediaPlayPause,Keys.MediaNextTrack,Keys.MediaPreviousTrack})MainKeys[k.ToString()]=k;
        string[] signs={"=","-",",",".","/",";","'","[","]","\\","~"};
        int[] codes={187,189,188,190,191,186,222,219,221,220,192};
        for(int i=0;i<codes.Length;i++)MainKeys[signs[i]]=(Keys)codes[i];
        try {
            if(!File.Exists(file))return;
            var lines=File.ReadAllLines(file);
            if(lines.Length>=4 && lines.Length<=8 && (lines[0]=="Glass1"||lines[0]=="Glass1-en"||lines[0]=="Glass1-zh")){
                English=lines[0]=="Glass1-en";
                int edge,pos;
                if(!int.TryParse(lines[1],out edge)||edge<0||edge>3||
                   !int.TryParse(lines[2],out pos)||pos<0||pos>1000)return;
                var valid=new List<string>();
                for(int i=3;i<lines.Length;i++){
                    var fields=lines[i].Split('|');
                    if(Parse(fields[0])==null)continue;
                    if(fields.Length==2)Modes[valid.Count]=fields[1]=="Hold"?Trigger.Hold:fields[1]=="Lock"?Trigger.Lock:Trigger.Tap;
                    valid.Add(fields[0]);
                }
                if(valid.Count>0)Slots=valid.ToArray();
                Edge=edge;Position=pos;return;
            }
            if(lines.Length!=4)return;
            English=false;
            for(int i=0;i<3;i++)if(Parse(lines[i])!=null)Slots[i]=lines[i];
            int y;
            if(int.TryParse(lines[3],out y)&&y>=0&&y<=1000)Position=y;
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    public static Keys[] Parse(string s){
        var parts=s.Split('+');
        var keys=new List<Keys>();
        for(int i=0;i<parts.Length;i++){
            int m=Array.IndexOf(Names,parts[i]);
            if(m<0&&i==parts.Length-1)break;
            if(m<0||keys.Contains(Mods[m]))return null;
            keys.Add(Mods[m]);
        }
        if(keys.Count==parts.Length)return keys.ToArray();
        Keys k;
        if(!MainKeys.TryGetValue(parts[parts.Length-1],out k))return null;
        keys.Add(k);
        return keys.ToArray();
    }
    public static bool Save(string[] slots,Trigger[] modes=null){
        modes=modes??Modes;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var lines=new List<string>{English?"Glass1-en":"Glass1-zh",Edge.ToString(),Position.ToString()};
            for(int i=0;i<slots.Length;i++)lines.Add(slots[i]+"|"+modes[i]);
            File.WriteAllLines(file,lines);
            Slots=slots;Modes=modes;
            return true;
        }catch(Exception){MessageBox.Show(T("无法保存设置，请检查本地应用数据目录的权限。","Could not save settings. Check write access to local app data."),"EdgeKeys");return false;}
    }
    public static string Label(string s){
        int modifier=Array.IndexOf(Names,s);
        if(modifier>=0)return ModifierName(modifier);
        if(s.Contains("+")&&Array.IndexOf(Names,s.Substring(s.LastIndexOf('+')+1))>=0)return s;
        switch(s){
            case "Ctrl+C":return Config.T("复制","Copy"); case "Ctrl+V":return Config.T("粘贴","Paste"); case "Ctrl+Z":return Config.T("撤销","Undo");
            case "Ctrl+X":return Config.T("剪切","Cut"); case "Ctrl+A":return Config.T("全选","All"); case "Ctrl+S":return Config.T("保存","Save");
            case "Ctrl+Y":return Config.T("重做","Redo"); case "Ctrl+F":return Config.T("查找","Find"); case "Ctrl+P":return Config.T("打印","Print");
            case "Win+Shift+S":case "Shift+Win+S":return Config.T("截图","Snip"); case "Win+D":return Config.T("桌面","Desktop");
            case "Alt+Tab":return Config.T("切换","Switch"); case "Alt+F4":return Config.T("关闭","Close"); case "Ctrl+T":return Config.T("新标签","New tab");
            case "Ctrl+W":return Config.T("关闭","Close"); case "Ctrl+Shift+Z":return Config.T("重做","Redo");
            default:return s.Substring(s.LastIndexOf('+')+1);
        }
    }
}

static class TypeStyle {
    public static readonly string Family=Array.Exists(FontFamily.Families,delegate(FontFamily f){return f.Name=="Microsoft YaHei UI"||f.GetName(1033)=="Microsoft YaHei UI";})?"Microsoft YaHei UI":"Segoe UI";
    public static readonly Font Body=new Font(Family,10f,FontStyle.Regular,GraphicsUnit.Point);
    public static readonly Font Title=new Font(Family,14f,FontStyle.Bold,GraphicsUnit.Point);
    public static void Paint(Graphics g,string text,Font font,Color color,Rectangle area,bool left){
        var state=g.Save();
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using(var brush=new SolidBrush(color))
        using(var format=new StringFormat(StringFormatFlags.NoWrap)){
            format.LineAlignment=StringAlignment.Center;
            format.Alignment=left?StringAlignment.Near:StringAlignment.Center;
            format.Trimming=StringTrimming.EllipsisCharacter;
            g.DrawString(text,font,brush,area,format);
        }
        g.Restore(state);
    }
}
class MenuSkin:ToolStripProfessionalRenderer{
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        TypeStyle.Paint(e.Graphics,e.Text,TypeStyle.Body,e.TextColor,e.TextRectangle,true);
    }
}
class SmoothLabel:Label {
    protected override void OnPaint(PaintEventArgs e){
        TypeStyle.Paint(e.Graphics,Text,Font,ForeColor,ClientRectangle,true);
    }
}
class Modifier:CheckBox {
    protected override void OnPaint(PaintEventArgs e){
        using(var b=new SolidBrush(Checked?Color.FromArgb(36,44,54):ClientRectangle.Contains(PointToClient(Cursor.Position))?Color.FromArgb(229,234,239):Color.White))
            e.Graphics.FillRectangle(b,ClientRectangle);
        e.Graphics.DrawRectangle(Focused?Pens.SteelBlue:Pens.LightGray,0,0,Width-1,Height-1);
        TypeStyle.Paint(e.Graphics,Text,Font,Checked?Color.White:ForeColor,ClientRectangle,false);
    }
}
class SmoothButton:Button {
    protected override void OnPaint(PaintEventArgs e){
        bool hover=ClientRectangle.Contains(PointToClient(Cursor.Position));
        using(var b=new SolidBrush(hover?ControlPaint.Light(BackColor,.25f):BackColor))
            e.Graphics.FillRectangle(b,ClientRectangle);
        e.Graphics.DrawRectangle(Focused?Pens.SteelBlue:Pens.LightGray,0,0,Width-1,Height-1);
        TypeStyle.Paint(e.Graphics,Text,Font,ForeColor,ClientRectangle,false);
    }
}
class KeyList:ComboBox {
    public KeyList(){DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=Font.Height+5;}
    protected override void OnFontChanged(EventArgs e){base.OnFontChanged(e);ItemHeight=Font.Height+5;}
    protected override void OnDrawItem(DrawItemEventArgs e){
        e.DrawBackground();
        if(e.Index<0)return;
        var box=e.Bounds;box.X+=4;box.Width-=4;
        TypeStyle.Paint(e.Graphics,Items[e.Index].ToString(),Font,e.ForeColor,box,true);
    }
}
class Editor:Form {
    readonly Modifier[,] mods=new Modifier[5,8];
    readonly KeyList[] keys=new KeyList[5],modes=new KeyList[5];
    readonly SmoothLabel hint=new SmoothLabel();
    readonly KeyList language=new KeyList();
    bool ready;
    static string T(string zh,string en){return Config.T(zh,en);}
    void LabelAt(string text,int x,int y,int w){
        Controls.Add(new SmoothLabel{Text=text,Bounds=new Rectangle(x,y,w,28)});
    }
    void Pick(KeyList c,int x,int y,int w){
        c.DropDownStyle=ComboBoxStyle.DropDownList;
        c.Bounds=new Rectangle(x,y,w,31);c.DropDownHeight=280;Controls.Add(c);
    }
    public Editor(){
        Text=T("轻键  ·  快捷键设置","EdgeKeys  ·  Shortcut settings");
        FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
        StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.Dpi;
        AutoScaleDimensions=new SizeF(96,96);Font=TypeStyle.Body;AutoScroll=true;
        BackColor=Color.FromArgb(245,247,249);ForeColor=Color.FromArgb(32,44,51);
        ClientSize=new Size(838,492);
        Controls.Add(new SmoothLabel{Text=T("快捷键与触发方式","Shortcuts and triggers"),Font=TypeStyle.Title,Bounds=new Rectangle(23,16,410,34)});
        LabelAt(T("语言","Language"),604,18,80);
        Pick(language,686,17,128);language.Items.AddRange(new object[]{"简体中文","English"});
        language.SelectedIndex=Config.English?1:0;
        LabelAt(T("左右修饰键可单独或组合使用。主键选「无」且不选修饰键时，该行隐藏。","Use left or right modifiers alone or together. Leave both modifiers and key empty to hide a row."),24,53,795);
        LabelAt(T("修饰键","Modifiers"),55,88,440);
        LabelAt(T("主键（可选）","Optional key"),554,88,135);
        LabelAt(T("触发方式","Trigger"),706,88,110);
        for(int i=0;i<5;i++){
            int y=119+i*44;
            LabelAt("0"+(i+1),24,y+2,30);
            for(int j=0;j<8;j++){
                int m=(j%2)*4+j/2;
                var b=mods[i,m]=new Modifier{Text=Config.ModifierName(m),Appearance=Appearance.Button,
                    FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(55+j*61,y,58,33)};
                b.CheckedChanged+=delegate{UpdateHint();};Controls.Add(b);
            }
            var c=keys[i]=new KeyList();Pick(c,554,y+1,142);
            c.Items.Add(T("无","None"));
            foreach(var k in Config.MainKeys.Keys)c.Items.Add(k);
            c.SelectedIndexChanged+=delegate{UpdateHint();};
            var t=modes[i]=new KeyList();Pick(t,706,y+1,108);
            for(int j=0;j<3;j++)t.Items.Add(Config.ModeName((Trigger)j));
            t.SelectedIndexChanged+=delegate{UpdateHint();};
        }
        hint.Bounds=new Rectangle(24,340,795,32);hint.ForeColor=Color.FromArgb(16,102,93);Controls.Add(hint);
        LabelAt(T("单击发送一次。长按时按住，松开即释放。锁定后再点一次释放，切换窗口也会释放。","Tap sends once. Hold until mouse-up. Lock until the next click or a change of window."),24,372,795);
        LabelAt(T("单键用右键拖动，多键拖动中心球。右键单击可释放按键并打开菜单。","Drag with the right button in single mode. Right-click to release keys and open the menu."),24,398,795);
        var reset=new SmoothButton{BackColor=Color.White,Text=T("恢复默认","Reset"),Bounds=new Rectangle(24,438,104,35)};
        reset.Click+=delegate{LoadKeys(new[]{"Ctrl+C","Ctrl+V","Ctrl+Z"},new Trigger[5]);};
        var cancel=new SmoothButton{BackColor=Color.White,Text=T("取消","Cancel"),DialogResult=DialogResult.Cancel,Bounds=new Rectangle(606,438,98,35)};
        var save=new SmoothButton{Text=T("保存","Save"),BackColor=Color.FromArgb(30,49,54),ForeColor=Color.White,Bounds=new Rectangle(716,438,98,35)};
        save.Click+=delegate{
            var slots=new List<string>();var actions=new List<Trigger>();
            for(int i=0;i<5;i++){
                string key=Row(i);if(key=="")continue;
                slots.Add(key);actions.Add((Trigger)modes[i].SelectedIndex);
            }
            if(slots.Count==0){MessageBox.Show(this,T("请至少设置一个按键。","Set at least one key."));return;}
            bool previous=Config.English;Config.English=language.SelectedIndex==1;
            if(Config.Save(slots.ToArray(),actions.ToArray()))DialogResult=DialogResult.OK;
            else Config.English=previous;
        };
        Controls.AddRange(new Control[]{reset,cancel,save});AcceptButton=save;CancelButton=cancel;
        LoadKeys(Config.Slots,Config.Modes);
    }
    string Row(int i){
        var parts=new List<string>();
        for(int j=0;j<8;j++)if(mods[i,j].Checked)parts.Add(Config.Names[j]);
        if(keys[i].SelectedIndex>0)parts.Add(keys[i].SelectedItem.ToString());
        return string.Join("+",parts);
    }
    void UpdateHint(){
        if(!ready)return;
        int count=0;
        for(int i=0;i<5;i++){
            modes[i].Enabled=Row(i)!="";
            if(modes[i].Enabled)count++;
        }
        hint.Text=count==0?T("请至少设置一个按键。","Choose at least one key."):
            count==1?T("单键直达 · 悬停展开为整圆，直接左击或按住整圆即可触发，不弹出子菜单。","Single shortcut · Hover to reveal the full circle. Left-click or hold it directly. No submenu."):
            T("环形菜单 · 当前 "+count+" 个快捷键。只保留一个时，悬停显示整圆，直接左击或按住即可触发。",
              "Radial menu · "+count+" shortcuts. Keep just one to click or hold the full circle directly on hover.");
    }
    void LoadKeys(string[] values,Trigger[] actions){
        ready=false;
        for(int i=0;i<5;i++){
            var parts=(i<values.Length?values[i]:"").Split('+');
            for(int j=0;j<8;j++)mods[i,j].Checked=Array.IndexOf(parts,Config.Names[j])>=0;
            keys[i].SelectedIndex=Math.Max(0,keys[i].Items.IndexOf(parts[parts.Length-1]));
            modes[i].SelectedIndex=i<actions.Length?(int)actions[i]:0;
        }
        ready=true;UpdateHint();
    }
}
class DockBar:Form {
    [STAThread] static void Main(){
        bool first;
        using(var mutex=new System.Threading.Mutex(true,@"Local\EdgeKeys.Single",out first)){
            if(!first)return;
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.Run(new DockBar());
        }
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{
        get{var p=base.CreateParams;p.ExStyle|=0x08080080;return p;}
    }
    
    const int Hub=5, Radius=132;
    readonly Timer timer=new Timer{Interval=15};
    readonly Stopwatch clock=Stopwatch.StartNew();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly PointF[] dots=new PointF[5];
    readonly float[] sizes=new float[5];
    readonly bool[] halves=new bool[5];
    float scale,progress;
    PointF anchor,center,from,destination;
    Point down;
    int hot=-1,pressed=-1;
    bool moving,free,busy,closing;
    long outsideSince;
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    long last,leave,snap;
    IntPtr target;
    Rectangle work;
    int Count{get{return Config.Slots.Length;}}
    int Px(float v){return (int)Math.Round(v*scale);}
    // Inward normals for right, bottom, left and top respectively.
    static readonly PointF[] normals={new PointF(-1,0),new PointF(0,-1),new PointF(1,0),new PointF(0,1)};
    PointF N{get{return normals[Config.Edge];}}
    static PointF Add(PointF a,PointF b,float k){return new PointF(a.X+b.X*k,a.Y+b.Y*k);}
    static float Distance(PointF a,PointF b){
        float x=a.X-b.X,y=a.Y-b.Y;
        return (float)Math.Sqrt(x*x+y*y);
    }
    static float Clamp(float v){return Math.Max(0,Math.Min(1,v));}
    PointF Pointer(){
        var p=Cursor.Position;
        return new PointF((p.X-work.Left)/scale,(p.Y-work.Top)/scale);
    }
    float WidthD{get{return work.Width/scale;}}
    float HeightD{get{return work.Height/scale;}}
    PointF Docked(){
        float length=N.X!=0?HeightD:WidthD;
        float margin=Math.Min(length/2,Count==1?50:123);
        float p=Math.Max(margin,Math.Min(length-margin,length*Config.Position/1000));
        return N.X!=0?new PointF(N.X<0?WidthD:0,p):new PointF(p,N.Y<0?HeightD:0);
    }
    void ResetDock(){
        Unlock();rightDrag=false;
        work=Screen.PrimaryScreen.WorkingArea;
        moving=free=closing=false;pressed=hot=-1;progress=0;
        center=anchor=Docked();
    }
    public DockBar(){
        Text=Config.T("轻键 EdgeKeys","EdgeKeys"); FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        ShowInTaskbar=false; TopMost=true; AutoScaleMode=AutoScaleMode.None;
        using(var g=Graphics.FromHwnd(IntPtr.Zero))scale=g.DpiX/96f;
        ResetDock();
        Bounds=new Rectangle(work.Left+Px(anchor.X-Radius),work.Top+Px(anchor.Y-Radius),Px(2*Radius),Px(2*Radius));
        Shown+=delegate{Draw();};
        timer.Tick+=Tick;
        menu.Font=TypeStyle.Body;menu.Renderer=new MenuSkin();menu.ShowImageMargin=false;
        menu.AutoClose=true;
        menu.Items.Add(Config.T("设置快捷键…","Shortcut settings…"),null,delegate{
            menu.Close();busy=true;timer.Stop();Hide();
            using(var dialog=new Editor())dialog.ShowDialog();
            Text=Config.T("轻键 EdgeKeys","EdgeKeys");
            menu.Items[0].Text=Config.T("设置快捷键…","Shortcut settings…");
            menu.Items[1].Text=Config.T("回到右侧中间","Reset position");
            menu.Items[3].Text=Config.T("退出轻键","Quit EdgeKeys");
            busy=false;ResetDock();Show();Draw();
        });
        menu.Items.Add(Config.T("回到右侧中间","Reset position"),null,delegate{
            Config.Edge=0;Config.Position=500;ResetDock();Draw();Config.Save(Config.Slots);
        });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Config.T("退出轻键","Quit EdgeKeys"),null,delegate{Close();});
        foreach(ToolStripItem item in menu.Items)if(!(item is ToolStripSeparator))item.Padding=new Padding(Px(8),Px(6),Px(8),Px(6));
        menu.Closed+=delegate{
            if(IsDisposed||Disposing)return;
            busy=false;closing=true;hot=pressed=-1;leave=-500;
            last=clock.ElapsedMilliseconds;timer.Interval=15;timer.Start();
        };
        FormClosing+=delegate{Unlock();};
        FormClosed+=delegate{Unlock();timer.Dispose();menu.Dispose();};
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x21){m.Result=(IntPtr)3;return;}
        base.WndProc(ref m);
        if((m.Msg==0x7e||m.Msg==0x1a)&&IsHandleCreated&&scale>0){ResetDock();Draw();}
    }
    void Start(){
        if(!busy&&!timer.Enabled){last=leave=clock.ElapsedMilliseconds;timer.Interval=15;timer.Start();}
    }
    protected override void OnMouseMove(MouseEventArgs e){
        if(busy||closing)return;
        if(pressed==Hub&&(e.Button&(rightDrag?MouseButtons.Right:MouseButtons.Left))!=0&&(moving||Distance(Cursor.Position,down)>Px(4))){
            if(!moving&&!Unlock())return;
            moving=free=true;progress=0;anchor=center=Pointer();hot=-1;Draw();
        }
        Start();
    }
    int Hit(PointF p){
        if(Count==1)return Distance(p,center)<=35&&progress>=.5f?0:-1;
        if(Distance(p,center)<=29)return Hub;
        if(progress>.72f)for(int i=0;i<Count;i++)if(Distance(p,dots[i])<=sizes[i])return i;
        return -1;
    }
    int active=-1;
    Keys[] held;
    IntPtr owner;
    bool rightDrag;
    bool Unlock(){
        if(active<0)return true;
        if(!Native.Release(held))return false;
        active=-1;held=null;return true;
    }
    void Fire(int index){
        bool toggleOff=index==active;
        if(!Unlock()||toggleOff){Draw();return;}
        if(target==IntPtr.Zero||Native.GetForegroundWindow()!=target){Draw();return;}
        var keys=Config.Parse(Config.Slots[index]);
        bool tap=Config.Modes[index]==Trigger.Tap;
        if(!Native.Send(keys,tap)){
            pressed=-1;Capture=false;busy=true;timer.Stop();
            MessageBox.Show(Config.T("系统未接收按键，请检查目标窗口权限。","Input blocked. Check the target window permissions."),"EdgeKeys");
            busy=false;Start();return;
        }
        if(!tap){active=index;held=keys;owner=target;Start();}
        Draw();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        if(busy||closing)return;
        down=Cursor.Position;
        if(e.Button==MouseButtons.Right){
            Unlock();rightDrag=Count==1;pressed=rightDrag?Hub:-1;
            Start();Draw();return;
        }
        if(e.Button!=MouseButtons.Left)return;
        pressed=Hit(Pointer());target=Native.GetForegroundWindow();
        if(pressed>=0&&pressed<Count&&Config.Modes[pressed]==Trigger.Hold)Fire(pressed);
        Start();Draw();
    }
    void Release(){
        pressed=-1;
        if(moving){
            moving=false;
            var d=new[]{WidthD-anchor.X,HeightD-anchor.Y,anchor.X,anchor.Y};
            int edge=0;
            for(int i=1;i<4;i++)if(d[i]<d[edge])edge=i;
            Config.Edge=edge;
            Config.Position=(int)Math.Round(1000*Clamp(N.X!=0?anchor.Y/HeightD:anchor.X/WidthD));
            from=anchor;destination=Docked();snap=clock.ElapsedMilliseconds+1200;
            Config.Save(Config.Slots);
        }
        Start();Draw();
    }
    protected override void OnMouseUp(MouseEventArgs e){
        if(busy)return;
        if(e.Button==MouseButtons.Right){
            bool dragged=moving;rightDrag=false;Release();
            if(dragged||!Unlock())return;
            busy=true;outsideSince=0;GetAsyncKeyState(1);
            menu.Show(Cursor.Position);timer.Interval=15;timer.Start();return;
        }
        if(e.Button!=MouseButtons.Left)return;
        int i=pressed;
        if(active>=0&&Config.Modes[active]==Trigger.Hold)Unlock();
        Release();
        if(i>=0&&i<Count&&Config.Modes[i]!=Trigger.Hold&&Hit(Pointer())==i)Fire(i);
    }
    protected override void OnMouseCaptureChanged(EventArgs e){
        base.OnMouseCaptureChanged(e);
        if(!Capture&&active>=0&&Config.Modes[active]==Trigger.Hold){Unlock();Draw();}
    }
    void Tick(object sender,EventArgs args){
        long now=clock.ElapsedMilliseconds;
        float delta=Math.Min(45,now-last);last=now;
        if(active>=0&&(owner!=Native.GetForegroundWindow()||
            (Config.Modes[active]==Trigger.Hold&&(MouseButtons&MouseButtons.Left)==0))){
            if(Unlock()){pressed=-1;Draw();}
        }
        if(menu.Visible){
            Point cursor=Cursor.Position;
            bool over=menu.Bounds.Contains(cursor);
            bool click=GetAsyncKeyState(1)!=0;
            var safe=menu.Bounds;safe.Inflate(Px(16),Px(16));
            bool far=!safe.Contains(cursor)&&Distance(Pointer(),center)>135;
            if(!far)outsideSince=0;
            else if(outsideSince==0)outsideSince=now;
            if((click&&!over)||(far&&now-outsideSince>=130))menu.Close();
            return;
        }
        if(busy)return;
        if(closing){
            progress=Math.Max(0,progress-delta/185f);
            if(progress==0){
                closing=false;free=false;center=anchor=Docked();if(active<0)timer.Stop();
            }
            Draw();return;
        }
        if(moving){
            if((MouseButtons&(rightDrag?MouseButtons.Right:MouseButtons.Left))==0){rightDrag=false;Release();}
            return;
        }
        if(pressed>=0&&(MouseButtons&(rightDrag?MouseButtons.Right:MouseButtons.Left))==0&&!Capture){pressed=-1;Draw();}
        if(free){
            if(now<snap||pressed==Hub)return;
            float u=Clamp((now-snap)/310f);
            float t=u*u*(3-2*u);
            anchor=new PointF(from.X+(destination.X-from.X)*t,from.Y+(destination.Y-from.Y)*t);
            if(u>=1){free=false;leave=now-400;}
            Draw();return;
        }
        PointF p=Pointer();
        int hit=Hit(p);
        bool inside=Count==1?Distance(p,center)<(progress>0?49:34):hit>=0||(progress>0&&Distance(p,center)<120);
        if(pressed>=0&&pressed<Count)inside=true;
        if(progress>0&&hit<0&&pressed<0&&(MouseButtons&MouseButtons.Left)!=0){closing=true;return;}
        if(inside)leave=now;
        bool expand=inside||now-leave<280;
        float next=pressed==Hub?progress:Clamp(progress+delta/(expand?315f:-235f));
        if(next!=progress||hit!=hot||(hit>=0&&Distance(lightPoint,p)>2)){
            progress=next;hot=hit;lightPoint=p;Draw();
        }
        if(progress==0&&!expand&&pressed<0&&active<0)timer.Stop();
        else timer.Interval=progress==0&&active>=0?45:progress==1&&inside?30:15;
    }
    static float Spring(float t){
        float a=t-1;
        return 1+a*a*(2.32f*a+1.32f);
    }
    void LayoutDrops(){
        if(Count==1){
            center=Add(anchor,N,free?0:34*Spring(progress));return;
        }
        bool ring=Count>3;
        center=Add(anchor,N,ring?116*Spring(progress):0);
        for(int i=0;i<Count;i++){
            float t=Spring(Clamp((progress-i*.032f)/(1-i*.032f)));
            halves[i]=!ring&&Count>1&&(Count==2||i!=1);
            PointF dir=N;
            if(ring){
                double angle=-Math.PI/2+2*Math.PI*i/Count;
                dir=new PointF((float)Math.Cos(angle),(float)Math.Sin(angle));
            }else if(halves[i]){
                int sign=i==0?-1:1;
                dir=N.X!=0?new PointF(0,sign):new PointF(sign,0);
            }
            dots[i]=Add(center,dir,(ring?77:79)*t);
            sizes[i]=(halves[i]?37:34)*t;
        }
    }
    static RectangleF Circle(PointF p,float r){return new RectangleF(p.X-r,p.Y-r,2*r,2*r);}
    PointF lightPoint;
    static Color White(int alpha){return Color.FromArgb(alpha,Color.White);}
    static Color Black(int alpha){return Color.FromArgb(alpha,Color.Black);}
    void Glass(Graphics g,PointF p,float r,bool active,bool hub){
        if(r<2)return;
        var bounds=Circle(p,r);
        // Neutral alpha only. Keep desktop hues and let the rim catch the light.
        for(int i=6;i>0;i--){
            using(var shadow=new SolidBrush(Black(4)))
                g.FillEllipse(shadow,Circle(new PointF(p.X,p.Y+1.6f),r+i*.84f));
        }
        using(var path=new GraphicsPath()){
            path.AddEllipse(bounds);
            using(var lens=new PathGradientBrush(path)){
                lens.CenterPoint=p;
                lens.InterpolationColors=new ColorBlend{
                    Colors=new[]{White(active?135:86),White(active?53:22),Black(36),Black(hub?78:103),Black(hub?87:116)},
                    Positions=new[]{0f,.065f,.15f,.35f,1f}
                };
                g.FillEllipse(lens,bounds);
            }
        }
        float angle=active?(float)(Math.Atan2(lightPoint.Y-p.Y,lightPoint.X-p.X)*180/Math.PI+180):58;
        using(var rim=new LinearGradientBrush(bounds,Color.White,White(0),angle)){
            rim.InterpolationColors=new ColorBlend{
                Colors=new[]{White(255),White(active?214:159),White(40),White(118),White(244)},
                Positions=new[]{0f,.14f,.51f,.86f,1f}};
            using(var pen=new Pen(rim,active?1.65f:1.15f))g.DrawEllipse(pen,Circle(p,r-.65f));
        }
        if(r<9)return;
        using(var light=new Pen(White(active?215:144),active?1.9f:1.25f)){
            light.StartCap=light.EndCap=LineCap.Round;
            g.DrawArc(light,Circle(p,r-2.65f),angle+155,50);
            light.Color=White(105);
            g.DrawArc(light,Circle(p,r-2.45f),angle-15,30);
        }
    }
    static void Caption(Graphics g,string s,PointF p,float size,float max,Color ink,bool bold){
        using(var font=new Font(TypeStyle.Family,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(ink))
        using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            var state=g.Save();g.TranslateTransform(p.X,p.Y);
            g.ScaleTransform(Math.Min(1,max/g.MeasureString(s,font,PointF.Empty,StringFormat.GenericTypographic).Width),1);
            using(var shade=new SolidBrush(Black(ink.A*3/5)))g.DrawString(s,font,shade,0,1,format);
            g.DrawString(s,font,brush,0,0,format);g.Restore(state);
        }
    }
    static void Neck(Graphics g,PointF a,PointF b,float r){
        float d=Distance(a,b);
        if(d<23||d>72)return;
        var state=g.Save();
        g.TranslateTransform(a.X,a.Y);
        g.RotateTransform((float)(Math.Atan2(b.Y-a.Y,b.X-a.X)*180/Math.PI));
        float k=Clamp((72-d)/18),w=17*k;
        using(var path=new GraphicsPath())
        using(var liquid=new SolidBrush(Black((int)(90*k)))){
            path.AddBezier(12,-w,d*.53f,w*.2f,d*.57f,w*.2f,d-r*.34f,-w);
            path.AddLine(d-r*.34f,-w,d-r*.34f,w);
            path.AddBezier(d-r*.34f,w,d*.57f,-w*.2f,d*.53f,-w*.2f,12,w);
            path.CloseFigure();g.FillPath(liquid,path);
        }
        g.Restore(state);
    }
    void PaintDrops(Graphics g){
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        if(Count==1){
            Glass(g,center,pressed==0?32:34,hot==0||active==0,true);
            if(progress>.38f){
                var ink=White((int)(255*Clamp((progress-.38f)*3)));
                string key=Config.Slots[0];
                string title=key.Contains("+")?key:Config.Label(key);
                Caption(g,title,new PointF(center.X,center.Y-7),14,54,ink,true);
                Caption(g,active==0?Config.T("已按下","Down"):Config.ModeName(Config.Modes[0]),
                    new PointF(center.X,center.Y+11),11,49,ink,true);
            }else DrawHandle(g);
            if(active==0)Mark(g,center,30);
            return;
        }
        if(progress>0&&progress<1)for(int i=0;i<Count;i++)Neck(g,center,dots[i],sizes[i]);
        for(int i=0;i<Count;i++){
            PointF p=dots[i];float r=sizes[i];
            if(r<3)continue;
            bool on=hot==i||active==i;
            Glass(g,p,r*(pressed==i?.93f:on?1.045f:1),on,false);
            if(active==i)Mark(g,p,r-4);
            int opacity=(int)(255*Clamp((progress-.43f)*3));
            if(opacity==0)continue;
            string key=Config.Slots[i],label=Config.Label(key);
            Color ink=White(opacity);
            if(halves[i]){
                p=Add(p,N,16);
                if(label.Length>3)label=ShortKey(label);
                Caption(g,label,p,13,N.X!=0?29:48,ink,true);
            }else{
                Caption(g,label,new PointF(p.X,p.Y-7),14,53,ink,true);
                Caption(g,key.Replace("Control","Ctrl").Replace("Shift","⇧").Replace("Win","⊞"),
                    new PointF(p.X,p.Y+11),11f,53,ink,true);
            }
        }
        Glass(g,center,28,hot==Hub,true);
        DrawHandle(g);
        if(active>=0)Mark(g,center,24);
    }
    static void Mark(Graphics g,PointF p,float radius){
        if(radius<2)return;
        using(var pen=new Pen(Color.White,2.6f))g.DrawEllipse(pen,Circle(p,radius));
    }
    void DrawHandle(Graphics g){
        PointF icon=Add(center,N,free?0:14*(Count>3?1-Clamp(progress*5):1));
        using(var b=new SolidBrush(Color.White))
            for(int i=-1;i<=1;i++){
                PointF pt=Add(icon,new PointF(-N.Y,N.X),i*8);
                using(var shade=new SolidBrush(Black(100)))g.FillEllipse(shade,Circle(new PointF(pt.X,pt.Y+.8f),2.6f));
                g.FillEllipse(b,Circle(pt,2.25f));
            }
    }
    static string ShortKey(string s){
        switch(s){
            case "Escape":return "Esc";case "Enter":return Config.T("回车","Enter");case "Space":return Config.T("空格","Space");
            case "Delete":return "Del";case "Insert":return "Ins";case "Back":return Config.T("退格","Back");
            case "Left":return "←";case "Right":return "→";case "Down":return "↓";
            case "PageDown":case "Next":return "Pg↓";case "PageUp":case "Prior":return "Pg↑";
            case "VolumeUp":return Config.T("音量+","Vol+");case "VolumeDown":return Config.T("音量-","Vol-");case "VolumeMute":return Config.T("静音","Mute");
            case "MediaPlayPause":return Config.T("播放","Play");case "MediaNextTrack":return Config.T("下首","Next");case "MediaPreviousTrack":return Config.T("上首","Prev");
            case "PrintScreen":case "Snapshot":return Config.T("截屏","Snap");case "CapsLock":case "Capital":return Config.T("大写","Caps");
            default:return s;
        }
    }
    void Draw(){
        LayoutDrops();
        int side=Px(2*Radius);
        var pos=new Point(work.Left+Px(center.X-Radius),work.Top+Px(center.Y-Radius));
        using(var bmp=new Bitmap(side,side,PixelFormat.Format32bppPArgb)){
            using(var g=Graphics.FromImage(bmp)){
                g.SetClip(new Rectangle(work.Left-pos.X,work.Top-pos.Y,work.Width,work.Height));
                g.TranslateTransform((Radius-center.X)*scale,(Radius-center.Y)*scale);
                g.ScaleTransform(scale,scale);
                PaintDrops(g);
            }
            var dc=Native.CreateCompatibleDC(IntPtr.Zero);
            var hb=bmp.GetHbitmap(Color.FromArgb(0));var old=Native.SelectObject(dc,hb);
            try{
                var size=bmp.Size;var zero=Point.Empty;int blend=0x01ff0000;
                Native.UpdateLayeredWindow(Handle,IntPtr.Zero,ref pos,ref size,dc,ref zero,0,ref blend,2);
            }finally{Native.SelectObject(dc,old);Native.DeleteObject(hb);Native.DeleteDC(dc);}
        }
    }
}
