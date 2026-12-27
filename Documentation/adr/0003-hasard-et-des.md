# ADR 0003 : hasard et dés

Statut : accepté, 27 décembre 2026

## Contexte
L'ancien jeu utilise une graine fixe (12345) : chaque partie donne les mêmes jets. En ligne, tous les joueurs doivent voir le même résultat.

## Décision
- Le core demande ses jets à un port `IDice`.
- En partie, un petit générateur écrit dans le core fournit les jets. Son état tient dans un nombre, enregistré avec la partie.
- Chaque nouvelle partie tire une graine différente. On peut en imposer une pour rejouer un cas.
- Seul l'arbitre lance les dés. L'arbitre est **le logiciel**, jamais une personne : c'est l'exemplaire du jeu qui applique les règles pour toute la partie (ADR 0006). Les autres joueurs reçoivent les résultats dans les faits, jamais l'état du générateur.
- Dans les tests, les dés suivent une liste écrite d'avance.

## Pourquoi pas `System.Random`
Son état ne s'enregistre pas, et ses tirages ne sont pas garantis identiques d'une version de .NET à l'autre.

## Conséquences
- Une partie rechargée continue avec les jets qu'elle aurait eus : recharger ne permet pas de retenter sa chance avec la même action.
- Un bug signalé avec sa graine et ses actions se reproduit.
