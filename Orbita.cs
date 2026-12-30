using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;
using Microsoft.Win32;
using System.Threading.Tasks;
using Path=System.IO.Path;
using Brush=System.Windows.Media.Brush;
using Forms=System.Windows.Forms;

[assembly: AssemblyProduct("Órbita Cursor Studio")]
[assembly: AssemblyTitle("Órbita Cursor Studio")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]
class Orbita:Window {
 static string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"OrbitaOSS");
 static string imports=Path.Combine(root,"Importados");
 static string[] roles="Default Help Work Busy Cross IBeam Handwriting Unavailiable Vertical Horizontal Diagonal_1 Diagonal_2 Move Alternate Link".Split();
 static string[] labels="Normal|Ayuda|Segundo plano|Ocupado|Precisión|Texto|Escritura|No disponible|Vertical|Horizontal|Diagonal 1|Diagonal 2|Mover|Alternativa|Enlace".Split('|');
 static string[] keys="Arrow Help AppStarting Wait Crosshair IBeam NWPen No SizeNS SizeWE SizeNWSE SizeNESW SizeAll UpArrow Hand Pin Person".Split();
 static int[] layout={0,14,2,3,5,4,1,6,7,8,9,10,11,12,13};
 static byte[] get(string file){return File.ReadAllBytes(file);}
 class Pack{
 public string title,dir;public int id;public string[] files=new string[15];
 public string Name{get{return title;}}
 public Pack(int index,string folder){
 id=index;dir=folder;title=Path.GetFileName(folder);
 if(string.IsNullOrEmpty(title)||title.IndexOfAny(new[]{',','%'})>=0)throw new Exception("Nombre de carpeta no permitido");
 for(int j=0;j<15;j++){
 string pre=Path.Combine(folder,roles[j]);
 string file=pre+(File.Exists(pre+".ani")?".ani":".cur");
 if(!File.Exists(file)||new FileInfo(file).Length>32000000)throw new Exception("Archivo ausente o demasiado grande: "+roles[j]);
 files[j]=file;
 }
 }
 }
 static int I(byte[] a,int p){return BitConverter.ToInt32(a,p);}
 static int U(byte[] a,int p){return BitConverter.ToUInt16(a,p);}
 static BitmapSource frame(byte[] d,int p,int size){
 int count=U(d,p+4),best=9999,pos=0;
 if(U(d,p+2)!=2||count<1||count>64)throw new Exception("CUR no compatible");
 for(int k=0;k<count;k++){
 int q=p+6+k*16,n=d[q]==0?256:d[q];int cost=n>=size?n-size:512-n;
 if(cost<best){best=cost;pos=q;}}
 int off=checked(p+I(d,pos+12)),len=I(d,pos+8);
 if(off<0||len<24||len>2000000||off>d.Length-len||I(d,off)!=unchecked((int)0x474e5089))throw new Exception("PNG no compatible");
 for(int i=off+16;i<=off+20;i+=4){
 int n=d[i+2]*256+d[i+3];
 if(d[i]!=0||d[i+1]!=0||n<1||n>256)throw new Exception("Dimensiones no compatibles");
 }
 using(var ms=new MemoryStream(d,off,len,false)){
 var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=ms;b.EndInit();b.Freeze();return b;}
 }
 class CursorClip{
 public BitmapSource[] frames;
 public int rate=2;
 public CursorClip(string file,int size,bool still){
 var d=get(file);if(I(d,0)!=0x46464952){frames=new[]{frame(d,0,size)};return;}
 if(I(d,12)!=0x68696e61||I(d,64)!=0x6d617266||I(d,52)!=1)throw new Exception("ANI no compatible. Usa el formato de los paquetes de Órbita.");
 int n=I(d,24);if(n<1||n>180)throw new Exception("Número de fotogramas no compatible.");
 rate=Math.Max(1,Math.Min(600,I(d,48)));frames=new BitmapSource[still?1:n];int p=68;
 for(int k=0;k<frames.Length;k++){
 if(I(d,p)!=0x6e6f6369)throw new Exception("Fotograma no válido.");
 frames[k]=frame(d,p+8,size);int len=I(d,p+4);p=checked(p+8+len+(len&1));}
 }
 public BitmapSource At(long ms){return frames[(ms*60/(rate*1000L))%frames.Length];}
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr LoadImage(IntPtr h,string file,int type,int x,int y,int flags);
 [DllImport("user32.dll")]static extern bool DestroyCursor(IntPtr h);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SystemParametersInfo(uint action,uint param,IntPtr v,uint flags);
 static string[] save(Pack p,string dest){
 Directory.CreateDirectory(dest);var list=new string[17];
 for(int i=0;i<15;i++){
 string f=Path.Combine(dest,roles[i]+Path.GetExtension(p.files[i]));File.WriteAllBytes(f,get(p.files[i]));
 var h=LoadImage(IntPtr.Zero,f,2,32,32,16);if(h==IntPtr.Zero)throw new Exception("Windows no pudo abrir "+roles[i]);DestroyCursor(h);list[i]=f;}
 list[15]=stock("pin");list[16]=stock("person");return list;}
 static string stock(string name){return name==""?"":Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Cursors","aero_"+name+(name=="working"||name=="busy"?".ani":".cur"));}
 static string[] standard(){return "arrow|helpsel|working|busy|||pen|unavail|ns|ew|nwse|nesw|move|up|link|pin|person".Split('|').Select(stock).ToArray();}
 const string reg=@"Control Panel\Cursors";
 static void change(string[] files,string name){
 using(var k=Registry.CurrentUser.OpenSubKey(reg,true))using(var schemes=k.CreateSubKey("Schemes")){
 var names=keys.Concat(new[]{ "","Scheme Source" }).ToArray();
 var before=names.Select(x=>k.GetValue(x,null,RegistryValueOptions.DoNotExpandEnvironmentNames)).ToArray();
 var kinds=names.Select((x,i)=>before[i]==null?RegistryValueKind.String:k.GetValueKind(x)).ToArray();
 object previous=schemes.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
 try{
 if(name!="")schemes.SetValue(name,string.Join(",",files),RegistryValueKind.String);
 for(int i=0;i<17;i++)k.SetValue(keys[i],files[i],RegistryValueKind.ExpandString);
 k.SetValue("",name);k.SetValue("Scheme Source",name==""?1:2,RegistryValueKind.DWord);
 if(!SystemParametersInfo(0x57,0,IntPtr.Zero,3))throw new Exception("Windows no pudo aplicar el esquema.");
 }catch{
 for(int i=0;i<names.Length;i++)if(before[i]==null)k.DeleteValue(names[i],false);else k.SetValue(names[i],before[i],kinds[i]);
 if(name!=""){if(previous==null)schemes.DeleteValue(name,false);else schemes.SetValue(name,previous);}
 SystemParametersInfo(0x57,0,IntPtr.Zero,3);throw;}
 }}
 Canvas canvas=new Canvas();List<Pack> packs=new List<Pack>();
 Pack current;int page=0,role=0;bool blue,locked;
 string accent,line,card,muted,bg;
 Image big;Image[] minis=new Image[15];CursorClip[] clips=new CursorClip[15];Dictionary<string,BitmapSource> thumb=new Dictionary<string,BitmapSource>();
 Stopwatch clock=Stopwatch.StartNew();DispatcherTimer timer=new DispatcherTimer();
 static Color col(string s){return (Color)ColorConverter.ConvertFromString(s);}
 static Brush brush(string s){return new SolidColorBrush(col(s));}
 static Brush glow(string a,string b){var g=new RadialGradientBrush(col(a),col(b));g.RadiusX=.62;g.RadiusY=.62;return g;}
 T put<T>(T el,double x,double y,double w,double h)where T:FrameworkElement{
 el.Width=w;el.Height=h;Canvas.SetLeft(el,x);Canvas.SetTop(el,y);canvas.Children.Add(el);return el;}
 Border box(double x,double y,double w,double h,double radius,string fill,string stroke){
 return put(new Border{CornerRadius=new CornerRadius(radius),BorderBrush=brush(stroke),BorderThickness=new Thickness(1),Background=brush(fill)},x,y,w,h);}
 TextBlock text(string s,double x,double y,double w,double size,string color,bool bold=false,bool center=false){
 return put(new TextBlock{Text=s,FontSize=size,Foreground=brush(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=center?TextAlignment.Center:TextAlignment.Left,IsHitTestVisible=false},x,y,w,size*1.7);}
 void action(string title,double x,double y,double w,double h,Action run){
 var b=put(new Button{ToolTip=title,Cursor=Cursors.Hand,Background=Brushes.Transparent,BorderThickness=new Thickness(0),Opacity=0,Focusable=true},x,y,w,h);
 System.Windows.Automation.AutomationProperties.SetName(b,title);
 b.MouseEnter+=(o,e)=>b.Opacity=.13;b.MouseLeave+=(o,e)=>b.Opacity=0;b.GotKeyboardFocus+=(o,e)=>b.Opacity=.22;b.LostKeyboardFocus+=(o,e)=>b.Opacity=0;
 b.Click+=(o,e)=>{if(locked)return;try{run();}catch(Exception err){error(err);}};}
 void error(Exception ex){MessageBox.Show(this,ex.Message,"Órbita",MessageBoxButton.OK,MessageBoxImage.Warning);}
 Image picture(BitmapSource src,double x,double y,double w){var im=put(new Image{Source=src,IsHitTestVisible=false},x,y,w,w);RenderOptions.SetBitmapScalingMode(im,BitmapScalingMode.HighQuality);return im;}
 void animate(){
 if(big==null||WindowState==WindowState.Minimized)return;long t=clock.ElapsedMilliseconds;
 for(int j=0;j<15;j++)if(clips[j]!=null&&minis[j]!=null)minis[j].Source=clips[j].At(t);
 big.Source=clips[role].At(t);}
 void choose(Pack p){
 var result=new CursorClip[15];for(int i=0;i<15;i++)result[i]=current==p&&clips[i]!=null&&(i!=role||clips[i].frames[0].PixelWidth>=160)?clips[i]:new CursorClip(p.files[i],i==role?160:48,false);
 clips=result;current=p;clock.Restart();draw();}
 void theme(bool value){blue=value;draw();Directory.CreateDirectory(root);File.WriteAllText(Path.Combine(root,"tema.txt"),blue?"Azul":"Verde");}
 void draw(){
 canvas.Children.Clear();accent=blue?"#78C9FF":"#6FF4BF";bg=blue?"#071326":"#051915";line=blue?"#2B4A71":"#24574C";card=blue?"#0D2441":"#0D2B26";muted=blue?"#ADC7E3":"#ABCDC4";
 string mid=blue?"#143F70":"#124B3F",white="#F5FAFF";
 var gradient=(RadialGradientBrush)glow(mid,bg);gradient.Center=gradient.GradientOrigin=new Point(.45,.29);canvas.Background=gradient;Background=brush(bg);
 box(0,62,1040,1,0,line,line);box(32,16,30,30,9,accent,accent);text("➤",39,18,24,17,bg,true);
 text("Cursor Studio",74,17,135,18,white,true);text("/   Órbita",196,20,110,15,muted);
 text("＋  Añadir paquete",492,21,153,14,white,true);action("Añadir carpeta de cursores",480,12,155,40,add);
 text("↺  Restaurar",662,21,124,14,white,true);action("Restaurar cursores de Windows",650,12,132,40,restore);
 text("Tema",821,21,52,14,muted);for(int j=0;j<2;j++){bool val=j==1;int x=879+44*j;
 box(x,15,32,32,16,bg,val==blue?white:line);box(x+5,20,22,22,11,val?"#78C9FF":"#6FF4BF",bg);action(val?"Azul oscuro":"Verde oscuro",x,14,34,34,()=>theme(val));}
 if(current==null){
 text("Tu biblioteca de cursores",120,190,800,36,white,true,true);
 text("Selecciona un esquema o una carpeta con varios paquetes CUR y ANI.",100,262,840,18,muted,false,true);
 box(380,340,280,58,14,accent,accent);
 text("Importar paquetes",380,356,280,18,bg,true,true);
 action("Importar paquetes",380,340,280,58,add);return;}
 box(185,85,278,278,139,"Transparent",line);box(204,104,240,240,120,"Transparent",line);
 big=picture(clips[role].frames[0],225,125,198);
 text(labels[role],201,365,246,14,muted,false,true);
 text("DISEÑO   "+(current.id+1).ToString("00")+"   /   "+packs.Count.ToString("00"),550,111,350,13,muted,true);
 text(current.title,547,132,460,44,white,true);text("15 cursores  ·  Windows 11",550,199,380,15,muted);
 text("Paquete local",550,252,358,17,accent,true);
 text("EXPLORAR DISEÑOS",36,392,380,13,muted,true);
 if(packs.Count>8){text("‹     "+(page+1)+" / "+((packs.Count+7)/8)+"     ›",876,385,125,18,white,true,true);
 action("Anterior",872,381,44,34,()=>{page=Math.Max(0,page-1);draw();});action("Siguiente",962,381,44,34,()=>{page=Math.Min((packs.Count-1)/8,page+1);draw();});}
 for(int i=0;i<8&&page*8+i<packs.Count;i++){
 Pack p=packs[page*8+i];bool active=p.id==current.id;if(active)p=current;
 int x=36+122*i;var border=box(x,423,113,112,14,active?mid:card,active?accent:line);if(active)border.BorderThickness=new Thickness(2);
 string file=p.files[0];if(!thumb.ContainsKey(file))try{thumb[file]=new CursorClip(file,72,true).frames[0];}catch{continue;}
 picture(thumb[file],x+27,435,66);text(p.title,x+3,505,107,13,white,true,true);
 if(active)text("✓",x+88,429,23,15,accent,true);
 action(p.title,x,423,113,112,()=>choose(p));}
 text("VISTA PREVIA   ·   "+labels[role].ToUpper(),36,559,560,12,muted,true);
 for(int i=0;i<15;i++){int r=layout[i],x=36+i*47;
 if(r==role)box(x,587,43,46,9,card,accent);
 minis[r]=picture(clips[r].frames[0],x+3,593,37);action(labels[r],x,587,44,46,()=>{role=r;choose(current);});}
 box(778,577,225,54,12,accent,accent);text("Instalar y aplicar",778,592,225,17,bg,true,true);action("Instalar y aplicar",778,577,225,54,install);
 text("Selecciona un icono para verlo ampliado",36,646,650,13,muted);
 animate();}
 void restore(){
 if(MessageBox.Show(this,"¿Aplicar los punteros predeterminados de Windows?","Restaurar",MessageBoxButton.YesNo)==MessageBoxResult.Yes){
 change(standard(),"");MessageBox.Show(this,"Se aplicaron los cursores de Windows.","Órbita");}}
 async void install(){
 locked=true;canvas.IsEnabled=false;var p=current;Title="Instalando "+p.Name+"…";
 try{
 string dest=Path.Combine(root,"Esquemas",Path.GetFileName(p.dir));
 var files=await Task.Run(()=>save(p,dest));change(files,"Órbita "+p.Name);
 MessageBox.Show(this,"Esquema aplicado: "+p.Name,"Órbita");}
 catch(Exception ex){error(ex);}finally{locked=false;canvas.IsEnabled=true;Title="Cursor Studio · Órbita";}}
 void add(){
 using(var dlg=new Forms.FolderBrowserDialog()){
 dlg.Description="Selecciona uno o varios esquemas en una carpeta. Cada uno requiere 15 archivos CUR o ANI de un esquema de Órbita.";dlg.ShowNewFolderButton=false;
 if(dlg.ShowDialog()!=Forms.DialogResult.OK)return;
 string folder=dlg.SelectedPath;
 string[] dirs=File.Exists(Path.Combine(folder,"Default.cur"))||File.Exists(Path.Combine(folder,"Default.ani"))?new[]{folder}:Directory.GetDirectories(folder);
 string v2=Path.Combine(folder,"Windows11"),v3=Path.Combine(folder,"Animados","Windows11");
 if(Directory.Exists(v2)&&Directory.Exists(v3)){
 var newer=Directory.GetDirectories(v3);
 var names=new HashSet<string>(newer.Select(x=>System.Text.RegularExpressions.Regex.Replace(Path.GetFileName(x),@"^V[23] ","")),StringComparer.OrdinalIgnoreCase);
 dirs=Directory.GetDirectories(v2).Where(x=>!names.Contains(System.Text.RegularExpressions.Regex.Replace(Path.GetFileName(x),@"^V[23] ",""))).Concat(newer).ToArray();
 }
 int first=packs.Count;
 var errors=new List<string>();
 Directory.CreateDirectory(imports);
 foreach(string d in dirs){
 string temp=null;
 try{
 var p=new Pack(packs.Count,d);
 string dest=Path.Combine(imports,p.title);
 if(Directory.Exists(dest))throw new Exception("Ya existe");
 foreach(var f in p.files)new CursorClip(f,48,false);
 temp=Path.Combine(root,Guid.NewGuid().ToString("N"));
 save(p,temp);Directory.Move(temp,dest);temp=null;
 packs.Add(new Pack(packs.Count,dest));
 }catch(Exception ex){errors.Add(Path.GetFileName(d)+" - "+ex.Message);}
 finally{if(temp!=null&&Directory.Exists(temp))Directory.Delete(temp,true);}
 }
 if(packs.Count>first){page=first/8;choose(packs[first]);}
 if(errors.Count>0||first==packs.Count)MessageBox.Show("Importados: "+(packs.Count-first)+"\n"+string.Join("\n",errors.Take(6)));
 }}
 public Orbita(){
 Title="Cursor Studio · Órbita";Width=Math.Min(1056,SystemParameters.WorkArea.Width*.96);Height=Math.Min(724,SystemParameters.WorkArea.Height*.96);
 MinWidth=640;MinHeight=440;WindowStartupLocation=WindowStartupLocation.CenterScreen;FontFamily=new FontFamily("Segoe UI");
 canvas.Width=1040;canvas.Height=684;Content=new Viewbox{Child=canvas};
 string pref=Path.Combine(root,"tema.txt");blue=File.Exists(pref)&&File.ReadAllText(pref)=="Azul";
 if(Directory.Exists(imports))foreach(string f in Directory.GetDirectories(imports))try{
 var pack=new Pack(packs.Count,f);packs.Add(pack);
 }catch(IOException){}catch(Exception ex){Debug.WriteLine(ex.Message);}
 foreach(var initial in packs){try{choose(initial);break;}catch(Exception ex){Debug.WriteLine(ex.Message);}} if(current==null)draw();
 timer.Interval=TimeSpan.FromMilliseconds(30);timer.Tick+=(o,e)=>{if(IsActive&&current!=null)animate();};timer.Start();
 }
 void test(){
 if(current==null)draw();
 foreach(var p in packs)choose(p);
 }
 [STAThread]public static void Main(string[] args){
 bool check=args.Length>0&&args[0]=="--test";
 try{
 if(check){root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString());imports=args.Length>1?args[1]:root;} var app=new Application();var win=new Orbita();if(check){win.Show();win.UpdateLayout();win.test();win.Close();return;}app.Run(win);}
 catch(Exception ex){if(check){Console.Error.WriteLine(ex);Environment.ExitCode=1;}else MessageBox.Show(ex.Message,"Órbita");}
 }
}

