# Chronique 1 : Ce qui bat sous la terre

Version 0.2, 28 décembre 2026. Les règles citées sont dans `../regles.md`.

**But :** une partie difficile, mais dont chaque danger est annoncé. Elle reprend tout le tutoriel et ajoute quatre mécaniques : l'or et le marchand (§ 12), les puits (§ 13), les brèches (§ 14), les compagnons (§ 15).

**Données :** `Assets/StreamingAssets/Veilleurs/chronique-1/`. Carte, créatures, histoire et textes lui sont propres : la modifier ne change pas le tutoriel, et l'inverse.

## Histoire

Trois jours après la Déchirure, Edric est retrouvé. Le Cœur avait un jumeau, donné il y a quarante ans au Colosse pour qu'il porte la Rouille à la place des hommes. Une porte s'est refermée sur lui. La Première, la plus vieille des sentinelles, la garde. Les brèches la nourrissent.

Répond au tutoriel : Edric a caché la carte dans le Rampant, et il a forgé les Sceaux avec Oriane.
Reste ouvert : ce qui dort derrière la porte, et la cloche qui répond en mer. La suite est dans `../histoire/fil-conducteur.md`, qui révèle tout.

## Carte

31 régions, dont 10 lieux, coupées en deux par la Faille. Trois passages : le Col des Soupirs (cher), le Pont des Géants (direct), le Tunnel Aveugle (risqué). Chaque région a au moins deux accès.

## Déroulé

1. **La trace du jardinier.** Trouver Edric au Sanctuaire des Eaux.
2. **Celle qui garde la porte.** Refermer les brèches des Jardins, du Désert et de la Forêt. La dernière est gardée par une Sentinelle.
3. **La porte du Gouffre.** Vaincre la Première aux Gouffres Corrompus. Elle portait l'Éclat du second cœur, premier objet contre le Colosse.

La Première a 36 de force et 36 de volonté. Chaque brèche refermée lui en retire 5, et la présence d'Edric aux Gouffres aussi. Le reste s'achète : la force coûte 2 or au Port. Sans aucun achat, le joueur automatique ne gagne plus que 2 à 6 % du temps.

Edric peut suivre un héros dès qu'on l'a trouvé. Avec lui, refermer une brèche coûte 1 Cycle au lieu de 3.

Quêtes facultatives : le Carnet d'Edric (Laboratoires, à lui apporter où qu'il soit) retire 2 de force à la Première ; la Cloche du Phare (Hauts-Plateaux, à rapporter au Port) rapporte 5 or.

## Ce que la Rouille raconte

L'histoire avance même pour qui n'explore pas. La piste de Rouille annonce ces crans par un « ! ». La Rouille laisse 17 jours, moins un par créature vaincue.

| Rouille | Événement | Effet |
|---|---|---|
| 3 | Une lanterne de trop | Aucun, un indice |
| 4 | Une sentinelle en marche | Une Sentinelle aux Hauts-Plateaux |
| 5 | La petite au bastion | Quête facultative : ramener Lise donne un bouclier et 2 or |
| 7 | La meute | Deux Rampants |
| 9 | Elle se redresse | La Première gagne 3 de force |
| 11 | Ce qui sort de l'eau | Un Rampant au Port, tout près de la Citadelle |
| 13 | Le Cœur bégaie | Aucun, un indice |
| 15 | La dernière porte | Dernier avertissement |

## Résultats de simulation

Le joueur automatique laisse entrer la créature la plus forte et arrête les autres.

1 500 parties par ligne (`scripts/simuler.sh chronique-1 1500`). « Temps perdu » : part des journées où un héros ne fait rien.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros | Achats |
|---|---|---|---|---|---|---|
| 0 brèches refermées | 0 % | 0.0 % | 7.7 (4-12) | 13.5 | 18.9 | 1.2 |
| 1 brèches refermées | 0 % | 0.1 % | 7.4 (5-13) | 12.9 | 12.4 | 2.5 |
| 2 brèches refermées | 0 % | 28.7 % | 8.0 (3-13) | 13.3 | 7.2 | 4.9 |
| 3 brèches refermées | 0 % | 92.5 % | 7.9 (6-11) | 14.8 | 0.2 | 11.1 |
| 0 brèches refermées | 10 % | 0.1 % | 7.4 (4-12) | 12.3 | 9.3 | 1.2 |
| 1 brèches refermées | 10 % | 1.9 % | 7.7 (5-12) | 12.6 | 7.3 | 3.0 |
| 2 brèches refermées | 10 % | 27.6 % | 8.6 (3-13) | 14.4 | 4.0 | 5.9 |
| 3 brèches refermées | 10 % | 67.1 % | 8.7 (5-12) | 16.0 | 0.8 | 10.5 |
| 0 brèches refermées | 20 % | 0.2 % | 6.9 (4-12) | 10.6 | 4.6 | 1.3 |
| 1 brèches refermées | 20 % | 1.4 % | 7.8 (5-13) | 12.0 | 3.9 | 3.3 |
| 2 brèches refermées | 20 % | 15.9 % | 8.8 (3-14) | 14.7 | 2.3 | 6.3 |
| 3 brèches refermées | 20 % | 34.9 % | 9.1 (4-13) | 16.4 | 1.3 | 9.5 |
| 0 brèches refermées | 30 % | 0.1 % | 6.5 (4-12) | 9.3 | 2.0 | 1.2 |
| 1 brèches refermées | 30 % | 0.4 % | 7.7 (5-13) | 11.2 | 1.8 | 3.2 |
| 2 brèches refermées | 30 % | 5.4 % | 8.6 (3-14) | 14.1 | 1.4 | 6.0 |
| 3 brèches refermées | 30 % | 11.5 % | 8.9 (4-12) | 15.8 | 1.4 | 8.1 |

Le repère est la ligne « 3 brèches refermées » entre 10 et 20 % de temps perdu : 67 % et 35 %, soit 51 % en moyenne. C'est le bas de la cible de 50 à 60 %, exprès : la première version a été jugée trop facile en jouant.

Limites : ce joueur automatique connaît la carte, prend d'abord les brèches et n'attend jamais mieux préparé avant d'attaquer. Presque aucune partie n'est gagnée sans refermer les trois brèches. À confirmer en jouant.
