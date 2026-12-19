using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Drawing.Text;
static class Ink {
    public static Color Hex(string s){return ColorTranslator.FromHtml("#"+s);}
    public static Color bg=Hex("0C1015"),bar=Hex("131920"),card=Hex("1A2028"),hover=Hex("262A35"),edge=Hex("323641"),text=Hex("F2F3F7"),muted=Hex("ABB1C0"),green=Hex("78E9C1"),accent=Hex("FFB06B");
    public static GraphicsPath Box(Rectangle r,int rad){
        GraphicsPath a=new GraphicsPath();int d=rad*2;
        a.AddArc(r.Left,r.Top,d,d,180,90);a.AddArc(r.Right-d,r.Top,d,d,270,90);
        a.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);a.AddArc(r.Left,r.Bottom-d,d,d,90,90);a.CloseFigure();return a;
    }
    public static void Round(Graphics g,Rectangle r,int rad,Color c,Color stroke){
        using(var path=Box(r,rad))using(var b=new SolidBrush(c))using(var pen=new Pen(stroke,1)){
            g.FillPath(b,path);if(stroke.A>0)g.DrawPath(pen,path);
        }
    }
    public static void Draw(Graphics g,string t,int x,int y,int w,int size,Color col,bool center=false,string font="Segoe UI Semibold"){
        using(var f=new Font(font=="Segoe MDL2 Assets"?font:"Segoe UI",size,font=="Segoe MDL2 Assets"||font=="Segoe UI"?FontStyle.Regular:FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(col))
        using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:StringAlignment.Near,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(t,f,b,new RectangleF(x,y-size-5,w,2*size+10),fmt);
    }
    public static void Brand(Graphics g,int x,int y){
        var state=g.Save();g.TranslateTransform(x,y-17);g.ScaleTransform(.53f,.53f);Mark(g);g.Restore(state);
        }
    public static void Mark(Graphics g){
        using(var grad=new LinearGradientBrush(new Point(0,0),new Point(64,64),Hex("FFDA77"),Hex("FF684E")))
        using(var path=Box(new Rectangle(1,1,62,62),16))g.FillPath(grad,path);
        using(var path=new GraphicsPath()){
            path.AddLine(14,13,24,13);path.AddLine(24,13,24,29);
            path.AddBezier(24,29,24,40,40,40,40,29);path.AddLine(40,29,40,13);
            path.AddLine(40,13,50,13);path.AddLine(50,13,50,29);
            path.AddBezier(50,29,50,51,14,51,14,29);path.CloseFigure();
            using(var brush=new SolidBrush(Hex("171329")))g.FillPath(brush,path);
        }
        Round(g,new Rectangle(14,49,36,5),2,Hex("171329"),Color.Transparent);
    }
    public static Icon Logo(){
        using(var pic=new Bitmap(64,64)){
            using(var g=Graphics.FromImage(pic)){g.SmoothingMode=SmoothingMode.AntiAlias;Mark(g);}
            var ptr=pic.GetHicon();try{using(var i=Icon.FromHandle(ptr))return (Icon)i.Clone();}finally{DestroyIcon(ptr);}
        }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr h);
}
class Tile:Button {
    public int kind;
    public Bitmap thumbnail;
    protected override void Dispose(bool disposing){
        if(disposing&&thumbnail!=null){thumbnail.Dispose();thumbnail=null;}
        base.Dispose(disposing);
    }
    public bool selected;
    public string glyph="",hint="";
    public Color accent=Ink.accent;
    bool hot;
    public Tile(){
        FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;UseVisualStyleBackColor=false;
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
    }
    protected override void OnTextChanged(EventArgs e){
        base.OnTextChanged(e);if(kind!=7)AccessibleName=Text;Invalidate();
    }
    protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnPaint(PaintEventArgs e){
        Graphics g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
        Color hilite=accent,txt=Enabled?Ink.text:Ink.muted;
        Color fill=hot&&Enabled?Ink.hover:Ink.card,border=Ink.edge;
        if(selected){fill=Color.FromArgb(52,39,29);border=accent;txt=accent;}
        if(kind==1&&Enabled){fill=hot?Color.FromArgb(255,206,159):accent;txt=Ink.bg;border=fill;}
        if(kind==9){fill=selected?Color.FromArgb(53,39,30):hot?Ink.hover:BackColor;border=fill;txt=selected?Ink.accent:Ink.muted;}
        if(kind==2){fill=selected?Ink.hover:hot?Ink.card:BackColor;border=fill;txt=selected?Ink.text:Ink.muted;}
        if(kind==5||kind==6){fill=hot?Ink.hover:BackColor;border=fill;}
        if(Focused&&ShowFocusCues)border=Ink.text;
        Ink.Round(g,new Rectangle(1,1,Width-3,Height-3),kind==6?Height/2-2:10,fill,border);
        int y=Height/2;
        if(kind==9){
            Ink.Draw(g,glyph,7,y,34,17,txt,true,"Segoe MDL2 Assets");Ink.Draw(g,Text,48,y,Width-52,14,selected?Ink.text:txt);
            if(selected)Ink.Round(g,new Rectangle(1,y-9,4,18),2,Ink.accent,Color.Transparent);
        }else if(kind==3){
            if(selected){using(var wash=new LinearGradientBrush(new Rectangle(2,2,Width-5,Height-5),Color.FromArgb(66,accent),Color.FromArgb(6,accent),0f))using(var path=Ink.Box(new Rectangle(2,2,Width-5,Height-5),10))g.FillPath(wash,path);}
            Ink.Round(g,new Rectangle(15,y-20,40,40),11,Color.FromArgb(30,hilite),Color.Transparent);
            Ink.Draw(g,glyph,15,y,40,21,hilite,true,"Segoe MDL2 Assets");
            Ink.Draw(g,Text,67,y-11,Width-74,18,Ink.text);
            Ink.Draw(g,hint,67,y+13,Width-73,13,Ink.muted,false,"Segoe UI");
            if(selected)using(var brush=new SolidBrush(accent))g.FillEllipse(brush,Width-22,14,7,7);
        }else if(kind==4){
            Ink.Draw(g,Text,13,y,Width-66,14,Ink.text);
            Ink.Round(g,new Rectangle(Width-49,y-10,36,20),10,selected?accent:Ink.edge,Color.Transparent);
            using(var b=new SolidBrush(selected?Ink.bg:Ink.muted))g.FillEllipse(b,Width-(selected?30:46),y-7,14,14);
        }else if(kind==7){
            Ink.Draw(g,hint,13,y-12,Width-24,12,Ink.muted);
            Ink.Draw(g,Text,13,y+10,Width-34,15,Ink.text);
            Ink.Draw(g,"\uE70D",Width-33,y+9,28,12,Ink.muted,true,"Segoe MDL2 Assets");
        }else if(kind==10){
            if(thumbnail!=null)g.DrawImageUnscaled(thumbnail,11,y-17);
            Ink.Draw(g,Text,159,y,Width-183,15,selected?accent:Ink.text);
            if(selected)using(var brush=new SolidBrush(accent))g.FillEllipse(brush,Width-23,y-4,8,8);
        }else if(kind==8){
            using(var b=new SolidBrush(accent))g.FillEllipse(b,14,y-7,14,14);
            Ink.Draw(g,Text,35,y,Width-36,14,Ink.text);
        }else if(glyph!="")Ink.Draw(g,glyph,0,y,Width,kind==6?20:17,txt,true,"Segoe MDL2 Assets");
        else Ink.Draw(g,Text,1,y,Width-2,14,txt,true);
    }
}
class SmoothPanel:System.Windows.Forms.Panel {
    public SmoothPanel(){DoubleBuffered=true;}
}
