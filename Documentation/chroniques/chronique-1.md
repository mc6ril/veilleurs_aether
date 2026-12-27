# Chronique 1 : Ce qui bat sous la terre

Version 0.1, 27 décembre 2026. Les règles citées sont dans `../regles.md`.

**But :** une partie difficile, mais dont chaque danger est annoncé. Elle reprend tout le tutoriel et ajoute trois mécaniques : l'or et le marchand (§ 12), les puits (§ 13), les brèches (§ 14).

**Données :** `Assets/StreamingAssets/Veilleurs/chronique-1/`. Carte, créatures, histoire et textes lui sont propres : la modifier ne change pas le tutoriel, et l'inverse.

## Histoire

Le Cœur avait un jumeau. Il y a quarante ans, Edric l'a donné à une machine, pour qu'elle porte la Rouille à la place des hommes : le Colosse. Elle est devenue folle. Les brèches sont ses poumons.

Les deux cœurs tenaient les terres en place. Le réveil du second les a fait dériver : les lieux du tutoriel ne sont plus au même endroit, et la Couronne Brisée a disparu.

Répond au tutoriel : Edric a caché la carte dans le Rampant, et il a forgé les Sceaux avec Oriane.
Reste ouvert : la porte verrouillée au fond du Gouffre.

## Carte

31 régions, dont 10 lieux, coupées en deux par la Faille. Trois passages : le Col des Soupirs (cher), le Pont des Géants (direct), le Tunnel Aveugle (risqué). Chaque région a au moins deux accès.

## Déroulé

1. **La trace du jardinier.** Trouver Edric au Sanctuaire des Eaux.
2. **Le souffle du Colosse.** Refermer les brèches des Jardins, du Désert et de la Forêt. La dernière est gardée par une Sentinelle.
3. **Le second cœur.** Vaincre le Colosse aux Gouffres Corrompus.

Le Colosse peut être attaqué à tout moment. Il a 29 de force ; chaque brèche refermée lui en retire 5. C'est le choix central : le temps contre la sûreté.

Quêtes facultatives : le Carnet d'Edric (Laboratoires, à rapporter au Sanctuaire) retire 2 de force au Colosse ; la Cloche du Phare (Hauts-Plateaux, à rapporter au Port) rapporte 5 or.

Renforts : une Sentinelle à 3 de Rouille, deux Rampants à 6. La partie est perdue à 14.

## Résultats de simulation

1 500 parties par ligne (`scripts/simuler.sh chronique-1 1500`). « Temps perdu » : part des journées où un héros ne fait rien.

| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros |
|---|---|---|---|---|---|
| Façon de jouer | Temps perdu | Victoires | Jours | Rouille finale | Chutes de héros |
| 1 brèches refermées | 0 % | 0.0 % | 8.6 (8-10) | 14.0 | 36.6 |
| 2 brèches refermées | 0 % | 11.3 % | 7.6 (3-9) | 12.9 | 18.8 |
| 3 brèches refermées | 0 % | 96.2 % | 5.5 (5-8) | 10.5 | 0.2 |
| 1 brèches refermées | 10 % | 0.0 % | 8.7 (8-11) | 14.0 | 24.1 |
| 2 brèches refermées | 10 % | 22.6 % | 7.5 (3-10) | 12.4 | 10.3 |
| 3 brèches refermées | 10 % | 74.9 % | 6.4 (5-8) | 11.7 | 0.3 |
| 1 brèches refermées | 20 % | 0.1 % | 8.8 (8-11) | 14.0 | 15.1 |
| 2 brèches refermées | 20 % | 20.5 % | 7.8 (3-10) | 12.9 | 6.1 |
| 3 brèches refermées | 20 % | 40.6 % | 7.0 (5-9) | 12.9 | 0.8 |
| 1 brèches refermées | 30 % | 0.0 % | 8.8 (7-11) | 14.0 | 8.8 |
| 2 brèches refermées | 30 % | 13.3 % | 8.0 (3-10) | 13.4 | 3.7 |
| 3 brèches refermées | 30 % | 14.9 % | 7.4 (5-9) | 13.7 | 1.4 |


Le repère est la ligne « 3 brèches refermées » entre 10 et 20 % de temps perdu : 75 % et 41 %, soit 58 % en moyenne, dans la cible de 50 à 60 %.

Limites : ce joueur automatique connaît la carte, prend d'abord les brèches et n'attend jamais mieux préparé avant d'attaquer. Quand la Rouille atteint 9, il va au Colosse même s'il reste des brèches. À confirmer en jouant.
