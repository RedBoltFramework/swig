global using static Swig.contract_cxx;

namespace Swig;

/* -----------------------------------------------------------------------------
 * This file is part of SWIG, which is licensed as a whole under version 3
 * (or any later version) of the GNU General Public License. Some additional
 * terms also apply to certain portions of SWIG. The full details of the SWIG
 * license and copyrights can be found in the LICENSE and COPYRIGHT files
 * included with the SWIG source code as distributed by the SWIG developers
 * and at https://www.swig.org/legal.html.
 *
 * contract.cxx
 *
 * Support for Wrap by Contract in SWIG.
 * ----------------------------------------------------------------------------- */

public static partial class contract_cxx {

  /* Contract structure.  This holds rules about the different kinds of contract sections
     and their combination rules */

  private struct Contract {
    public string section;
    public string combiner;
  }

  /* Contract rules.  This table defines what contract sections are recognized as well as
     how contracts are to combined via inheritance */

  private static Contract[] Rules = {
    new Contract { section = "require:", combiner = "&&" },
    new Contract { section = "ensure:", combiner = "||" },
    new Contract { section = null, combiner = null },
  };

  /* ----------------------------------------------------------------------------
   * class Contracts:
   *
   * This class defines the functions that need to be used in
   *         "wrap by contract" module.
   * ------------------------------------------------------------------------- */

  public class Contracts : Dispatcher {
    private String make_expression(String s) {
      String str_assert, expr = null;
      List list_assert;

      str_assert = NewString(s);
      /* Omit all useless characters and split by ; */
      Replaceall(str_assert, "\n", "");
      Replaceall(str_assert, "{", "");
      Replaceall(str_assert, "}", "");
      Replace(str_assert, " ", "", DOH_REPLACE_ANY | DOH_REPLACE_NOQUOTE);
      Replace(str_assert, "\t", "", DOH_REPLACE_ANY | DOH_REPLACE_NOQUOTE);

      list_assert = Split(str_assert, ';', -1);
      Delete(str_assert);

      /* build up new assertion */
      str_assert = NewString("");
      Iterator ei;

      for (ei = First(list_assert); ei.item != null; ei = Next(ei)) {
        expr = ei.item;
        if (Len(expr) != 0) {
          if (Len(str_assert) != 0)
            Append(str_assert, "&&");
          Printf(str_assert, "(%s)", expr);
        }
      }
      Delete(list_assert);
      return str_assert;
    }

    private void substitute_parms(String s, ParmList p, int method, String name) {
      int len = ParmList_len(p);
      int position;

      /* The names are replaced by position first, $0 for self, so that a replacement is not replaced too.  For example:
           int f(int x, int arg1, int *result);
         'x' becomes 'arg1' and the function's name 'f' becomes 'result', neither of which is then replaced again.  A member
         with the name of a parameter or of the function, such as the 'n' in 'p->n', is left alone. */
      if (method != 0)
        Replaceid(s, "$self", "$0");
      ParmList_replace_expression_names_positional(s, p, null);
      Swig_replace_expression_identifier(s, name, Swig_cresult_name());
      for (position = method != 0 ? 0 : 1; position <= len; position++) {
        String dollar = NewStringf("$%d", position);
        String argname = NewStringf("arg%d", position + method);
        Replace(s, dollar, argname, DOH_REPLACE_NUMBER_END);
        Delete(argname);
        Delete(dollar);
      }
    }

    public Hash ContractSplit(Node n) {

      String contract = Getattr(n, "feature:contract");
      Hash result;
      if (contract == null)
        return null;

      result = NewHash();
      String current_section = NewString("");
      string current_section_name = Rules[0].section;
      List l = SplitLines(contract);

      Iterator i;
      for (i = First(l); i.item != null; i = Next(i)) {
        int found = 0;
        if (Strchr(i.item, '{') >= 0)
          continue;
        if (Strchr(i.item, '}') >= 0)
          continue;
        for (int j = 0; Rules[j].section != null; j++) {
          if (Strstr(i.item, Rules[j].section) >= 0) {
            if (Len(current_section) != 0) {
              Setattr(result, current_section_name, current_section);
              current_section = Getattr(result, Rules[j].section);
              if (current_section == null)
                current_section = NewString("");
            }
            current_section_name = Rules[j].section;
            found = 1;
            break;
          }
        }
        if (found == 0)
          Append(current_section, i.item);
      }
      if (Len(current_section) != 0)
        Setattr(result, current_section_name, current_section);
      return result;
    }

    /* This function looks in base classes and collects contracts found */
    private static void inherit_contracts(Node c, Node n, Hash contracts, Hash messages) {

      Node b, temp;
      String name, type, local_decl, base_decl;
      List bases;
      int found = 0;

      bases = Getattr(c, "bases");
      if (bases == null)
        return;

      name = Getattr(n, "name");
      type = Getattr(n, "type");
      local_decl = Getattr(n, "decl");
      if (local_decl != null) {
        local_decl = SwigType_typedef_resolve_all(local_decl);
      } else {
        return;
      }
      /* Width first search */
      for (int i = 0; i < Len(bases); i++) {
        b = Getitem(bases, i);
        temp = firstChild(b);
        while (temp != null) {
          base_decl = Getattr(temp, "decl");
          if (base_decl != null) {
            base_decl = SwigType_typedef_resolve_all(base_decl);
            if ((checkAttribute(temp, "storage", "virtual")) && (checkAttribute(temp, "name", name)) && (checkAttribute(temp, "type", type)) &&
                (Strcmp(local_decl, base_decl) == 0)) {
              /* Yes, match found. */
              Hash icontracts = Getattr(temp, "contract:rules");
              Hash imessages = Getattr(temp, "contract:messages");
              found = 1;
              if (icontracts != null && imessages != null) {
                /* Add inherited contracts and messages to the contract rules above */
                int j = 0;
                for (j = 0; Rules[j].section != null; j++) {
                  String t = Getattr(contracts, Rules[j].section);
                  String s = Getattr(icontracts, Rules[j].section);
                  if (s != null) {
                    if (t != null) {
                      Insert(t, 0, "(");
                      Printf(t, ") %s (%s)", Rules[j].combiner, s);
                      String m = Getattr(messages, Rules[j].section);
                      Printf(m, " %s [%s from %s]", Rules[j].combiner, Getattr(imessages, Rules[j].section), Getattr(b, "name"));
                    } else {
                      Setattr(contracts, Rules[j].section, NewString(s));
                      Setattr(messages, Rules[j].section, NewStringf("[%s from %s]", Getattr(imessages, Rules[j].section), Getattr(b, "name")));
                    }
                  }
                }
              }
            }
            Delete(base_decl);
          }
          temp = nextSibling(temp);
        }
      }
      Delete(local_decl);
      if (found == 0) {
        for (int j = 0; j < Len(bases); j++) {
          b = Getitem(bases, j);
          inherit_contracts(b, n, contracts, messages);
        }
      }
    }

    public int emit_contract(Node n, int method) {
      Hash contracts;
      Hash messages;
      String c;

      ParmList cparms;

      if (Getattr(n, "feature:contract") == null)
        return SWIG_ERROR;

      /* Get contract parameters */
      cparms = Getmeta(Getattr(n, "feature:contract"), "parms");

      /*  Split contract into preassert & postassert */
      contracts = ContractSplit(n);
      if (contracts == null)
        return SWIG_ERROR;

      /* This messages hash is used to hold the error messages that will be displayed on
         failed contract. */

      messages = NewHash();

      /* Take the different contract expressions and clean them up a bit */
      Iterator i;
      for (i = First(contracts); i.item != null; i = Next(i)) {
        String e = make_expression(i.item);
        substitute_parms(e, cparms, method, Getattr(n, "name"));
        Setattr(contracts, i.key, e);

        /* Make a string containing error messages */
        Setattr(messages, i.key, NewString(e));
      }

      /* If we're in a class. We need to inherit other assertions. */
      if (InClass != 0) {
        inherit_contracts(CurrentClass, n, contracts, messages);
      }

      /* Save information */
      Setattr(n, "contract:rules", contracts);
      Setattr(n, "contract:messages", messages);

      /* Okay.  Generate the contract runtime code. */

      if ((c = Getattr(contracts, "require:")) != null) {
        Setattr(n, "contract:preassert", NewStringf("SWIG_contract_assert(%s, \"Contract violation: require: %s\");\n", c, Getattr(messages, "require:")));
      }
      if ((c = Getattr(contracts, "ensure:")) != null) {
        Setattr(n, "contract:postassert", NewStringf("SWIG_contract_assert(%s, \"Contract violation: ensure: %s\");\n", c, Getattr(messages, "ensure:")));
      }
      return SWIG_OK;
    }

    public override int cDeclaration(Node n) {
      int ret = SWIG_OK;
      String decl = Getattr(n, "decl");

      /* Not a function.  Don't even bother with it (for now) */
      if (!SwigType_isfunction(decl))
        return SWIG_OK;

      if (Getattr(n, "feature:contract") != null)
        ret = emit_contract(n, InClass != 0 && !Swig_storage_isstatic(n) ? 1 : 0);
      return ret;
    }

    public override int constructorDeclaration(Node n) {
      int ret = SWIG_OK;
      if (Getattr(n, "feature:contract") != null)
        ret = emit_contract(n, 0);
      return ret;
    }

    public override int externDeclaration(Node n) {
      return emit_children(n);
    }

    public override int extendDirective(Node n) {
      return emit_children(n);
    }

    public override int importDirective(Node n) {
      return emit_children(n);
    }

    public override int includeDirective(Node n) {
      return emit_children(n);
    }

    public override int namespaceDeclaration(Node n) {
      return emit_children(n);
    }

    public override int classDeclaration(Node n) {
      int ret = SWIG_OK;
      int oldInClass = InClass;
      Node oldClass = CurrentClass;
      InClass = 1;
      CurrentClass = n;
      emit_children(n);
      InClass = oldInClass;
      CurrentClass = oldClass;
      return ret;
    }

    public override int top(Node n) {
      emit_children(n);
      return SWIG_OK;
    }
  }

  private static int Contract_Mode = 0; /* contract option */
  private static int InClass = 0;       /* Parsing C++ or not */
  private static Node CurrentClass = null;

  /* Set the contract mode, default is 0 (not open) */
  /* Normally set in main.cxx, when get the "-contracts" option */
  public static void Swig_contract_mode_set(int flag) {
    Contract_Mode = flag;
  }

  /* Get the contract mode */
  public static bool Swig_contract_mode_get() {
    return Contract_Mode != 0;
  }

  /* Apply contracts */
  public static void Swig_contracts(Node n) {

    Contracts a = new Contracts();
    a.top(n);
  }
}
