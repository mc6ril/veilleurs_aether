# ADR 0004 : données du jeu et des Chroniques

Statut : accepté, 27 décembre 2026

## Contexte
Aujourd'hui, le JSON est importé en assets Unity. Il y a donc deux versions des mêmes données, et les assets de la Chronique 1 ont perdu le lien vers leur script : le jeu ne la charge plus. De plus, une valeur inconnue est remplacée par une valeur par défaut, avec un simple avertissement.

## Décision
- Le JSON est la **seule source** pour les règles : carte, héros, créatures, Chroniques.
- Un adapter le lit au démarrage et le traduit en définitions du core. Plus d'étape d'import.
- Le core vérifie les définitions avant de créer la partie : identifiants inconnus, régions inaccessibles, victoire impossible faute d'objet. Une erreur bloque le lancement et indique l'élément fautif.
- Les images et les couleurs restent côté Unity, dans la feuille de style, reliées par identifiant (`carte-lame`, `heros-lame`).
- Les fichiers sont dans `Assets/StreamingAssets/Veilleurs/` : les héros sont communs ; tout le reste est dans un dossier par Chronique (`carte.json`, `creatures.json`, `chronique.json`, `textes.json`). Régler une Chronique ne change donc jamais les autres.
- L'éditeur de carte sera repris plus tard : il lira et écrira le JSON.
- Le JSON est lu avec Newtonsoft Json (paquet Unity), car `JsonUtility` ne gère ni les dictionnaires ni les effets de formes différentes.

## Conséquences
- Écrire une Chronique ne demande que du JSON, tant qu'elle utilise des déclencheurs et des effets existants.
- Un test charge tous les fichiers réels et vérifie qu'ils sont valides.
- Une faute de frappe dans un nom de champ ou de type bloque aussi la lecture, avec le nom du fichier.
- L'éditeur de carte doit être adapté, et les importateurs disparaissent.
