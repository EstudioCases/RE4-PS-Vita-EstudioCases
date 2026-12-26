using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;
using Forms = System.Windows.Forms;
[assembly:AssemblyTitle("Estudio Cases · RE4 para PS Vita")]
[assembly:AssemblyCompany("Estudio Cases")]
[assembly:AssemblyProduct("Estudio Cases · Instalador para PS Vita")]
[assembly:AssemblyVersion("1.1.0.0")]
[assembly:AssemblyFileVersion("1.1.0.0")]

namespace EstudioCases
{
    internal sealed class App
    {
        internal readonly Window window;
        readonly string[] iso = new string[2];
        readonly string[] id = new string[2];
        string parent = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string device, serial;
        int page;
        bool busy, done;
        volatile bool cancelled;
        T Get<T>(string name) where T:class { return (T)window.FindName(name); }
        Button B(string name){return Get<Button>(name);}
        TextBlock Text(string name){return Get<TextBlock>(name);}
        CheckBox C(string name){return Get<CheckBox>(name);}
        bool Yes(string name){return C(name).IsChecked==true;}
        static SolidColorBrush ColorOf(string hex){return (SolidColorBrush)new BrushConverter().ConvertFromString("#"+hex);}
        static Stream Resource(string name){return typeof(App).Assembly.GetManifestResourceStream(name);}
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);

        public App()
        {
            using(var src=Resource("main.xaml")) window=(Window)XamlReader.Load(src);
            window.SourceInitialized+=delegate
            {
                int dark=1;
                DwmSetWindowAttribute(new WindowInteropHelper(window).Handle,20,ref dark,4);
            };
            window.Height=Math.Min(window.Height,SystemParameters.WorkArea.Height-12);
            window.Width=Math.Min(window.Width,SystemParameters.WorkArea.Width-12);
            var logo=new BitmapImage();
            using(var s=Resource("EC.Logo"))
            {
                logo.BeginInit(); logo.CacheOption=BitmapCacheOption.OnLoad;
                logo.StreamSource=s; logo.DecodePixelWidth=160; logo.EndInit(); logo.Freeze();
            }
            Get<Image>("Logo").Source=logo;
            var cover=new BitmapImage();
            using(var s=Resource("EC.Portada"))
            {
                cover.BeginInit();
                cover.CacheOption=BitmapCacheOption.OnLoad;
                cover.StreamSource=s;
                cover.EndInit();
                cover.Freeze();
            }
            Get<Image>("Cover").Source=cover;
            foreach(string k in new[]{"D1","D2"})
            {
                B(k).Click+=delegate
                {
                    var dlg = new Microsoft.Win32.OpenFileDialog {
                        Title="Selecciona las imágenes de los discos de GameCube",
                        Multiselect=true,CheckFileExists=true,Filter="Discos de GameCube (*.iso, *.gcm)|*.iso;*.gcm"
                    };
                    if(dlg.ShowDialog(window)==true) ChooseDiscs(dlg.FileNames);
                };
                B(k).Drop+=delegate(object sender, DragEventArgs e)
                {
                    if(e.Data.GetDataPresent(DataFormats.FileDrop)) ChooseDiscs((string[])e.Data.GetData(DataFormats.FileDrop));
                };
            }
            B("Choose").Click+=delegate
            {
                using(var dialog=new Forms.FolderBrowserDialog{Description="Carpeta donde se creará RE4 - Estudio Cases",SelectedPath=parent,ShowNewFolderButton=true})
                {
                    if(dialog.ShowDialog()==Forms.DialogResult.OK) parent=dialog.SelectedPath;
                    Destination();
                }
            };
            B("Detect").Click+=delegate{Detect();};
            C("USB").Click+=delegate{if(Yes("USB"))Detect();Destination();};
            C("Data").Click+=delegate{Destination();};
            C("VPK").Click+=delegate{Destination();};
            B("Next").Click+=delegate{Advance();};
            B("Back").Click+=delegate
            {
                if(done){window.Close();return;}
                if(!busy)Show(page-1);
            };
            window.Closing+=delegate(object s,System.ComponentModel.CancelEventArgs e)
            {
                if(busy){e.Cancel=true;Cancel();}
            };
            Show(0);
        }

        void Warn(string message)
        {
            Text("Feedback").Text=message;
            Text("Feedback").ToolTip=message;
        }
        internal void ChooseDiscs(string[] names)
        {
            Warn("");
            try
            {
                if(names.Length>2) throw new IOException("Selecciona solo dos imágenes, una por disco.");
                foreach(string path in names)
                {
                    var h=new byte[8];
                    using(var s=File.OpenRead(path))
                    {
                        if(s.Length!=Install.DiscSize || s.Read(h,0,8)!=8 || h[6]>1 || h[7]!=0)
                            throw new IOException("Necesitas una ISO o GCM original de GameCube, de revisión 0 y sin comprimir.");
                    }
                    var code=Encoding.ASCII.GetString(h,0,6);
                    int region=Array.IndexOf(new[]{"G4BE08","G4BP08","G4BJ08"},code);
                    if(region<0) throw new IOException("Este archivo no corresponde a una edición compatible de Resident Evil 4.");
                    int k=h[6];
                    iso[k]=path;id[k]=code;
                    var line=Text("F"+(k+1));
                    line.Text=Install.Regions[region]+"   ·   "+Path.GetFileName(path);
                    line.ToolTip=path;
                    line.Foreground=ColorOf("EBD09B");
                    Get<Image>("Disc"+(k+1)).Visibility=Visibility.Hidden;
                    Get<System.Windows.Shapes.Path>("Selected"+(k+1)).Visibility=Visibility.Visible;
                }
                if(iso.All(f=>f!=null) && id[0]!=id[1]) { Text("DiscNote").Text="Las regiones no coinciden."; Warn("Los dos discos deben ser de la misma región."); }
                else if(iso.All(f=>f!=null)) Text("DiscNote").Text="Discos reconocidos   ·   "+id[0]+"   ·   Se verificarán antes de la descarga.";
                else Text("DiscNote").Text="Se ha reconocido un disco. Añade el que falta para continuar.";
            }
            catch(Exception e){Warn(e.Message);}
        }
        void Detect()
        {
            device=null; serial=null;
            try
            {
                var vita=Usb.Detect();
                if(vita.Count==1)
                {
                    device=vita.Keys.First();serial=vita[device];
                    Text("UsbStatus").Text="PS Vita detectada en "+device;
                }
                else Text("UsbStatus").Text=vita.Count==0?"No se ha detectado una PS Vita en modo USB.":"Conecta una sola consola para continuar.";
            }
            catch(Exception){Text("UsbStatus").Text="No se ha podido identificar la consola.";}
        }
        void Destination()
        {
            Warn("");
            Text("Folder").Text=parent;Text("Folder").ToolTip=parent;
            Text("Footprint").Text= Yes("Data")?
                (Yes("VPK")?"Instalación completa. Deja 12 GB libres en el PC. Se descargarán hasta 3,42 GB de parches de GitHub.":"Solo datos. Necesitarás el VPK de esta edición. Reserva 12 GB en el PC, incluidos 3,39 GB de parches."):
                (Yes("VPK")?"Solo VPK. Descarga de 33 MB para actualizar una instalación que ya dispone de los datos de Estudio Cases.":"Selecciona los datos, el VPK o ambos.");
            Get<DockPanel>("UsbLine").Visibility=Yes("USB")?Visibility.Visible:Visibility.Collapsed;
            Text("UsbHint").Text=Yes("USB")?
                (Yes("VPK")?"Cierra el juego. El instalador respalda y actualiza la burbuja compatible. Si es la primera vez, confirma el VPK en VitaShell al terminar.":"Cierra el juego. Se comprobarán los archivos en ux0 y se conservarán las partidas."):
                "En VitaShell, selecciona ux0 y activa el modo USB. Marca esta opción si quieres copiar los archivos a la consola al terminar.";
            B("Next").Content=Yes("USB")?"Generar y transferir   ›":"Generar archivos   ›";
        }
        internal void Show(int index)
        {
            page=index;
            Warn("");
            for(int i=0;i<3;i++)
            {
                Text("S"+i).Foreground=ColorOf(i==page?"F0CE93":"C9C1B1");
                Get<Border>("L"+i).Background=ColorOf(i<=page?"D7AE72":"695F50");
                Get<StackPanel>("P"+i).Visibility=i==page?Visibility.Visible:Visibility.Collapsed;
            }
            Text("Heading").Text=new[]{"Tu copia original","¿Qué quieres instalar?","Preparando la edición"}[page];
            Text("Privacy").Visibility=page==0?Visibility.Visible:Visibility.Collapsed;
            B("Back").Visibility=page==1?Visibility.Visible:Visibility.Collapsed;
            B("Back").Content="‹   Atrás";
            B("Next").IsEnabled=true;
            B("Next").Content=page==0?"Continuar    ›":"Cancelar";
            if(page==1)Destination();
        }
        void Update(string message,int n)
        {
            Text("Step").Text=message;
            Text("Pct").Text=n+" %";
            Get<Border>("Fill").Width=516.0*n/100;
        }
        void Cancel()
        {
            if(cancelled)return;
            if(MessageBox.Show(window,"¿Quieres detener el proceso? Se conservarán los archivos ya verificados y las descargas que se puedan reanudar.","Estudio Cases",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            if(!busy)return;
            cancelled=true;
            B("Next").IsEnabled=false;
            Text("Step").Text="Deteniendo la operación de forma segura…";
        }
        async void Advance()
        {
            if(busy){Cancel();return;}
            if(done)
            {
                try{Process.Start("explorer.exe","\""+Path.Combine(parent,"RE4 - Estudio Cases")+"\"");}
                catch(Exception e){Warn(e.Message);}
                return;
            }
            if(page==2){Show(1);return;}
            if(page==0)
            {
                if(iso.Any(f=>f==null) || id[0]!=id[1]) {Warn("Elige los dos discos de la misma región para continuar.");return;}
                if(!Yes("Own")){Warn("Confirma que estás utilizando tu copia original.");return;}
                Show(1);return;
            }
            if(!Yes("Data")&&!Yes("VPK")){Warn("Elige los datos, el VPK o ambos.");return;}
            bool usb=Yes("USB");
            if(usb)
            {
                if(device==null){Detect();if(device==null){Warn("Conecta la consola con VitaShell o desmarca la transferencia.");return;}}
                string confirm="Se transferirá la selección a "+device+" (ux0). Cierra el juego y conserva una copia de tus partidas.";
                if(Yes("VPK"))confirm+=" Si existe una burbuja compatible, se actualizará tras respaldar los archivos que cambien.";
                if(MessageBox.Show(window,confirm+"\n\n¿Iniciar la transferencia después de generar los archivos?","Estudio Cases · VitaShell",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
            }
            var run=new Install{First=iso[0], Second=iso[1], Parent=parent, OwnCopy=Yes("Own"), MakeVpk=Yes("VPK"), MakeData=Yes("Data"), Device=usb?device:null, Serial=usb?serial:null};
            Show(2); busy=true; cancelled=false;
            Text("ActionLabel").Text="Los archivos se generan en tu PC. Si ya hay parches descargados, se comprobarán antes de reutilizarlos.";
            Text("Advice").Text=usb?"Mantén VitaShell en modo USB hasta que termine la verificación.":"Al terminar podrás abrir la carpeta de salida y copiar los archivos a la consola.";
            Update("Comprobando los discos…",0);
            var watch=Stopwatch.StartNew();
            try
            {
                string result=await Task.Run(()=>run.Run((s,n)=>{
                    if(cancelled && n<100) throw new OperationCanceledException();
                    if(watch.ElapsedMilliseconds<80 && n<100)return;
                    watch.Restart();
                    window.Dispatcher.Invoke(new Action(()=>Update(s,n)));
                }));
                done=true;
                Text("Heading").Text=usb?"Transferencia completada":"Archivos preparados";
                Text("ActionLabel").Text=result;
                Update("Archivos verificados con SHA-256",100);
                Text("Advice").Text="Para volver al selector, pulsa SELECT durante el logotipo. También puedes abrirlo con L + R desde Opciones.";
                B("Next").Content="Abrir carpeta   ›";
                B("Back").Content="Cerrar";
                B("Back").Visibility=Visibility.Visible;
            }
            catch(Exception e)
            {
                bool user=e is OperationCanceledException;
                Text("Heading").Text=user?"Proceso detenido":"No se pudo completar";
                Text("ActionLabel").Text=user?"Se han conservado los archivos verificados. Puedes volver a intentarlo.":"Comprueba el origen y el destino antes de reintentar.";
                Text("Step").Text=user?"Cancelado":"Operación interrumpida";
                Text("Advice").Text=user?"Las descargas parciales compatibles se reanudarán en el siguiente intento.":e.Message;
                Text("Advice").ToolTip=e.Message;
                B("Next").Content="Revisar opciones   ›";
            }
            finally { busy=false;B("Next").IsEnabled=true; }
        }

        [STAThread] public static void Main()
        {
            try
            {
                var wpf=new Application();
                var ui=new App();
                wpf.Run(ui.window);
            }
            catch(Exception e)
            {
                MessageBox.Show("No se pudo iniciar el instalador.\n"+e.GetBaseException().Message,"Estudio Cases",MessageBoxButton.OK,MessageBoxImage.Error);
            }
        }
    }
}
