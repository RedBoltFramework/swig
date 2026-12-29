global using static Swig.naming_c;

namespace Swig;

public static partial class naming_c {
  public static void Swig_name_register(Doh method, Doh format) => throw new NotImplementedException("Swig_name_register");
  public static void Swig_name_unregister(Doh method) => throw new NotImplementedException("Swig_name_unregister");
  public static String Swig_name_mangle_type(SwigType s) => throw new NotImplementedException("Swig_name_mangle_type");
  public static String Swig_name_type(Doh tname) => throw new NotImplementedException("Swig_name_type");
  public static String Swig_name_mangle_string(String s) {
  Doh result = NewStringEmpty();
  int space = 0;
  int state = 0;
  int pc, cb;

  string src = Char(s);
  pc = cb = 0;
  while (At(src, pc) != '\0') {
    char c = At(src, pc);
    if (isalnum(c) || (c == '_')) {
      state = 1;
      if (space != 0 && (space == state)) {
        Append(result, "_SS_");
      }
      space = 0;
      Printf(result, "%c", (int)c);

    } else {
      if (isspace(c)) {
        space = state;
        ++pc;
        continue;
      } else {
        state = 3;
        space = 0;
      }
      switch (c) {
      case '.':
        if ((cb != pc) && (At(src, pc - 1) == 'p')) {
          Append(result, "_");
          ++pc;
          continue;
        } else {
          c = 'f';
        }
        break;
      case ':':
        if (At(src, pc + 1) == ':') {
          Append(result, "_");
          ++pc;
          ++pc;
          continue;
        }
        break;
      case '*':
        c = 'm';
        break;
      case '&':
        c = 'A';
        break;
      case '<':
        c = 'l';
        break;
      case '>':
        c = 'g';
        break;
      case '=':
        c = 'e';
        break;
      case ',':
        c = 'c';
        break;
      case '(':
        c = 'p';
        break;
      case ')':
        c = 'P';
        break;
      case '[':
        c = 'b';
        break;
      case ']':
        c = 'B';
        break;
      case '^':
        c = 'x';
        break;
      case '|':
        c = 'o';
        break;
      case '~':
        c = 'n';
        break;
      case '!':
        c = 'N';
        break;
      case '%':
        c = 'M';
        break;
      case '?':
        c = 'q';
        break;
      case '+':
        c = 'a';
        break;
      case '-':
        c = 's';
        break;
      case '/':
        c = 'd';
        break;
      default:
        break;
      }
      if (isalpha(c)) {
        Printf(result, "_S%c_", (int)c);
      } else {
        Printf(result, "_S%02X_", (int)(sbyte)c);
      }
    }
    ++pc;
  }
  return result;
}
  public static String Swig_name_wrapper(Doh fname) => throw new NotImplementedException("Swig_name_wrapper");
  public static String Swig_name_member(Doh nspace, Doh classname, Doh membername) => throw new NotImplementedException("Swig_name_member");
  public static String Swig_name_get(Doh nspace, Doh vname) => throw new NotImplementedException("Swig_name_get");
  public static String Swig_name_set(Doh nspace, Doh vname) => throw new NotImplementedException("Swig_name_set");
  public static String Swig_name_construct(Doh nspace, Doh classname) => throw new NotImplementedException("Swig_name_construct");
  public static String Swig_name_copyconstructor(Doh nspace, Doh classname) => throw new NotImplementedException("Swig_name_copyconstructor");
  public static String Swig_name_destroy(Doh nspace, Doh classname) => throw new NotImplementedException("Swig_name_destroy");
  public static String Swig_name_disown(Doh nspace, Doh classname) => throw new NotImplementedException("Swig_name_disown");
  public static void Swig_name_object_set(Hash namehash, String name, SwigType decl, Doh @object) => throw new NotImplementedException("Swig_name_object_set");
  public static Doh Swig_name_object_get(Hash namehash, String prefix, String name, SwigType decl) => throw new NotImplementedException("Swig_name_object_get");
  public static SwigType Swig_name_constrained_decl(SwigType decl, Node constraint, ParmList templateparms) => throw new NotImplementedException("Swig_name_constrained_decl");
  public static void Swig_name_object_inherit(Hash namehash, String @base, String derived) => throw new NotImplementedException("Swig_name_object_inherit");
  public static void Swig_features_get(Hash features, String prefix, String name, SwigType decl, Node node) => throw new NotImplementedException("Swig_features_get");
  public static void Swig_feature_set(Hash features, Doh name, SwigType decl, Doh featurename, Doh value, Hash featureattribs) => throw new NotImplementedException("Swig_feature_set");
  public static bool Swig_need_redefined_warn(Node a, Node b, int InClass) => throw new NotImplementedException("Swig_need_redefined_warn");
  public static bool Swig_need_protected(Node n) => throw new NotImplementedException("Swig_need_protected");
  public static void Swig_name_namewarn_add(String prefix, String name, SwigType decl, Hash namewrn) => throw new NotImplementedException("Swig_name_namewarn_add");
  public static String Swig_name_warning(Node n, String prefix, String name, SwigType decl) => throw new NotImplementedException("Swig_name_warning");
  public static void Swig_name_rename_add(String prefix, String name, SwigType decl, Hash newname, ParmList declaratorparms) => throw new NotImplementedException("Swig_name_rename_add");
  public static String Swig_name_make(Node n, String prefix, Doh cname, SwigType decl, String oldname) => throw new NotImplementedException("Swig_name_make");
  public static void Swig_name_inherit(String @base, String derived) => throw new NotImplementedException("Swig_name_inherit");
  public static void Swig_inherit_base_symbols(List bases) => throw new NotImplementedException("Swig_inherit_base_symbols");
  public static List Swig_make_inherit_list(String clsname, List names, String Namespaceprefix) => throw new NotImplementedException("Swig_make_inherit_list");
  public static String Swig_name_str(Node n) => throw new NotImplementedException("Swig_name_str");
  public static String Swig_name_decl(Node n) => throw new NotImplementedException("Swig_name_decl");
  public static String Swig_name_fulldecl(Node n) => throw new NotImplementedException("Swig_name_fulldecl");
  public static String Swig_name_extern_decl(Node n, SwigType type) => throw new NotImplementedException("Swig_name_extern_decl");
}
