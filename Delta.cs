using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace EstudioCases
{
    // Lector secuencial. Las rutas y longitudes de destino proceden siempre del
    // manifiesto de la aplicación, nunca de un paquete descargado.
    internal sealed class Delta : IDisposable
    {
        readonly BinaryReader commands;
        readonly Stream[] source;
        readonly int region;
        readonly bool voice;
        readonly byte[] block = new byte[1048576], changes = new byte[1048576];
        readonly Action<long> tick;
        long produced;

        public Delta(string path, Stream[] input, int edition, bool sound, Action<long> onBytes)
        {
            source = input; region = edition; voice = sound; tick = onBytes;
            FileStream fs = File.OpenRead(path);
            try
            {
                var prefix = new byte[8];
                Exact(fs,prefix,8);
                if (Encoding.ASCII.GetString(prefix) != (voice ? "ECVOZ1\r\n" : "ECVITA1\n"))
                    throw new InvalidDataException("Cabecera de parche incorrecta.");
                commands = new BinaryReader(new BufferedStream(
                    new DeflateStream(fs,CompressionMode.Decompress), 131072));
            }
            catch { fs.Dispose(); throw; }
        }

        static void Exact(Stream stream, byte[] buffer, int n)
        {
            int k = 0;
            while (k < n)
            {
                int count = stream.Read(buffer,k,n-k);
                if (count < 1) throw new InvalidDataException("Se ha interrumpido la lectura del parche o del disco.");
                k += count;
            }
        }

        void ReadSource(uint offset, int n)
        {
            Stream src = source[voice ? 0 : (int)(offset >> 31)];
            long position = voice ? (long)offset : (long)(offset & 0x7fffffffu);
            if (position + n > src.Length) throw new InvalidDataException("Referencia fuera del disco.");
            if (position != src.Position) src.Position = position;
            Exact(src,block,n);
        }

        public void Extract(Stream output, long bytes)
        {
            while (bytes > 0)
            {
                byte op = commands.ReadByte();
                if (op > 2) throw new InvalidDataException("Tramo de parche incompleto.");
                uint start = 0;
                if (voice) start = commands.ReadUInt32();
                int n = commands.ReadInt32();
                if (n <= 0 || n > bytes) throw new InvalidDataException("Tamaño de tramo incorrecto.");
                if (!voice && op != 2)
                {
                    for (int i=0;i<3;i++)
                    {
                        uint p = commands.ReadUInt32();
                        if (region==i) start=p;
                    }
                }
                int basis = (!voice && op==1) ? commands.ReadInt32() : n;
                if (basis<=0 || basis>n || (op==1 && n>block.Length))
                    throw new InvalidDataException("Diferencia demasiado grande.");
                for (int i=0;i<n;i+=block.Length)
                {
                    int len = Math.Min(block.Length,n-i);
                    if (op==2) Array.Clear(block,0,len);
                    else
                    {
                        ReadSource(checked(start+(uint)i),Math.Min(basis,len));
                        if (op==1)
                        {
                            for (int k=basis;k<len;k*=2)
                                Buffer.BlockCopy(block,0,block,k,Math.Min(k,len-k));
                            Exact(commands.BaseStream,changes,len);
                            if (voice)
                                for(int j=0;j<len;j++) block[j]^=changes[j];
                            else
                                for(int j=0;j<len;j++) block[j]=unchecked((byte)(block[j]+changes[j]));
                        }
                    }
                    output.Write(block,0,len);
                    bytes -= len;
                    produced += len;
                    if ((produced >> 21) != ((produced-len) >> 21)) tick(produced);
                }
            }
        }
        public void Finish()
        {
            if (commands.ReadByte()!=255 || commands.BaseStream.ReadByte()!=-1)
                throw new InvalidDataException("El parche no termina donde corresponde.");
        }
        public void Dispose() { commands.Dispose(); }
    }
}
