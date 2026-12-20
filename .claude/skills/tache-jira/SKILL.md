---
name: tache-jira
description: Démarre le travail sur une tâche Jira du projet (ex. /tache-jira SCRUM-29) : lit la tâche, vérifie les docs, crée la branche Git et propose un plan avant de coder.
---

# Démarrer une tâche Jira

Argument : la clé de la tâche (`SCRUM-XX`). Si elle manque, la demander.

1. **Lire la tâche dans Jira** (site `project-epf-videogame-2026-2027.atlassian.net`, cloudId `f5005f7c-8ce8-4894-9c73-92cfa13a0a91`) : titre, description, sous-tâches, epic parente, liens « Blocks / is blocked by », commentaires, sprint. Ne rien modifier dans Jira.
2. **Vérifier les dépendances** : si une tâche bloquante n'est pas terminée, le signaler avant d'aller plus loin.
3. **Repérer les sections utiles** : `docs/Conventions.md` et `docs/README.md` sont déjà chargés par `CLAUDE.md` ; lire la ou les fiches de `docs/architecture/` du système concerné (le `README.md` dit laquelle) et, si le ticket prolonge un travail existant, sa ligne dans `docs/Jira.md`. Elles cadrent le plan.
4. **Préparer Git** :
   - `git status` : s'il y a des changements non commités, s'arrêter et demander quoi en faire.
   - `git checkout main` puis `git pull`.
   - `git checkout -b SCRUM-XX-titre-court-en-minuscules` (sans accents ni espaces).
5. **Proposer un plan** : fichiers à créer / modifier (avec leur namespace), API publique, events, ce qui sera à faire dans l'éditeur Unity, moyen de test (`…Tester` ou `[ContextMenu]`), sections des docs à mettre à jour. Attendre la validation avant de coder.
