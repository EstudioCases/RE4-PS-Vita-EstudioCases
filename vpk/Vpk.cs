using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace EstudioCases
{
    // Se conoce una sola distribución de origen. Sus posiciones se emplean
    // exclusivamente después de comprobar el archivo por SHA-256.
    internal static partial class Vpk
    {
        public const string SourceHash = "2da3b94ec3c42fc33670944dd54b3c8a8b8ed6989377cafd6e06d11439de202d";
        public const string OutputHash = "f745dd40e5dfce42740398e1acd6dcdf58d12c5aad6d7ed043d2bd968a769468";
        public const string BootHash = "1cf5ab2dea42347245ad81372b4ed4f76284b32bcee36c2f5214b115e1c7b038";
        const string LogoHash = "bd9b3019f97aa1bf8899bf8051eb4346431edcc4fc36f0a7c1046233947db947";
        const string SceneHash = "32a74e813b434738182bf849ea4e2e3428c93a35b3670fe580b94dc91e7abd0f";

        static string Hash(byte[] bytes)
        {
            using (var h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
        }

        static byte[] Check(byte[] bytes, string expected, string message)
        {
            if (Hash(bytes) != expected) throw new InvalidDataException(message);
            return bytes;
        }

        static byte[] Resource(string name)
        {
            using (var s = typeof(Vpk).Assembly.GetManifestResourceStream(name))
            {
                if (s == null) throw new InvalidDataException("Recurso del instalador ausente: " + name);
                using (var r = new BinaryReader(s)) return r.ReadBytes((int)s.Length);
            }
        }

        // Solo necesitamos unos segmentos gráficos del port. El parche de la
        // aplicación los genera en memoria incluso si se elige «Solo VPK».
        [ThreadStatic] static System.Collections.Generic.Dictionary<long,byte[]> prepared;

        static byte[] Segment(string file, long offset, int count, string sha)
        {
            byte[] segment;
            if (!prepared.TryGetValue(offset, out segment) || segment.Length != count)
                throw new InvalidDataException("Recurso de interfaz incompleto.");
            return Check(segment, sha, "No coincide el recurso de interfaz de " + file);
        }

        public static void Build(MemoryStream source, string outputVpk, Action<string,int> progress)
        {
            progress("Comprobando los componentes de la aplicación", 0);
            source.Position = 0;
            var input = new BinaryReader(source);
            var original = Check(input.ReadBytes(41186665), SourceHash, "No coincide la aplicación de base.");
            prepared = new System.Collections.Generic.Dictionary<long,byte[]>();
            try
            {
                long[,] slices = { {1795115008,98848}, {12691456,298304}, {14839808,2700416},
                    {12952488,68}, {12940202,68}, {23090642,148}, {26215748,146}, {26150154,166},
                    {26185742,146}, {32623094,112}, {22275434,142}, {24332610,158} };
                for(int i=0;i<slices.GetLength(0);i++)
                    prepared.Add(slices[i,0], input.ReadBytes((int)slices[i,1]));
                if(source.Position!=source.Length) throw new InvalidDataException("Recursos sobrantes.");
                Assemble(original, "", outputVpk, progress);
            }
            finally { prepared = null; }
        }

        static void Assemble(byte[] original, string dataRoot, string outputVpk, Action<string,int> progress)
        {
            progress("Preparando los controles y los subtítulos", 15);
            var boot = MakeBoot(original, dataRoot);
            progress("Componiendo la presentación y las opciones", 40);
            var graphics = new Backdrop(dataRoot);
            var logo = Check(graphics.Intro(), LogoHash, "La presentación generada no coincide con la versión probada.");
            var scene = Check(graphics.Options(), SceneHash, "El menú generado no coincide con la versión probada.");
            progress("Empaquetando el VPK", 70);
            var bytes = Pack(original, boot, logo, scene);
            progress("Verificando el VPK completo", 90);
            Check(bytes, OutputHash, "El VPK generado no coincide con la edición verificada. Utiliza Windows y .NET Framework 4.8.");
            // No sobrescribe ni el origen ni un VPK existente. La escritura
            // parcial nunca queda visible con el nombre del archivo final.
            string output = Path.GetFullPath(outputVpk);
            string temp = output + "." + Guid.NewGuid().ToString("N") + ".part";
            using (var f = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                try { f.Write(bytes, 0, bytes.Length); f.Flush(true); }
                catch { f.Dispose(); File.Delete(temp); throw; }
            }
            try
            {
                Check(File.ReadAllBytes(temp), OutputHash, "Error de verificación al escribir el VPK.");
                File.Move(temp, output);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
            progress("VPK verificado", 100);
        }

        static void Set16(byte[] a, int p, int value)
        {
            a[p] = (byte)value;
            a[p + 1] = (byte)(value >> 8);
        }

        static void Set32(byte[] a, int p, int value)
        {
            Set16(a, p, value);
            Set16(a, p + 2, value >> 16);
        }

        static int Crc(byte[] bytes)
        {
            var table = new uint[256];
            for (uint i = 0; i < table.Length; i++)
            {
                uint n = i;
                for (int j = 0; j < 8; j++)
                    n = (n >> 1) ^ ((n & 1) == 1 ? 0xedb88320u : 0u);
                table[i] = n;
            }
            uint crc = 0xffffffffu;
            foreach (byte value in bytes) crc = table[(value ^ crc) & 255] ^ (crc >> 8);
            return unchecked((int)~crc);
        }

        // Añade una entrada ZIP con los atributos de la edición validada.
        static void Texture(BinaryWriter body, BinaryWriter central, string name, byte[] raw)
        {
            int offset = (int)body.BaseStream.Position, crc = Crc(raw);
            byte[] path = Encoding.ASCII.GetBytes(name);
            using (var data = new MemoryStream())
            {
                using (var d = new DeflateStream(data, CompressionLevel.Optimal, true))
                    d.Write(raw, 0, raw.Length);
                foreach (var writer in new[] { body, central })
                {
                    bool entry = writer == central;
                    writer.Write(entry ? 0x02014b50 : 0x04034b50);
                    if (entry) writer.Write((ushort)20);
                    writer.Write((ushort)20);
                    writer.Write((ushort)0);
                    writer.Write((ushort)8); // DEFLATE
                    writer.Write((ushort)0);
                    writer.Write((ushort)0x5d9a);
                    writer.Write(crc);
                    writer.Write((int)data.Length);
                    writer.Write(raw.Length);
                    writer.Write((ushort)path.Length);
                    writer.Write((ushort)0);
                    if (entry)
                    {
                        writer.Write(0);
                        writer.Write((ushort)0);
                        writer.Write(0x81b40000u);
                        writer.Write(offset);
                    }
                    writer.Write(path);
                }
                body.Write(data.GetBuffer(), 0, (int)data.Length);
            }
        }

        const int BootHeader = 7607106, BootStart = BootHeader + 39, BootSize = 23974440;
        const int DirectoryStart = 41184573;

        // Preserva las 29 entradas sin cambios, incluidos los metadatos de
        // VitaShell. Solo varían el tamaño del ejecutable y los dos fondos.
        static byte[] Pack(byte[] src, byte[] boot, byte[] intro, byte[] scene)
        {
            using (var output = new MemoryStream(42627460))
            using (var directory = new MemoryStream())
            using (var body = new BinaryWriter(output))
            using (var central = new BinaryWriter(directory))
            {
                int crc = Crc(boot), delta = boot.Length - BootSize;
                byte[] header = new byte[BootStart - BootHeader];
                Buffer.BlockCopy(src, BootHeader, header, 0, header.Length);
                Set32(header, 14, crc);
                Set32(header, 18, boot.Length);
                Set32(header, 22, boot.Length);
                body.Write(src, 0, BootHeader);
                body.Write(header);
                body.Write(boot);
                body.Write(src, BootStart + BootSize, DirectoryStart - BootStart - BootSize);

                byte[] index = new byte[src.Length - DirectoryStart - 22];
                Buffer.BlockCopy(src, DirectoryStart, index, 0, index.Length);
                for (int i = 0; i < index.Length;)
                {
                    int local = BitConverter.ToInt32(index, i + 42);
                    if (local == BootHeader)
                    {
                        Set32(index, i + 16, crc);
                        Set32(index, i + 20, boot.Length);
                        Set32(index, i + 24, boot.Length);
                    }
                    if (local > BootHeader) Set32(index, i + 42, local + delta);
                    i += 46 + BitConverter.ToUInt16(index, i + 28) +
                        BitConverter.ToUInt16(index, i + 30) + BitConverter.ToUInt16(index, i + 32);
                }
                central.Write(index);
                Texture(body, central, "ecases/estudio.tex", intro);
                Texture(body, central, "ecases/escena.tex", scene);
                int start = (int)output.Position;
                body.Write(directory.ToArray());
                body.Write(0x06054b50);
                body.Write(0);
                body.Write((ushort)32);
                body.Write((ushort)32);
                body.Write((int)directory.Length);
                body.Write(start);
                body.Write((ushort)0);
                return output.GetBuffer().Length == output.Length ? output.GetBuffer() : output.ToArray();
            }
        }
    }
}
