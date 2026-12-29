global using static Swig.file_c;

namespace Swig;

public sealed class DohFile : Doh {
  public System.IO.Stream filep;
  public bool closeondel;

  public override string objname => "DohFile";

  public override void doh_del() => throw new NotImplementedException("DelFile");
  public override int doh_read(Span<char> buffer) => throw new NotImplementedException("File_read");
  public override int doh_write(ReadOnlySpan<char> buffer) => throw new NotImplementedException("File_write");
  public override int doh_putc(int ch) => throw new NotImplementedException("File_putc");
  public override int doh_getc() => throw new NotImplementedException("File_getc");
  public override int doh_ungetc(int ch) => throw new NotImplementedException("File_ungetc");
  public override int doh_seek(long offset, int whence) => throw new NotImplementedException("File_seek");
  public override long doh_tell() => throw new NotImplementedException("File_tell");
}

public static partial class file_c {
  public static Doh NewFile(Doh filename, string mode, Doh outfiles) => throw new NotImplementedException("DohNewFile");
  public static Doh NewFileFromFile(System.IO.Stream file) => throw new NotImplementedException("DohNewFileFromFile");
  public static Doh NewFileFromFd(int fd) => throw new NotImplementedException("DohNewFileFromFd");
  public static void FileErrorDisplay(Doh filename) => throw new NotImplementedException("DohFileErrorDisplay");
  public static void CloseAllOpenFiles() => throw new NotImplementedException("DohCloseAllOpenFiles");
}
