---
name: terminer-tache
description: Termine une tâche Jira dont la branche est finie et validée (ex. /terminer-tache SCRUM-29) : remet la branche à jour avec main (rebase, conflits validés par l'utilisateur), réunit ses commits en un seul, pousse, ouvre la PR si besoin, la merge sur main sans commit de merge, supprime la branche sur GitHub et en local, puis passe la tâche et ses sous-tâches en Terminé dans Jira.
---

# Terminer une tâche Jira

Argument : la clé de la tâche (`SCRUM-XX`). Si elle manque, la déduire du nom de la branche courante (`SCRUM-XX-…`), sinon la demander.

Lancer ce skill, ou dire que la branche est terminée et validée, vaut accord pour rebaser, pousser, merger, supprimer la branche et changer les statuts Jira de cette tâche : ne pas redemander à chaque étape. Seule exception : la résolution d'un conflit pendant le rebase (étape 2) se valide avec l'utilisateur.

## 1. Vérifier avant de merger

S'arrêter et le dire si l'un de ces points n'est pas rempli :

- La branche courante est la branche de la tâche, pas `main`.
- L'utilisateur a confirmé que le projet compile dans Unity et que la console n'affiche pas d'erreur.
- `git status` : tout est commité (y compris les `.meta` des nouveaux scripts). Sinon, proposer le commit d'abord.
- Les docs sont à jour dans `docs/` (skill `/maj-docs`).

## 2. Mettre la branche à jour avec `main` avant de pousser

Rien ne se pousse tant que la branche n'est pas à jour avec `main`.

```bash
git fetch origin
git merge-base --is-ancestor origin/main HEAD   # code 0 : à jour, passer à l'étape 3
```

Si elle n'est pas à jour, la rebaser sur `main` :

```bash
git checkout main && git pull && git checkout <branche>
git rebase main
```

- **Conflit pendant le rebase : ne rien résoudre sans validation.** Lister les fichiers en conflit (`git status`), montrer pour chacun ce que contient `main` et ce que contient la branche, proposer une résolution et attendre l'accord de l'utilisateur. Une fois validée : appliquer la résolution, `git add <fichiers>`, `git rebase --continue`.
- Fichiers Unity en conflit (`.unity`, `.prefab`, `.asset`) : ne pas fusionner le texte à la main. Proposer de garder une des deux versions puis de refaire l'autre modification dans l'éditeur.
- Si l'utilisateur veut arrêter : `git rebase --abort`, la branche revient à son état d'avant.
- Après un rebase qui a changé du code, redemander à l'utilisateur de vérifier dans Unity que le projet compile et que la console n'affiche pas d'erreur.

La suite de la tâche ne commence qu'une fois la branche à jour avec `main`.

## 3. Un seul commit sur la branche

`git log --oneline main..HEAD` : la branche ne doit contenir **qu'un seul commit** `SCRUM-XX : …`. S'il y en a plusieurs, les réunir :

```bash
git reset --soft $(git merge-base main HEAD)
git commit -F <fichier du message>   # SCRUM-XX : résumé, puis la liste des changements
```

## 4. Pousser et ouvrir la PR

- `git push -u origin <branche>`. Si la branche était déjà sur GitHub avant le rebase ou la réunion des commits, repousser avec `git push --force-with-lease` (jamais `--force` seul).
- `gh pr view` : s'il n'y a pas de PR pour la branche, l'ouvrir vers `main` avec `gh pr create` (titre = message du commit, description en français : lien Jira, changements, points à noter pour l'équipe, comment tester). Jamais de mention de Claude.

## 5. Merger sans commit de merge

La branche est à jour avec `main` et n'a qu'un commit : on l'ajoute au bout de `main`, sans commit de merge.

```bash
gh pr merge <numéro> --rebase --delete-branch
```

- Sur `main`, seul le commit `SCRUM-XX : …` de la branche apparaît, avec le même message.
- Jamais `--merge` (commit de merge) ni `--squash`. Jamais de `Co-Authored-By` ni de mention de Claude.
- Si GitHub refuse (conflit avec `main`, PR non mergeable, par exemple si `main` a avancé entre-temps) : ne rien forcer, revenir à l'étape 2.

## 6. Supprimer la branche et remettre `main` à jour

`--delete-branch` supprime la branche sur GitHub et en local, et repasse sur `main`. Vérifier, puis compléter si besoin :

```bash
git checkout main
git pull
git branch -D <branche>                 # seulement si elle existe encore (-D : GitHub a recréé le commit, Git ne le reconnaît pas comme mergé)
git push origin --delete <branche>      # seulement si elle existe encore sur GitHub
git fetch --prune
```

## 7. Passer la tâche en Terminé dans Jira

- Passer en **Terminé** (transition `transitionJiraIssue`) la tâche et ses sous-tâches qui ne le sont pas déjà.
- Seulement cette tâche et ses sous-tâches : pas les tâches liées, pas l'epic, pas les tâches des autres. Si une sous-tâche n'a pas été faite dans la branche, la laisser et le signaler.
- Ne rien assigner, ne rien commenter.

## 8. Récapituler

Numéro de la PR et commit de la tâche sur `main`, rebase fait ou non (et conflits résolus), branche supprimée (GitHub et local), tâches passées en Terminé, ce qui reste ouvert, et la prochaine tâche prévue.
