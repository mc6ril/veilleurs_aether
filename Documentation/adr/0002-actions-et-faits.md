# ADR 0002 : actions en entrée, faits en sortie

Statut : accepté, 27 décembre 2026

## Contexte
L'ancien code modifie l'état depuis de nombreux endroits et renvoie des phrases en français, que l'interface analyse pour choisir un style. En ligne, chaque écran doit savoir ce qui s'est passé.

## Décision
- Le core a une seule entrée : il reçoit une **action** (« attaquer cette créature ») et renvoie un résultat.
- Une action acceptée produit une liste ordonnée de **faits** (« dés lancés », « volonté perdue », « créature vaincue »).
- Une action refusée renvoie un code de refus et ne change rien.
- Actions, faits et refus contiennent des identifiants et des nombres, jamais de texte affichable.
- Seul le core modifie l'état. Les autres couches en reçoivent une copie en lecture.
- Un combat est une suite d'actions : participer, retourner un dé, continuer, se retirer.

## Conséquences
- Un test s'écrit simplement : un état, une action, les faits attendus.
- L'interface anime les faits dans l'ordre, au lieu de deviner ce qui a changé.
- Le même mécanisme sert en local et en ligne (ADR 0006).
- En contrepartie, chaque nouvelle règle visible demande un nouveau type de fait.
