# Tutoriel : La Première Lueur

Version 0.4, 27 décembre 2026. Les règles citées sont dans `../regles.md`.

**But :** apprendre les règles de base, une à la fois, au moment où elles servent. Tout ce qui est appris ici resservira dans le scénario 1.

**Données :** `Assets/StreamingAssets/Veilleurs/tutoriel/`. La carte est faite pour ce tutoriel : 29 régions, dont 8 lieux. Chaque région a au moins deux accès.

## Histoire

Le Cœur-Citadelle a cessé de battre. Oriane, sa vieille gardienne, envoie les quatre Veilleurs le rallumer. Ils suivent la trace d'Edric, le jardinier disparu, et trouvent une carte laissée exprès pour eux.

Restent ouverts pour la suite : qui a caché la carte, pourquoi le nom d'Edric est sur un Sceau, et ce qui bat aux Gouffres Corrompus (le Colosse, accroche du scénario 1).

## Déroulé

Les quatre héros partent du Cœur-Citadelle. Un « ! » montre le lieu de la quête, puis la Citadelle quand il faut rentrer. Chaque récit est séparé de sa leçon, dans un encadré « À savoir ».

| Quête | Le joueur fait | Il apprend |
|---|---|---|
| 1. Rallumer les lanternes | Va à l'Allée des Lanternes, à un pas | Se déplacer, les Cycles, le brouillard, la volonté |
| 2. Retrouver le jardinier | Va aux Jardins Oubliés et trouve la Fiole | Les objets, finir la journée |
| 3. La bête de la Forêt | Bat à plusieurs un Rampant immobile | Se regrouper, combattre, la récompense |
| 4. Ce que cachait la bête | Ramasse la carte et la rapporte avec la Fiole | Ramasser et livrer, le prix d'une mise à mort |
| 5. Les deux Sceaux | Se sépare en deux groupes ; un Rampant marche sur la Citadelle | Se répartir, les routes abîmées, la nuit, choisir ses combats |
| 6. La gardienne endormie | Bat la Sentinelle à deux ou plus | La mêlée protège, se retirer |
| 7. Rendre son souffle au Cœur | Rapporte la Relique | Donner un objet, la victoire |

Quête facultative, « La forge ensablée » : le marteau du Désert des Échos, rapporté à la Citadelle, donne 2 de force à son porteur.

Les quêtes s'enchaînent dans l'ordre même si le joueur explore en avance : une étape déjà faite est reconnue dès que la précédente s'achève.

La Rouille perd la partie à 14 au lieu de 12, pour laisser le temps d'explorer.

## Brouillard

Contenus fixes, pour que chaque leçon arrive au bon moment. Les six premiers sont sur le trajet de l'histoire ou presque ; les autres récompensent la curiosité, sauf un, qui apprend à s'en méfier.

| Région | Contenu |
|---|---|
| Allée des Lanternes, vers les Jardins | 3 de volonté |
| Jardins Oubliés | Fiole d'Æther |
| Couronne Brisée | Premier sceau |
| Hauts-Plateaux | Second sceau |
| Galerie Basse, vers les Laboratoires | 3 de volonté |
| Désert des Échos | Le marteau d'Ilvar, quête facultative |
| Lisière Bleue | 1 de force, entre les Jardins et la Forêt |
| Muraille Effondrée | 3 de volonté |
| Corniche | 3 de volonté |
| Terres Oxydées | 1 de force et des traces du Colosse, qui annoncent le scénario 1 |
| Plaine de Cendre | 1 de force |
| Marais Salé | Un Rampant, qui marche vers la Citadelle |

## Résultats de simulation

5 000 parties par ligne, jouées par un joueur automatique avec les vraies règles (`scripts/simuler.sh tutoriel 5000`). « Temps perdu » : part des journées où un héros ne fait rien. Entre parenthèses, la partie la plus courte et la plus longue.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros |
|---|---|---|---|---|---|
| Prudent, à deux | 0 % | 100.0 % | 4.0 (4-4) | 5.0 | 0.0 |
| Prudent, à trois | 0 % | 100.0 % | 4.0 (4-4) | 5.0 | 0.0 |
| Acharné, à deux | 0 % | 100.0 % | 4.0 (4-4) | 5.0 | 0.0 |
| Curieux, à deux | 0 % | 100.0 % | 5.0 (5-6) | 7.0 | 0.0 |
| Prudent, à deux | 10 % | 100.0 % | 4.7 (4-10) | 6.2 | 0.0 |
| Prudent, à trois | 10 % | 100.0 % | 4.8 (4-10) | 6.3 | 0.0 |
| Acharné, à deux | 10 % | 100.0 % | 4.7 (4-10) | 6.2 | 0.0 |
| Curieux, à deux | 10 % | 100.0 % | 5.7 (5-10) | 7.6 | 0.0 |
| Prudent, à deux | 20 % | 99.9 % | 5.6 (4-12) | 7.3 | 0.0 |
| Prudent, à trois | 20 % | 99.9 % | 5.8 (4-12) | 7.5 | 0.0 |
| Acharné, à deux | 20 % | 100.0 % | 5.6 (4-12) | 7.3 | 0.0 |
| Curieux, à deux | 20 % | 99.5 % | 6.4 (5-11) | 8.6 | 0.0 |
| Prudent, à deux | 30 % | 98.5 % | 6.7 (4-13) | 8.6 | 0.1 |
| Prudent, à trois | 30 % | 97.8 % | 7.0 (4-13) | 8.9 | 0.0 |
| Acharné, à deux | 30 % | 98.9 % | 6.6 (4-13) | 8.5 | 0.0 |
| Curieux, à deux | 30 % | 95.0 % | 7.4 (5-13) | 9.8 | 0.0 |

« Curieux » : s'arrête à chaque brouillard voisin de son chemin.

Limites : les autres joueurs automatiques ignorent les brouillards facultatifs. Aucun n'intercepte le second Rampant ni n'attaque seul. Tous connaissent le but à chaque instant. Un débutant sera plus lent.
