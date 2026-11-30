using System.Collections.Generic;
using UnityEngine;

public enum Difficulte { Facile, Moyen, Difficile, TresDifficile }

// "Fiche" d'un niveau : une ligne de la feuille "Liste des niveaux" (KAN-23).
[CreateAssetMenu(fileName = "niveau_00", menuName = "3Witches/Niveau", order = 3)]
public class NiveauData : ScriptableObject
{
    [Header("Identité")]
    public int numero = 1;
    public string nom = "Nouveau niveau";
    public Difficulte difficulte = Difficulte.Facile;
    [TextArea(2, 4)] public string nouveautes;
    [TextArea(2, 4)] public string particularite;

    [Header("Clients et objectif")]
    public int nombreClients = 5;
    public int objectifClients = 3;
    [Tooltip("Commandes en même temps (4 au maximum)")]
    [Range(1, 4)] public int commandesMax = 1;
    [Tooltip("Préparations qu'on peut garder prêtes en cuisine avant d'aller servir (2 aux niveaux 1-4, 3 ensuite)")]
    [Range(1, 3)] public int preparationsDAvance = 2;

    [Header("Arrivées (KAN-38) et clients relous (KAN-100)")]
    [Tooltip("Les clients arrivent par groupes de min à max (Règles : par 2 au niveau 3, par 3-4 ensuite)")]
    [Range(1, 4)] public int tailleGroupeMin = 1;
    [Range(1, 4)] public int tailleGroupeMax = 1;
    [Tooltip("Nombre de clients relous dans la journée (Règles : 1 aux niveaux 3-5, 2 aux niveaux 6-8)")]
    [Range(0, 4)] public int nombreRelous;

    [Header("Fantôme (KAN-57)")]
    [Tooltip("Un fantôme vient forcément en milieu de journée, même sans client mort")]
    public bool fantomeObligatoire;

    [Header("Temps (en secondes)")]
    [Tooltip("Durée de la journée : après, plus aucun client n'entre")]
    public float dureeSecondes = 240f;
    [Tooltip("Patience de base d'un client (multipliée par celle du client)")]
    public float patienceSecondes = 90f;
    [Tooltip("Temps entre deux arrivées de clients")]
    public float delaiEntreClients = 4f;

    [Header("Contenu")]
    [Tooltip("Recettes que les clients peuvent commander à ce niveau. Les ingrédients affichés en cuisine " +
             "viennent de l'étagère de Sarah (niveau de déblocage + option empoisonner).")]
    public List<RecetteData> recettes = new List<RecetteData>();

    [Tooltip("Démo guidée au début du niveau (prévue pour le niveau 1)")]
    public bool avecDemo;

    public string TexteDifficulte
    {
        get
        {
            switch (difficulte)
            {
                case Difficulte.Facile: return "Facile";
                case Difficulte.Moyen: return "Moyen";
                case Difficulte.Difficile: return "Difficile";
                default: return "Très difficile";
            }
        }
    }
}
