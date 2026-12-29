global using static Swig.list_c;

using System.Collections.Generic;

namespace Swig;

public sealed class DohList : Doh {
  public Doh file;
  public int line;
  public readonly List<Doh> items = new List<Doh>();

  public override string objname => "List";

  public override Doh doh_copy() => throw new NotImplementedException("CopyList");
  public override void doh_clear() => throw new NotImplementedException("List_clear");
  public override Doh doh_str() => throw new NotImplementedException("List_str");
  public override int doh_dump(Doh @out) => throw new NotImplementedException("List_dump");
  public override int doh_len() => throw new NotImplementedException("List_len");
  public override DohIterator doh_first() => throw new NotImplementedException("List_first");
  public override DohIterator doh_next(DohIterator iter) => throw new NotImplementedException("List_next");
  public override void doh_setfile(Doh file) => throw new NotImplementedException("List_setfile");
  public override Doh doh_getfile() => throw new NotImplementedException("List_getfile");
  public override void doh_setline(int line) => throw new NotImplementedException("List_setline");
  public override int doh_getline() => throw new NotImplementedException("List_getline");
  public override Doh doh_getitem(int index) => throw new NotImplementedException("List_get");
  public override int doh_setitem(int index, Doh value) => throw new NotImplementedException("List_set");
  public override int doh_delitem(int index) => throw new NotImplementedException("List_remove");
  public override int doh_insitem(int index, Doh value) => throw new NotImplementedException("List_insert");
}

public static partial class list_c {
  public static Doh NewList() => throw new NotImplementedException("DohNewList");
  // A null `cmp` selects Cmp, as a NULL pointer does in C.
  public static void SortList(Doh lo, Comparison<Doh> cmp) => throw new NotImplementedException("DohSortList");
}
