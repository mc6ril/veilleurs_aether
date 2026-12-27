# Les Veilleurs d'Æther

Jeu de plateau coopératif, de 1 à 4 joueurs, inspiré d'Andor. Unity 6000.5.4f1.

| Pour | Voir |
|---|---|
| Jouer au POC | [Documentation/jouer.md](Documentation/jouer.md) |
| Les règles, qui font foi | [Documentation/regles.md](Documentation/regles.md) |
| Le monde et les personnages, sans révélation | [monde.md](Documentation/histoire/monde.md), [personnages.md](Documentation/histoire/personnages.md) |
| Le tutoriel et sa difficulté mesurée | [Documentation/chroniques/tutoriel.md](Documentation/chroniques/tutoriel.md) |
| Les décisions d'architecture | [Documentation/adr/](Documentation/adr/) |

## Code

Le nouveau code est dans `Assets/Veilleurs/` : `UI → Adapters → Core`, branchés par `Bootstrap`. `Assets/Scripts/`, `Assets/Editor/` et `Assets/Tests/` contiennent l'ancien jeu, conservé pour référence.

| Commande | Rôle |
|---|---|
| `scripts/verifier.sh` | Structure, format, compilation et tests, sans Unity (comme la CI) |
| `scripts/verifier-unity.sh` | Compilation et tests dans Unity, écran compris |
| `scripts/simuler.sh` | Mesure la difficulté d'une Chronique |

Une branche par ajout, partie de `main-dev`. `main` n'avance que par le workflow Release.
