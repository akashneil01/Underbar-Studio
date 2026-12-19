using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Collections.Generic;

partial class Studio {
    string Pick(string filter,bool save=false){
        using(FileDialog f=save?(FileDialog)new SaveFileDialog():new OpenFileDialog()){
            f.Filter=filter;f.RestoreDirectory=true;
            return f.ShowDialog(this)==DialogResult.OK?f.FileName:null;
        }
    }
    string Ask(string title,string caption,string initial,bool many=false){
        using(var f=new Form{Text=title,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(638,many?419:212),BackColor=Ink.bg,ForeColor=Ink.text,MinimizeBox=false,MaximizeBox=false}){
            LabelAt(f,caption,20,8,598,63,14,Ink.muted);
            var input=new TextBox{Text=initial,Multiline=many,ScrollBars=many?ScrollBars.Vertical:ScrollBars.None,BackColor=Ink.card,ForeColor=Ink.text,Font=new Font("Segoe UI",12),MaxLength=8000,AcceptsReturn=many};
            input.SetBounds(22,75,593,many?265:42);f.Controls.Add(input);
            int y=f.ClientSize.Height-62;
            f.CancelButton=ButtonAt(f,"Cancel",313,y,144,42,0,()=>f.Close());
            f.AcceptButton=ButtonAt(f,"Save",466,y,150,42,1,()=>f.DialogResult=DialogResult.OK);
            f.Shown+=(s,e)=>input.Focus();return f.ShowDialog(this)==DialogResult.OK?input.Text.Trim():null;
        }
    }
    void History(){
        using(var f=new Form{Text="Session history",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(1060,515),BackColor=Ink.bg,ForeColor=Ink.text}){
            var table=new ListView{View=View.Details,FullRowSelect=true,BackColor=Ink.card,ForeColor=Ink.text,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",10)};
            table.SetBounds(20,69,1015,367);f.Controls.Add(table);
            string[] columns={"When","Game","Length","Avg FPS","1%","0.1%","Target","Peak °C","Avg W","Wh","Samples","FPS source","Last capture issue","Pacing score","FPS per W","Possible limit","High VRAM samples"};
            for(int i=0;i<columns.Length;i++)table.Columns.Add(columns[i],i==0?157:i==1?198:i==2?96:i==11?184:i==12?330:77);
            var rows=RunLog.History().Reverse().Select(x=>new[]{x.when.ToString("yyyy-MM-dd HH:mm"),x.name,RunLog.Duration(x.sec),x.Average.ToString(),x.low.ToString(),x.tiny.ToString(),x.target.ToString(),x.peak.ToString(),x.measured>0?x.watts.ToString("0"):"—",x.measured>0?x.wh.ToString("0.0"):"—",x.count.ToString(),String.IsNullOrEmpty(x.fpsSource)?"—":x.fpsSource,String.IsNullOrEmpty(x.fpsIssue)?"—":x.fpsIssue,x.Consistency().ToString(),x.Efficiency()>0?x.Efficiency().ToString("0.000"):"-",x.Bound(),x.hotSamples.ToString()}.Select(y=>y=="-1"?"—":y).ToArray()).ToArray();
            foreach(var row in rows)table.Items.Add(new ListViewItem(row));
            LabelAt(f,rows.Length==0?"No completed sessions yet. Play for at least five seconds.":"Game history     /     "+rows.Length+" completed",21,11,870,44,20,Ink.text);
            LabelAt(f,"FPS uses one-second samples. Scroll right for the capture source and last issue.",23,451,785,43,14,Ink.muted);
            ButtonAt(f,"Export CSV",850,451,187,43,1,()=>Safe(()=>{
                string file=Pick("CSV|*.csv",true);if(file==null)return;
                File.WriteAllLines(file,new[]{columns}.Concat(rows).Select(r=>String.Join(",",r.Select(t=>"\""+("=+-@".Contains(t.Trim().FirstOrDefault())?"'":"")+t.Replace("\"","\"\"")+"\""))),System.Text.Encoding.UTF8);
            }));f.ShowDialog(this);
        }
    }
    void Safe(Action a){try{a();}catch(Exception ex){MessageBox.Show(this,ex.GetBaseException().Message,"Underbar",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
    void Design(){
        var old=Board.Clone(o.boards);int index=o.layout,pin=o.pin;
        var b=o.boards[o.layout];o.pin=17;Frame();
        using(var f=new Form{Text="Underbar    /    Canvas editor",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(1170,675),BackColor=Ink.bg,ForeColor=Ink.text,AutoScroll=true,KeyPreview=true}){
            var canvas=new SmoothPanel{BackColor=Ink.card};canvas.SetBounds(25,75,1120,280);f.Controls.Add(canvas);
            int active=0;bool drag=false,size=false,binding=false;Point anchor=Point.Empty;Rectangle start=Rectangle.Empty;
            Func<Block> item=()=>active>=0&&active<b.items.Count?b.items[active]:null;
            LabelAt(f,"Canvas    /    "+b.name,24,9,467,53,24,Ink.text);
            LabelAt(f,"Drag a widget to move it. Resize from its lower-right corner. Arrow keys nudge by 1 px.",492,10,654,50,14,Ink.muted);
            var selectors=new List<ComboBox>();
            Action<int,int,string,string[]> combo=(x,w,title,list)=>{
                LabelAt(f,title,x,365,w,27,13,Ink.muted);
                var c=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Font=new Font("Segoe UI",11),BackColor=Ink.card,ForeColor=Ink.text,FlatStyle=FlatStyle.Flat,MaxDropDownItems=14};
                c.Items.AddRange(list);c.SetBounds(x,396,w,36);f.Controls.Add(c);selectors.Add(c);};
            combo(25,198,"Widget",new string[0]);combo(235,212,"Reading",Board.fields);combo(460,151,"Style",Board.kinds);
            combo(623,235,"Typeface",FontFamily.Families.Where(x=>x.IsStyleAvailable(FontStyle.Regular)).Select(x=>x.Name).ToArray());
            LabelAt(f,"Label or text",872,365,264,27,13,Ink.muted);
            var label=new TextBox{BackColor=Ink.card,ForeColor=Ink.text,Font=new Font("Segoe UI",11),MaxLength=100};label.SetBounds(872,396,273,36);f.Controls.Add(label);
            var nums=new List<NumericUpDown>();int j=0;
            foreach(string name in new[]{"X","Y","Width","Height","Font size","Panel opacity %"}){
                int x=25+j++*130;LabelAt(f,name,x,441,125,27,13,Ink.muted);var n=new NumericUpDown{Minimum=0,Maximum=1920,BackColor=Ink.card,ForeColor=Ink.text,Font=new Font("Segoe UI",11)};
                n.SetBounds(x,471,116,33);f.Controls.Add(n);nums.Add(n);
            }
            var revisions=new BoardHistory(b);bool restored=false;
            Action update=()=>{if(!drag&&!restored)revisions.Push(b);Frame();canvas.Invalidate();};
            Action sync=()=>{
                binding=true;var m=item();
                selectors[0].Items.Clear();selectors[0].Items.AddRange(b.items.Select((z,i)=>(i+1)+"   "+Board.fields[z.metric]).ToArray());
                foreach(var c in nums.Cast<Control>().Concat(selectors).Concat(new[]{label}))c.Enabled=m!=null;
                if(m!=null){
                    selectors[0].SelectedIndex=active;selectors[1].SelectedIndex=m.metric;selectors[2].SelectedIndex=m.kind;selectors[3].SelectedItem=m.font;label.Text=m.label;
                    int[] vals={m.x,m.y,m.w,m.h,m.size,m.opacity};for(int i=0;i<6;i++)nums[i].Value=vals[i];
                }
                binding=false;update();};
            selectors[0].SelectedIndexChanged+=(a,e)=>{if(!binding){active=selectors[0].SelectedIndex;sync();}};
            for(int i=1;i<selectors.Count;i++)selectors[i].SelectedIndexChanged+=(a,e)=>{
                var m=item();if(binding||m==null)return;
                m.metric=selectors[1].SelectedIndex;m.kind=selectors[2].SelectedIndex;m.font=(string)selectors[3].SelectedItem??m.font;sync();};
            label.TextChanged+=(a,e)=>{if(!binding&&item()!=null){item().label=label.Text;update();}};
            foreach(var n in nums)n.ValueChanged+=(a,e)=>{
                var z=item();if(binding||z==null)return;
                z.x=(int)nums[0].Value;z.y=(int)nums[1].Value;z.w=(int)nums[2].Value;z.h=(int)nums[3].Value;z.size=(int)nums[4].Value;z.opacity=(int)nums[5].Value;z.Fit();update();};
            const double scale=1120.0/1920;
            Func<Block,Rectangle> rect=z=>new Rectangle((int)(z.x*scale),(int)(z.y*scale),(int)(z.w*scale),(int)(z.h*scale));
            canvas.Paint+=(a,e)=>{
                e.Graphics.DrawImage(screen.Image,canvas.ClientRectangle);var z=item();if(z==null)return;
                var box=rect(z);using(var pen=new Pen(Ink.green,2))e.Graphics.DrawRectangle(pen,box);
                e.Graphics.FillRectangle(Brushes.White,box.Right-13,box.Bottom-13,13,13);};
            canvas.MouseDown+=(a,e)=>{
                int hit=b.items.FindLastIndex(z=>rect(z).Contains(e.Location));if(hit<0)return;active=hit;
                anchor=e.Location;var z1=item();var box=rect(z1);size=anchor.X>box.Right-20&&anchor.Y>box.Bottom-20;
                start=new Rectangle(z1.x,z1.y,z1.w,z1.h);drag=true;canvas.Capture=true;sync();};
            canvas.MouseMove+=(a,e)=>{if(!drag||item()==null)return;var z=item();
                int x=(int)((e.X-anchor.X)/scale),y=(int)((e.Y-anchor.Y)/scale);
                if(size){z.w=Math.Min(1920-z.x,start.Width+x);z.h=Math.Min(480-z.y,start.Height+y);}
                else{z.x=start.X+x;z.y=start.Y+y;}if((Control.ModifierKeys&Keys.Alt)==0)BoardHistory.Snap(b,z,size);z.Fit();update();};
            canvas.MouseUp+=(a,e)=>{drag=false;canvas.Capture=false;sync();};
            Action<bool> travel=undo=>{
                restored=true;try{b=revisions.Travel(undo);o.boards[index]=b;active=Math.Max(0,Math.Min(active,b.items.Count-1));sync();}finally{restored=false;}
            };
            f.KeyDown+=(a,e)=>{if(e.Control&&(e.KeyCode==Keys.Z||e.KeyCode==Keys.Y)){e.SuppressKeyPress=true;travel(e.KeyCode==Keys.Z);return;}if(label.Focused||item()==null||!e.Control&&f.ActiveControl is NumericUpDown)return;
                var z=item();switch(e.KeyCode){case Keys.Up:z.y--;break;case Keys.Down:z.y++;break;case Keys.Left:z.x--;break;case Keys.Right:z.x++;break;default:return;}z.Fit();e.SuppressKeyPress=true;sync();};
            Action<bool> color=widget=>{
                if(widget&&item()==null)return;
                using(var chooser=new ColorDialog{FullOpen=true,Color=Ink.Hex(widget?item().color:b.back)})if(chooser.ShowDialog(f)==DialogResult.OK){
                    var hex=(chooser.Color.ToArgb()&0xffffff).ToString("X6");if(widget)item().color=hex;else b.back=hex;update();}};
            ButtonAt(f,"Widget colour",812,458,158,44,0,()=>color(true));
            ButtonAt(f,"Background",980,458,165,44,0,()=>color(false));
            Action<bool> add=copy=>{if(b.items.Count>=48)return;var v=copy&&item()!=null?Board.Clone(item()):new Block();v.x+=24;v.y+=20;v.Fit();b.items.Add(v);active=b.items.Count-1;sync();};
            ButtonAt(f,"Add widget",25,528,150,47,1,()=>add(false));ButtonAt(f,"Duplicate",185,528,133,47,0,()=>add(true));
            ButtonAt(f,"Remove",328,528,125,47,0,()=>{if(item()!=null){b.items.RemoveAt(active);active=Math.Max(0,active-1);sync();}});
            ButtonAt(f,"Bring to front",463,528,158,47,0,()=>{var z=item();if(z!=null){b.items.Remove(z);b.items.Add(z);active=b.items.Count-1;sync();}});
            ButtonAt(f,"Image or GIF",631,528,161,47,0,()=>{var file=Pick("Image|*.png;*.jpg;*.jpeg;*.gif;*.bmp");if(file!=null){b.wall=file;update();if(render.wallStatus!="")MessageBox.Show(f,render.wallStatus);}});
            ButtonAt(f,"Clear image",802,528,153,47,0,()=>{b.wall="";update();});
            ButtonAt(f,"Reset layout",965,528,180,47,0,()=>{b.items=new Board().items;active=0;sync();});
            ButtonAt(f,"Undo   Ctrl Z",25,603,146,46,0,()=>travel(true));ButtonAt(f,"Redo   Ctrl Y",180,603,146,46,0,()=>travel(false));
            LabelAt(f,"Hold Alt to move without magnetic guides",345,603,445,46,14,Ink.muted);
            f.CancelButton=ButtonAt(f,"Cancel",805,603,145,47,0,()=>f.Close());ButtonAt(f,"Save layout",960,603,185,47,1,()=>f.DialogResult=DialogResult.OK);
            using(var timer1=new Timer{Interval=150}){
                timer1.Tick+=(a,e)=>canvas.Invalidate();timer1.Start();sync();
                if(test){
                    f.Opacity=0;f.ShowInTaskbar=false;
                    f.Shown+=(ss,ee)=>f.BeginInvoke(new Action(()=>{
                        add(false);selectors[1].SelectedIndex=18;selectors[2].SelectedIndex=4;nums[0].Value=528;nums[2].Value=300;
                        using(var screenshot=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(screenshot,new Rectangle(0,0,f.Width,f.Height));screenshot.Save("editor.png",System.Drawing.Imaging.ImageFormat.Png);}
                        f.DialogResult=DialogResult.Cancel;
                    }));
                }
                if(f.ShowDialog(this)!=DialogResult.OK){o.boards=old;o.layout=index;o.pin=pin;}else o.SetPin(17,0,DateTime.UtcNow);
                timer1.Stop();Change();Page(7);
            }
        }
    }
}
