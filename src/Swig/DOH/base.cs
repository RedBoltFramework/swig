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
  public static void Delete(Doh obj) {
    if (obj is DohFile && !obj.flag_intern)
      obj.doh_del();
  }
  public static Doh Copy(Doh obj) {
    if (obj == null)
      return null;
    Doh bc = obj.doh_copy();
    if (bc != null && obj.meta != null)
      bc.meta = Copy(obj.meta);
    return bc;
  }
  public static void DohIncref(Doh obj) { }
  public static void Clear(Doh obj) => obj.doh_clear();
  public static Doh Str(Doh obj) => obj == null ? NewStringEmpty() : obj.doh_str();
  public static int Dump(Doh obj, Doh @out) => obj.doh_dump(@out);
  public static int Len(Doh obj) => obj == null ? 0 : obj.doh_len();
  public static int Hashval(Doh obj) => obj.doh_hashval();
  public static object Data(Doh obj) => obj?.doh_data();
  public static int Cmp(Doh obj1, Doh obj2) {
    if (obj1 == null || obj2 == null)
      return obj1 == obj2 ? 0 : obj1 != null ? 1 : -1;
    if (obj1.GetType() == obj2.GetType())
      return obj1.doh_cmp(obj2);
    return obj1.serial.CompareTo(obj2.serial);
  }
  public static int Cmp(Doh obj1, string obj2) {
    if (obj1 == null || obj2 == null)
      return obj1 != null ? 1 : obj2 != null ? -1 : 0;
    return Char(obj1) is string text ? strcmp(text, obj2) : 1;
  }
  public static bool Equal(Doh obj1, Doh obj2) {
    if (obj1 == null || obj2 == null)
      return obj1 == obj2;
    return obj1.GetType() == obj2.GetType() && obj1.doh_equal(obj2);
  }
  public static bool Equal(Doh obj1, string obj2) {
    if (obj1 == null || obj2 == null)
      return obj1 == null && obj2 == null;
    return obj1 is DohString s && s.str.AsSpan(0, s.len).SequenceEqual(cstr(obj2));
  }

  public static DohIterator First(Doh obj) => obj == null ? default : obj.doh_first();
  public static DohIterator Next(DohIterator iter) => iter.@object == null ? iter : iter.@object.doh_next(iter);

  public static bool DohIsMapping(Doh obj) => obj is DohHash;
  public static Doh Getattr(Doh obj, Doh name) {
    Doh r = obj.doh_getattr(name);
    return r == None ? null : r;
  }
  public static Doh Getattr(Doh obj, string name) => obj is DohHash ? Getattr(obj, find_key(name)) : null;
  public static int Setattr(Doh obj, Doh name, Doh value) => obj.doh_setattr(name, value);
  public static int Setattr(Doh obj, string name, Doh value) => obj is DohHash ? obj.doh_setattr(find_key(name), value) : 0;
  public static int Setattr(Doh obj, string name, string value) => Setattr(obj, name, (Doh)value);
  public static int Delattr(Doh obj, Doh name) => obj.doh_delattr(name);
  public static bool Checkattr(Doh obj, Doh name, Doh value) {
    Doh attr = Getattr(obj, name);
    return attr != null && Equal(attr, value);
  }
  public static Doh Keys(Doh obj) => obj.doh_keys();
  public static Doh SortedKeys(Doh obj, Comparison<Doh> cmp) {
    Doh keys = Keys(obj);
    if (keys != null)
      SortList(keys, cmp);
    return keys;
  }
  public static int GetInt(Doh obj, Doh name) => GetChar(obj, name) is string val ? atoi(val) : 0;
  public static double GetDouble(Doh obj, Doh name) => GetChar(obj, name) is string val ? atof(val) : 0;
  public static string GetChar(Doh obj, Doh name) => Getattr(obj, name) is DohString val ? Char(val) : null;
  public static Doh GetFlagAttr(Doh obj, Doh name) => flag_value(Getattr(obj, name));
  public static Doh GetFlagAttr(Doh obj, string name) => flag_value(Getattr(obj, name));
  private static Doh flag_value(Doh val) => val is DohString && strcmp(Char(val), "0") == 0 ? null : val;
  public static bool GetFlag(Doh obj, Doh name) => GetFlagAttr(obj, name) != null;
  public static bool GetFlag(Doh obj, string name) => GetFlagAttr(obj, name) != null;
  public static object GetVoid(Doh obj, Doh name) => Data(Getattr(obj, name));
  public static void SetInt(Doh obj, Doh name, int value) => Setattr(obj, name, NewStringf("%d", value));
  public static void SetDouble(Doh obj, Doh name, double value) => Setattr(obj, name, NewStringf("%0.17f", value));
  public static void SetFlagAttr(Doh obj, Doh name, Doh attr) => Setattr(obj, name, attr ?? "0");
  public static void SetFlag(Doh obj, Doh name) => Setattr(obj, name, "1");
  public static void SetVoid(Doh obj, Doh name, object value) => Setattr(obj, name, NewVoid(value, null));

  public static bool DohIsSequence(Doh obj) => obj is DohList or DohString;
  public static Doh Getitem(Doh obj, int index) => obj.doh_getitem(index);
  public static int Setitem(Doh obj, int index, Doh value) => obj.doh_setitem(index, value);
  public static int Delitem(Doh obj, int index) => obj.doh_delitem(index);
  public static int Insert(Doh obj, int index, Doh value) => obj.doh_insitem(index, value);
  public static int Insert(Doh obj, int index, string value) => obj is DohString s ? s.insert(index, cstr(value)) : obj.doh_insitem(index, value);
  public static int Delslice(Doh obj, int sindex, int eindex) => obj.doh_delslice(sindex, eindex);

  // True also for a DohString.
  public static bool DohIsFile(Doh obj) => obj is DohFile or DohString;
  public static int Read(Doh obj, Span<char> buffer, int length) => obj.doh_read(buffer.Slice(0, length));
  public static int Write(Doh obj, ReadOnlySpan<char> buffer, int length) => obj.doh_write(buffer.Slice(0, length));
  public static int Seek(Doh obj, long offset, int whence) => obj.doh_seek(offset, whence);
  public static long Tell(Doh obj) => obj.doh_tell();
  public static int Getc(Doh obj) => obj.doh_getc();
  public static int Putc(int ch, Doh obj) => obj.doh_putc(ch);
  public static int Ungetc(int ch, Doh obj) => obj.doh_ungetc(ch);

  public static bool DohIsString(Doh obj) => obj is DohString;
  public static int Replace(Doh src, Doh token, Doh rep, int flags) => src is DohString && token != null ? src.doh_replace(token, rep ?? "", flags) : 0;
  public static int Replace(Doh src, string token, Doh rep, int flags) => Replace(src, token, rep == null ? "" : Char(rep), flags);
  public static int Replace(Doh src, string token, string rep, int flags) => src is DohString s && token != null ? s.replace(token, rep ?? "", flags) : 0;
  public static void Chop(Doh src) => src?.doh_chop();

  public static void Setfile(Doh ho, Doh file) => ho?.doh_setfile(file);
  public static Doh Getfile(Doh ho) => ho?.doh_getfile();
  public static void Setline(Doh ho, int l) => ho?.doh_setline(l);
  public static int Getline(Doh ho) => ho == null ? 0 : ho.doh_getline();

  public static Doh Getmeta(Doh ho, Doh name) => ho?.meta == null ? null : Getattr(ho.meta, name);
  public static int Setmeta(Doh ho, Doh name, Doh value) {
    if (ho == null)
      return 0;
    ho.meta ??= NewHash();
    return Setattr(ho.meta, name, value);
  }
  public static int Delmeta(Doh ho, Doh name) => ho?.meta == null ? 0 : Delattr(ho.meta, name);
  public static void Setmark(Doh ho, int x) => ho.flag_usermark = x;
  public static int Getmark(Doh ho) => ho.flag_usermark;
  public static Doh Call(Doh func, Doh args) => GetVoid(func, "builtin") is Func<Doh, Doh> builtin ? builtin(args) : null;
}
