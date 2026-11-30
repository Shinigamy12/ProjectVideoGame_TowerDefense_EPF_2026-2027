---
name: tache-jira
description: Démarre le travail sur une tâche Jira du projet (ex. /tache-jira SCRUM-29) : lit la tâche, vérifie les docs, crée la branche Git et propose un plan avant de coder.
---

# Démarrer une tâche Jira

Argument : la clé de la tâche (`SCRUM-XX`). Si elle manque, la demander.

1. **Lire la tâche dans Jira** (site `project-epf-videogame-2026-2027.atlassian.net`, cloudId `f5005f7c-8ce8-4894-9c73-92cfa13a0a91`) : titre, description, sous-tâches, epic parente, liens « Blocks / is blocked by », commentaires, sprint. Ne rien modifier dans Jira.
2. **Vérifier les dépendances** : si une tâche bloquante n'est pas terminée, le signaler avant d'aller plus loin.
3. **Relire les sections utiles** de `docs/Conventions.md` et `docs/Architecture.md`. Vérifier rapidement que le Google Doc correspondant du Drive n'a pas changé depuis la dernière copie dans `docs/` ; s'il diffère, le signaler (ne pas écraser).
4. **Préparer Git** :
   - `git status` : s'il y a des changements non commités, s'arrêter et demander quoi en faire.
   - `git checkout main` puis `git pull`.
   - `git checkout -b SCRUM-XX-titre-court-en-minuscules` (sans accents ni espaces).
5. **Proposer un plan** : fichiers à créer / modifier (avec leur namespace), API publique, events, ce qui sera à faire dans l'éditeur Unity, moyen de test (`…Tester` ou `[ContextMenu]`), sections des docs à mettre à jour. Attendre la validation avant de coder.
