using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Outil d'éditeur (KAN-23) : crée les 8 niveaux de la feuille « Liste des niveaux »
// et la liste qui les relie à la carte. Les recettes sont celles de Sarah
// (menu 3Witches > Créer les recettes de l'Excel) : on ne les recrée pas.
// Menu en haut de Unity : 3Witches > Créer les niveaux
// Relancer le menu remet les valeurs de ce tableau (équilibrage KAN-53) dans les fiches.
public static class ImportNiveaux
{
    const string DossierIngredients = "Assets/Data/Ingredients";
    const string DossierRecettes = "Assets/Data/Recettes";
    const string DossierNiveaux = "Assets/Data/Niveaux";
    public const string CheminListe = DossierNiveaux + "/liste_niveaux.asset";

    // ---------- Niveaux (feuille « Liste des niveaux ») ----------

    struct LigneNiveau
    {
        public int numero, clients, objectif, commandesMax;
        public string nom, nouveautes, particularite;
        public Difficulte difficulte;
        public float duree, patience, delai;
        public bool demo;
        public bool fantome;
        public int groupeMin, groupeMax, relous;
    }

    // Valeurs de Règles.txt (24/11) : durée et nombre de clients ; objectif = servir tous les clients.
    // Patience et délais réglés par simulation (KAN-53) : un joueur qui prépare une commande en
    // 20 à 25 s sert tout le monde ; un joueur deux fois plus lent perd des clients dès le niveau 3.
    static readonly LigneNiveau[] niveaux =
    {
        new LigneNiveau { numero = 1, nom = "Ouverture de la boutique", difficulte = Difficulte.Facile,
            clients = 3, commandesMax = 1, duree = 120, patience = 90, delai = 12, groupeMin = 1, groupeMax = 1, demo = true,
            nouveautes = "Soupe de citrouille, soupe de champignons.",
            particularite = "Une démo guidée pour apprendre les touches et le service." },
        new LigneNiveau { numero = 2, nom = "Les premiers habitués", difficulte = Difficulte.Facile,
            clients = 4, commandesMax = 2, duree = 120, patience = 85, delai = 12, groupeMin = 1, groupeMax = 1,
            nouveautes = "Soupe de carottes brumeuses, potion d'énergie. Deux commandes à la fois.",
            particularite = "Tout le monde doit repartir servi." },
        new LigneNiveau { numero = 3, nom = "Le client relou", difficulte = Difficulte.Moyen,
            clients = 5, commandesMax = 3, duree = 180, patience = 110, delai = 50, groupeMin = 2, groupeMax = 2, relous = 1,
            nouveautes = "Potion de soin. Les clients arrivent par deux. Certains ingrédients se coupent au couteau.",
            particularite = "Un client relou : pressé, il change d'avis en pleine préparation." },
        new LigneNiveau { numero = 4, nom = "Nuit agitée", difficulte = Difficulte.Moyen,
            clients = 6, commandesMax = 4, duree = 180, patience = 130, delai = 50, groupeMin = 3, groupeMax = 4, relous = 1,
            nouveautes = "Potion de sommeil. Les clients arrivent par trois ou quatre.",
            particularite = "Un seul chaudron pour tout un groupe : choisis bien l'ordre des commandes." },
        new LigneNiveau { numero = 5, nom = "La lettre du manager", difficulte = Difficulte.Difficile,
            clients = 7, commandesMax = 4, duree = 240, patience = 135, delai = 50, groupeMin = 3, groupeMax = 4, relous = 1,
            nouveautes = "Le poison se débloque, et le manager paie double les potions empoisonnées. Soupe du sorcier, élixir de chance, philtre d'oubli.",
            particularite = "Le philtre d'oubli endort un client : il attend sans perdre patience." },
        new LigneNiveau { numero = 6, nom = "Fées et fantômes", difficulte = Difficulte.Difficile,
            clients = 8, commandesMax = 4, duree = 240, patience = 165, delai = 25, groupeMin = 3, groupeMax = 4, relous = 2,
            nouveautes = "Des fées se cachent parmi les clients. Un client mort revient en fantôme.",
            particularite = "Bien servie, une fée offre de la poussière de fée : l'ingrédient secret de la potion anti-fantôme." },
        new LigneNiveau { numero = 7, nom = "La boutique hantée", difficulte = Difficulte.TresDifficile,
            clients = 9, commandesMax = 4, duree = 240, patience = 180, delai = 30, groupeMin = 3, groupeMax = 4, relous = 2, fantome = true,
            nouveautes = "Potion anti-fantôme : poussière de fée, herbe lunaire, eau de source pure.",
            particularite = "Un fantôme arrive forcément en milieu de journée. Pas chassé à la fin de la journée : niveau perdu." },
        new LigneNiveau { numero = 8, nom = "Le dernier jour", difficulte = Difficulte.TresDifficile,
            clients = 10, commandesMax = 4, duree = 240, patience = 155, delai = 25, groupeMin = 3, groupeMax = 4, relous = 2,
            nouveautes = "Toutes les recettes sont en jeu.",
            particularite = "La fin dépend du nombre de clients empoisonnés." },
    };

    [MenuItem("3Witches/Créer les niveaux")]
    public static void CreerDepuisMenu()
    {
        ListeNiveaux liste = CreerTout(out string erreur);
        if (liste == null) EditorUtility.DisplayDialog("3Witches", erreur, "OK");
        else EditorUtility.DisplayDialog("3Witches",
            liste.niveaux.Count + " niveaux et " + liste.clients.Count +
            " clients prêts.\nDossiers : Assets/Data/Niveaux et Assets/Data/Clients.", "OK");
    }

    // Crée ce qui manque et renvoie la liste des niveaux (null + message s'il manque les fiches de Sarah)
    public static ListeNiveaux CreerTout(out string erreur)
    {
        erreur = "";
        if (AssetDatabase.LoadAssetAtPath<IngredientData>(DossierIngredients + "/ingr_herbe_lunaire.asset") == null)
        {
            erreur = "Les ingrédients sont introuvables dans " + DossierIngredients + ".\n" +
                     "Fais d'abord un Pull, puis lance 3Witches > Créer les ingrédients de l'Excel.";
            return null;
        }
        if (TousLesRecettes().Count == 0)
        {
            erreur = "Les recettes sont introuvables dans " + DossierRecettes + ".\n" +
                     "Lance d'abord 3Witches > Créer les recettes de l'Excel (outil de Sarah).";
            return null;
        }

        CreerDossier("Assets", "Data");
        CreerDossier("Assets/Data", "Niveaux");
        ImportClients.Creer();

        var liste = AssetDatabase.LoadAssetAtPath<ListeNiveaux>(CheminListe);
        if (liste == null)
        {
            liste = ScriptableObject.CreateInstance<ListeNiveaux>();
            AssetDatabase.CreateAsset(liste, CheminListe);
        }

        liste.niveaux = new List<NiveauData>();
        foreach (LigneNiveau l in niveaux) liste.niveaux.Add(CreerNiveau(l));
        liste.clients = ImportClients.TousLesClients();
        liste.potionAntiFantome = CreerPotionAntiFantome();
        liste.spriteFantome = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Clients/fantome.png");   // KAN-69
        EditorUtility.SetDirty(liste);
        AssetDatabase.SaveAssets();
        return liste;
    }

    static NiveauData CreerNiveau(LigneNiveau l)
    {
        string chemin = DossierNiveaux + "/niveau_" + l.numero.ToString("00") + ".asset";
        // On met à jour la fiche si elle existe déjà (ex. Sarah a ajouté des recettes)
        var n = AssetDatabase.LoadAssetAtPath<NiveauData>(chemin);
        bool nouvelle = n == null;
        if (nouvelle) n = ScriptableObject.CreateInstance<NiveauData>();
        n.numero = l.numero;
        n.nom = l.nom;
        n.difficulte = l.difficulte;
        n.nouveautes = l.nouveautes;
        n.particularite = l.particularite;
        n.nombreClients = l.clients;
        n.objectifClients = l.objectif > 0 ? l.objectif : l.clients;   // Règles : servir tous les clients
        n.commandesMax = l.commandesMax;
        n.preparationsDAvance = l.numero <= 4 ? 2 : 3;   // 2 préparations d'avance aux niveaux 1-4, 3 ensuite
        n.dureeSecondes = l.duree;
        n.patienceSecondes = l.patience;
        n.delaiEntreClients = l.delai;
        n.avecDemo = l.demo;
        n.fantomeObligatoire = l.fantome;
        n.tailleGroupeMin = Mathf.Max(1, l.groupeMin);
        n.tailleGroupeMax = Mathf.Max(n.tailleGroupeMin, l.groupeMax);
        n.nombreRelous = l.relous;

        // Recettes de Sarah débloquées jusqu'à ce niveau (champ « niveau de déblocage » de chaque fiche)
        n.recettes = new List<RecetteData>();
        foreach (RecetteData r in TousLesRecettes())
            if (r.niveauDeblocage <= l.numero) n.recettes.Add(r);

        if (nouvelle) AssetDatabase.CreateAsset(n, chemin);
        else EditorUtility.SetDirty(n);
        return n;
    }

    // ---------- Outils ----------

    static List<RecetteData> TousLesRecettes()
    {
        var liste = new List<RecetteData>();
        foreach (string guid in AssetDatabase.FindAssets("t:RecetteData", new[] { DossierRecettes }))
        {
            var r = AssetDatabase.LoadAssetAtPath<RecetteData>(AssetDatabase.GUIDToAssetPath(guid));
            if (r != null) liste.Add(r);
        }
        liste.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
        return liste;
    }

    public static RecetteData TrouverRecette(string id) => TousLesRecettes().Find(r => r.id == id);

    static void CreerDossier(string parent, string nom)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + nom)) AssetDatabase.CreateFolder(parent, nom);
    }

    // ---------- Potion anti-fantôme (KAN-58) ----------
    // Rangée à part (Assets/Data/Speciales) pour ne pas toucher aux recettes de Sarah.
    // Son ingrédient secret est la poussière de fée, offerte par les fées (Sarah).
    const string CheminPotionAntiFantome = "Assets/Data/Speciales/rec_potion_anti_fantome.asset";
    static readonly string[] ingredientsAntiFantome = { "ING15", "ING01", "ING18" };   // poussière de fée, herbe lunaire, eau de source pure

    static RecetteData CreerPotionAntiFantome()
    {
        CreerDossier("Assets/Data", "Speciales");
        var r = AssetDatabase.LoadAssetAtPath<RecetteData>(CheminPotionAntiFantome);
        bool nouvelle = r == null;
        if (nouvelle) r = ScriptableObject.CreateInstance<RecetteData>();
        r.id = "REC_FANTOME";
        r.nom = "Potion anti-fantôme";
        r.categorie = CategorieRecette.Potion;
        r.prixVente = 0;
        r.niveauDeblocage = 6;
        r.ingredients = new List<IngredientData>();
        foreach (string id in ingredientsAntiFantome)
        {
            IngredientData i = TrouverIngredient(id);
            if (i != null) r.ingredients.Add(i);
        }
        if (nouvelle) AssetDatabase.CreateAsset(r, CheminPotionAntiFantome);
        else EditorUtility.SetDirty(r);
        return r;
    }

    static IngredientData TrouverIngredient(string id)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:IngredientData", new[] { DossierIngredients }))
        {
            var i = AssetDatabase.LoadAssetAtPath<IngredientData>(AssetDatabase.GUIDToAssetPath(guid));
            if (i != null && i.id == id) return i;
        }
        Debug.LogWarning("Ingrédient " + id + " introuvable dans " + DossierIngredients);
        return null;
    }

}
