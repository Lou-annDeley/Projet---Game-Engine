using UnityEngine;
using UnityEngine.InputSystem;

// Touches de test pour aller vite pendant le développement (idée d'Ali sur KAN-27).
// Elles ne marchent que dans l'éditeur Unity, pas dans le jeu final.
// Partout (carte comprise) :
//   D : débloquer tous les niveaux de la carte
//   P : +1 poussière de fée dans le stock
// Pendant un niveau :
//   E : faire entrer un client tout de suite
//   R : faire entrer un client relou tout de suite (KAN-100)
//   A : mettre dans le bol la préparation parfaite pour le client sélectionné
//   T : finir la journée (plus aucun client n'entre)
//   F : faire venir un fantôme (KAN-57)
public class DebugTouches : MonoBehaviour
{
#if UNITY_EDITOR
    void Update()
    {
        Keyboard clavier = Keyboard.current;
        GameManager gm = GameManager.Instance;
        if (clavier == null || gm == null) return;

        if (clavier.dKey.wasPressedThisFrame) gm.TestDebloquerTout();
        if (clavier.pKey.wasPressedThisFrame) gm.TestPoussiereDeFee();
        if (!gm.NiveauEnCours) return;

        if (clavier.eKey.wasPressedThisFrame) gm.TestNouveauClient();
        if (clavier.rKey.wasPressedThisFrame) gm.TestRelou();
        if (clavier.aKey.wasPressedThisFrame) gm.TestPreparationParfaite();
        if (clavier.tKey.wasPressedThisFrame) gm.TestFinDuTemps();
        if (clavier.fKey.wasPressedThisFrame) gm.TestFantome();
    }
#endif
}
