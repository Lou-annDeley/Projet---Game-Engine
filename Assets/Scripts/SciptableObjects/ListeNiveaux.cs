using System.Collections.Generic;
using UnityEngine;

// Tous les niveaux dans l'ordre de la carte, et tous les clients du village.
[CreateAssetMenu(fileName = "liste_niveaux", menuName = "3Witches/Liste des niveaux", order = 4)]
public class ListeNiveaux : ScriptableObject
{
    public List<NiveauData> niveaux = new List<NiveauData>();
    public List<ClientData> clients = new List<ClientData>();

    [Tooltip("Recette contre les fantômes, avec la poussière de fée (KAN-58). Créée par 3Witches > Créer les niveaux.")]
    public RecetteData potionAntiFantome;

    [Tooltip("Sprite du fantôme de Lou-Ann (KAN-69). Rempli par 3Witches > Créer les niveaux.")]
    public Sprite spriteFantome;

    public NiveauData Suivant(NiveauData niveau)
    {
        int i = niveaux.IndexOf(niveau);
        return i >= 0 && i + 1 < niveaux.Count ? niveaux[i + 1] : null;
    }
}
