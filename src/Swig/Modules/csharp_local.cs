using System.Collections.Generic;
using System.Text;

namespace Swig;

// Local extension: the attribute kind of the typemap csclassmodifiers. PORTING.md has the rules.
// kind="value": the proxy is a blittable struct with the fields of the C++ class.
// kind="handle": the proxy is a struct with one pointer. It has a copy of each base method, because a struct has no base.
public partial class CSHARP {
  private bool has_class_kinds;                         // The input has a csclassmodifiers typemap with the attribute kind
  private string class_kind;                            // The kind of the current class, or null
  private List<(string name, string code)> class_methods;  // The methods of the current handle class
  private readonly Dictionary<Node, List<(string name, string code)>> handle_methods = new(ReferenceEqualityComparer.Instance);
  private String layout_native_code;   // One row for each value class: the size and the offsets in C++
  private String layout_managed_code;  // One check for each value class

  // All processes of -jobs use this before the generation. At that time a typemap lookup does not give the kind.
  public static bool hasClassKinds(Node n) {
    if (Equal(nodeType(n), "typemap") && Equal(Getattr(n, "method"), "csclassmodifiers")) {
      for (Parm p = Getattr(n, "kwargs"); p != null; p = nextSibling(p)) {
        if (Equal(Getattr(p, "name"), "kind"))
          return true;
      }
    }
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      if (hasClassKinds(c))
        return true;
    }
    return false;
  }

  private string classKind(Node n) {
    if (!has_class_kinds || !proxy_flag)
      return null;
    Node attributes = NewHash();
    typemapLookup(n, "csclassmodifiers", Getattr(n, "name"), WARN_NONE, attributes);
    String kind = Getattr(attributes, "tmap:csclassmodifiers:kind");
    return kind != null ? Char(kind) : null;
  }

  // The base class that emitProxyClassDefAndCPPCasts() uses
  private Node proxyBase(Node n) {
    for (Iterator i = First(Getattr(n, "bases")); i.item != null; i = Next(i)) {
      if (!GetFlag(i.item, "feature:ignore") && !GetFlag(i.item, "feature:interface") && getProxyName(Getattr(i.item, "name")) != null)
        return i.item;
    }
    return null;
  }

  private void beginLocalClass(Node n) {
    class_kind = classKind(n);
    class_methods = null;
    if (class_kind == "handle")
      handle_methods[n] = class_methods = new();
    else if (class_kind != null && class_kind != "value")
      Swig_error(Getfile(n), Getline(n), "Unknown kind '%s' in the csclassmodifiers typemap for %s.\n", class_kind, SwigType_namestr(Getattr(n, "name")));
    else if (class_kind == "value" && cparse_cplusplus == 0)
      Swig_error(Getfile(n), Getline(n), "The value class %s needs the option -c++.\n", proxy_class_name);
  }

  private void endLocalClass(Node n) {
    if (class_kind == "value")
      emitValueClass(n);
    else if (class_kind == "handle")
      emitHandleClass(n);
  }

  // A value class has no accessor for a field. A variable from %extend is not a field.
  private bool isValueField(Node n) {
    return class_kind == "value" && Extend == 0 && SmartPointer == 0;
  }

  private static List<Node> valueFields(Node n) {
    List<Node> fields = new();
    bool is_public = !Equal(Getattr(n, "kind"), "class");
    for (Node c = firstChild(n); c != null; c = nextSibling(c)) {
      if (Equal(nodeType(c), "access"))
        is_public = Equal(Getattr(c, "kind"), "public");
      else if (is_public && Equal(nodeType(c), "cdecl") && Equal(Getattr(c, "kind"), "variable") && !Swig_storage_isstatic(c) && !GetFlag(c, "feature:ignore") &&
               Getattr(c, "sym:name") != null)
        fields.Add(c);
    }
    return fields;
  }

  // Returns the text of the typemap csfield, for example "int".
  private string fieldType(Node n, Node field) {
    SwigType type = Copy(Getattr(field, "type"));
    SwigType_push(type, Getattr(field, "decl"));
    Parm parm = NewParm(type, Getattr(field, "name"), field);
    String tm = Swig_typemap_lookup("csfield", parm, "", null);
    if (tm == null) {
      Swig_error(Getfile(field), Getline(field), "No csfield typemap defined for %s in the value class %s.\n", SwigType_str(type, Getattr(field, "name")), SwigType_namestr(Getattr(n, "name")));
      return "";
    }
    substituteClassname(type, tm);
    return Char(tm);
  }

  private void emitValueClass(Node n) {
    string classname = Char(SwigType_namestr(Getattr(n, "name")));
    string proxyname = Char(getProxyName(Getattr(n, "name")));
    StringBuilder fields = new(), refs = new(), native = new(), managed = new();
    HashSet<string> names = new();
    string path = "";
    for (Node c = n; c != null; path += "Base.") {
      foreach (Node field in valueFields(c)) {
        string name = Char(Getattr(field, "sym:name"));
        if (Getattr(field, "bitfield") != null)
          Swig_error(Getfile(field), Getline(field), "The value class %s cannot have the bitfield %s.\n", classname, name);
        if (!names.Add(name))  // A field of a derived class hides it.
          continue;
        native.Append($", offsetof({classname}, {Char(Getattr(field, "name"))})");
        managed.Append($", (byte*)&value.{path}{name} - start");
        if (c == n)
          fields.Append(have_docstring(field) ? Char(docstring(field, tab2)) : "").Append($"  public {fieldType(n, field)} {name};\n");
        else
          refs.Append($"  [System.Diagnostics.CodeAnalysis.UnscopedRef] public ref {fieldType(n, field)} {name} => ref Base.{name};\n");
      }
      List bases = Getattr(c, "bases");
      if (Len(bases) == 0)
        break;
      Node @base = proxyBase(c);
      if (Len(bases) > 1 || @base == null || classKind(@base) != "value") {
        if (c == n)
          Swig_error(Getfile(n), Getline(n), "The value class %s must have only one base class, which must be a value class.\n", classname);
        break;
      }
      if (c == n)
        fields.Insert(0, $"  public {Char(getProxyName(Getattr(@base, "name")))} Base;\n");
      c = @base;
    }
    Insert(proxy_class_code, 0, $"{fields}{refs}\n");

    String init_name = Swig_name_member(getNSpace(), getClassPrefix(), "Init");
    String wname = Swig_name_wrapper(init_name);
    Printv(imclass_cppcasts_code, "\n  [global::System.Runtime.InteropServices.DllImport(\"", dllimport, "\", EntryPoint=\"", wname, "\")]\n", NIL);
    Printf(imclass_cppcasts_code, "  public static extern unsafe void %s(void* jarg1);\n", init_name);
    Printv(upcasts_code, "SWIGEXPORT void SWIGSTDCALL ", wname, "(void *jarg1) {\n    new (jarg1) ", classname, "{};\n}\n\n", NIL);

    // shortcut: a class name with a comma is not a valid argument of the macro offsetof, use a typedef when a template needs it
    Append(layout_native_code, $"    sizeof({classname}){native},\n");
    Append(layout_managed_code, $"    {{ {proxyname} value = default; byte* start = (byte*)&value; CheckLayout(ref native, \"{proxyname}\", sizeof({proxyname}){managed}); }}\n");
  }

  private void emitHandleClass(Node n) {
    StringBuilder conversions = new(), methods = new();
    HashSet<string> names = new();
    foreach (var (name, _) in class_methods)
      names.Add(name);
    for (Node c = proxyBase(n); c != null; c = proxyBase(c)) {
      if (!handle_methods.TryGetValue(c, out var base_methods)) {
        Swig_error(Getfile(n), Getline(n), "The base class %s of the handle class %s must be a handle class of this module.\n", SwigType_namestr(Getattr(c, "name")),
                   SwigType_namestr(Getattr(n, "name")));
        break;
      }
      String tm = Copy(typemapLookup(n, "csbaseconv", Getattr(n, "name"), WARN_NONE));
      Replaceall(tm, "$csbaseclassname", getProxyName(Getattr(c, "name")));
      conversions.Append(Char(tm));
      foreach (var (name, code) in base_methods) {
        if (!names.Contains(name))
          methods.Append(code);
      }
      foreach (var (name, _) in base_methods)
        names.Add(name);
    }
    Insert(proxy_class_code, 0, conversions.ToString());
    Append(proxy_class_code, methods.ToString());
  }

  private void addClassMethod(String name, String comment, String code) {
    if (class_methods == null || SmartPointer != 0)
      return;
    String text = NewStringf("%s%s", comment, code);
    Replaceall(text, "$csclazzname", Swig_name_member(getNSpace(), getClassPrefix(), ""));  // The copy still calls the function of this class.
    class_methods.Add((Char(name), Char(text)));
  }

  // The native table of all value classes, and the function of the module class that compares it with the C# structs
  private void emitLayout() {
    if (Len(layout_native_code) == 0)
      return;
    String name = NewStringf("%s_Layout", module_class_name);
    String wname = Swig_name_wrapper(name);
    Printf(f_header, "#include <cstddef>\n#include <new>\n");
    Printv(upcasts_code, "SWIGEXPORT const void * SWIGSTDCALL ", wname, "() {\n  static const std::ptrdiff_t table[] = {\n", layout_native_code, "  };\n  return table;\n}\n\n", NIL);
    Printv(imclass_cppcasts_code, "\n  [global::System.Runtime.InteropServices.DllImport(\"", dllimport, "\", EntryPoint=\"", wname, "\")]\n", NIL);
    Printf(imclass_cppcasts_code, "  public static extern unsafe void* %s();\n", name);
    Printv(module_class_code, "  /// <summary>Compares the size and the field offsets of each struct with the native library.</summary>\n",
           "  public static unsafe void VerifyLayout() {\n    nint* native = (nint*)", imclass_name, ".", name, "();\n", layout_managed_code, "  }\n\n", NIL);
    Append(module_class_code, """
  private static unsafe void CheckLayout(ref nint* native, string type, params long[] managed) {
    for (int i = 0; i < managed.Length; i++, native++) {
      if (*native != managed[i])
        throw new global::System.InvalidOperationException(type + ": " + (i == 0 ? "the size" : "the offset of field " + (i - 1)) + " is " + managed[i] + ", but C++ has " + *native + ".");
    }
  }


""");
  }
}
