# ADR 0001 : découpage en couches

Statut : accepté, 27 décembre 2026

## Contexte
Dans l'ancien code, tout peut appeler tout. Les règles lisent des assets Unity, et la carte dépend de l'interface.

## Décision
Quatre assemblies (modules compilés séparément), dans `Assets/Veilleurs/` :

| Assembly | Contenu | Peut utiliser |
|---|---|---|
| `Veilleurs.Core` | Règles, état, moteur des Chroniques, ports | Rien, pas même Unity (`noEngineReferences`) |
| `Veilleurs.Adapters` | Lecture des données, sauvegarde, réseau, préparation de l'affichage | Core, pas Unity (`noEngineReferences`) |
| `Veilleurs.UI` | Écrans, carte, saisie du joueur | Adapters |
| `Veilleurs.Bootstrap` | Création et branchement des objets au démarrage | Toutes |

- L'UI ne voit pas le core : les adapters lui donnent leurs propres types, prêts à afficher.
- Une interface n'existe que pour un port (dés, sauvegarde, transport), pas pour chaque classe.
- Une classe par fichier, au nom exact de la classe.
- Les textes affichés vivent dans les adapters ou l'UI, jamais dans le core.

## Conséquences
- Une dépendance interdite ne compile pas.
- Le core et les adapters se testent sans lancer Unity : la CI les vérifie avec .NET (`scripts/verifier.sh`).
- L'UI et le Bootstrap ne se vérifient qu'avec Unity, sur un ordinateur (`scripts/verifier-unity.sh`).
- L'ancien code reste dans `Assets/Scripts/`. Le nouveau ne peut pas l'utiliser, donc on reprend chaque morceau volontairement. L'ancien est supprimé une fois remplacé.
