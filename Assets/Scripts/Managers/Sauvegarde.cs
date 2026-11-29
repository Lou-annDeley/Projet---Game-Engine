using System.Collections.Generic;
using System.Text;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// KAN-47 : sauvegarde de la progression avec PlayerPrefs (fonctionne aussi dans le navigateur, en WebGL).
// Ce qui est gardé : niveau max débloqué, étoiles de chaque niveau, démo déjà faite, argent, stock.
// Sauvegarde automatique à la fin de chaque niveau (et quand on rejoue un niveau).
// Pour repartir de zéro : menu 3Witches > Effacer la sauvegarde (ou Sauvegarde.Effacer() depuis un bouton).
public static class Sauvegarde
{
    const string Prefixe = "3W_";
    const string CleExiste = Prefixe + "existe";
    const string CleNiveauMax = Prefixe + "niveauMax";
    const string CleEtoiles = Prefixe + "etoiles";
    const string CleDemo = Prefixe + "demo";
    const string CleArgent = Prefixe + "argent";
    const string CleStock = Prefixe + "stock";

    public static bool Existe => PlayerPrefs.GetInt(CleExiste, 0) == 1;
    public static int NiveauMaxDebloque => PlayerPrefs.GetInt(CleNiveauMax, 1);
    public static bool DemoFaite => PlayerPrefs.GetInt(CleDemo, 0) == 1;

    public static int Argent(int parDefaut) => Existe ? PlayerPrefs.GetInt(CleArgent, parDefaut) : parDefaut;

    // Étoiles enregistrées sous la forme "1:3;2:2;3:1"
    public static Dictionary<int, int> Etoiles()
    {
        var resultat = new Dictionary<int, int>();
        foreach (var paire in Lire(CleEtoiles))
            if (int.TryParse(paire.Key, out int niveau) && int.TryParse(paire.Value, out int etoiles))
                resultat[niveau] = etoiles;
        return resultat;
    }

    // Stock enregistré sous la forme "ING01:9;ING02:5" (par id d'ingrédient)
    public static bool QuantiteStock(IngredientData ingredient, out int quantite)
    {
        quantite = 0;
        if (!Existe || ingredient == null) return false;
        return Lire(CleStock).TryGetValue(ingredient.id, out string texte) && int.TryParse(texte, out quantite);
    }

    public static void Sauver(GameManager gm)
    {
        if (gm == null) return;

        PlayerPrefs.SetInt(CleExiste, 1);
        PlayerPrefs.SetInt(CleNiveauMax, gm.NiveauMaxDebloque);
        PlayerPrefs.SetInt(CleDemo, gm.DemoDejaFaite ? 1 : 0);

        var etoiles = new StringBuilder();
        foreach (var paire in gm.EtoilesParNiveau) etoiles.Append(paire.Key).Append(':').Append(paire.Value).Append(';');
        PlayerPrefs.SetString(CleEtoiles, etoiles.ToString());

        if (ArgentManager.Instance != null) PlayerPrefs.SetInt(CleArgent, ArgentManager.Instance.Pieces);

        if (StockManager.Instance != null)
        {
            var stock = new StringBuilder();
            foreach (var ing in StockManager.Instance.ingredients)
                if (ing != null) stock.Append(ing.id).Append(':').Append(StockManager.Instance.Quantite(ing)).Append(';');
            PlayerPrefs.SetString(CleStock, stock.ToString());
        }

        PlayerPrefs.Save();
        Debug.Log($"[Sauvegarde] Partie sauvegardée (niveau max {gm.NiveauMaxDebloque})");
    }

    public static void Effacer()
    {
        foreach (string cle in new[] { CleExiste, CleNiveauMax, CleEtoiles, CleDemo, CleArgent, CleStock })
            PlayerPrefs.DeleteKey(cle);
        PlayerPrefs.Save();
        Debug.Log("[Sauvegarde] Sauvegarde effacée : la prochaine partie repart de zéro.");
    }

    static Dictionary<string, string> Lire(string cle)
    {
        var resultat = new Dictionary<string, string>();
        foreach (string morceau in PlayerPrefs.GetString(cle, "").Split(';'))
        {
            int deuxPoints = morceau.IndexOf(':');
            if (deuxPoints > 0) resultat[morceau.Substring(0, deuxPoints)] = morceau.Substring(deuxPoints + 1);
        }
        return resultat;
    }

#if UNITY_EDITOR
    [MenuItem("3Witches/Effacer la sauvegarde")]
    static void EffacerDepuisMenu()
    {
        Effacer();
        EditorUtility.DisplayDialog("3Witches", "Sauvegarde effacée : la prochaine partie repart du niveau 1, avec le budget et le stock de départ.", "OK");
    }
#endif
}
