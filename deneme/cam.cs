using System; using System.Drawing; using System.Drawing.Drawing2D; using System.Runtime.InteropServices; using System.Windows.Forms;
class Zemin : Form { public Zemin(){ FormBorderStyle=0; StartPosition=0; Bounds=new Rectangle(0,0,1000,600);} 
 protected override void OnPaint(PaintEventArgs e){ e.Graphics.Clear(Color.White); for(int i=0;i<1000;i+=24){ e.Graphics.FillRectangle(i/24%3==0?Brushes.Crimson:i/24%3==1?Brushes.RoyalBlue:Brushes.Gold,i,0,12,600);} for(int y=10;y<600;y+=60)e.Graphics.DrawString("arkadaki yazı arkadaki yazı arkadaki yazı arkadaki yazı arkadaki yazı",new Font("Segoe UI",16),Brushes.Black,5,y);} }
class Cam : Form { int durum; uint renk; bool bolge;
 [StructLayout(LayoutKind.Sequential)] struct P{public int a,b;public uint c;public int d;} [StructLayout(LayoutKind.Sequential)] struct V{public int k;public IntPtr v;public int n;}
 [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(IntPtr h,ref V v);
 public Cam(int x,int d,uint r,bool b){durum=d;renk=r;bolge=b;FormBorderStyle=0;StartPosition=0;ShowInTaskbar=false;TopMost=true;BackColor=Color.Black;Bounds=new Rectangle(x,60,170,400);}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x08000080;return c;}}
 protected override void OnLoad(EventArgs e){ base.OnLoad(e); var p=new P{a=durum,b=2,c=renk}; var m=Marshal.AllocHGlobal(16); Marshal.StructureToPtr(p,m,false); var v=new V{k=19,v=m,n=16}; Console.WriteLine(durum+" "+SetWindowCompositionAttribute(Handle,ref v));
  if(bolge){var g=new GraphicsPath();g.AddEllipse(0,0,120,120);g.AddRectangle(new Rectangle(60,60,110,200));g.FillMode=FillMode.Winding;Region=new Region(g);} } }
class T { [STAThread] static void Main(){ var z=new Zemin(); z.Show(); z.Refresh();
 new Cam(20,3,0x99000000,true).Show(); new Cam(210,4,0x99000000,true).Show(); new Cam(400,3,0x99000000,false).Show(); new Cam(590,4,0x99000000,false).Show(); new Cam(780,4,0x40000000,true).Show();
 var t=new Timer{Interval=5000}; t.Tick+=(s,e)=>{ var b=new Bitmap(1000,600); Graphics.FromImage(b).CopyFromScreen(0,0,0,0,b.Size); b.Save("cam.jpg",System.Drawing.Imaging.ImageFormat.Jpeg); Application.Exit();}; t.Start(); Application.Run(); } }
