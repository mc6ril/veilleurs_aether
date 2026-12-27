# Tutoriel : La Première Lueur

Version 0.3, 27 décembre 2026. Les règles citées sont dans `../regles.md`.

**But :** apprendre les règles de base, une à la fois, au moment où elles servent. Tout ce qui est appris ici resservira dans le scénario 1.

**Données :** `Assets/StreamingAssets/Veilleurs/tutoriel/`. La carte est faite pour ce tutoriel : 29 régions, dont 8 lieux. Chaque région a au moins deux accès.

## Déroulé

Les quatre héros partent du Cœur-Citadelle.

| Étape | Le joueur fait | Il apprend |
|---|---|---|
| 1 | Marche vers les Jardins Oubliés. Un premier brouillard, sur la route, rend 3 de volonté. | Se déplacer, les Cycles, dévoiler le brouillard |
| 2 | Dévoile les Jardins et trouve la fiole d'Æther. Un Rampant immobile apparaît à la Forêt de Verre. | Les objets, un événement |
| 3 | Bat le Rampant à la Forêt. Il laisse tomber une carte. | Combattre, se retirer, la récompense, la Rouille d'une mise à mort |
| 4 | Un second Rampant part des Terres Oxydées vers la Citadelle : l'intercepter ou le laisser passer. | La nuit, le déplacement des créatures, choisir ses combats |
| 5 | Emprunte des routes abîmées, qui coûtent 2 Cycles, et se sépare en deux groupes : un sceau dans le brouillard de la Couronne Brisée, un autre dans celui des Hauts-Plateaux. | Le coût d'entrée, se répartir les tâches |
| 6 | Réunit la fiole et les deux sceaux au Cœur-Citadelle. La Sentinelle Endommagée s'éveille aux Laboratoires Déchus. | Transporter et donner un objet |
| 7 | Bat la Sentinelle à deux ou plus. | Combattre en groupe, la mêlée protège, le pouvoir du Tisseur |
| 8 | Ramène la Relique au Cœur-Citadelle : victoire. | La condition de victoire |

Le récit de fin montre le Colosse qui s'éveille aux Gouffres Corrompus. C'est l'accroche du scénario 1 : il n'apparaît pas dans le tutoriel.

## Brouillard

Contenus fixes, pour que chaque leçon arrive au bon moment. Les six premiers sont sur le trajet de l'histoire ou presque ; les autres récompensent la curiosité, sauf un, qui apprend à s'en méfier.

| Région | Contenu |
|---|---|
| Allée des Lanternes, vers les Jardins | 3 de volonté |
| Jardins Oubliés | Fiole d'Æther |
| Couronne Brisée | Premier sceau |
| Hauts-Plateaux | Second sceau |
| Galerie Basse, vers les Laboratoires | 3 de volonté |
| Désert des Échos | 1 de force, un détour facultatif |
| Lisière Bleue | 1 de force, entre les Jardins et la Forêt |
| Muraille Effondrée | 3 de volonté |
| Corniche | 3 de volonté |
| Terres Oxydées | 1 de force et des traces du Colosse, qui annoncent le scénario 1 |
| Plaine de Cendre | 1 de force |
| Marais Salé | Un Rampant, qui marche vers la Citadelle |

## Résultats de simulation

5 000 parties par ligne, jouées par un joueur automatique avec les vraies règles (`scripts/simuler.sh 5000`). « Temps perdu » : part des journées où un héros ne fait rien. Entre parenthèses, la partie la plus courte et la plus longue.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros |
|---|---|---|---|---|---|
| Prudent, à deux | 0 % | 100.0 % | 4.0 (4-4) | 6.0 | 0.0 |
| Prudent, à trois | 0 % | 100.0 % | 4.0 (4-4) | 6.0 | 0.0 |
| Acharné, à deux | 0 % | 100.0 % | 4.0 (4-4) | 6.0 | 0.0 |
| Curieux, à deux | 0 % | 100.0 % | 4.0 (4-5) | 6.0 | 0.0 |
| Prudent, à deux | 10 % | 100.0 % | 4.3 (4-9) | 6.3 | 0.0 |
| Prudent, à trois | 10 % | 100.0 % | 4.5 (4-9) | 6.5 | 0.0 |
| Acharné, à deux | 10 % | 100.0 % | 4.3 (4-9) | 6.3 | 0.0 |
| Curieux, à deux | 10 % | 100.0 % | 4.8 (4-8) | 6.9 | 0.0 |
| Prudent, à deux | 20 % | 99.9 % | 4.8 (4-10) | 6.7 | 0.0 |
| Prudent, à trois | 20 % | 99.7 % | 5.2 (4-10) | 7.2 | 0.0 |
| Acharné, à deux | 20 % | 99.9 % | 4.7 (4-9) | 6.7 | 0.0 |
| Curieux, à deux | 20 % | 98.9 % | 5.5 (4-9) | 7.8 | 0.0 |
| Prudent, à deux | 30 % | 98.2 % | 5.5 (4-10) | 7.5 | 0.1 |
| Prudent, à trois | 30 % | 95.6 % | 6.2 (4-11) | 8.2 | 0.0 |
| Acharné, à deux | 30 % | 99.1 % | 5.4 (4-10) | 7.4 | 0.0 |
| Curieux, à deux | 30 % | 92.5 % | 6.3 (4-9) | 8.8 | 0.0 |

« Curieux » : s'arrête à chaque brouillard voisin de son chemin.

Limites : les autres joueurs automatiques ignorent les brouillards facultatifs. Aucun n'intercepte le second Rampant ni n'attaque seul. Tous connaissent le but à chaque instant. Un débutant sera plus lent.
