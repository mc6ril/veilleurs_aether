# ADR 0005 : sauvegarde de l'état

Statut : accepté, 27 décembre 2026

## Contexte
Une partie entre amis peut s'interrompre. En ligne, un joueur qui revient doit retrouver la partie en cours. L'ancien code disperse l'état dans plusieurs objets.

## Décision
- Le core sait produire une **photo complète** de la partie et repartir d'elle, y compris au milieu d'un combat.
- La photo contient : jour et phase, héros, créatures, objets, Rouille, avancement de la Chronique, combat en cours, état des dés, répartition des héros entre joueurs.
- Elle porte un numéro de format et la version de la Chronique.
- Un adapter l'écrit dans un fichier après chaque action acceptée.
- Une sauvegarde d'un format inconnu est refusée proprement, sans tenter de la deviner.

## Pourquoi pas l'historique des actions
Rejouer toutes les actions donnerait un résultat différent dès qu'une règle change. L'historique reste utile pour comprendre un bug, pas pour sauvegarder.

## Conséquences
- Un test vérifie qu'une partie sauvegardée puis rechargée se poursuit à l'identique.
- Toute nouvelle donnée de partie doit entrer dans la photo.
- Pendant le développement, les anciennes sauvegardes peuvent devenir illisibles. C'est accepté.
