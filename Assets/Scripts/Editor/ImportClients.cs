using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Outil d'éditeur (KAN-37) : crée les fiches des clients du village en un clic.
// Menu en haut de Unity : 3Witches > Créer les clients
// Relancer le menu met à jour les noms, métiers et répliques ; les images déjà reliées sont gardées.
public static class ImportClients
{
    public const string Dossier = "Assets/Data/Clients";
    const string DossierSprites = "Assets/Sprites/Clients";

    struct Fiche
    {
        public string id, fichier, nom, metier, couleur;
        public string[] commandes;
        public string retour, content, mecontent, empoisonne, impatient;
        public float patience;
        public bool fee;
        public int niveau;
        public string[] prefere;
        public string image;   // nom de l'image s'il ne suit pas « fichier_calme.png »
    }

    // Noms et métiers choisis d'après les images de Lou-Ann (KAN-67).
    static readonly Fiche[] fiches =
    {
        new Fiche { id = "CLI01", fichier = "client_meunier", nom = "Père Bertrand", metier = "le cueilleur d'herbes", couleur = "#597CB0",
            commandes = new[] { "Bonsoir ! J'ai les jambes en compote... {recette}, s'il te plaît.",
                                "J'ai ramassé des herbes toute la journée. Il me faudrait {recette}." },
            retour = "Encore moi ! Ma hotte est pleine, mon ventre est vide.",
            content = "Ah, ça, c'est du travail bien fait !", mecontent = "Ce n'est pas ce que j'ai demandé, petite !",
            empoisonne = "Hmm... ça pique un peu, ton affaire.", impatient = "À mon âge, on n'attend plus si longtemps !",
            patience = 0.9f, niveau = 1 },
        new Fiche { id = "CLI02", fichier = "client_boulangere", nom = "Mireille", metier = "l'apprentie alchimiste", couleur = "#A5624D",
            commandes = new[] { "Bonsoir ! Tu me ferais {recette} ? Je veux voir comment tu t'y prends.",
                                "J'ai raté toutes mes fioles aujourd'hui... Il me faut {recette}." },
            retour = "Me revoilà ! J'ai pris des notes la dernière fois.",
            content = "Parfait ! Je note la recette.", mecontent = "Oh... ce n'est pas du tout ça.",
            empoisonne = "C'est... original. Je crois.", impatient = "Mon chaudron va déborder, je file !",
            patience = 1.2f, niveau = 1, prefere = new[] { "REC01", "REC02", "REC03", "REC07" } },
        new Fiche { id = "CLI03", fichier = "client_forgeron", nom = "Pépin", metier = "le forgeron", couleur = "#8C5E3C",
            commandes = new[] { "Salut, sorcière ! Vite, {recette}, ma forge refroidit !",
                                "Une journée à taper sur l'enclume... Donne-moi {recette}." },
            retour = "C'est encore Pépin ! J'en redemande.",
            content = "Merci ! Ça redonne des forces.", mecontent = "Mais j'avais dit autre chose...",
            empoisonne = "Ouh, ça me fait tout drôle dans le ventre.", impatient = "Ma forge m'attend, tant pis !",
            patience = 0.8f, niveau = 1 },
        new Fiche { id = "CLI04", fichier = "client_herboriste", nom = "Ombeline", metier = "la cueilleuse de champignons", couleur = "#9B7DA0",
            commandes = new[] { "Je pourrais la faire moi-même, mais bon... {recette}.",
                                "On m'a dit que tu savais faire {recette}. Montre-moi ça." },
            retour = "Je reviens vérifier si ton talent était un hasard.",
            content = "Hmpf. Pas mal. Pas mal du tout.", mecontent = "Même mes champignons feraient mieux.",
            empoisonne = "Intéressant... ce n'était pas dans la recette.", impatient = "Je n'ai pas toute la nuit, moi.",
            patience = 1.0f, niveau = 2, prefere = new[] { "REC04", "REC05", "REC06", "REC08" } },
        new Fiche { id = "CLI05", fichier = "client_fleuriste", nom = "Rosalie", metier = "la sorcière des haies", couleur = "#BF4794",
            commandes = new[] { "Bonsoir, consœur... Il paraît que tu fais {recette} comme personne.",
                                "Les haies m'ont soufflé ton nom. Je prendrai {recette}." },
            retour = "Les haies m'ont dit de revenir ici.",
            content = "Tu as un cœur pur... je le sens.", mecontent = "Oh. Tant pis.",
            empoisonne = "...Tu n'aurais pas dû.", impatient = "Je repasserai quand la lune sera haute.",
            patience = 1.3f, fee = true, niveau = 2 },
        new Fiche { id = "CLI06", fichier = "client_chevalier", nom = "Aubert", metier = "l'archer elfe", couleur = "#4A5F86",
            commandes = new[] { "Sorcière ! Ma prochaine chasse exige {recette} !",
                                "Trois jours dans la forêt... {recette}, je te prie." },
            retour = "La forêt me ramène à ton comptoir.",
            content = "Droit au but, comme mes flèches !", mecontent = "Raté. Comme un mauvais tir.",
            empoisonne = "Je vois... deux cibles au lieu d'une.", impatient = "Le gibier n'attend pas, moi non plus !",
            patience = 1.0f, niveau = 2 },
        new Fiche { id = "CLI07", fichier = "client_notaire", nom = "Corbin", metier = "le jeune scribe", couleur = "#5C4448",
            commandes = new[] { "Je souhaiterais, dans les règles, {recette}.",
                                "Article premier : je veux {recette}. Article deux : rapidement." },
            retour = "Je reviens, comme noté dans mon registre.",
            content = "Tout est en ordre. Parfait.", mecontent = "Ceci n'est pas conforme à ma commande.",
            empoisonne = "Je... note un léger vertige.", impatient = "Le temps, c'est de l'encre perdue. Adieu.",
            patience = 0.9f, niveau = 3 },
        new Fiche { id = "CLI08", fichier = "client_doyenne", nom = "Grand-mère Odile", metier = "la doyenne", couleur = "#B08AA8",
            commandes = new[] { "Ah, ma petite... tu me prépares {recette} ? Prends ton temps.",
                                "De mon temps, on faisait {recette} au feu de bois. Fais-moi plaisir." },
            retour = "Je suis revenue, tes plats me rappellent ma jeunesse.",
            content = "Comme ceux de ma propre grand-mère !", mecontent = "Ce n'est pas grave... mais ce n'est pas ça.",
            empoisonne = "Tiens, je vois des papillons.", impatient = "Même à mon âge, ça fait long.",
            patience = 1.4f, niveau = 4 },
        new Fiche { id = "CLI09", fichier = "client_pecheur", nom = "Barnabé", metier = "le colporteur", couleur = "#3E6E9A",
            commandes = new[] { "Bonsoir ! Je vends de tout, sauf {recette}. Tu m'en fais ?",
                                "Trois villages à pied aujourd'hui... Donne-moi {recette}." },
            retour = "La route m'a ramené chez toi.",
            content = "Je vais en parler dans tous les villages !", mecontent = "Je ne pourrai même pas revendre ça.",
            empoisonne = "Bizarre... ma lanterne bouge toute seule.", impatient = "Ma route est longue, je repasserai !",
            patience = 1.0f, niveau = 3 },
        new Fiche { id = "CLI10", fichier = "client_voyageuse", nom = "Céleste", metier = "la diseuse de bonne aventure", couleur = "#7D5BA6",
            commandes = new[] { "J'ai lu dans les cartes que tu me servirais {recette}.",
                                "Les étoiles m'ont conduite ici. Je prendrai {recette}." },
            retour = "Les cartes m'avaient dit que je reviendrais.",
            content = "Je savais que tu réussirais.", mecontent = "Les cartes s'étaient trompées sur toi.",
            empoisonne = "Ça, je ne l'avais pas vu venir.", impatient = "Mon avenir est ailleurs, visiblement.",
            patience = 1.1f, fee = true, niveau = 5 },
        new Fiche { id = "CLI11", fichier = "client_fossoyeur", nom = "Ignace", metier = "le fossoyeur", couleur = "#493F56",
            commandes = new[] { "Bonsoir. Je viens de creuser une tombe... il me faut {recette}.",
                                "Les morts sont calmes, ce soir. Moi, j'ai besoin de {recette}." },
            retour = "Me revoilà. Les vivants ont meilleur goût que les morts, finalement.",
            content = "Hm. Ça réchauffe les os.", mecontent = "Même un mort n'en voudrait pas.",
            empoisonne = "Je crois que je vais bientôt avoir du travail... sur moi.", impatient = "Je reviendrai. Je reviens toujours.",
            patience = 1.0f, niveau = 6 },
        new Fiche { id = "CLI12", fichier = "client_sorciere_sombre", nom = "Morgane", metier = "la sorcière des marais", couleur = "#5A3D6B",
            commandes = new[] { "Tiens, une collègue. Voyons si tu sais faire {recette}.",
                                "Je pourrais te jeter un sort... ou te commander {recette}." },
            retour = "Encore moi. Ta boutique m'intrigue.",
            content = "Hmm. Tu as du talent, je le reconnais.", mecontent = "Pathétique. Même mon crapaud ferait mieux.",
            empoisonne = "Bien joué... je n'ai rien senti venir.", impatient = "Je n'attends personne, moi.",
            patience = 0.9f, niveau = 5, image = "client_05_sorciere_sombre" },
    };

    [MenuItem("3Witches/Créer les clients")]
    public static void CreerDepuisMenu()
    {
        int crees = Creer();
        EditorUtility.DisplayDialog("3Witches",
            crees + " client(s) créé(s) dans " + Dossier + ".\nLes autres fiches ont été mises à jour (noms, métiers, répliques).", "OK");
    }

    // Renvoie le nombre de fiches créées
    public static int Creer()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Data")) AssetDatabase.CreateFolder("Assets", "Data");
        if (!AssetDatabase.IsValidFolder(Dossier)) AssetDatabase.CreateFolder("Assets/Data", "Clients");

        int crees = 0;
        foreach (Fiche f in fiches)
        {
            string chemin = Dossier + "/" + f.fichier + ".asset";
            var client = AssetDatabase.LoadAssetAtPath<ClientData>(chemin);
            bool nouveau = client == null;
            if (nouveau) client = ScriptableObject.CreateInstance<ClientData>();
            client.id = f.id;
            client.nom = f.nom;
            client.metier = f.metier;
            client.couleurProvisoire = Palette.Hex(f.couleur);
            client.repliquesCommande = f.commandes;
            client.repliqueRetour = f.retour;
            client.repliqueContent = f.content;
            client.repliqueMecontent = f.mecontent;
            client.repliqueEmpoisonne = f.empoisonne;
            client.repliqueImpatient = f.impatient;
            client.facteurPatience = f.patience;
            client.estFeeCachee = f.fee;
            client.niveauApparition = f.niveau;
            client.commandesPossibles = new List<RecetteData>();
            if (f.prefere != null)
                foreach (string idRecette in f.prefere)
                {
                    RecetteData r = ImportNiveaux.TrouverRecette(idRecette);
                    if (r != null) client.commandesPossibles.Add(r);
                }

            // Sprites de Lou-Ann : client_meunier_calme.png, _enerve, _furieux (on garde ceux déjà reliés)
            string image = DossierSprites + "/" + (string.IsNullOrEmpty(f.image) ? f.fichier + "_calme" : f.image) + ".png";
            if (client.spriteCalme == null) client.spriteCalme = AssetDatabase.LoadAssetAtPath<Sprite>(image);
            if (client.spriteEnerve == null) client.spriteEnerve = AssetDatabase.LoadAssetAtPath<Sprite>(DossierSprites + "/" + f.fichier + "_enerve.png");
            if (client.spriteFurieux == null) client.spriteFurieux = AssetDatabase.LoadAssetAtPath<Sprite>(DossierSprites + "/" + f.fichier + "_furieux.png");

            if (nouveau) { AssetDatabase.CreateAsset(client, chemin); crees++; }
            else EditorUtility.SetDirty(client);
        }
        AssetDatabase.SaveAssets();
        return crees;
    }

    public static List<ClientData> TousLesClients()
    {
        var clients = new List<ClientData>();
        foreach (Fiche f in fiches)
        {
            var c = AssetDatabase.LoadAssetAtPath<ClientData>(Dossier + "/" + f.fichier + ".asset");
            if (c != null) clients.Add(c);
        }
        return clients;
    }
}
