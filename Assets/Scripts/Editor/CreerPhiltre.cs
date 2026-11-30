using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// KAN-51 / KAN-52 : crée le philtre d'oubli en un clic.
// - fiche recette Assets/Data/Recettes/rec_philtre_d_oubli (Belladone + Champignon pourpre, niveau 5)
// - ajoute le composant Endormissement au prefab StockManager et y relie le philtre
// - ajoute le philtre au Grimoire de la scène ouverte (ouvre la scène Cuisine avant)
// Menu : 3Witches > Créer le philtre d'oubli
public static class CreerPhiltre
{
    const string CheminPhiltre = "Assets/Data/Recettes/rec_philtre_d_oubli.asset";
    const string CheminPrefab = "Assets/Prefabs/StockManager.prefab";

    [MenuItem("3Witches/Créer le philtre d'oubli")]
    public static void Creer()
    {
        // 1) La fiche recette
        var philtre = AssetDatabase.LoadAssetAtPath<RecetteData>(CheminPhiltre);
        if (philtre == null)
        {
            philtre = ScriptableObject.CreateInstance<RecetteData>();
            AssetDatabase.CreateAsset(philtre, CheminPhiltre);
        }
        philtre.id = "REC09";
        philtre.nom = "Philtre d'oubli";
        philtre.categorie = CategorieRecette.Potion;
        philtre.ingredients = new List<IngredientData>
        {
            AssetDatabase.LoadAssetAtPath<IngredientData>("Assets/Data/Ingredients/ingr_belladone.asset"),
            AssetDatabase.LoadAssetAtPath<IngredientData>("Assets/Data/Ingredients/ingr_champignon_pourpre.asset"),
        };
        philtre.tempsPreparation = 15;
        philtre.prixVente = 0;           // ne se vend pas
        philtre.niveauDeblocage = 5;     // en même temps que l'empoisonnement
        philtre.ingredientPoison = null;
        EditorUtility.SetDirty(philtre);
        AssetDatabase.SaveAssets();

        // 2) Le composant Endormissement sur le prefab StockManager
        string messagePrefab;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) != null)
        {
            GameObject racine = PrefabUtility.LoadPrefabContents(CheminPrefab);
            var endormissement = racine.GetComponent<Endormissement>();
            if (endormissement == null) endormissement = racine.AddComponent<Endormissement>();
            endormissement.philtre = philtre;
            PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
            PrefabUtility.UnloadPrefabContents(racine);
            messagePrefab = "Prefab StockManager : composant Endormissement ajouté et relié.";
        }
        else messagePrefab = "Prefab StockManager introuvable : ajoute Endormissement à la main.";

        // 3) Le grimoire de la scène ouverte
        string messageGrimoire = "Aucun Grimoire dans la scène ouverte : ouvre la scène Cuisine et relance ce menu.";
        var grimoire = Object.FindFirstObjectByType<Grimoire>();
        if (grimoire != null)
        {
            if (!grimoire.recettes.Contains(philtre))
            {
                Undo.RecordObject(grimoire, "Ajouter le philtre au grimoire");
                grimoire.recettes.Add(philtre);
                EditorUtility.SetDirty(grimoire);
                EditorSceneManager.MarkSceneDirty(grimoire.gameObject.scene);
            }
            messageGrimoire = "Philtre ajouté au Grimoire (onglet Potions). Pense à Ctrl+S.";
        }

        EditorUtility.DisplayDialog("3Witches",
            $"Philtre d'oubli créé : {CheminPhiltre}\n\n{messagePrefab}\n{messageGrimoire}", "OK");
    }
}
