using System.Collections.Generic;
using UnityEngine;

// KAN-50 : les ingrédients s'améliorent avec les niveaux.
// Niveaux 1-2 : ordinaires, 3-5 : de qualité, 6-8 : extra.
// Un ingrédient garde la qualité de sa fiche (champ « qualite » de Sarah) si elle est meilleure.
// Plus la qualité est haute, plus la préparation se vend cher (+25 % par cran)
// et plus l'ingrédient coûte cher à la boutique (+50 % par cran, à utiliser par la boutique de Sarah).
public static class QualiteIngredients
{
    public static int QualiteDuNiveau(int niveau)
    {
        if (niveau >= 6) return 3;
        if (niveau >= 3) return 2;
        return 1;
    }

    public static int Qualite(IngredientData ingredient, int niveau)
    {
        int deBase = ingredient != null ? ingredient.qualite : 1;
        return Mathf.Clamp(Mathf.Max(deBase, QualiteDuNiveau(niveau)), 1, 3);
    }

    public static string NomQualite(int qualite)
    {
        if (qualite >= 3) return "extra";
        if (qualite == 2) return "de qualité";
        return "ordinaires";
    }

    // Multiplicateur du prix de vente selon la qualité moyenne des ingrédients utilisés
    public static float Bonus(List<IngredientData> contenu, int niveau)
    {
        if (contenu == null || contenu.Count == 0) return 1f;
        float total = 0f;
        foreach (var ingredient in contenu) total += Qualite(ingredient, niveau);
        float moyenne = total / contenu.Count;
        return 1f + 0.25f * (moyenne - 1f);
    }

    public static int PrixDeVente(int prix, List<IngredientData> contenu, int niveau) =>
        Mathf.RoundToInt(prix * Bonus(contenu, niveau));

    // Pour la boutique : un ingrédient de meilleure qualité coûte plus cher
    public static int PrixAchat(IngredientData ingredient, int niveau)
    {
        if (ingredient == null) return 0;
        int q = Qualite(ingredient, niveau);
        return Mathf.CeilToInt(ingredient.prixAchat * (1f + 0.5f * (q - 1)));
    }
}
