# Chronique 1 : Ce qui bat sous la terre

Version 0.1, 27 décembre 2026. Les règles citées sont dans `../regles.md`.

**But :** une partie difficile, mais dont chaque danger est annoncé. Elle reprend tout le tutoriel et ajoute trois mécaniques : l'or et le marchand (§ 12), les puits (§ 13), les brèches (§ 14).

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

La Première a 40 de force et 36 de volonté. Chaque brèche refermée lui en retire 5, et le sifflet qu'Edric confie au Sanctuaire aussi, une fois porté aux Gouffres. Le reste s'achète : la force coûte 2 or au Port. Sans aucun achat, le joueur automatique ne gagne plus que 2 à 8 % du temps.

Quêtes facultatives : le Carnet d'Edric (Laboratoires, à rapporter au Sanctuaire) retire 2 de force à la Première ; la Cloche du Phare (Hauts-Plateaux, à rapporter au Port) rapporte 5 or.

Renforts : une Sentinelle à 3 de Rouille, deux Rampants à 6. La partie est perdue à 16.

## Résultats de simulation

1 500 parties par ligne (`scripts/simuler.sh chronique-1 1500`). « Temps perdu » : part des journées où un héros ne fait rien.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros | Achats |
|---|---|---|---|---|---|---|
| 0 brèches refermées | 0 % | 0.0 % | 9.0 (8-10) | 16.0 | 65.3 | 0.0 |
| 1 brèches refermées | 0 % | 0.0 % | 9.5 (9-11) | 16.0 | 56.9 | 2.0 |
| 2 brèches refermées | 0 % | 0.0 % | 9.5 (8-11) | 16.0 | 46.0 | 1.0 |
| 3 brèches refermées | 0 % | 96.3 % | 5.9 (5-9) | 11.5 | 0.2 | 9.4 |
| 0 brèches refermées | 10 % | 0.0 % | 9.0 (8-10) | 16.0 | 41.6 | 0.0 |
| 1 brèches refermées | 10 % | 0.0 % | 9.6 (8-12) | 16.0 | 36.3 | 1.8 |
| 2 brèches refermées | 10 % | 1.3 % | 9.6 (5-12) | 15.9 | 28.2 | 1.4 |
| 3 brèches refermées | 10 % | 73.3 % | 7.1 (5-10) | 13.5 | 0.7 | 8.6 |
| 0 brèches refermées | 20 % | 0.0 % | 9.0 (8-10) | 16.0 | 25.8 | 0.0 |
| 1 brèches refermées | 20 % | 0.0 % | 9.7 (8-12) | 16.0 | 22.0 | 1.7 |
| 2 brèches refermées | 20 % | 1.5 % | 9.6 (5-12) | 15.9 | 16.8 | 1.7 |
| 3 brèches refermées | 20 % | 34.9 % | 7.9 (5-10) | 15.0 | 1.8 | 7.4 |
| 0 brèches refermées | 30 % | 0.0 % | 9.0 (8-10) | 16.0 | 15.5 | 0.0 |
| 1 brèches refermées | 30 % | 0.0 % | 9.8 (8-12) | 16.0 | 12.4 | 1.5 |
| 2 brèches refermées | 30 % | 0.7 % | 9.5 (5-12) | 16.0 | 9.9 | 1.8 |
| 3 brèches refermées | 30 % | 11.0 % | 8.3 (5-11) | 15.7 | 2.4 | 6.5 |

Le repère est la ligne « 3 brèches refermées » entre 10 et 20 % de temps perdu : 73 % et 35 %, soit 54 % en moyenne, dans la cible de 50 à 60 %.

Limites : ce joueur automatique connaît la carte, prend d'abord les brèches et n'attend jamais mieux préparé avant d'attaquer. Presque aucune partie n'est gagnée sans refermer les trois brèches. À confirmer en jouant.
