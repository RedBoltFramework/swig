global using static Swig.list_c;

using System.Collections.Generic;
using System.Linq;

namespace Swig;

public sealed class DohList : Doh {
  public Doh file;
  public int line;
  public readonly List<Doh> items = new List<Doh>();

  public override string objname => "List";

  public override Doh doh_copy() {
    DohList nl = new DohList { file = file, line = line };
    nl.items.AddRange(items);
    return nl;
  }

  public override void doh_clear() => items.Clear();

  public override Doh doh_str() {
    Doh s = NewStringEmpty();
    if (flag_marked) {
      Printf(s, "List(%p)", this);
      return s;
    }
    flag_marked = true;
    Printf(s, "List[ ");
    for (int i = 0; i < items.Count; i++) {
      Printf(s, "%s", items[i]);
      if (i + 1 < items.Count)
        Printf(s, ", ");
    }
    Printf(s, " ]");
    flag_marked = false;
    return s;
  }

  public override int doh_dump(Doh @out) {
    int nsent = 0;
    for (int i = 0; i < items.Count; i++) {
      int ret = Dump(items[i], @out);
      if (ret < 0)
        return -1;
      nsent += ret;
    }
    return nsent;
  }

  public override int doh_len() => items.Count;

  public override DohIterator doh_first() => new DohIterator { @object = this, item = items.Count > 0 ? items[0] : null };

  public override DohIterator doh_next(DohIterator iter) {
    iter._index++;
    iter.item = iter._index >= items.Count ? null : items[iter._index];
    return iter;
  }

  // C makes an empty string from a null file name.
  public override void doh_setfile(Doh file) => this.file = file ?? NewString((string)null);
  public override Doh doh_getfile() => file;
  public override void doh_setline(int line) => this.line = line;
  public override int doh_getline() => line;

  // The reference build has no asserts. The result is thus null for an index out of range.
  public override Doh doh_getitem(int index) {
    if (index == DOH_END)
      index = items.Count - 1;
    if (index == DOH_BEGIN)
      index = 0;
    return index < 0 || index >= items.Count ? null : items[index];
  }

  public override int doh_setitem(int index, Doh value) {
    if (value == null)
      return -1;
    items[index] = value;
    return 0;
  }

  public override int doh_delitem(int index) {
    if (index == DOH_END)
      index = items.Count - 1;
    if (index == DOH_BEGIN)
      index = 0;
    items.RemoveAt(index);
    return 0;
  }

  public override int doh_insitem(int index, Doh value) {
    if (value == null)
      return -1;
    if (index == DOH_END)
      index = items.Count;
    items.Insert(Math.Clamp(index, 0, items.Count), value);
    return 0;
  }
}

public static partial class list_c {
  public static Doh NewList() => new DohList();

  // A null `cmp` selects Cmp, as a NULL pointer does in C.
  // The qsort of glibc is a stable merge sort. List<T>.Sort is not stable.
  public static void SortList(Doh lo, Comparison<Doh> cmp) {
    List<Doh> items = ((DohList)lo).items;
    Doh[] sorted = items.OrderBy(x => x, Comparer<Doh>.Create(cmp ?? Cmp)).ToArray();
    items.Clear();
    items.AddRange(sorted);
  }
}
