# Règles pour Claude

- Lire `Documentation/regles.md` (règles du jeu, numérotées) et `Documentation/adr/` avant de coder. En cas d'écart avec le code, les règles ont raison.
- Règle floue : suivre Andor, l'écrire dans `regles.md` et le signaler.
- Répondre et écrire (commits, PR, docs) en français ; identifiants du code en anglais.
- GitHub : compte `mc6ril` uniquement, jamais `cyrill-blip`. Une branche par ajout, partie de `main-dev`, PR vers `main-dev`, fusion seulement si la CI est verte. Jamais de commit direct sur `main` ni `main-dev`.
- TDD : test rouge, code, test vert. Le nom d'un test commence par le numéro de sa règle (`R4_2_…`).
- Couches (ADR 0001) : `UI → Adapters → Core`. Core et Adapters n'utilisent pas Unity.
- Avant une PR : `scripts/verifier.sh`, et `scripts/verifier-unity.sh` si du code Unity change.
- `Assets/Scripts`, `Assets/Editor`, `Assets/Tests` : ancien code, à ne pas modifier ni utiliser. Suppression sur accord explicite.
- Docs : le minimum de mots, le pourquoi plutôt que des exemples.
