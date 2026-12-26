using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;

namespace EstudioCases
{
    internal sealed class Install
    {
        internal string First, Second, Parent, Device, Serial;
        internal bool MakeData, MakeVpk, OwnCopy;
        internal string Root { get { return Path.Combine(Parent, "RE4 - Estudio Cases"); } }
        const string BaseFile = "data/re4gc/data.pak", Spanish = "data/re4gc/eces.pak";
        const string VpkFile = "VPK/RE4_Vita_EstudioCases_v1.0.2.vpk";
        internal const long DiscSize = 1459978240;
        internal static readonly string[] Regions = {"América", "Europa", "Japón"};
        readonly Dictionary<string,string> paths = new Dictionary<string,string>();
        readonly List<Entry> assets = Read("files.txt"), patches = Read("patches.txt"), discs = Read("discs.txt");
        class Entry
        {
            public string Name, Sha;
            public long Length;
        }
        static List<Entry> Read(string manifest)
        {
            var result = new List<Entry>();
            using(var sr = new StreamReader(typeof(Install).Assembly.GetManifestResourceStream(manifest)))
            {
                string line;
                while((line = sr.ReadLine()) != null)
                {
                    if (line.Length == 0) continue;
                    string[] s = line.Split('|');
                    result.Add(new Entry { Name=s[0], Length=long.Parse(s[1]), Sha=s[2] });
                }
            }
            return result;
        }

        public static string Digest(Stream input, Action<int> progress)
        {
            using (var h = new SHA256CryptoServiceProvider())
            {
                byte[] buf = new byte[2097152];
                int n;
                while ((n=input.Read(buf,0,buf.Length))>0)
                {
                    h.TransformBlock(buf,0,n,null,0);
                    if (progress!=null) progress((int)(input.Position*100/input.Length));
                }
                h.TransformFinalBlock(buf,0,0);
                return BitConverter.ToString(h.Hash).Replace("-","").ToLowerInvariant();
            }
        }

        // Las dos imágenes se mantienen abiertas en modo de solo lectura durante la generación.
        int Identify(FileStream input, Action<int> tick)
        {
            const string invalid = "Selecciona un disco de GameCube completo, revisión 0, en ISO o GCM sin modificar.";
            if (input.Length != DiscSize) throw new InvalidDataException(invalid);
            var head = new byte[8];
            if (input.Read(head,0,8)!=8 || head[7]!=0 || head[6]>1) throw new InvalidDataException(invalid);
            string id = System.Text.Encoding.ASCII.GetString(head,0,6);
            int i = discs.FindIndex(x=>x.Name==id && x.Length==head[6]+1);
            if(i<0) throw new InvalidDataException(invalid);
            input.Position=0;
            if(Digest(input,tick)!=discs[i].Sha) throw new InvalidDataException(
                "El disco "+(head[6]+1)+" de "+Regions[i/2]+" no coincide con la copia original compatible. Comprueba el volcado y la revisión.");
            return i;
        }
        string Local(string name)
        {
            string target=Path.Combine(Root,name.Replace('/','\\'));
            for(string p=target; p!=null; p=Path.GetDirectoryName(p))
            {
                try
                {
                    if ((File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
                        throw new IOException("Elige una carpeta local sin enlaces ni redirecciones.");
                }
                catch(FileNotFoundException) {}
                catch(DirectoryNotFoundException) {}
            }
            return target;
        }

        // Si hay una instalación anterior se reutilizan archivos idénticos y se
        // conservan los diferentes. No se toca el árbol de las imágenes.
        readonly HashSet<string> existing = new HashSet<string>();
        static void Verify(string path, Entry spec, Action<int> progress)
        {
            using (var fs=File.OpenRead(path))
                if (fs.Length!=spec.Length || Digest(fs,progress)!=spec.Sha)
                    throw new InvalidDataException("El archivo "+spec.Name+" no coincide. Si ya existe, se conserva. Elige otra carpeta.");
        }
        void Emit(string name, Action<FileStream> write, Action<int> check)
        {
            if(existing.Contains(name)) { write(null); return; }
            var spec=assets.Single(x=>x.Name==name);
            var dst=Local(name);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            string temp=dst+"."+Guid.NewGuid().ToString("N")+".part";
            try
            {
                using(var fs=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None,262144))
                {
                    write(fs);
                    fs.Flush(true);
                }
                Verify(temp,spec,check);
                File.Move(temp,dst);
            }
            finally { if(File.Exists(temp)) File.Delete(temp); }
        }
        static int Fraction(int low,int high,long n,long size)
        {
            return low+(int)((high-low)*n/size);
        }
        static void CopyWithTitle(string src, FileStream dest, long titleOffset, byte[] title)
        {
            using(var s=File.OpenRead(src)) s.CopyTo(dest);
            if(title!=null){ dest.Position=titleOffset; dest.Write(title,0,title.Length); }
        }
        void Data(Stream[] iso, int region, Action<string,int> progress)
        {
            if(!existing.Contains(BaseFile))
            {
                Emit(BaseFile,delegate(FileStream dst){
                    long offset=0;
                    foreach(string part in new[]{"Datos-A.ecp","Datos-B.ecp"})
                    {
                        using(var delta=new Delta(paths[part],iso,region,false,n=>
                            progress("Adaptando los dos discos a PS Vita",Fraction(0,37,n+offset,3040116736L))))
                        {
                            delta.Extract(dst,offset==0?1533796352L:1506320384L);
                            delta.Finish();
                        }
                        offset=dst.Position;
                    }
                },n=>progress("Verificando los datos de juego",Fraction(37,43,n,100)));
            }
            var resources=assets.Where(e=>!e.Name.Contains("eces.pak") && e.Name!=BaseFile && e.Name!=VpkFile).ToList();
            if(resources.Any(e=>!existing.Contains(e.Name)))
            {
                using(var delta=new Delta(paths["Recursos.ecp"],iso,region,false,n=>
                    progress("Preparando los idiomas y las texturas",Fraction(43,56,n,877324958L))))
                {
                    foreach(var spec in resources)
                        Emit(spec.Name,dst=>delta.Extract(dst==null?Stream.Null:dst,spec.Length),null);
                    delta.Finish();
                }
            }
            if(!existing.Contains(Spanish))
            {
                using(var src=File.OpenRead(Local(BaseFile)))
                using(var delta=new Delta(paths["Castellano.ecvoz"],new Stream[]{src},0,true,n=>
                    progress("Integrando el doblaje y las cinemáticas",Fraction(56,90,n,3798046720L))))
                {
                    Emit(Spanish,dst=>{ delta.Extract(dst,3798046720L); delta.Finish(); },
                        n=>progress("Verificando el audio en castellano",Fraction(90,99,n,100)));
                }
            }
            progress("Comprobando los bancos de sonido",99);
            byte[] title;
            using(var s=File.OpenRead(Local(Spanish)))
            using(var reader=new BinaryReader(s)) { s.Position=2335219712L; title=reader.ReadBytes(362208); }
            var offsets=new Dictionary<string,long>{{"chs",12480512},{"cht",12468224},{"jpn",22145024}};
            foreach(var pair in offsets)
            {
                string folder="data/re4gc/langs/"+pair.Key+"/";
                if(!existing.Contains(folder+"eces.pak"))
                    Emit(folder+"eces.pak",dst=>CopyWithTitle(Local(folder+"lang.pak"),dst,pair.Value,title),null);
            }
            if(!existing.Contains(Spanish+".geo"))
                Emit(Spanish+".geo",dst=>CopyWithTitle(Local(BaseFile+".geo"),dst,0,null),null);
            progress("Datos verificados",100);
        }

        public string Run(Action<string,int> report)
        {
            if(!OwnCopy || (!MakeVpk && !MakeData)) throw new InvalidOperationException("Confirma el uso de tu copia original y elige qué quieres generar.");
            if(String.IsNullOrWhiteSpace(Parent)) throw new IOException("Elige una carpeta de destino del PC.");
            Parent=Path.GetFullPath(Parent);
            if(Parent.StartsWith(@"\\") || Parent.Length>140 || !Directory.Exists(Parent))
                throw new IOException("Elige una ruta local existente de hasta 140 caracteres.");
            string drive=Path.GetPathRoot(Parent);
            if(Usb.Detect().ContainsKey(drive.ToUpperInvariant()) || Directory.Exists(Path.Combine(drive,"VitaShell")))
                throw new IOException("Elige una carpeta del PC. La transferencia a VitaShell se hace al final.");
            if(!String.IsNullOrEmpty(Device) && new DriveInfo(drive).DriveType!=DriveType.Fixed)
                throw new IOException("Selecciona una carpeta de un disco fijo del PC para el respaldo y la transferencia USB.");
            string current;
            if(!String.IsNullOrEmpty(Device) && (!Usb.Detect().TryGetValue(Device,out current) || current!=Serial || drive.Equals(Device,StringComparison.OrdinalIgnoreCase)))
                throw new IOException("Vuelve a detectar la consola. La salida local debe estar en el PC.");
            var files=assets.Where(x=>x.Name==VpkFile?MakeVpk:MakeData).ToList();
            existing.Clear();
            paths.Clear();
            int end=String.IsNullOrEmpty(Device)?100:72;
            report("Comprobando el primer disco",0);
            using(var a=File.OpenRead(First))
            using(var b=File.OpenRead(Second))
            {
                int i=Identify(a,n=>report("Comprobando el primer disco",Fraction(0,5,n,100)));
                int j=Identify(b,n=>report("Comprobando el segundo disco",Fraction(5,10,n,100)));
                if(i==j || i/2!=j/2) throw new InvalidDataException("Se necesitan los discos 1 y 2 de la misma región.");
                report("Copia verificada  ·  "+Regions[i/2],10);
                foreach(var e in files)
                {
                    string p=Local(e.Name);
                    if (!File.Exists(p)) continue;
                    Verify(p,e,n=>report("Verificando "+Path.GetFileName(p)+"   "+n+" %",10));
                    existing.Add(e.Name);
                }
                bool app=MakeVpk && !existing.Contains(VpkFile);
                bool data=MakeData && files.Any(x=>x.Name!=VpkFile && !existing.Contains(x.Name));
                bool resources=data && files.Any(x=>x.Name!=VpkFile && x.Name!=BaseFile && !x.Name.Contains("eces.pak") && !existing.Contains(x.Name));
                var required=patches.Where(x=>{
                    if (x.Name=="Aplicacion.ecp") return app;
                    if (x.Name=="Recursos.ecp") return resources;
                    if (x.Name=="Castellano.ecvoz") return data && !existing.Contains(Spanish);
                    return data && !existing.Contains(BaseFile);
                }).ToList();
                long total=required.Sum(x=>x.Length), acquired=0;
                long needed=files.Where(x=>!existing.Contains(x.Name)).Sum(x=>x.Length);
                foreach(var patch in required)
                {
                    var p=Local("Parches/"+patch.Name);
                    if (!File.Exists(p) && !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,patch.Name)) &&
                        !File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Parches",patch.Name)))
                        {
                        // Una descarga interrumpida ya ocupa parte del espacio necesario.
                        string cache=Path.GetDirectoryName(p);
                        string prefix=".ec-"+patch.Name+"-"+patch.Sha.Substring(0,16)+"-";
                        long partial=Directory.Exists(cache)?Directory.GetFiles(cache,prefix+"*.part")
                            .Select(f=>new FileInfo(f).Length).Where(n=>n<patch.Length).DefaultIfEmpty(0L).Max():0L;
                        needed+=patch.Length-partial;
                    }
                }
                if (new DriveInfo(drive).AvailableFreeSpace < needed+104857600L)
                    throw new IOException("Espacio insuficiente. Deja "+Math.Ceiling(needed/1e9+0.11)+" GB libres en "+drive);
                Directory.CreateDirectory(Root);
                int ready=MakeData?32:42;
                foreach(var patch in required)
                {
                    string file=Downloads.Get(patch.Name,patch.Length,patch.Sha,Root,(s,n)=>
                        report(s,Fraction(10,ready,acquired+patch.Length*n/100,total)));
                    paths.Add(patch.Name,file); acquired+=patch.Length;
                }
                using(var ma=MemoryMappedFile.CreateFromFile(i%2==0?a:b,null,0,MemoryMappedFileAccess.Read,HandleInheritability.None,true))
                using(var mb=MemoryMappedFile.CreateFromFile(i%2==0?b:a,null,0,MemoryMappedFileAccess.Read,HandleInheritability.None,true))
                using(var first=ma.CreateViewStream(0,0,MemoryMappedFileAccess.Read))
                using(var second=mb.CreateViewStream(0,0,MemoryMappedFileAccess.Read))
                {
                    Stream[] source={first,second};
                    int from=app?(MakeData?ready+4:end):ready;
                    if(app)
                    {
                        using(var buffer=new MemoryStream(44285387))
                        using(var delta=new Delta(paths["Aplicacion.ecp"],source,i/2,false,n=>
                            report("Adaptando la aplicación a PS Vita",Fraction(ready,from,n,2*44285387L))))
                        {
                            delta.Extract(buffer,44285387);
                            delta.Finish();
                            Directory.CreateDirectory(Path.GetDirectoryName(Local(VpkFile)));
                            Vpk.Build(buffer,Local(VpkFile),(s,n)=>report(s,Fraction(ready,from,100+n,200)));
                        }
                    }
                    if(data) Data(source,i/2,(s,n)=>report(s,Fraction(from,end,n,100)));
                }
            }
            if (!String.IsNullOrEmpty(Device))
                return Usb.Transfer(Device,Serial,Root,files.ToDictionary(x=>x.Name,x=>x.Sha),
                    (s,n)=>report(s,Fraction(end,100,n,100)));
            report("Verificación completada",100);
            if (!MakeData) return "VPK verificado. Instálalo en VitaShell sobre una copia que ya tenga los datos de esta edición.";
            if (!MakeVpk) return "Datos verificados. Copia la carpeta data en ux0 y utiliza el VPK de esta edición.";
            return "Copia data y VPK en ux0 y abre el VPK con VitaShell. Al iniciar, elige Español para los textos del juego.";
        }
    }
}
