using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace EstudioCases
{
    internal static class Usb
    {
        const string Package = "VPK/RE4_Vita_EstudioCases_v1.0.2.vpk";
        const string App = "app/RE4GC0001/";
        const string Original = "9d5fd10143437da8f6c397f7b23a6d2fcd11a8066ab7e57adc6b4a8e41b98d3d";
        const string Previous = "1e3d0401143cc02b7f4920c4ffcee0d73ee69076938ded7e53e3afe88e7be1cf";
        const string PreviousVpk = "12b83c9a9dd8c9ebffaac69b17398bfa4a6a0155d9e9db1870a4e310fce3731f";
        const string Current = "1cf5ab2dea42347245ad81372b4ed4f76284b32bcee36c2f5214b115e1c7b038";
        static readonly string[] Overlay = { "ecases/estudio.tex", "ecases/escena.tex", "eboot.bin" };

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security,
            uint creation, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool DeviceIoControl(SafeFileHandle h, uint control, byte[] input, int inSize,
            [Out] byte[] output, int outSize, out int used, IntPtr overlap);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool GetVolumeInformation(string root, StringBuilder label, int labelSize,
            out uint serial, out uint maxName, out uint flags, StringBuilder fs, int fsSize);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool MoveFileEx(string from, string to, uint flags);

        static string Field(byte[] descriptor, int used, int index)
        {
            int start = BitConverter.ToInt32(descriptor, index);
            if (start < 36 || start >= used) return "";
            int end = Array.IndexOf<byte>(descriptor, 0, start, used - start);
            return end < 0 ? "" : Encoding.ASCII.GetString(descriptor, start, end - start).Trim();
        }

        // STORAGE_DEVICE_DESCRIPTOR. El nombre asignado por el usuario a la unidad no identifica la consola.
        static bool IsVita(byte[] descriptor, int used)
        {
            if (used < 36 || used > descriptor.Length || BitConverter.ToInt32(descriptor, 28) != 7) return false;
            string vendor = Field(descriptor, used, 12);
            string model = Field(descriptor, used, 16).Replace("\"", "");
            return vendor.Equals("SONY", StringComparison.OrdinalIgnoreCase) &&
                (model.Equals("PS Vita", StringComparison.OrdinalIgnoreCase) ||
                 model.StartsWith("PS Vita ", StringComparison.OrdinalIgnoreCase));
        }

        static string Identify(string root)
        {
            if (root == null || root.Length != 3 || root[0] < 'A' || root[0] > 'Z' || root.Substring(1) != @":\")
                return null;
            DriveType type = new DriveInfo(root).DriveType;
            if (type != DriveType.Removable && type != DriveType.Fixed) return null;
            // Consulta sin privilegios de administrador y sin permisos de escritura al volumen.
            using (var h = CreateFile(@"\\.\" + root.Substring(0, 2), 0, 7, IntPtr.Zero, 3, 0, IntPtr.Zero))
            {
                byte[] info = new byte[4096];
                int used;
                if (h.IsInvalid || !DeviceIoControl(h, 0x2d1400, new byte[12], 12, info, info.Length, out used, IntPtr.Zero) ||
                    !IsVita(info, used)) return null;
            }
            uint serial, maxName, flags;
            var fs = new StringBuilder(32);
            if (!GetVolumeInformation(root, null, 0, out serial, out maxName, out flags, fs, fs.Capacity) ||
                (flags & 0x80000) != 0 || (fs.ToString() != "exFAT" && fs.ToString() != "FAT32")) return null;
            if (!Directory.Exists(root + "VitaShell") || !Directory.Exists(root + "app") ||
                !(Directory.Exists(root + "user") || Directory.Exists(root + "appmeta") || File.Exists(root + "id.dat")))
                return null;
            return serial.ToString("X8");
        }

        public static Dictionary<string, string> Detect()
        {
            var result = new Dictionary<string, string>();
            foreach (string root in Directory.GetLogicalDrives())
            {
                try
                {
                    string id = Identify(root);
                    if (id != null) result.Add(root, id);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return result;
        }

        public static string Transfer(string root, string serial, string pcFolder,
            Dictionary<string, string> files, Action<string, int> progress)
        {
            Action guard = delegate
            {
                if (String.IsNullOrEmpty(serial) || Identify(root) != serial)
                    throw new IOException("La Vita ha cambiado o se ha desconectado. Comprueba el USB y vuelve a detectarla.");
            };
            guard();
            string pc = Path.GetFullPath(pcFolder);
            if (pc.StartsWith(root, StringComparison.OrdinalIgnoreCase) || pc.StartsWith(@"\\") ||
                new DriveInfo(Path.GetPathRoot(pc)).DriveType != DriveType.Fixed)
                throw new IOException("Selecciona una carpeta local del PC para los archivos y el respaldo.");
            return Send(root, pc, files, guard, progress ?? delegate { });
        }

        // Se comprueban todos los componentes, también los antecesores de la carpeta de salida del PC.
        static string Checked(string folder, string relative)
        {
            string path = Path.GetFullPath(Path.Combine(folder, relative.Replace('/', '\\')));
            if (!path.StartsWith(folder.TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("La ruta sale de la carpeta seleccionada.");
            string part = Path.GetPathRoot(path);
            foreach (string name in path.Substring(part.Length).Split('\\'))
            {
                part = Path.Combine(part, name);
                try
                {
                    var attr = File.GetAttributes(part);
                    if ((attr & FileAttributes.ReparsePoint) != 0)
                        throw new IOException("No se permiten enlaces ni puntos de unión en las rutas de instalación.");
                    if (((attr & FileAttributes.Directory) != 0) == (part == path))
                        throw new IOException("Conflicto entre archivo y carpeta en " + part);
                }
                catch (FileNotFoundException) { break; }
                catch (DirectoryNotFoundException) { break; }
            }
            return path;
        }

        sealed class Item
        {
            internal string Name, Source, Target, Hash, Before, Temp;
            internal long Length;
            internal byte[] Content;
            internal bool Changed { get { return Before != Hash; } }
        }

        // La lista se lee del ejecutable. El usuario elige un subconjunto, nunca una ruta libre.
        static List<Item> Plan(string root, string pc, Dictionary<string, string> files)
        {
            var plan = new List<Item>();
            using (var stream = typeof(Usb).Assembly.GetManifestResourceStream("files.txt"))
            {
                if (stream == null) throw new InvalidDataException("Falta el manifiesto de instalación.");
                using (var reader = new StreamReader(stream))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        string[] f = line.Split('|');
                        string hash;
                        if (!files.TryGetValue(f[0], out hash)) continue;
                        if (!(f[0] == Package || f[0].StartsWith("data/re4gc/", StringComparison.Ordinal)) ||
                            !String.Equals(hash, f[2], StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("La huella de origen no coincide con la versión compatible.");
                        var item = new Item { Name = f[0], Hash = f[2], Length = Int64.Parse(f[1]),
                            Source = Checked(pc, f[0]), Target = Checked(root, f[0]) };
                        if (new FileInfo(item.Source).Length != item.Length)
                            throw new IOException("Tamaño incorrecto en el PC. " + item.Name);
                        plan.Add(item);
                    }
                }
            }
            if (plan.Count != files.Count || plan.Count == 0)
                throw new InvalidDataException("La selección contiene rutas no permitidas o está vacía.");
            return plan;
        }

        static string Hex(byte[] hash) { return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant(); }

        // El callback recibe los bytes leídos y puede cancelar incluso en paquetes de varios GiB.
        static string Process(Stream input, FileStream output, Action<int> advance)
        {
            byte[] buf = new byte[2 * 1024 * 1024];
            using (var h = new SHA256CryptoServiceProvider())
            {
                int count;
                while ((count = input.Read(buf, 0, buf.Length)) > 0)
                {
                    h.TransformBlock(buf, 0, count, null, 0);
                    if (output != null) output.Write(buf, 0, count);
                    if (advance != null) advance(count);
                }
                h.TransformFinalBlock(buf, 0, 0);
                if (output != null) output.Flush(true);
                return Hex(h.Hash);
            }
        }

        static string Hash(string path, Action<int> advance)
        {
            using (var input = File.OpenRead(path)) return Process(input, null, advance);
        }

        static void CheckApp(string root, string name, string hash)
        {
            string path = Checked(root, App + name);
            if (!File.Exists(path) || Hash(path, null) != hash)
                throw new IOException("La aplicación instalada es de otra edición. Se necesita Catchuru 1.0.2 o la versión compatible de Estudio Cases.");
        }

        static void AddApp(string root, Item vpk, List<Item> plan)
        {
            CheckApp(root, "build.txt", "977ae9930560b01e2cae498221f64ab72c82638872027b9a040eb32d8a580251");
            CheckApp(root, "sce_sys/param.sfo", "383c6cfa83a32cad24d81789442bcc6d4ae10c3e2ec09dfcc669ebdffad0cb0d");
            // Abrir el mismo archivo verificado durante toda la extracción y no confiar en nombres de la tabla ZIP.
            using (var source = File.OpenRead(vpk.Source))
            {
                if (Process(source, null, null) != vpk.Hash) throw new InvalidDataException("El VPK ha cambiado.");
                source.Position = 0;
                using (var zip = new ZipArchive(source, ZipArchiveMode.Read))
                foreach (string entry in Overlay)
                {
                    byte[] content;
                    using (var s = zip.GetEntry(entry).Open())
                    using (var memory = new MemoryStream()) { s.CopyTo(memory); content = memory.ToArray(); }
                    string hash;
                    using (var h = new SHA256CryptoServiceProvider()) hash = Hex(h.ComputeHash(content));
                    string target = Checked(root, App + entry);
                    string before = File.Exists(target) ? Hash(target, null) : null;
                    if (entry == "eboot.bin")
                    {
                        if (hash != Current || (before != Original && before != Previous && before != Current))
                            throw new IOException("El ejecutable instalado no coincide con ninguna de las versiones compatibles.");
                    }
                    else if (before != null && before != hash)
                        throw new IOException("Hay una textura personalizada en la Vita. Se ha conservado " + entry);
                    plan.Add(new Item { Name = App + entry, Target = target, Hash = hash, Content = content,
                        Length = content.Length, Before = before });
                }
            }
        }

        static Stream Input(Item item)
        {
            return item.Content == null ? (Stream)File.OpenRead(item.Source) : new MemoryStream(item.Content, false);
        }

        static void Space(string folder, long bytes, string where)
        {
            if (bytes > 0 && new DriveInfo(Path.GetPathRoot(folder)).AvailableFreeSpace < bytes + 32L * 1024 * 1024)
                throw new IOException("Espacio insuficiente en " + where + ". Se necesitan al menos " +
                    Math.Ceiling(bytes / 1048576.0 + 32) + " MiB libres.");
        }

        static void Backup(string pc, string root, List<Item> plan, Action guard)
        {
            string folder = "Respaldo-Vita-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                Guid.NewGuid().ToString("N").Substring(0, 6);
            foreach (Item item in plan)
            {
                if (!item.Changed || item.Before == null) continue;
                guard();
                string path = Checked(pc, folder + "/" + item.Name);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (var input = File.OpenRead(Checked(root, item.Name)))
                using (var output = new FileStream(Checked(pc, folder + "/" + item.Name),
                    FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    if (Process(input, output, null) != item.Before)
                        throw new IOException("La copia instalada ha cambiado durante el respaldo.");
                if (Hash(path, null) != item.Before) throw new IOException("No se ha podido verificar el respaldo del PC.");
            }
        }

        static string Send(string root, string pc, Dictionary<string, string> files, Action guard, Action<string, int> progress)
        {
            progress("Comprobando los archivos del PC", 0);
            var plan = Plan(root, pc, files);
            Item vpk = plan.Find(delegate(Item i) { return i.Name == Package; });
            long total = 0, done = 0;
            foreach (Item file in plan) total += file.Length;
            foreach (Item file in plan)
            {
                if (Hash(file.Source, delegate(int n) { done += n; progress("Validando " + file.Name, (int)(20 * done / total)); }) != file.Hash)
                    throw new IOException("Error de verificación del archivo del PC. " + file.Name);
            }
            guard();
            done = 0;
            foreach (Item file in plan)
            {
                if (!File.Exists(file.Target)) { done += file.Length; continue; }
                guard();
                if (new FileInfo(file.Target).Length != file.Length && file != vpk)
                    throw new IOException("Ya existe otra versión en la Vita. Se conserva " + file.Name);
                file.Before = Hash(Checked(root, file.Name), delegate(int n) {
                    done += n; progress("Comparando " + file.Name, 20 + (int)Math.Min(20, 20 * done / total)); });
                if (file.Changed && (file != vpk || file.Before != PreviousVpk))
                    throw new IOException("Ya existe otra versión en la Vita. Se conserva " + file.Name);
            }
            guard();
            bool installed = Directory.Exists(Path.Combine(root, "app", "RE4GC0001"));
            if (installed && vpk != null) AddApp(root, vpk, plan);
            long needed = 0, backup = 0;
            foreach (Item file in plan)
            {
                if (!file.Changed) continue;
                needed += file.Length;
                if (file.Before != null) backup += new FileInfo(file.Target).Length;
            }
            Space(root, needed, "la Vita");
            Space(pc, backup, "el PC");
            if (backup > 0)
            {
                progress("Guardando un respaldo verificado en el PC", 40);
                Backup(pc, root, plan, guard);
            }
            done = 0;
            try
            {
                foreach (Item file in plan)
                {
                    if (!file.Changed) continue;
                    guard();
                    string temp = file.Name + "." + Guid.NewGuid().ToString("N") + ".part";
                    Directory.CreateDirectory(Path.GetDirectoryName(Checked(root, temp)));
                    using (var input = Input(file))
                    using (var output = new FileStream(Checked(root, temp), FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        file.Temp = temp;
                        if (Process(input, output, delegate(int n) {
                            done += n; progress("Copiando " + file.Name, 40 + (int)(58 * done / (2 * needed))); }) != file.Hash)
                            throw new IOException("El archivo de origen ha cambiado. " + file.Name);
                    }
                    guard();
                    if (Hash(Checked(root, temp), delegate(int n) {
                        done += n; progress("Verificando en la Vita " + file.Name, 40 + (int)(58 * done / (2 * needed))); }) != file.Hash)
                        throw new IOException("La verificación por USB ha fallado. " + file.Name);
                }
                // Todos los archivos están verificados. No interrumpir los cambios de nombre.
                // Cada temporal se encuentra en su carpeta definitiva y el ejecutable se activa el último.
                progress("Confirmando la instalación en la Vita", 99);
                foreach (Item file in plan)
                {
                    if (!file.Changed) continue;
                    guard();
                    string dest = Checked(root, file.Name);
                    if (file.Before != null && Hash(dest, null) != file.Before)
                        throw new IOException("El archivo instalado ha cambiado. Se conserva " + file.Name);
                    if (!MoveFileEx(Checked(root, file.Temp), dest, file.Before == null ? 8u : 9u))
                        throw new IOException("No se pudo confirmar " + file.Name, new Win32Exception(Marshal.GetLastWin32Error()));
                    file.Temp = null;
                    if (new FileInfo(dest).Length != file.Length || (file.Before != null && Hash(dest, null) != file.Hash))
                        throw new IOException("Error de verificación final. " + file.Name);
                }
                guard();
            }
            finally
            {
                foreach (Item file in plan)
                {
                    if (file.Temp == null) continue;
                    try { guard(); File.Delete(Checked(root, file.Temp)); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                }
            }
            try { progress("Transferencia verificada", 100); }
            catch (OperationCanceledException) { } // La instalación ya está confirmada.
            if (vpk == null) return "Datos verificados en la Vita. Necesitas el VPK de Estudio Cases para jugar con el doblaje.";
            if (!installed) return "Expulsa la unidad y sal del USB. Instala el VPK desde ux0:VPK en VitaShell para crear la burbuja.";
            return backup > 0 ? "Burbuja actualizada. Respaldo en la carpeta de salida del PC. Expulsa la unidad y sal del USB." :
                "Archivos verificados. Expulsa la unidad, sal del USB y abre la burbuja habitual.";
        }
    }
}
