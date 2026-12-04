using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ReceptyOks.Shared.Misc
{
    /// <summary>
    /// Writes a file atomically by writing to a temporary file next to the target and then moving it into place.
    /// Depends only on the BCL, so the file can be copied as-is into another solution.
    /// </summary>
    public class AtomicFileWriter
    {
        private const string TempFileSuffix = ".tmp";
        private const int ErrorAlreadyExists = unchecked((int)0x800700B7);
        private const int Unbuffered = 1; 

        public void WriteAllText(string path, string contents, Encoding encoding)
        {
            WriteAllBytes(path, Encode(contents, encoding));
        }

        public void WriteAllBytes(string path, byte[] bytes)
        {
            string tempPath = path + TempFileSuffix;
            FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None);

            try
            {
                using (stream)
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }

            MoveIntoPlace(tempPath, path);
        }

        public Task WriteAllTextAsync(string path, string contents, Encoding encoding, CancellationToken cancellationToken)
        {
            return WriteAllBytesAsync(path, Encode(contents, encoding), cancellationToken);
        }

        public async Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken)
        {
            string tempPath = path + TempFileSuffix;
            FileStream stream = new FileStream(tempPath, FileMode.Create, FileAccess.ReadWrite, FileShare.None, Unbuffered, FileOptions.Asynchronous);

            try
            {
                using (stream)
                {
                    await stream.WriteAsync(bytes, 0, bytes.Length, cancellationToken).ConfigureAwait(false);
                    stream.Flush(true);
                }

                cancellationToken.ThrowIfCancellationRequested();
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }

            MoveIntoPlace(tempPath, path);
        }

        private static byte[] Encode(string contents, Encoding encoding)
        {
            // File.WriteAllText treats null contents as empty text and still writes the preamble.
            string text = contents ?? string.Empty;
            byte[] preamble = encoding.GetPreamble();
            byte[] bytes = new byte[preamble.Length + encoding.GetByteCount(text)];
            Buffer.BlockCopy(preamble, 0, bytes, 0, preamble.Length);
            encoding.GetBytes(text, 0, text.Length, bytes, preamble.Length);
            return bytes;
        }

        private static void MoveIntoPlace(string tempPath, string path)
        {
            if (File.Exists(path) && TryReplace(tempPath, path))
            {
                return;
            }

            try
            {
                File.Move(tempPath, path);
            }
            catch (IOException ex) when (ex.HResult == ErrorAlreadyExists)
            {
                File.Replace(tempPath, path, null);
            }
        }

        private static bool TryReplace(string tempPath, string path)
        {
            try
            {
                File.Replace(tempPath, path, null);
                return true;
            }
            catch (FileNotFoundException) when (!File.Exists(path))
            {
                return false;
            }
        }

        private static void TryDelete(string path)
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
            }
        }
    }
}
