# ADR 0007 : un écran piloté par une vue

Statut : accepté, 27 décembre 2026

## Contexte
L'ancienne interface décidait elle-même de ce qui était possible et devinait l'état du jeu dans des phrases. On ne pouvait la vérifier qu'à la main.

## Décision
- Un adapter prépare une **vue** complète : textes, positions, boutons proposés. L'UI la dessine et renvoie seulement trois gestes : choisir un héros, choisir une région, appuyer sur un bouton.
- Les boutons proposés viennent du core : chaque action possible est essayée sur une copie de la partie, et seules les actions acceptées sont montrées. Aucune règle n'est recopiée dans l'écran.
- À chaque changement, l'écran est redessiné en entier.
- Un combat terminé reste affiché jusqu'à ce que le joueur le ferme.

## Conséquences
- Un test gagne le tutoriel avec les seuls boutons, sans Unity.
- L'écran définitif pourra remplacer celui du POC sans toucher aux règles.
- Les animations demanderont de suivre les faits un par un, et plus seulement la vue finale. Ce sera à décider avec la vraie UI.
