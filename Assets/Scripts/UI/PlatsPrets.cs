using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Les préparations prêtes, posées côte à côte (2 d'avance aux niveaux 1-4, 3 ensuite).
// Sert en cuisine et au comptoir : la place 0 utilise le bol et la fiole de la scène,
// les autres places sont des copies faites au lancement, décalées de « pas ».
// Rien à changer dans les scènes.
public class PlatsPrets
{
    public class Place
    {
        public GameObject bol, fiole;
        public Image liquideBol, liquideFiole;
        public Text texte;
        public Button jeter;
    }

    readonly GameObject bol, fiole;
    readonly Image liquideBol, liquideFiole;
    readonly Text texte;
    readonly Button jeter;
    readonly Vector2 pas;
    readonly List<Place> places = new List<Place>();

    public PlatsPrets(GameObject bol, Image liquideBol, GameObject fiole, Image liquideFiole, Text texte, Button jeter, Vector2 pas)
    {
        this.bol = bol; this.liquideBol = liquideBol;
        this.fiole = fiole; this.liquideFiole = liquideFiole;
        this.texte = texte; this.jeter = jeter; this.pas = pas;
        places.Add(new Place { bol = bol, fiole = fiole, liquideBol = liquideBol, liquideFiole = liquideFiole, texte = texte, jeter = jeter });

        // Le nom de chaque préparation tient sous son plat (sur deux lignes si besoin)
        if (texte != null && Mathf.Abs(pas.x) > 1f)
        {
            texte.rectTransform.sizeDelta = new Vector2(Mathf.Abs(pas.x) - 12f, texte.rectTransform.sizeDelta.y);
            texte.horizontalOverflow = HorizontalWrapMode.Wrap;
            texte.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }

    public int Nombre => places.Count;

    // Renvoie la place n° i (créée si besoin à partir de la place 0)
    public Place Obtenir(int i)
    {
        while (places.Count <= i) places.Add(Copier(places.Count));
        return places[i];
    }

    Place Copier(int i)
    {
        Vector2 decalage = pas * i;
        var p = new Place();
        p.bol = Dupliquer(bol, decalage);
        p.fiole = Dupliquer(fiole, decalage);
        p.liquideBol = Trouver(p.bol, liquideBol);
        p.liquideFiole = Trouver(p.fiole, liquideFiole);
        if (texte != null)
        {
            var go = Dupliquer(texte.gameObject, decalage);
            p.texte = go.GetComponent<Text>();
            p.texte.text = "";
        }
        if (jeter != null)
        {
            var go = Dupliquer(jeter.gameObject, decalage);
            p.jeter = go.GetComponent<Button>();
            p.jeter.onClick = new Button.ButtonClickedEvent();   // les clics de la place 0 ne sont pas copiés
        }
        return p;
    }

    static GameObject Dupliquer(GameObject modele, Vector2 decalage)
    {
        if (modele == null) return null;
        var copie = Object.Instantiate(modele, modele.transform.parent, false);
        copie.name = modele.name + "_" + Mathf.RoundToInt(decalage.magnitude);
        var rt = (RectTransform)copie.transform;
        GlisserPotion glisserModele = modele.GetComponent<GlisserPotion>();
        Vector2 base_ = glisserModele != null ? glisserModele.Depart : ((RectTransform)modele.transform).anchoredPosition;
        rt.anchoredPosition = base_ + decalage;
        GlisserPotion glisser = copie.GetComponent<GlisserPotion>();
        if (glisser != null) glisser.FixerPlace();   // sinon il reviendrait sur le plat d'origine
        copie.SetActive(false);
        return copie;
    }

    // Le liquide de la copie a le même nom que celui du modèle
    static Image Trouver(GameObject copie, Image liquideModele)
    {
        if (copie == null || liquideModele == null) return null;
        Transform t = copie.transform.Find(liquideModele.name);
        return t != null ? t.GetComponent<Image>() : null;
    }

    // Montre chaque préparation à sa place ; cache les places vides
    public void Afficher(IReadOnlyList<Potion> potions, bool avecNomEmpoisonne)
    {
        for (int i = 0; i < Mathf.Max(potions.Count, places.Count); i++)
        {
            Potion potion = i < potions.Count ? potions[i] : null;
            if (potion == null && i >= places.Count) break;
            Place p = Obtenir(i);
            if (p.bol != null) p.bol.SetActive(potion != null && potion.DansUnBol);
            if (p.fiole != null) p.fiole.SetActive(potion != null && !potion.DansUnBol);
            if (p.jeter != null) p.jeter.gameObject.SetActive(potion != null);
            if (p.texte != null && i > 0) p.texte.gameObject.SetActive(potion != null);
            if (potion == null)
            {
                if (p.texte != null && i > 0) p.texte.text = "";
                continue;
            }
            Color couleur = Textes.CouleurPreparation(potion);
            if (p.liquideBol != null) p.liquideBol.color = couleur;
            if (p.liquideFiole != null) p.liquideFiole.color = Palette.AvecAlpha(couleur, 0.6f);   // le verre reste visible
            if (p.texte != null) p.texte.text = avecNomEmpoisonne && potion.empoisonnee ? potion.Nom + " (empoisonnée)" : potion.Nom;
        }
    }
}
