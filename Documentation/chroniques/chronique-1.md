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

La Première a 38 de force et 36 de volonté. Chaque brèche refermée lui en retire 5, et la présence d'Edric aux Gouffres aussi. Le reste s'achète : la force coûte 2 or au Port. Sans aucun achat, le joueur automatique ne gagne plus que 1 à 3 % du temps.

Edric peut suivre un héros dès qu'on l'a trouvé. Avec lui, refermer une brèche coûte 1 Cycle au lieu de 3.

Quêtes facultatives : le Carnet d'Edric (Laboratoires, à lui apporter où qu'il soit) retire 2 de force à la Première ; la Cloche du Phare (Hauts-Plateaux, à rapporter au Port) rapporte 5 or.

## Ce que la Rouille raconte

L'histoire avance même pour qui n'explore pas. La piste de Rouille annonce ces crans par un « ! ». La partie est perdue à 17.

| Rouille | Événement | Effet |
|---|---|---|
| 2 | Une lanterne de trop | Aucun, un indice |
| 3 | Une sentinelle en marche | Une Sentinelle aux Hauts-Plateaux |
| 4 | La petite au bastion | Quête facultative : ramener Lise donne 1 de force et 2 or |
| 6 | La meute | Deux Rampants |
| 8 | Elle se redresse | La Première gagne 3 de force |
| 10 | Ce qui sort de l'eau | Un Rampant au Port, tout près de la Citadelle |
| 12 | Le Cœur bégaie | Aucun, un indice |
| 14 | La dernière porte | Dernier avertissement |

## Résultats de simulation

1 500 parties par ligne (`scripts/simuler.sh chronique-1 1500`). « Temps perdu » : part des journées où un héros ne fait rien.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros | Achats |
|---|---|---|---|---|---|---|
| 0 brèches refermées | 0 % | 0.0 % | 9.0 (8-10) | 17.0 | 61.9 | 0.0 |
| 1 brèches refermées | 0 % | 0.0 % | 9.5 (9-12) | 17.0 | 49.7 | 2.0 |
| 2 brèches refermées | 0 % | 12.1 % | 9.1 (3-11) | 15.8 | 30.2 | 2.9 |
| 3 brèches refermées | 0 % | 95.9 % | 7.4 (6-10) | 14.2 | 0.1 | 9.9 |
| 0 brèches refermées | 10 % | 0.0 % | 9.0 (8-10) | 17.0 | 38.4 | 0.0 |
| 1 brèches refermées | 10 % | 0.0 % | 9.6 (8-13) | 17.0 | 32.4 | 1.6 |
| 2 brèches refermées | 10 % | 8.7 % | 9.2 (5-12) | 16.2 | 18.2 | 3.0 |
| 3 brèches refermées | 10 % | 64.1 % | 8.1 (6-10) | 15.6 | 0.8 | 9.6 |
| 0 brèches refermées | 20 % | 0.0 % | 9.0 (8-10) | 17.0 | 22.7 | 0.0 |
| 1 brèches refermées | 20 % | 0.0 % | 9.7 (8-13) | 17.0 | 20.0 | 1.4 |
| 2 brèches refermées | 20 % | 6.3 % | 9.4 (5-12) | 16.5 | 10.6 | 3.1 |
| 3 brèches refermées | 20 % | 30.3 % | 8.5 (7-11) | 16.4 | 1.8 | 9.0 |
| 0 brèches refermées | 30 % | 0.0 % | 9.0 (8-10) | 17.0 | 12.8 | 0.1 |
| 1 brèches refermées | 30 % | 0.0 % | 9.8 (8-12) | 17.0 | 11.3 | 1.3 |
| 2 brèches refermées | 30 % | 1.7 % | 9.4 (5-12) | 16.9 | 6.6 | 3.2 |
| 3 brèches refermées | 30 % | 10.1 % | 8.6 (7-11) | 16.8 | 2.3 | 8.0 |

Le repère est la ligne « 3 brèches refermées » entre 10 et 20 % de temps perdu : 64 % et 30 %, soit 47 % en moyenne. C'est un peu sous la cible de 50 à 60 %, exprès : la première version a été jugée trop facile en jouant.

Limites : ce joueur automatique connaît la carte, prend d'abord les brèches et n'attend jamais mieux préparé avant d'attaquer. Presque aucune partie n'est gagnée sans refermer les trois brèches. À confirmer en jouant.
