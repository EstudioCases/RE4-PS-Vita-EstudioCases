using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace EstudioCases
{
    internal static class Downloads
    {
        const string Release = "https://github.com/EstudioCases/RE4-PS-Vita-EstudioCases/releases/download/v1.0.0/";
        const string Links = "No se admiten enlaces ni puntos de unión en las rutas de los parches.";
        const int BufferSize = 1024 * 1024;
        static readonly string[] Names = { "Aplicacion.ecp", "Datos-A.ecp", "Datos-B.ecp", "Recursos.ecp", "Castellano.ecvoz" };

        [StructLayout(LayoutKind.Sequential)]
        struct FileInfoByHandle
        {
            public uint Attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME Created, Access, Written;
            public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetFileInformationByHandle(SafeFileHandle h, out FileInfoByHandle info);

        // Se comprueban también los enlaces físicos y la identidad del archivo.
        // Una descarga parcial solo se reanuda si conserva su identidad original.
        static string Identity(FileStream file)
        {
            FileInfoByHandle i;
            if (!GetFileInformationByHandle(file.SafeFileHandle, out i))
                throw new IOException("No se pudo identificar el archivo local del parche.");
            if (i.Links != 1 || (i.Attributes & (uint)FileAttributes.ReparsePoint) != 0)
                throw new IOException(Links);
            return i.Volume.ToString("x8") + i.IndexHigh.ToString("x8") + i.IndexLow.ToString("x8");
        }

        static bool Exists(string path, bool directory)
        {
            string root = Path.GetPathRoot(path);
            if (root.Length != 3 || root[1] != ':' || new DriveInfo(root).DriveType == DriveType.Network)
                throw new IOException("Usa una carpeta local para los parches.");
            string part = root;
            foreach (string item in path.Substring(root.Length).Split('\\'))
            {
                if (item.Length == 0) continue;
                part = Path.Combine(part, item);
                try
                {
                    var attributes = File.GetAttributes(part);
                    if ((attributes & FileAttributes.ReparsePoint) != 0) throw new IOException(Links);
                    if (((attributes & FileAttributes.Directory) != 0) != (directory || part != path))
                        throw new IOException("Conflicto entre archivo y carpeta en " + part);
                }
                catch (FileNotFoundException) { return false; }
                catch (DirectoryNotFoundException) { return false; }
            }
            return true;
        }

        static bool Verified(FileStream input, string name, long size, string sha, int start, Action<string, int> notify)
        {
            Identity(input);
            if (input.Length != size) return false;
            input.Position = 0;
            byte[] buf = new byte[BufferSize];
            using (var h = new SHA256CryptoServiceProvider())
            {
                int n;
                while ((n = input.Read(buf, 0, buf.Length)) > 0)
                {
                    notify("Verificando " + name, start + (int)(input.Position * (99 - start) / size));
                    h.TransformBlock(buf, 0, n, null, 0);
                }
                h.TransformFinalBlock(buf, 0, 0);
                string hash = BitConverter.ToString(h.Hash).Replace("-", "");
                return string.Equals(hash, sha, StringComparison.OrdinalIgnoreCase);
            }
        }

        static FileStream OpenPartial(string folder, string prefix, out string path)
        {
            foreach (string candidate in Directory.GetFiles(folder, prefix + "*.part"))
            {
                if (!Exists(candidate, false)) continue;
                var file = new FileStream(candidate, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                try
                {
                    if (Path.GetFileName(candidate) == prefix + Identity(file) + ".part")
                    {
                        path = candidate;
                        return file;
                    }
                }
                catch { file.Dispose(); throw; }
                file.Dispose();
            }

            // Se crea con un nombre nuevo. No se recorta ni reemplaza ningún archivo preexistente.
            string temp = Path.Combine(folder, prefix + Guid.NewGuid().ToString("N") + ".new");
            using (var created = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                path = Path.Combine(folder, prefix + Identity(created) + ".part");
            File.Move(temp, path);
            if (!Exists(path, false)) throw new IOException("Ha desaparecido la descarga parcial.");
            var opened = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            try
            {
                if (Path.GetFileName(path) != prefix + Identity(opened) + ".part")
                    throw new IOException("Ha cambiado la descarga parcial.");
                return opened;
            }
            catch { opened.Dispose(); throw; }
        }

        static bool Trusted(Uri uri)
        {
            if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length != 0) return false;
            string host = uri.DnsSafeHost.ToLowerInvariant();
            return host == "github.com" || host == "release-assets.githubusercontent.com" ||
                   host == "objects.githubusercontent.com" || host == "github-releases.githubusercontent.com";
        }

        sealed class RangeUnsupported : Exception { }

        sealed class Interrupted : IOException
        {
            public Interrupted() : base("Se interrumpió la conexión con GitHub.") { }
        }

        // Los métodos asíncronos de .NET Framework no aplican Timeout por sí solos.
        // Se sondea la cancelación también al resolver el host y cuando la red deja de responder.
        static void WaitFor(IAsyncResult result, HttpWebRequest request, Action pulse)
        {
            if (result.IsCompleted) return;
            try
            {
                var timer = Stopwatch.StartNew();
                var wait = result.AsyncWaitHandle;
                while (!wait.WaitOne(200))
                {
                    pulse();
                    if (timer.ElapsedMilliseconds > 45000) throw new Interrupted();
                }
            }
            catch { request.Abort(); throw; }
        }

        static HttpWebResponse Connect(HttpWebRequest request, Action pulse)
        {
            try
            {
                var result = request.BeginGetResponse(null, null);
                WaitFor(result, request, pulse);
                return (HttpWebResponse)request.EndGetResponse(result);
            }
            catch (WebException e)
            {
                using (var response = e.Response as HttpWebResponse)
                {
                    if (response == null) throw new Interrupted();
                    int code = (int)response.StatusCode;
                    if (code == 416 && request.Headers["Range"] != null) throw new RangeUnsupported();
                    if (code == 408 || code == 429 || code >= 500) throw new Interrupted();
                    throw new IOException("GitHub no pudo servir el parche (HTTP " + code + ").");
                }
            }
        }

        static int Read(Stream input, HttpWebRequest request, byte[] buf, Action pulse)
        {
            try
            {
                var result = input.BeginRead(buf, 0, buf.Length, null, null);
                WaitFor(result, request, pulse);
                return input.EndRead(result);
            }
            catch (IOException) { throw new Interrupted(); }
            catch (WebException) { throw new Interrupted(); }
        }

        static void Fetch(string name, long size, FileStream dest, Action<string, int> notify)
        {
            Uri url = new Uri(Release + name);
            long offset = dest.Length;
            Action pulse = delegate
            {
                string detail = size < BufferSize ? "" : string.Format(CultureInfo.CurrentCulture,
                    "  ·  {0:N1} de {1:N1} MiB", dest.Position / (double)BufferSize, size / (double)BufferSize);
                notify("Descargando " + name + detail, (int)(dest.Position * 90 / size));
            };
            dest.Position = offset;
            pulse();

            for (int hop = 0; hop < 6; hop++)
            {
                if (!Trusted(url)) throw new IOException("GitHub ha redirigido la descarga a un destino no permitido.");
                var req = (HttpWebRequest)WebRequest.Create(url);
                req.AllowAutoRedirect = false;
                req.UserAgent = "EstudioCases-Vita/1.0";
                req.UseDefaultCredentials = false;
                req.AutomaticDecompression = DecompressionMethods.None;
                if (offset > 0) req.AddRange(offset);
                HttpWebResponse response;
                try { response = Connect(req, pulse); }
                catch (RangeUnsupported)
                {
                    offset = 0;
                    url = new Uri(Release + name);
                    continue;
                }
                using (response)
                {
                    int status = (int)response.StatusCode;
                    if (status == 301 || status == 302 || status == 303 || status == 307 || status == 308)
                    {
                        Uri next;
                        if (!Uri.TryCreate(url, response.Headers["Location"], out next))
                            throw new IOException("Redirección de GitHub incorrecta.");
                        url = next;
                        continue;
                    }
                    if (status == 206)
                    {
                        string expected = string.Format(CultureInfo.InvariantCulture, "bytes {0}-{1}/{2}", offset, size - 1, size);
                        if (!string.Equals(response.Headers["Content-Range"], expected, StringComparison.OrdinalIgnoreCase))
                            throw new IOException("El servidor entregó un tramo incorrecto de " + name + ".");
                    }
                    else if (status == 200) offset = 0;
                    else throw new IOException("Respuesta inesperada de GitHub (HTTP " + status + ").");

                    if (response.ContentLength >= 0 && response.ContentLength != size - offset)
                        throw new IOException("El tamaño publicado no coincide con " + name + ".");
                    // Un servidor sin soporte de Range devuelve todo el archivo.
                    // En ese caso se empieza de cero solo en nuestro propio parcial.
                    if (offset == 0 && dest.Length > 0) dest.SetLength(0);
                    dest.Position = offset;
                    byte[] buf = new byte[BufferSize];
                    var clock = Stopwatch.StartNew();
                    using (var source = response.GetResponseStream())
                    {
                        int n;
                        while ((n = Read(source, req, buf, pulse)) != 0)
                        {
                            if (n > size - dest.Position)
                                throw new IOException("La descarga excede el tamaño de " + name + ".");
                            dest.Write(buf, 0, n);
                            if (clock.ElapsedMilliseconds >= 125)
                            {
                                pulse();
                                clock.Restart();
                            }
                        }
                    }
                    if (dest.Length != size) throw new Interrupted();
                    pulse();
                    return;
                }
            }
            throw new IOException("Demasiadas redirecciones en la descarga de GitHub.");
        }

        public static string Get(string name, long size, string sha, string outputRoot, Action<string, int> progress)
        {
            if (Array.IndexOf(Names, name) < 0 || size <= 0 || size > Int32.MaxValue ||
                sha == null || sha.Length != 64 || !Array.TrueForAll(sha.ToCharArray(), Uri.IsHexDigit))
                throw new InvalidDataException("La ficha del parche no es válida.");
            if (string.IsNullOrWhiteSpace(outputRoot)) throw new ArgumentException("Selecciona una carpeta de salida.");
            Action<string, int> notify = progress ?? delegate { };
            notify("Buscando " + name, 0);

            string exe = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
            string folder = Path.Combine(Path.GetFullPath(outputRoot), "Parches");
            string target = Path.Combine(folder, name);
            foreach (string dir in new[] { exe, Path.Combine(exe, "Parches"), folder })
            {
                string candidate = Path.Combine(dir, name);
                if (!Exists(candidate, false)) continue;
                using (var file = File.OpenRead(candidate))
                {
                    if (Verified(file, name, size, sha, 0, notify))
                    {
                        notify("Verificado " + name, 100);
                        return candidate;
                    }
                }
                if (string.Equals(candidate, target, StringComparison.OrdinalIgnoreCase))
                    throw new IOException("El parche no coincide con la versión esperada. Aparta el archivo y vuelve a intentarlo sin sobrescribirlo: " + target);
            }

            if (!Exists(folder, true)) Directory.CreateDirectory(folder);
            if (!Exists(folder, true)) throw new IOException("No se pudo preparar la carpeta de parches.");
            if (ServicePointManager.SecurityProtocol != 0)
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            string prefix = ".ec-" + name + "-" + sha.Substring(0, 16).ToLowerInvariant() + "-";
            string path;
            bool verified;
            using (var partial = OpenPartial(folder, prefix, out path))
            {
                if (partial.Length > size) throw new IOException("Tamaño parcial incorrecto. Aparta este archivo: " + path);
                for (int attempt = 1; partial.Length < size; attempt++)
                {
                    try { Fetch(name, size, partial, notify); }
                    catch (Interrupted)
                    {
                        if (attempt == 3)
                            throw new IOException("Se interrumpió " + name + ". Vuelve a intentarlo para reanudar la descarga o coloca el parche en " + folder + ".");
                        for (int t = 0; t < 5 * attempt; t++)
                        {
                            notify("Reintentando " + name, (int)(partial.Length * 90 / size));
                            Thread.Sleep(200);
                        }
                    }
                    catch (IOException e)
                    {
                        throw new IOException(e.Message + " También puedes colocar " + name + " en " + folder + ".", e);
                    }
                }
                partial.Flush(true);
                verified = Verified(partial, name, size, sha, 90, notify);
            }
            if (!Exists(path, false)) throw new IOException("No se encontró el parche descargado.");
            if (!verified)
            {
                File.Move(path, Path.Combine(folder, ".ec-" + name + "-" + Guid.NewGuid().ToString("N") + ".invalido"));
                throw new InvalidDataException("SHA-256 incorrecto para " + name + ". Se ha apartado la descarga. Vuelve a intentarlo.");
            }
            if (Exists(target, false)) throw new IOException("Ya existe el archivo de destino: " + target);
            File.Move(path, target);
            notify("Verificado " + name, 100);
            return target;
        }
    }
}
