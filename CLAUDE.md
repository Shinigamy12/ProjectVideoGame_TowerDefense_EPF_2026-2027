# Tower Defense EPF 2026-2027 — Instructions pour Claude Code

Tower defense 3D rendu en effet 2D (sprites, style cartoon), PC, solo, développé sous **Unity 6000.6** (URP, Input System, uGUI + TextMeshPro) par une équipe de 4 étudiants de l'EPF. Une seule map, victoire après 10 manches. Boucle d'une manche : tirage de cartes (1 parmi 3) → pose des défenses → vague d'ennemis.

Les règles du projet sont dans deux documents, importés ci-dessous. **Ils font foi** : les relire avant d'écrire du code.

- Conventions (nommage, dossiers, Git, Input System, layers, sprites, plateau) : @docs/Conventions.md
- Architecture (GameManager, phases, events, composants communs, cartes) : @docs/Architecture.md

---

## Où se trouve quoi

Trois outils, chacun avec un rôle. Ne pas les confondre.

| Outil | Rôle | Accès |
|---|---|---|
| **Jira** | Les tâches : quoi faire, pour qui, dans quel sprint | Site `project-epf-videogame-2026-2027.atlassian.net`, projet **SCRUM** (cloudId `f5005f7c-8ce8-4894-9c73-92cfa13a0a91`). Connecteur Atlassian. |
| **Google Drive** | Les documents de l'équipe (référence partagée, lue par toute l'équipe et les enseignants) | Dossier https://drive.google.com/drive/folders/157xKyPQ0kwAiI93oAi9oHWXwe6V4NlgL. Google Doc « Conventions » (id `12Mekj68vOr1s88ArIs5I6NynjqIdE8TSy-mSbELVcd0`), Google Doc « Architecture » (id `1LKK0PcB6dSm_OvFr8AsEyFakltujG3maYjTqSmv_pHc`). Connecteur Google Drive. |
| **Git / GitHub** | Le code, et une copie versionnée des documents dans `docs/` | https://github.com/Shinigamy12/ProjectVideoGame_TowerDefense_EPF_2026-2027, branche principale `main`. |

Les connecteurs Jira et Google Drive viennent du compte claude.ai (vérifier avec `/mcp`). S'ils ne sont pas disponibles, le dire au lieu de deviner le contenu d'une tâche ou d'un document.

### Jira

- Epics : SCRUM-68 Fondations techniques (Bastien), SCRUM-7 Cartes (Bastien), SCRUM-6 Personnage (Valentine), SCRUM-9 Ennemis (Tristan), SCRUM-10 Grille & défenses (Jonah). Sans responsable : 57 Boucle de jeu, 69 Documentation, 72 Level design, 73 HUD, 58 Menus, 76 Tutoriel, 77 Build.
- Sprints de 2 semaines (S1 Fondations → S5 GOLD, fin le 20/12/2026). Estimation : 1 point = 1 heure.
- **Lire Jira librement, ne rien y modifier sans validation explicite** (statut, commentaire, création, lien). Exception : en fin de tâche, le skill `/terminer-tache` passe la tâche et ses sous-tâches en Terminé. **Ne jamais assigner** une tâche ou une epic à quelqu'un sans demande explicite.

### Google Drive

- **Lire librement. Modifier un document du Drive uniquement pour reporter un changement fait dans `docs/`** (voir « Garder la documentation à jour »), ou sur demande explicite.

### Git

- Une branche par tâche Jira, nommée avec la clé : `SCRUM-28-systeme-de-tirage`. Toujours partir de `main` à jour. Jamais de travail direct sur `main`.
- Message de commit en français, clé Jira en tête : `SCRUM-28 : tirage pondéré des cartes`.
- **Ne committer qu'une fois la tâche terminée**, pas à chaque étape. Ne pas proposer de commit intermédiaire.
- **Commits au nom de l'utilisateur uniquement** : jamais de ligne `Co-Authored-By: Claude`, jamais de mention « généré par Claude / Claude Code » dans les commits, PR, reviews ou commentaires (réglé aussi dans `.claude/settings.json`).
- **Demander avant de pousser** (`git push`) et avant d'ouvrir une PR.
- **Fin de tâche** : quand la branche est terminée et validée, le skill `/terminer-tache SCRUM-XX` pousse, ouvre la PR si besoin, réunit les commits de la branche en un seul (`SCRUM-XX : …`), la merge sur `main` avec un commit de merge (`Merge pull request #… from …`), supprime la branche sur GitHub et en local, puis passe la tâche en Terminé dans Jira. Le lancer vaut validation pour toutes ces étapes.
- Le dépôt utilise **Git LFS** (`.gitattributes`) : vérifier que `git lfs` est installé avant de committer des binaires (images, sons, modèles).

---

## Façon de travailler

1. **Partir de la tâche Jira** : lire la tâche (description, sous-tâches, dépendances, commentaires) avant de coder. Si rien ne correspond, le signaler. Le skill `/tache-jira SCRUM-XX` fait ce démarrage.
2. **Écrire le code puis l'expliquer** : Claude écrit le code lui-même, puis explique comment il fonctionne (rôle de chaque classe, enchaînement, pièges). Une question de l'utilisateur n'est pas une décision : répondre, et attendre la validation avant de modifier.
3. **Respecter les Conventions et l'Architecture** à la lettre (namespace = chemin depuis `Assets`, `_camelCase`, `[SerializeField] private`, events sans `On`, abonnement dans `OnEnable` / désabonnement dans `OnDisable`, seul Singleton = GameManager, jamais de `GameObject.Find`, jamais de touche en dur).
4. **Fournir un moyen de tester** : comme pour les composants existants, un script `…Tester` ou des `[ContextMenu]` utilisables en mode Play.
5. **Mettre à jour la documentation** (section suivante) dans la même branche que le code.
6. **Récapituler à la fin** : fichiers créés ou modifiés, ce qu'il reste à faire dans Unity (glisser des références, créer un asset…), docs mises à jour, proposition de message de commit.
7. **Terminer la tâche** une fois validée : skill `/terminer-tache SCRUM-XX`.

---

## Garder la documentation à jour (obligatoire)

Le code et les documents ne doivent jamais se contredire. **Toute action dans le code qui change une règle ou un élément décrit dans les docs met à jour les documents, dans le dépôt ET dans le Drive.** Le skill `/maj-docs` détaille la procédure.

Exemples de changements qui imposent une mise à jour :

| Changement dans le code | Document et section |
|---|---|
| Nouveau dossier de scripts / namespace | Conventions §3 (tableau des namespaces) |
| Nouveau dossier dans `Assets/_Project` | Conventions §4 |
| Nouvelle action d'Input | Conventions §7 |
| Nouveau layer | Conventions §8 |
| Nouvelle règle de nommage, de Git, de sprite… | Conventions, section concernée |
| Nouvel event ou changement d'un event existant | Architecture §4 (tableau des events) |
| Nouveau composant commun ou nouveau système | Architecture, nouvelle section (API publique, réglages, exemple / test) |
| Nouvel appel au GameManager, nouvelle phase | Architecture §1 à §3 |
| Point de « Reste à faire » réglé | Architecture §13 |

Procédure :

1. Modifier `docs/Conventions.md` et / ou `docs/Architecture.md` dans la branche de la tâche, avec la clé Jira à côté de l'élément ajouté (ex. « (SCRUM-30) »).
2. Reporter le **même** changement dans le Google Doc correspondant du Drive (ids ci-dessus), à l'endroit équivalent, sans toucher au reste du document.
3. Le signaler dans le récapitulatif de fin de tâche. Si le Drive n'est pas accessible, le dire clairement pour que l'utilisateur le fasse à la main.

Une **nouvelle règle d'équipe** (pas seulement la description d'un nouveau code) se décide en équipe : la proposer, l'écrire après validation.

---

## Spécificités Unity

- **Fichiers `.meta`** : ne jamais en supprimer, renommer ou modifier à la main. Un nouveau script C# a besoin de son `.meta` : il est créé par Unity à l'ouverture de l'éditeur, donc prévenir l'utilisateur de laisser Unity importer avant de committer.
- **Ne pas éditer à la main** les `.unity`, `.prefab`, `.asset`, `.inputactions`, `.mixer` ni `ProjectSettings/` sauf demande explicite : décrire plutôt les manipulations à faire dans l'éditeur.
- **Scènes** : chacun teste dans `Scenes/Tests/Test_<Prénom>.unity`. Une seule personne à la fois touche la scène principale.
- **Compilation** : Claude ne peut pas lancer Unity. Après une modification, demander à l'utilisateur de revenir dans Unity et de recopier les erreurs de la console s'il y en a. Ne jamais annoncer qu'un code « marche » sans ce retour.
- Ne jamais lire ni modifier `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, ni les `.csproj` / `.sln` (générés par Unity).
- Les packs d'assets importés à la racine de `Assets/` ne se modifient pas : copier dans `_Project` si besoin.
