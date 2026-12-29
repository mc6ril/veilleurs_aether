# Les Veilleurs d'Æther : règles du jeu

Version 0.11, 28 décembre 2026. Ce document fait foi. En cas d'écart avec le code ou avec `veilleurs-aether.html`, c'est lui qui a raison.

- Chaque règle a un numéro stable, repris dans le nom de son test. Une règle supprimée ne libère pas son numéro.
- **[Plus tard]** : hors de la première version jouable.

## Vocabulaire

| Terme | Sens |
|---|---|
| Joueur | Une personne. Elle contrôle un ou plusieurs héros. |
| Cycle | Unité de temps d'un héros. Il en a 6 par jour. |
| Volonté | Réserve d'un héros ou d'une créature. Elle baisse quand il encaisse. |
| Force | Bonus fixe ajouté au meilleur dé en combat. |
| Rouille | Compte à rebours commun. Elle fait aussi avancer l'histoire. |
| Bouclier | Protection du Cœur-Citadelle. Il se brise quand une créature y entre. |
| Région | Case de la carte. Les régions voisines sont reliées entre elles. |
| Chronique | Un scénario : départ, événements, objectif, victoire. |

## 1. Partie et joueurs

- **R1.1** Le jeu est coopératif : tous les joueurs gagnent ou perdent ensemble.
- **R1.2** Une partie se joue de 1 à 4 joueurs.
- **R1.3** Les 4 héros sont toujours en jeu, répartis entre les joueurs : 4 pour un joueur seul, 2 et 2 à deux, 2, 1 et 1 à trois, 1 chacun à quatre.
- **R1.4** Seul le joueur qui contrôle un héros décide pour lui.
- **R1.5** Toutes les informations de la partie sont visibles par tous les joueurs, sauf ce que cache le brouillard (§ 11).
- **R1.6 [Plus tard]** Si un joueur se déconnecte, ses héros sont confiés à un autre joueur jusqu'à son retour.

## 2. Héros

- **R2.1** Un héros a une volonté, une force, un nombre de dés, une portée (mêlée ou distance) et une aptitude. Seule l'Archère attaque à distance ; plus tard, un objet pourra le permettre à un autre.
- **R2.2** Il commence avec 7 de volonté et 2 de force.
- **R2.3** Sa volonté ne dépasse jamais 20.
- **R2.4** Sous 7 de volonté, il lance un dé de moins, avec un minimum d'un dé.

| Héros | Portée | Dés (d6) | Aptitude |
|---|---|---|---|
| La Lame | Mêlée | 3 | **R2.5** Elle encaisse 1 dégât de moins à chaque round perdu. |
| L'Archère-Traqueuse | Distance | 3 | **R2.6** Chaque dé qui fait 1 est relancé une fois. |
| Le Tisseur d'Æther | Mêlée | 1 | **R2.7** Une fois par round, il peut retourner un petit dé, le sien ou celui d'un allié du combat : 1→6, 2→5, 3→4. |
| Le Forgeron-Nain | Mêlée | 3 | **R2.8** Un dé ne compte jamais pour moins de 3. |

- **R2.11** Le Tisseur choisit après les jets de tous les héros et avant celui de la créature. Il retourne le dé tel qu'il est tombé, relance de l'Archère comprise. Si aucun dé ne vaut 3 ou moins, il n'a rien à choisir et le round continue. Le minimum du Forgeron (R2.8) s'applique ensuite.
- **R2.9** Un héros qui tombe à 0 de volonté quitte le combat, perd 1 de force (minimum 1) et revient à 3 de volonté. Il reste dans sa région et garde ses objets.
- **R2.10 [Plus tard]** Une Chronique peut remplacer R2.9 par une chute définitive. Le héros dépose alors ses objets dans sa région.

## 3. Le jour

- **R3.1** Chaque héros commence la journée avec 6 Cycles.
- **R3.2** Les héros agissent dans l'ordre voulu par les joueurs, autant de fois que leurs Cycles le permettent.
- **R3.3** Quand il n'a plus de Cycle, un héros peut utiliser jusqu'à 3 Cycles supplémentaires par jour. Chacun lui coûte 2 de volonté.
- **R3.4** Un Cycle supplémentaire ne peut jamais faire tomber un héros à 0 de volonté.
- **R3.5** Un joueur peut terminer la journée de son héros à tout moment. Ce héros n'agit plus et ne combat plus jusqu'à l'aube.
- **R3.6** La journée d'un héros se termine d'elle-même quand il ne peut plus dépenser aucun Cycle, supplémentaire ou non. Pendant un combat, on attend la fin du combat et le partage de la récompense.
- **R3.7** La nuit tombe quand la journée de tous les héros est terminée.
- **R3.8** En ligne, les actions sont résolues une par une, dans leur ordre d'arrivée. Une action devenue impossible est refusée et ne coûte rien.

## 4. Déplacement

- **R4.1** Un héros se déplace de région voisine en région voisine.
- **R4.2** Entrer dans une région coûte son coût d'entrée en Cycles : 1, sauf indication de la carte.
- **R4.3** Si le joueur vise une région éloignée, le héros prend le chemin le moins cher. Il s'arrête quand il n'a plus assez de Cycles normaux. Un Cycle supplémentaire ne sert qu'à entrer dans une région voisine, choisie exprès.
- **R4.4** Un déplacement s'interrompt dès qu'un événement se déclenche.
- **R4.5** Plusieurs héros peuvent occuper la même région.
- **R4.6** Une créature ne bloque pas le passage et ne déclenche pas de combat.
- **R4.7** Un joueur peut annuler ses derniers déplacements, du plus récent au plus ancien. Un déplacement devient définitif dès qu'une autre action est faite, ou s'il a révélé quelque chose (brouillard, événement, nuit).
- **R4.8** Les lanternes des régions où un héros est passé, même sans s'y arrêter, s'allument et le restent toute la partie. Annuler le déplacement les éteint.

## 5. Combat

### Engager
- **R5.1** Un héros peut attaquer une créature de sa région. Un héros à distance peut aussi attaquer depuis une région voisine.
- **R5.2** L'attaquant participe forcément. Les autres héros à portée, dont la journée n'est pas terminée, choisissent de participer ou non. Le premier round commence quand tous ont répondu.
- **R5.3** Pendant un combat, aucune autre action n'est possible dans la partie.

### Un round
- **R5.4** Chaque participant paie 1 Cycle, supplémentaire si besoin (R3.3). S'il ne peut pas payer, il se retire.
- **R5.5** Chaque participant lance ses dés, garde le meilleur et ajoute sa force. Le score du groupe est la somme de ces résultats.
- **R5.6** La créature lance ses dés, garde le meilleur et ajoute sa force. Ses dés identiques s'additionnent : un double 4 vaut 8. Cela ne vaut pas pour les héros.
- **R5.7** Le camp au score le plus faible encaisse la **différence** entre les deux scores.
- **R5.8** En cas d'égalité, personne n'encaisse.

### Qui encaisse
- **R5.9** Les dégâts vont aux participants en mêlée. S'il n'y en a aucun, ils vont aux participants à distance.
- **R5.10** Ils sont partagés également. Le reste va, point par point, aux héros qui ont le plus de volonté.

### Continuer ou partir
- **R5.11** Après chaque round, chaque participant choisit de continuer ou de se retirer. Le retrait est gratuit et définitif pour ce combat.
- **R5.12** S'il ne reste aucun participant, le combat s'arrête et la créature récupère toute sa volonté.
- **R5.13** À 0 de volonté, la créature est vaincue et retirée de la carte. Les événements liés à sa mort se déclenchent, puis la Rouille avance de 1.
- **R5.14** Les participants du dernier round se partagent librement la récompense de la créature, en volonté ou, si la Chronique a un marchand, en or (§ 12). L'un d'eux annonce le partage pour tous. Rien d'autre n'est possible avant.

## 6. Créatures

| Créature | Dés | Force | Volonté | Ordre de déplacement | Récompense |
|---|---|---|---|---|---|
| Rampant | 2d6 | 1 | 8 | 1 | 3 |
| Sentinelle Endommagée | 2d8 | 5 | 13 | 2 | 5 |
| Sentinelle Rouillée | 2d8 | 12 | 15 | 2 | 5 |
| Colosse Corrompu | 4d8 | 50 | 36 | 0 | 10 |

Ces valeurs sont celles du tutoriel. Chaque Chronique a les siennes, dans son fichier `creatures.json`.

Intention de chaque créature, à respecter si les valeurs changent. Chances de victoire mesurées par simulation (4 000 combats par équipe), en jeu prudent puis acharné :

| Créature | Intention | Héros en forme (6 Cycles) | Héros fatigués (3 Cycles) |
|---|---|---|---|
| Rampant | Un pari pour un héros seul, sans danger à deux | 1 héros : 50 %, 66 % | 1 héros : 11 %, 40 % |
| Sentinelle Endommagée (tutoriel) | Apprendre à combattre en groupe | 2 héros : 79 %, 91 % | 2 héros : 21 %, 69 % |
| Sentinelle Rouillée | Impossible à deux, disputée à trois, sûre à quatre | 3 héros : 78 %, 91 % | 3 héros : 16 %, 64 % |
| Colosse | Hors d'atteinte dans le tutoriel : c'est l'adversaire final de toute la saga | 4 héros : 0 % | 4 héros : 0 % |

- *Prudent* : retrait à 3 de volonté ou moins, aucun Cycle supplémentaire.
- *Acharné* : aucun retrait volontaire, Cycles supplémentaires utilisés.

- **R6.1** Une Chronique peut rendre une créature immobile. Elle ne se déplace alors jamais.
- **R6.2** Chaque nuit, les autres créatures avancent d'une région vers le Cœur-Citadelle, par le chemin le plus court.
- **R6.3** Elles avancent une par une, par ordre de déplacement croissant. À égalité, la plus proche du Cœur-Citadelle passe d'abord, puis la plus ancienne.
- **R6.4** Si la région visée contient déjà une créature, celle qui avance saute à la suivante, et ainsi de suite.
- **R6.5** Une créature qui atteint le Cœur-Citadelle brise un bouclier et disparaît. La Rouille n'avance pas : laisser passer une créature fait gagner du temps, une fois.
- **R6.9** Le nombre de boucliers dépend des héros en jeu au départ : 4 pour un héros, 3 pour deux, 2 pour trois, 1 pour quatre. Avec R1.3, il y en a donc 1.
- **R6.10** Si une créature entre alors qu'il ne reste aucun bouclier, la partie est perdue aussitôt.
- **R6.11** Un événement peut ajouter un bouclier.
- **R6.6** Une créature qui apparaît pendant la nuit ne bouge pas avant la nuit suivante.
- **R6.7** Un événement peut faire apparaître plusieurs créatures dans la même région. R6.4 ne concerne que les déplacements.
- **R6.8** Le trajet des créatures visibles (R11.8) est connu de tous : la carte montre où chacune ira cette nuit, puis la suite de sa route.

## 7. La nuit

- **R7.1** La nuit se déroule dans cet ordre :
  1. les créatures avancent ;
  2. une créature sort de la brèche qui gronde (§ 14) ;
  3. la Rouille avance de 1 ;
  4. l'aube se lève : chaque héros retrouve 6 Cycles et ses 3 Cycles supplémentaires, les puits se remplissent, et l'on sait quelle brèche gronde.
- **R7.2** La volonté ne remonte pas à l'aube.

## 8. Rouille

- **R8.1** La Rouille part de 1, comme les jours, et finit à 13, la case « Fin ». Une Chronique peut changer la limite.
- **R8.2** Elle avance toujours d'un cran à la fois. Les événements d'un cran se déclenchent avant le cran suivant.
- **R8.3** Dès qu'elle atteint sa limite, la partie est perdue, de jour comme de nuit.

## 9. Objets

- **R9.1** Ramasser, déposer ou donner un objet ne coûte pas de Cycle.
- **R9.2** Un héros ramasse ou dépose un objet dans sa région. Il donne un objet à un héros de la même région.
- **R9.3** Ces gestes sont interdits pendant un combat, et à un héros dont la journée est terminée.
- **R9.4** Le nombre d'objets portés n'est pas limité dans la première version.

## 10. Chroniques et fin de partie

- **R10.1** Une Chronique définit les régions de départ, les créatures, les événements, l'objectif affiché et la condition de victoire.
- **R10.2** Un événement se déclenche quand :
  - la Rouille atteint un cran ;
  - un héros entre dans une région, avec un objet précis si la Chronique le demande ;
  - une créature est vaincue, désignée par son type ou précisément ;
  - tous les héros ont quitté un combat contre une créature précise ;
  - une créature, précise ou non, atteint le Cœur-Citadelle, avant que le bouclier se brise ;
  - un objet est ramassé dans une région (le recevoir du brouillard ou d'un héros ne compte pas) ;
  - un brouillard est dévoilé ;
  - une brèche est refermée ;
  - un héros apporte un objet là où s'en trouve un autre (ou un compagnon) ;
  - plusieurs étapes de l'histoire sont accomplies.
- **R10.12** Les crans de Rouille qui portent un événement sont annoncés à tous, sans dire lequel.
- **R10.3** Un événement ne se déclenche qu'une fois, sauf indication contraire.
- **R10.4** Les effets d'un événement s'appliquent dans l'ordre où ils sont écrits.
- **R10.5** La partie est gagnée dès que la condition de victoire est remplie.
- **R10.6** La première condition de fin remplie, victoire ou défaite, arrête la partie.
- **R10.8** Un événement peut demander l'objet qu'un héros apporte : le héros le remet, et l'objet quitte la partie.
- **R10.9** Un événement peut faire perdre ou gagner de la force à une créature, pour toute la partie, avec un minimum de 0.
- **R10.10** Un événement peut donner la victoire. Un combat perdu peut donc terminer une Chronique gagnée, comme dans le tutoriel.
- **R10.11** Chaque Chronique commence avec les valeurs de R2.2 : la force et l'or gagnés ailleurs ne suivent pas.
- **R10.7 [Plus tard]** Dans une Chronique à chute définitive (R2.10), la partie est aussi perdue quand tous les héros sont tombés.

## 11. Brouillard

- **R11.1** Une Chronique peut couvrir des régions de brouillard. Les joueurs voient où il se trouve, pas ce qu'il cache.
- **R11.2** Un héros qui **termine** son déplacement dans une région couverte dévoile le brouillard. La traverser ne le dévoile pas.
- **R11.3** L'effet s'applique aussitôt au héros qui l'a dévoilé, puis le brouillard disparaît. Cela ne coûte pas de Cycle.
- **R11.4** Un brouillard peut cacher de la volonté, un point de force, un objet, une créature ou un événement.
- **R11.5** La Chronique fixe la place de chaque contenu. **[Plus tard]** Elle pourra les mélanger au début de la partie.
- **R11.6** Une créature dans la région n'empêche pas de dévoiler le brouillard. Une créature cachée apparaît sans déclencher de combat.
- **R11.7** Le nom d'une région reste caché tant que son brouillard n'est pas dissipé. La quête, elle, peut la nommer.
- **R11.8** Une créature sous le brouillard est cachée : ni pion, ni trajet, ni attaque possible. On apprend seulement qu'elle est apparue quelque part. Elle se montre quand elle en sort ou quand un héros dissipe le brouillard. C'est un écart voulu avec Andor, pour que la chercher soit un enjeu.

## 12. Or et marchand

- **R12.1** Une Chronique qui a un marchand utilise l'or. Chaque héros a le sien.
- **R12.2** Chaque point de récompense devient, au choix, 1 de volonté ou 1 or pour un vainqueur, même s'il est seul.
- **R12.3** Un héros dans la région du marchand achète autant d'offres que son or le permet. Lui seul en profite. Cela ne coûte pas de Cycle.
- **R12.4** La Chronique fixe les offres et leur prix. Un marchand vend de la force et des objets, jamais de volonté : elle vient des puits (§ 13).
- **R12.5** Un héros peut donner de l'or à un héros de sa région dont la journée n'est pas terminée, sans dépenser de Cycle.

## 13. Puits de volonté

- **R13.1** Un héros dans la région d'un puits peut y boire pour gagner 3 de volonté, sans dépenser de Cycle.
- **R13.2** Chaque puits sert une fois par jour, pour un seul héros. Il se remplit à l'aube.
- **R13.3** Un héros à 20 de volonté ne peut pas y boire.

## 14. Brèches

- **R14.1** Une Chronique peut ouvrir des brèches dans certaines régions. À chaque aube, on en tire une au hasard : elle gronde. Tous les joueurs le voient.
- **R14.2** La nuit suivante, une créature en sort. Elle n'avance que la nuit d'après (R6.6).
- **R14.3** Une brèche refermée reste dans le tirage. Si elle est tirée, la nuit est calme.
- **R14.4** Un héros referme une brèche de sa région en payant son coût en Cycles, supplémentaires compris. Elle se tait aussitôt et ne se rouvre pas.
- **R14.5** Une créature dans la région empêche de refermer la brèche.

## 15. Compagnons

- **R15.1** Un compagnon a son pion sur la carte. Un héros de sa région peut l'emmener, le confier à un autre ou le laisser, comme un objet (§ 9). Il se déplace alors avec lui.
- **R15.2** Un compagnon ne se bat pas. La Chronique dit ce qu'il apporte, par exemple des Cycles en moins pour refermer une brèche de sa région (minimum 1).
- **R15.3** Quand les créatures se sont déplacées la nuit, un compagnon qui se trouve sans héros dans la région de l'une d'elles s'enfuit au Cœur-Citadelle.

## Difficulté des Chroniques

- **Tutoriel : 100 % de victoires visé.** Il apprend les règles une par une et pardonne les erreurs. Il dure 5 jours au mieux, 6 à 8 en découvrant le jeu. Voir `chroniques/tutoriel.md`.
- **Scénario 1 : 50 à 60 % de victoires visé.** Il reprend toutes les règles du tutoriel et ajoute l'or, les puits, les brèches et les compagnons. Voir `chroniques/chronique-1.md`.
- La Rouille garde les mêmes règles partout : on règle la difficulté par les ennemis, le brouillard, les objectifs et les distances.
- Chaque Chronique est simulée en entier avant d'être acceptée.

## Carte

Chaque Chronique a sa carte. Celle du tutoriel est volontairement petite ; celle du scénario 1 est décrite dans `chroniques/chronique-1.md`. Aucun test de règle ne dépend de leur forme : ces tests utilisent de petites cartes écrites pour eux.

## Prévu plus tard

Équipement, potions et runes, une famille par Chronique (`histoire/fil-conducteur.md`). Rouille qui envahit les routes.
