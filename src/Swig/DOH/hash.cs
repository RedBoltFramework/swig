global using static Swig.hash_c;

namespace Swig;

public sealed class HashNode {
  public Doh key;
  public Doh @object;
  public HashNode next;
}

public sealed class DohHash : Doh {
  public const int HASH_INIT_SIZE = 7;

  public Doh file;
  public int line;
  public HashNode[] hashtable = new HashNode[HASH_INIT_SIZE];
  public int nitems;

  public override string objname => "Hash";

  public override Doh doh_copy() => throw new NotImplementedException("CopyHash");
  public override void doh_clear() => throw new NotImplementedException("Hash_clear");
  public override Doh doh_str() => throw new NotImplementedException("Hash_str");
  public override int doh_len() => throw new NotImplementedException("Hash_len");
  public override DohIterator doh_first() => throw new NotImplementedException("Hash_firstiter");
  public override DohIterator doh_next(DohIterator iter) => throw new NotImplementedException("Hash_nextiter");
  public override void doh_setfile(Doh file) => throw new NotImplementedException("Hash_setfile");
  public override Doh doh_getfile() => throw new NotImplementedException("Hash_getfile");
  public override void doh_setline(int line) => throw new NotImplementedException("Hash_setline");
  public override int doh_getline() => throw new NotImplementedException("Hash_getline");
  public override Doh doh_getattr(Doh name) => throw new NotImplementedException("Hash_getattr");
  public override int doh_setattr(Doh name, Doh value) => throw new NotImplementedException("Hash_setattr");
  public override int doh_delattr(Doh name) => throw new NotImplementedException("Hash_delattr");
  public override Doh doh_keys() => throw new NotImplementedException("Hash_keys");
}

public static partial class hash_c {
  public static Doh NewHash() => throw new NotImplementedException("DohNewHash");
  public static void SetMaxHashExpand(int count) => throw new NotImplementedException("DohSetMaxHashExpand");
  public static int GetMaxHashExpand() => throw new NotImplementedException("DohGetMaxHashExpand");
}
