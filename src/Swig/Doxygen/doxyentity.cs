using System.Collections.Generic;

namespace Swig;

/*
 * Structure to represent a doxygen comment entry
 */
public class DoxygenEntity {
  public string typeOfEntity;
  public string data = "";
  public bool isLeaf;
  public List<DoxygenEntity> entityList = new();

  public DoxygenEntity(string typeEnt) {
    typeOfEntity = typeEnt;
    isLeaf = true;
  }

  /* Basic node for commands that have
   * only 1 item after them
   * example: \b word
   * OR holding a std::string
   */
  public DoxygenEntity(string typeEnt, string param1) {
    typeOfEntity = typeEnt;
    data = param1;
    isLeaf = true;
  }

  /* Nonterminal node
   * contains
   */
  public DoxygenEntity(string typeEnt, List<DoxygenEntity> entList) {
    typeOfEntity = typeEnt;
    isLeaf = false;
    entityList = new List<DoxygenEntity>(entList);  // The element objects are shared. No element is in two lists.
  }

  public void printEntity(int level) {

    int thisLevel = level;

    if (isLeaf) {
      for (int i = 0; i < thisLevel; i++) {
        Printf(stdout, "\t");
      }

      Printf(stdout, "Node Leaf Command: '%s',  ", typeOfEntity);

      if (data.Length != 0) {
        Printf(stdout, "Node Data: '%s'", data);
      }
      Printf(stdout, "\n");

    } else {

      for (int i = 0; i < thisLevel; i++) {
        Printf(stdout, "\t");
      }

      Printf(stdout, "Node Command: '%s'\n", typeOfEntity);

      thisLevel++;

      foreach (DoxygenEntity p in entityList) {
        p.printEntity(thisLevel);
      }
    }
  }
}
