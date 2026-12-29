# Tutoriel : La Première Lueur

Version 0.6, 29 décembre 2026. Les règles citées sont dans `../regles.md`.

**But :** apprendre les règles de base, une à la fois, au moment où elles servent. Tout ce qui est appris ici resservira dans le scénario 1.

**Données :** `Assets/StreamingAssets/Veilleurs/tutoriel/`. La carte est faite pour ce tutoriel : 29 régions, dont 8 lieux. Chaque région a au moins deux accès.

## Histoire

Le Cœur-Citadelle a cessé de battre. Oriane, sa vieille gardienne, envoie les quatre Veilleurs le rallumer. Ils suivent la trace d'Edric, le jardinier disparu, et trouvent une carte laissée exprès pour eux.

Le Cœur repart, et réveille le Colosse. Il traverse les héros sans les voir, touche la Citadelle, et les terres se déchirent : c'est la Déchirure, qui explique la nouvelle carte de la Chronique 1.

Ce combat est perdu d'avance, et la partie est gagnée quand même. Le joueur doit en retenir trois choses : il faudra de la force, il faudra être quatre, il faudra des objets. Les héros y perdent la force gagnée en route.

Restent ouverts pour la suite : qui a caché la carte, pourquoi le nom d'Edric est sur un Sceau, et ce que venait chercher le Colosse.

## Déroulé

Les quatre héros partent du Cœur-Citadelle. Un losange doré montre le lieu de la quête, puis la Citadelle quand il faut rentrer. Chaque récit est séparé de sa leçon, dans un encadré « À savoir ».

| Quête | Le joueur fait | Il apprend |
|---|---|---|
| 1. Rallumer les lanternes | Va à l'Allée des Lanternes, à un pas | Se déplacer, les Cycles, le brouillard, la volonté |
| 2. Retrouver le jardinier | Va aux Jardins Oubliés et trouve la Fiole | Les objets, finir la journée |
| 3. La bête dans la brume | Cherche un Rampant immobile dans trois régions du nord, puis le bat à plusieurs | La brume cache des créatures, se regrouper, combattre, la récompense |
| 4. Ce que cachait la bête | Ramasse la carte et la rapporte avec la Fiole | Ramasser et livrer, le prix d'une mise à mort |
| 5. Les deux Sceaux | Se sépare en deux groupes ; un Rampant marche sur la Citadelle, caché la première nuit | Se répartir, les routes abîmées, la nuit, choisir ses combats |
| 6. La gardienne endormie | Bat la Sentinelle à deux ou plus | La mêlée protège, se retirer |
| 7. Rendre son souffle au Cœur | Rapporte la Relique | Donner un objet |
| 8. Ce qui vient de l'Allée | Affronte le Colosse, ou le laisse passer | On ne gagne pas tout par le courage |

Quête facultative, « La forge ensablée » : le marteau du Désert des Échos, rapporté à la Citadelle, donne 2 de force à son porteur.

Les quêtes s'enchaînent dans l'ordre même si le joueur explore en avance : une étape déjà faite est reconnue dès que la précédente s'achève.

La Rouille laisse 12 jours, moins un par créature vaincue. C'est la piste la plus courte qui garde 100 % de victoires en jouant normalement ; à 11 jours, explorer serait puni.

## Brouillard

Contenus fixes, pour que chaque leçon arrive au bon moment. Les sept premiers sont sur le trajet de l'histoire ou presque ; les autres récompensent la curiosité, sauf un, qui apprend à s'en méfier.

| Région | Contenu |
|---|---|
| Allée des Lanternes, vers les Jardins | 3 de volonté |
| Jardins Oubliés | Fiole d'Æther |
| Forêt de Verre | Rien, sinon le Rampant s'il est déjà éveillé. Il reste immobile : il porte la carte, il ne doit pas l'emporter dans la Citadelle |
| Couronne Brisée | Premier sceau |
| Hauts-Plateaux | Second sceau |
| Galerie Basse, vers les Laboratoires | 3 de volonté |
| Désert des Échos | Le marteau d'Ilvar, quête facultative |
| Lisière Bleue | 1 de force, entre les Jardins et la Forêt |
| Muraille Effondrée | 3 de volonté |
| Corniche | 3 de volonté |
| Terres Oxydées | 1 de force et des traces du Colosse, qui annoncent la fin |
| Plaine de Cendre | 1 de force |
| Marais Salé | Un Rampant, qui marche vers la Citadelle |

## Résultats de simulation

5 000 parties par ligne, jouées par un joueur automatique avec les vraies règles (`scripts/simuler.sh tutoriel 5000`). « Temps perdu » : part des journées où un héros ne fait rien. Entre parenthèses, la partie la plus courte et la plus longue.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros |
|---|---|---|---|---|---|
| Prudent, à deux | 0 % | 100.0 % | 6.0 (6-6) | 8.0 | 3.2 |
| Prudent, à trois | 0 % | 100.0 % | 5.0 (5-5) | 7.0 | 2.5 |
| Acharné, à deux | 0 % | 100.0 % | 6.0 (6-6) | 8.0 | 4.0 |
| Curieux, à deux | 0 % | 100.0 % | 5.9 (5-7) | 8.9 | 2.6 |
| Prudent, à deux | 10 % | 100.0 % | 6.3 (5-10) | 8.3 | 2.8 |
| Prudent, à trois | 10 % | 100.0 % | 5.8 (5-10) | 7.8 | 2.3 |
| Acharné, à deux | 10 % | 100.0 % | 6.3 (5-10) | 8.3 | 3.5 |
| Curieux, à deux | 10 % | 99.1 % | 7.0 (5-9) | 10.0 | 2.5 |
| Prudent, à deux | 20 % | 98.8 % | 6.9 (5-11) | 8.9 | 2.4 |
| Prudent, à trois | 20 % | 98.7 % | 6.8 (5-11) | 8.8 | 1.7 |
| Acharné, à deux | 20 % | 99.0 % | 6.9 (5-10) | 8.9 | 2.9 |
| Curieux, à deux | 20 % | 91.7 % | 7.7 (5-10) | 10.7 | 2.0 |
| Prudent, à deux | 30 % | 91.8 % | 7.8 (5-11) | 9.9 | 1.9 |
| Prudent, à trois | 30 % | 88.6 % | 8.0 (5-11) | 10.0 | 1.0 |
| Acharné, à deux | 30 % | 93.2 % | 7.7 (5-11) | 9.7 | 2.3 |
| Curieux, à deux | 30 % | 70.9 % | 8.3 (5-11) | 11.5 | 1.3 |

« Curieux » : s'arrête à chaque brouillard voisin de son chemin.

Les chutes viennent toutes du dernier combat, ou presque : elles sont voulues.

Limites : les autres joueurs automatiques ignorent les brouillards facultatifs. Aucun n'intercepte le second Rampant ni n'attaque seul. Ils cherchent le premier Rampant dans le pire ordre, mais connaissent sinon le but à chaque instant. Un débutant sera plus lent.
