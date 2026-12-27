# ADR 0006 : préparation du jeu en ligne

Statut : accepté, 27 décembre 2026

## Contexte
Le jeu se joue de 1 à 4, en ligne entre amis. Le réseau arrive après la première version jouable, mais il ne doit pas obliger à refaire le core.

## Décision
- L'**arbitre** est le logiciel, pas un joueur : un seul exemplaire du core applique les règles et lance les dés. Il tourne sur une seule machine, celle d'un joueur ou un serveur. Les autres machines envoient des actions et reçoivent des faits.
- Le joueur dont la machine héberge l'arbitre n'a aucun pouvoir de plus que les autres.
- Chaque action indique son joueur. Le core refuse une action sur un héros que ce joueur ne contrôle pas (R1.4).
- L'arbitre traite les actions une par une, dans leur ordre d'arrivée (R3.8).
- Les faits sont numérotés. Un joueur qui en a manqué, ou qui revient, reçoit la photo complète (ADR 0005), sans l'état des dés ni le contenu du brouillard non dévoilé.
- L'envoi passe par un port de transport. En local, il relie directement l'interface au core : une partie solo suit le même chemin qu'une partie en ligne. Les messages passent même par leur forme texte en local : une action ou un fait qui ne saurait pas voyager se voit tout de suite.

## Ce qui reste ouvert
- **Hébergement :** la machine d'un joueur, avec un relais pour traverser les box internet, ou un petit serveur.
- **Bibliothèque réseau.**

Un essai jetable entre deux machines, juste après la première version jouable, tranchera ces deux points dans un nouvel ADR.

## Conséquences
- Le core ignore tout du réseau.
- Les triches sont limitées : seul l'arbitre décide. Si un joueur héberge, il faut lui faire confiance, ce qui est acceptable entre amis.
- Si l'arbitre s'arrête, la partie s'arrête et reprend depuis sa sauvegarde.
