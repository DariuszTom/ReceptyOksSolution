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
            ValidateArguments(path, bytes);
            string tempPath = CreateTempPath(path);

            try
            {
                using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }

                MoveIntoPlace(tempPath, path);
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }
        }

        public Task WriteAllTextAsync(string path, string contents, Encoding encoding, CancellationToken cancellationToken)
        {
            return WriteAllBytesAsync(path, Encode(contents, encoding), cancellationToken);
        }

        public async Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken)
        {
            ValidateArguments(path, bytes);
            string tempPath = CreateTempPath(path);

            try
            {
                using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, Unbuffered, FileOptions.Asynchronous))
                {
                    await stream.WriteAsync(bytes, 0, bytes.Length, cancellationToken).ConfigureAwait(false);
                    stream.Flush(true);
                }

                cancellationToken.ThrowIfCancellationRequested();
                MoveIntoPlace(tempPath, path);
            }
            catch
            {
                TryDelete(tempPath);
                throw;
            }
        }

        private static void ValidateArguments(string path, byte[] bytes)
        {
            if (path == null) throw new ArgumentNullException(nameof(path));
            if (path.Length == 0) throw new ArgumentException("Path cannot be empty.", nameof(path));
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
        }


        private static string CreateTempPath(string path)
        {
            string directory = Path.GetDirectoryName(path) ?? string.Empty;
            return Path.Combine(directory, $"{Path.GetFileName(path)}.{Guid.NewGuid():N}{TempFileSuffix}");
        }

        private static byte[] Encode(string contents, Encoding encoding)
        {
            // Same contract as File.WriteAllText: a null encoding is an error, not a silent default.
            if (encoding == null) throw new ArgumentNullException(nameof(encoding));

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
