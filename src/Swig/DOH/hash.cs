global using static Swig.hash_c;

using System.Collections.Generic;

namespace Swig;

public sealed class HashNode {
  public Doh key;
  public Doh @object;
  public HashNode next;
}

public sealed class DohHash : Doh {
  public const int HASH_INIT_SIZE = 7;

  private static int doh_str_expanded;

  public Doh file;
  public int line;
  public HashNode[] hashtable = new HashNode[HASH_INIT_SIZE];
  public int nitems;

  public override string objname => "Hash";

  private void resize() {
    if (nitems < 2 * hashtable.Length)
      return;

    int newsize = 2 * hashtable.Length + 1;
    int p = 3;
    while (p < (newsize >> 1)) {
      if (newsize % p == 0) {
        newsize += 2;
        p = 3;
        continue;
      }
      p += 2;
    }

    HashNode[] table = new HashNode[newsize];
    for (int i = 0; i < hashtable.Length; i++) {
      HashNode n = hashtable[i];
      while (n != null) {
        int hv = Hashval(n.key) % newsize;
        HashNode next = n.next;
        n.next = table[hv];
        table[hv] = n;
        n = next;
      }
    }
    hashtable = table;
  }

  public override Doh doh_copy() {
    DohHash nho = new DohHash { file = file, line = line, hashtable = new HashNode[hashtable.Length] };
    for (int i = 0; i < hashtable.Length; i++) {
      for (HashNode n = hashtable[i]; n != null; n = n.next)
        nho.doh_setattr(n.key, n.@object);
    }
    return nho;
  }

  public override void doh_clear() {
    Array.Clear(hashtable);
    nitems = 0;
  }

  public override Doh doh_str() {
    const string tab = "  ";
    Doh s = NewStringEmpty();
    if (flag_marked) {
      Printf(s, "Hash(%p)", this);
      return s;
    }
    if (doh_str_expanded >= GetMaxHashExpand()) {
      // Each attribute becomes a '.'.
      Printf(s, "Hash(%p) {", this);
      for (int i = 0; i < nitems; i++)
        Putc('.', s);
      Putc('}', s);
      return s;
    }
    flag_marked = true;
    Printf(s, "Hash(%p) {\n", this);
    for (int i = 0; i < hashtable.Length; i++) {
      for (HashNode n = hashtable[i]; n != null; n = n.next) {
        for (int j = 0; j < doh_str_expanded + 1; j++)
          Printf(s, tab);
        doh_str_expanded++;
        Printf(s, "'%s' : %s, \n", n.key, n.@object);
        doh_str_expanded--;
      }
    }
    for (int j = 0; j < doh_str_expanded; j++)
      Printf(s, tab);
    Printf(s, "}");
    flag_marked = false;
    return s;
  }

  public override int doh_len() => nitems;

  // `_current` is the next node, thus the caller can delete the current item.
  public override DohIterator doh_first() => doh_next(new DohIterator { @object = this, _index = -1 });

  public override DohIterator doh_next(DohIterator iter) {
    HashNode n = (HashNode)iter._current;
    if (n == null) {
      iter._index++;
      while (iter._index < hashtable.Length && hashtable[iter._index] == null)
        iter._index++;
      if (iter._index >= hashtable.Length) {
        iter.item = null;
        iter.key = null;
        return iter;
      }
      n = hashtable[iter._index];
    }
    iter.key = n.key;
    iter.item = n.@object;
    iter._current = n.next;
    return iter;
  }

  // C makes an empty string from a null file name.
  public override void doh_setfile(Doh file) => this.file = file ?? NewString((string)null);
  public override Doh doh_getfile() => file;
  public override void doh_setline(int line) => this.line = line;
  public override int doh_getline() => line;

  // The last match wins, as in C. A change of a key object can make two equal keys.
  public override Doh doh_getattr(Doh name) {
    Doh obj = null;
    for (HashNode n = hashtable[Hashval(name) % hashtable.Length]; n != null; n = n.next) {
      if (Equal(name, n.key))
        obj = n.@object;
    }
    return obj;
  }

  public override int doh_setattr(Doh name, Doh value) {
    if (value == null)
      return doh_delattr(name);
    int hv = Hashval(name) % hashtable.Length;
    HashNode prev = null;
    for (HashNode n = hashtable[hv]; n != null; n = n.next) {
      if (Cmp(n.key, name) == 0) {
        n.@object = value;
        return 1;
      }
      prev = n;
    }
    HashNode node = new HashNode { key = name, @object = value };
    if (prev != null)
      prev.next = node;
    else
      hashtable[hv] = node;
    nitems++;
    resize();
    return 0;
  }

  public override int doh_delattr(Doh name) {
    int hv = Hashval(name) % hashtable.Length;
    HashNode prev = null;
    for (HashNode n = hashtable[hv]; n != null; n = n.next) {
      if (Cmp(n.key, name) == 0) {
        if (prev != null)
          prev.next = n.next;
        else
          hashtable[hv] = n.next;
        nitems--;
        return 1;
      }
      prev = n;
    }
    return 0;
  }

  public override Doh doh_keys() {
    Doh keys = NewList();
    for (DohIterator i = First(this); i.key != null; i = Next(i))
      Append(keys, i.key);
    return keys;
  }
}

public static partial class hash_c {
  // C uses a binary tree. Its order is not visible, thus a Dictionary gives the same result.
  private static readonly Dictionary<string, Doh> root = new Dictionary<string, Doh>(StringComparer.Ordinal);
  private static int max_expand = 1;

  // Finds or makes the interned key object for a C string.
  internal static Doh find_key(string c) {
    if (!root.TryGetValue(c, out Doh key)) {
      key = NewString(c);
      DohIntern(key);
      root.Add(c, key);
    }
    return key;
  }

  public static Doh NewHash() => new DohHash();
  public static void SetMaxHashExpand(int count) => max_expand = count;
  public static int GetMaxHashExpand() => max_expand;
}
