global using static Swig.base_c;

namespace Swig;

// The DohBase header plus the DohObjInfo method table of dohint.h.
// A slot that is 0 in the C table is the default here. The default gives the result of base.c for an empty slot.
// `==` and `!=` are reference equality. Do not add these operators.
public abstract class Doh {
  private static int last_serial;

  // The C address of the object. %p prints it. Cmp uses it to compare different types.
  public readonly int serial = ++last_serial;

  public Doh meta;
  public bool flag_intern;
  public bool flag_marked;
  public int flag_usermark;

  public static implicit operator Doh(string s) => s == null ? null : new DohString(s);

  public abstract string objname { get; }

  public virtual void doh_del() { }
  public virtual Doh doh_copy() => null;
  public virtual void doh_clear() { }

  public virtual Doh doh_str() => $"<Object '{objname}' at 0x{serial:x}>";
  public virtual object doh_data() => null;
  public virtual int doh_dump(Doh @out) => 0;

  public virtual int doh_len() => 0;
  public virtual int doh_hashval() => 0;

  // Only for an object of the same type. Equal and Cmp make sure of this.
  public virtual int doh_cmp(Doh obj2) => serial.CompareTo(obj2.serial);
  public virtual bool doh_equal(Doh obj2) => doh_cmp(obj2) == 0;

  public virtual DohIterator doh_first() => default;
  public virtual DohIterator doh_next(DohIterator iter) => iter;

  public virtual void doh_setfile(Doh file) { }
  public virtual Doh doh_getfile() => null;
  public virtual void doh_setline(int line) { }
  public virtual int doh_getline() => 0;

  // DohHashMethods
  public virtual Doh doh_getattr(Doh name) => null;
  public virtual int doh_setattr(Doh name, Doh value) => 0;
  public virtual int doh_delattr(Doh name) => 0;
  public virtual Doh doh_keys() => null;

  // DohListMethods
  public virtual Doh doh_getitem(int index) => null;
  public virtual int doh_setitem(int index, Doh value) => -1;
  public virtual int doh_delitem(int index) => -1;
  public virtual int doh_insitem(int index, Doh value) => -1;
  public virtual int doh_delslice(int sindex, int eindex) => -1;

  // DohFileMethods
  public virtual int doh_read(Span<char> buffer) => -1;
  public virtual int doh_write(ReadOnlySpan<char> buffer) => -1;
  public virtual int doh_putc(int ch) => -1;
  public virtual int doh_getc() => -1;
  public virtual int doh_ungetc(int ch) => -1;
  public virtual int doh_seek(long offset, int whence) => -1;
  public virtual long doh_tell() => -1;

  // DohStringMethods
  public virtual int doh_replace(Doh token, Doh rep, int flags) => 0;
  public virtual void doh_chop() { }
}

public struct DohIterator {
  public Doh key;
  public Doh item;
  public Doh @object;
  public object _current;
  public int _index;
}

public static partial class base_c {
  public static void Delete(Doh obj) => throw new NotImplementedException("DohDelete");
  public static Doh Copy(Doh obj) => throw new NotImplementedException("DohCopy");
  public static void DohIncref(Doh obj) => throw new NotImplementedException("DohIncref");
  public static void Clear(Doh obj) => throw new NotImplementedException("DohClear");
  public static Doh Str(Doh obj) => throw new NotImplementedException("DohStr");
  public static int Dump(Doh obj, Doh @out) => throw new NotImplementedException("DohDump");
  public static int Len(Doh obj) => throw new NotImplementedException("DohLen");
  public static int Hashval(Doh obj) => throw new NotImplementedException("DohHashval");
  public static object Data(Doh obj) => throw new NotImplementedException("DohData");
  public static int Cmp(Doh obj1, Doh obj2) => throw new NotImplementedException("DohCmp");
  public static int Cmp(Doh obj1, string obj2) => throw new NotImplementedException("DohCmp");
  public static bool Equal(Doh obj1, Doh obj2) => throw new NotImplementedException("DohEqual");
  public static bool Equal(Doh obj1, string obj2) => throw new NotImplementedException("DohEqual");

  public static DohIterator First(Doh obj) => throw new NotImplementedException("DohFirst");
  public static DohIterator Next(DohIterator iter) => throw new NotImplementedException("DohNext");

  public static bool DohIsMapping(Doh obj) => throw new NotImplementedException("DohIsMapping");
  public static Doh Getattr(Doh obj, Doh name) => throw new NotImplementedException("DohGetattr");
  public static Doh Getattr(Doh obj, string name) => throw new NotImplementedException("DohGetattr");
  public static int Setattr(Doh obj, Doh name, Doh value) => throw new NotImplementedException("DohSetattr");
  public static int Setattr(Doh obj, string name, Doh value) => throw new NotImplementedException("DohSetattr");
  public static int Setattr(Doh obj, string name, string value) => throw new NotImplementedException("DohSetattr");
  public static int Delattr(Doh obj, Doh name) => throw new NotImplementedException("DohDelattr");
  public static bool Checkattr(Doh obj, Doh name, Doh value) => throw new NotImplementedException("DohCheckattr");
  public static Doh Keys(Doh obj) => throw new NotImplementedException("DohKeys");
  public static Doh SortedKeys(Doh obj, Comparison<Doh> cmp) => throw new NotImplementedException("DohSortedKeys");
  public static int GetInt(Doh obj, Doh name) => throw new NotImplementedException("DohGetInt");
  public static double GetDouble(Doh obj, Doh name) => throw new NotImplementedException("DohGetDouble");
  public static string GetChar(Doh obj, Doh name) => throw new NotImplementedException("DohGetChar");
  public static Doh GetFlagAttr(Doh obj, Doh name) => throw new NotImplementedException("DohGetFlagAttr");
  public static Doh GetFlagAttr(Doh obj, string name) => throw new NotImplementedException("DohGetFlagAttr");
  public static bool GetFlag(Doh obj, Doh name) => throw new NotImplementedException("DohGetFlag");
  public static bool GetFlag(Doh obj, string name) => throw new NotImplementedException("DohGetFlag");
  public static object GetVoid(Doh obj, Doh name) => throw new NotImplementedException("DohGetVoid");
  public static void SetInt(Doh obj, Doh name, int value) => throw new NotImplementedException("DohSetInt");
  public static void SetDouble(Doh obj, Doh name, double value) => throw new NotImplementedException("DohSetDouble");
  public static void SetFlagAttr(Doh obj, Doh name, Doh attr) => throw new NotImplementedException("DohSetFlagAttr");
  public static void SetFlag(Doh obj, Doh name) => throw new NotImplementedException("DohSetFlag");
  public static void SetVoid(Doh obj, Doh name, object value) => throw new NotImplementedException("DohSetVoid");

  public static bool DohIsSequence(Doh obj) => throw new NotImplementedException("DohIsSequence");
  public static Doh Getitem(Doh obj, int index) => throw new NotImplementedException("DohGetitem");
  public static int Setitem(Doh obj, int index, Doh value) => throw new NotImplementedException("DohSetitem");
  public static int Delitem(Doh obj, int index) => throw new NotImplementedException("DohDelitem");
  public static int Insert(Doh obj, int index, Doh value) => throw new NotImplementedException("DohInsertitem");
  public static int Insert(Doh obj, int index, string value) => throw new NotImplementedException("DohInsertitem");
  public static int Delslice(Doh obj, int sindex, int eindex) => throw new NotImplementedException("DohDelslice");

  // True also for a DohString.
  public static bool DohIsFile(Doh obj) => throw new NotImplementedException("DohIsFile");
  public static int Read(Doh obj, Span<char> buffer, int length) => throw new NotImplementedException("DohRead");
  public static int Write(Doh obj, ReadOnlySpan<char> buffer, int length) => throw new NotImplementedException("DohWrite");
  public static int Seek(Doh obj, long offset, int whence) => throw new NotImplementedException("DohSeek");
  public static long Tell(Doh obj) => throw new NotImplementedException("DohTell");
  public static int Getc(Doh obj) => throw new NotImplementedException("DohGetc");
  public static int Putc(int ch, Doh obj) => throw new NotImplementedException("DohPutc");
  public static int Ungetc(int ch, Doh obj) => throw new NotImplementedException("DohUngetc");

  public static bool DohIsString(Doh obj) => throw new NotImplementedException("DohIsString");
  public static int Replace(Doh src, Doh token, Doh rep, int flags) => throw new NotImplementedException("DohReplace");
  public static int Replace(Doh src, string token, Doh rep, int flags) => throw new NotImplementedException("DohReplace");
  public static int Replace(Doh src, string token, string rep, int flags) => throw new NotImplementedException("DohReplace");
  public static void Chop(Doh src) => throw new NotImplementedException("DohChop");

  public static void Setfile(Doh ho, Doh file) => throw new NotImplementedException("DohSetfile");
  public static Doh Getfile(Doh ho) => throw new NotImplementedException("DohGetfile");
  public static void Setline(Doh ho, int l) => throw new NotImplementedException("DohSetline");
  public static int Getline(Doh ho) => throw new NotImplementedException("DohGetline");

  public static Doh Getmeta(Doh ho, Doh name) => throw new NotImplementedException("DohGetmeta");
  public static int Setmeta(Doh ho, Doh name, Doh value) => throw new NotImplementedException("DohSetmeta");
  public static int Delmeta(Doh ho, Doh name) => throw new NotImplementedException("DohDelmeta");
  public static void Setmark(Doh ho, int x) => throw new NotImplementedException("DohSetmark");
  public static int Getmark(Doh ho) => throw new NotImplementedException("DohGetmark");
  public static Doh Call(Doh func, Doh args) => throw new NotImplementedException("DohCall");
}
