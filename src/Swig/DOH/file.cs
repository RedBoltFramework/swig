global using static Swig.file_c;

using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Swig;

public sealed class DohFile : Doh {
  public Stream filep;
  public bool closeondel;
  public long written;

  // The character of ungetc, or EOF. C guarantees only one.
  private int pushback = EOF;

  public override string objname => "DohFile";

  public override void doh_del() {
    if (closeondel) {
      close();
      open_files_list_remove(this);
    }
  }

  internal void close() {
    try {
      filep?.Dispose();
    } catch (IOException e) {
      errno = errno_of(e);
    }
    closeondel = false;
    filep = null;
  }

  public override int doh_read(Span<char> buffer) {
    if (filep == null)
      return -1;
    int n = 0;
    if (pushback != EOF && buffer.Length > 0) {
      buffer[n++] = (char)pushback;
      pushback = EOF;
    }
    byte[] bytes = new byte[buffer.Length - n];
    try {
      int count = filep.ReadAtLeast(bytes, bytes.Length, false);
      return n + Encoding.Latin1.GetChars(bytes.AsSpan(0, count), buffer.Slice(n));
    } catch (Exception e) when (e is IOException or NotSupportedException) {
      errno = errno_of(e);
      return n;
    }
  }

  public override int doh_write(ReadOnlySpan<char> buffer) {
    if (filep == null)
      return -1;
    try {
      filep.Write(Encoding.Latin1.GetBytes(buffer.ToArray()));
      written += buffer.Length;
      return buffer.Length;
    } catch (Exception e) when (e is IOException or NotSupportedException) {
      errno = errno_of(e);
      return -1;
    }
  }

  public override int doh_putc(int ch) {
    if (filep == null)
      return -1;
    try {
      filep.WriteByte((byte)ch);
      written++;
      return (byte)ch;
    } catch (Exception e) when (e is IOException or NotSupportedException) {
      errno = errno_of(e);
      return EOF;
    }
  }

  public override int doh_getc() {
    if (filep == null)
      return EOF;
    int c = pushback;
    if (c != EOF) {
      pushback = EOF;
      return c;
    }
    try {
      return filep.ReadByte();
    } catch (Exception e) when (e is IOException or NotSupportedException) {
      errno = errno_of(e);
      return EOF;
    }
  }

  public override int doh_ungetc(int ch) {
    if (filep == null || ch == EOF || pushback != EOF)
      return EOF;
    return pushback = (byte)ch;
  }

  public override int doh_seek(long offset, int whence) {
    if (filep == null)
      return -1;
    if (whence == SEEK_CUR && pushback != EOF)
      offset--;
    try {
      filep.Seek(offset, (SeekOrigin)whence);
      pushback = EOF;
      return 0;
    } catch (Exception e) when (e is IOException or NotSupportedException or ArgumentException) {
      errno = errno_of(e);
      return -1;
    }
  }

  public override long doh_tell() {
    if (filep == null || !filep.CanSeek)
      return -1;
    return filep.Position - (pushback != EOF ? 1 : 0);
  }
}

public static partial class file_c {
  private static readonly List<DohFile> all_open_files = new List<DohFile>();

  internal static void open_files_list_remove(DohFile f) => all_open_files.Remove(f);

  internal static void flush_open_files() {
    foreach (DohFile f in all_open_files)
      fflush(f);
  }

  public static Doh NewFile(Doh filename, string mode, Doh outfiles) {
    if (mode[0] == 'w' && Shard.Open(Char(filename)) is Stream memory)
      return new DohFile { filep = memory, closeondel = true };
    string path = to_os(Char(filename));
    Stream file;
    bool update = mode.Contains('+');
    try {
      file = mode[0] switch {
        // In C, fopen of a directory for input succeeds, and each read gives no data.
        'r' when !update && Directory.Exists(path) => Stream.Null,
        'r' when Shard.OpenInput(path) is Stream empty => empty,
        'r' => open(path, FileMode.Open, update ? FileAccess.ReadWrite : FileAccess.Read),
        'w' => open(path, FileMode.Create, update ? FileAccess.ReadWrite : FileAccess.Write),
        // shortcut: "a+" cannot read. SWIG does not use this mode.
        _ => open(path, FileMode.Append, FileAccess.Write),
      };
    } catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) {
      // .NET has the same exception for ENOTDIR and ENOENT.
      errno = Directory.Exists(path) ? EISDIR : System.IO.File.Exists(Path.GetDirectoryName(path)) && e is DirectoryNotFoundException ? ENOTDIR : errno_of(e);
      return null;
    }
    if (mode[0] == 'r')
      Shard.OpenedInput(file);
    if (outfiles != null)
      Append(outfiles, filename);
    DohFile f = new DohFile { filep = file, closeondel = true };
    all_open_files.Add(f);
    return f;
  }

  // fopen does not lock the file.
  private static FileStream open(string path, FileMode mode, FileAccess access) =>
    new FileStream(path, mode, access, FileShare.ReadWrite | FileShare.Delete);

  public static Doh NewFileFromFile(Stream file) => new DohFile { filep = file };
  // C reads and writes a descriptor only with DOH_INTFILE. Without it, all operations fail.
  public static Doh NewFileFromFd(int fd) => new DohFile();
  public static void FileErrorDisplay(Doh filename) => Printf(stderr, "Unable to open file %s: %s\n", filename, strerror(errno));

  public static void CloseAllOpenFiles() {
    foreach (DohFile f in all_open_files)
      f.close();
    all_open_files.Clear();
  }
}
