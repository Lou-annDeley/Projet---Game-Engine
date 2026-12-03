3 Witches
Jeu de gestion en 2D fait avec Unity, dans l'esprit de Cooking Mama. On tient une boutique de potions : on prend les commandes au comptoir, on cuisine en arrière-boutique et on sert les clients avant qu'ils perdent patience. On peut aussi empoisonner certains clients, et ce choix décide de la fin du jeu.
Projet du cours Game Engine, réalisé par Syrine Hamidi, Sarah Dorseuil--Massaad et Lou-Ann Deley.
---
Lancer le jeu
Ouvrir le projet avec Unity 6000.3.24f1 (Unity 6.3).
Ouvrir la scène `Assets/Scenes/MenuCarte.unity`.
Appuyer sur Play.
Pour repartir de zéro (niveaux, pièces, stock, étoiles) : menu 3Witches → Effacer la sauvegarde.
Le jeu est prévu en 1920 × 1080. Dans la vue Game, choisir Full HD (1920x1080).
---
Comment on joue
Une partie, c'est 8 niveaux, un par journée. Sur la carte, on choisit le niveau débloqué, puis la journée commence.
Au comptoir, les clients arrivent et passent commande. Leurs tickets s'affichent en haut à droite. La barre de couleur sous chaque ticket montre leur patience.
En cuisine, on ouvre le grimoire pour lire la recette, puis on glisse les ingrédients dans le chaudron. Certains ingrédients se coupent d'abord sur la planche. On lance la cuisson et on suit le mini-jeu.
Le plat fini attend sur le côté. On peut en préparer 2 d'avance (niveaux 1 à 4), puis 3 (niveaux 5 à 8).
De retour au comptoir, on attrape un plat et on le glisse sur le client pour le servir.
La journée se termine quand tous les clients sont servis ou quand le temps est écoulé.
Il faut acheter les ingrédients à la boutique. Le vendeur demande toujours combien on en veut avant de vendre.
Commandes
Où	Touche / geste	Action
Partout	Tab	Passer du comptoir à la cuisine (et inversement)
Partout	B	Aller à la boutique
Comptoir	1 à 4 ou clic sur un ticket	Choisir un client
Comptoir	Glisser un plat sur le client	Servir
Cuisine	Glisser un ingrédient	Le mettre dans le chaudron
Cuisine	Espace	Lancer la préparation
Cuisine	Retour arrière	Vider le chaudron
Cuisine	G	Ouvrir / fermer le grimoire
Boutique	Clic sur un ingrédient	Le vendeur propose de l'emballer
Boutique	← / →	Quantité − / +
Boutique	Entrée / Échap	Oui / Non
---
Les niveaux
N°	Nom	Clients	Nouveautés
1	Ouverture de la boutique	3	Tutoriel. Soupe de citrouille, soupe de champignons
2	Les premiers habitués	4	Soupe de carottes brumeuses, potion d'énergie. Deux commandes à la fois
3	Le client relou	5	Potion de soin, découpe au couteau, clients par deux, premier client relou
4	Nuit agitée	6	Potion de sommeil, clients par trois ou quatre
5	La lettre du manager	7	Poison, lettre du manager, philtre d'oubli, soupe du sorcier, élixir de chance
6	Fées et fantômes	8	Fées cachées parmi les clients, premiers fantômes
7	La boutique hantée	9	Un fantôme vient forcément. Potion anti-fantôme
8	Le dernier jour	10	Toutes les recettes sont en jeu
L'objectif de chaque niveau est de servir tous les clients. Réussir un niveau débloque le suivant.
---
Les règles en plus
Client relou (dès le niveau 3). Il a une pastille rouge « ! » sur son ticket et sa patience baisse plus vite. Il lui arrive de changer de commande pendant la préparation, ou même au moment où on le sert : il faut alors jeter le plat. Bien servi, il laisse un pourboire. En cuisine, une alerte prévient quand il est sur le point de partir.
Poison (dès le niveau 5). On peut empoisonner une préparation, et le manager paie double les potions empoisonnées. Le client empoisonné revient plus tard et demande un remède. Après trop de remèdes ratés, il meurt.
Philtre d'oubli (dès le niveau 5). Servi à un client, il l'endort : sa patience ne baisse plus pendant un moment.
Fées (dès le niveau 6). Elles se cachent parmi les clients. Une fée bien servie offre de la poussière de fée. Empoisonner une fée fait perdre le niveau.
Fantômes (dès le niveau 6). Un client mort revient hanter la boutique en milieu de journée, et tous les clients s'enfuient. Pour le chasser, il faut lui servir la potion anti-fantôme :
> poussière de fée + herbe lunaire + eau de source pure
Une fois le fantôme chassé, on gagne 30 pièces et les clients reviennent. S'il est encore là à la fin de la journée, le niveau est perdu.
---
Étoiles et fins
Chaque niveau réussi rapporte de 1 à 3 étoiles :
★ tous les clients sont servis ;
★★ aucun client n'a été servi alors qu'il était furieux ;
★★★ tout le monde a été servi calme.
Sur la carte, une jauge va de Gentille à Empoisonneuse. Les étoiles tirent vers la gentillesse. Chaque client empoisonné pèse autant que 3 étoiles dans l'autre sens.
Après le niveau 8, le jeu se termine sur l'une des deux fins :
La sorcière bien-aimée, si les étoiles l'emportent ;
L'empoisonneuse, si le poison l'emporte.
---
Pour tester plus vite
Ces touches marchent seulement dans l'éditeur Unity, pas dans le jeu final.
Touche	Effet
D	Débloquer tous les niveaux (sur la carte)
P	+1 poussière de fée
E	Faire entrer un client tout de suite
R	Faire entrer un client relou
A	Mettre dans le chaudron la recette parfaite du client choisi
T	Finir la journée (plus aucun client n'entre)
F	Faire venir un fantôme
On peut aussi changer les réglages d'un niveau dans `Assets/Data/Niveaux/niveau_0X` : nombre de clients, patience, durée, relous, taille des groupes, fantôme obligatoire, préparations d'avance.
---
Le projet
```
Assets/
├── Scenes/          MenuCarte, Comptoir, Cuisine, Boutique
├── Scripts/
│   ├── Managers/    GameManager, sauvegarde, sons, touches de test
│   ├── Clients/     commandes, comptoir, service en glissant
│   ├── Cuisine/     chaudron, cuisson, planche à découper
│   ├── Boutique/    étal et achats
│   ├── Poison/      poison, remèdes, philtre d'oubli
│   ├── Fees/        fées et poussière de fée
│   ├── UI/          carte, tickets, écrans de fin, réglages, habillage
│   ├── SciptableObjects/  fiches des niveaux, recettes, ingrédients, clients
│   └── Editor/      menus 3Witches (import des données)
└── Data/            niveaux, recettes, remèdes, ingrédients, clients
```
Les données (recettes, ingrédients, remèdes, clients, niveaux) sont des ScriptableObjects. Elles se régénèrent depuis le menu 3Witches. Le plus simple est 3Witches → Construire le prototype, qui met tout à jour sans toucher aux scènes.
`Règles.txt`, à la racine, contient les règles de jeu décidées en équipe.
---
Organisation
Suivi des tâches sur Jira (projet KAN).
Une branche par fonctionnalité, puis une Pull Request vers `main`.
