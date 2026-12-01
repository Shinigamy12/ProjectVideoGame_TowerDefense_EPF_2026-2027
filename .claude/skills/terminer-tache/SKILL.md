---
name: terminer-tache
description: Termine une tâche Jira dont la branche est finie et validée (ex. /terminer-tache SCRUM-29) : réunit les commits de la branche en un seul, pousse, ouvre la PR si besoin, la merge sur main avec un commit de merge, supprime la branche sur GitHub et en local, puis passe la tâche et ses sous-tâches en Terminé dans Jira.
---

# Terminer une tâche Jira

Argument : la clé de la tâche (`SCRUM-XX`). Si elle manque, la déduire du nom de la branche courante (`SCRUM-XX-…`), sinon la demander.

Lancer ce skill, ou dire que la branche est terminée et validée, vaut accord pour pousser, merger, supprimer la branche et changer les statuts Jira de cette tâche : ne pas redemander à chaque étape.

## 1. Vérifier avant de merger

S'arrêter et le dire si l'un de ces points n'est pas rempli :

- La branche courante est la branche de la tâche, pas `main`.
- L'utilisateur a confirmé que le projet compile dans Unity et que la console n'affiche pas d'erreur.
- `git status` : tout est commité (y compris les `.meta` des nouveaux scripts). Sinon, proposer le commit d'abord.
- Les docs sont à jour (skill `/maj-docs`), dans le dépôt et dans le Drive.

## 2. Un seul commit sur la branche, puis pousser et ouvrir la PR

- `git log --oneline main..HEAD` : la branche ne doit contenir **qu'un seul commit** `SCRUM-XX : …`. S'il y en a plusieurs, les réunir :

  ```bash
  git reset --soft $(git merge-base main HEAD)
  git commit -F <fichier du message>   # SCRUM-XX : résumé, puis la liste des changements
  ```

  Si la branche était déjà poussée, repousser avec `git push --force-with-lease` (jamais `--force` seul).
- `git push -u origin <branche>`.
- `gh pr view` : s'il n'y a pas de PR pour la branche, l'ouvrir vers `main` avec `gh pr create` (titre = message du commit, description en français : lien Jira, changements, points à noter pour l'équipe, comment tester). Jamais de mention de Claude.

## 3. Merger avec un commit de merge

Comme pour SCRUM-29 (#19) : sur `main`, le commit unique de la branche, puis le commit de merge de GitHub.

```bash
gh pr merge <numéro> --merge --delete-branch
```

- Ne pas passer `--subject` ni `--body` : GitHub écrit lui-même le commit de merge, `Merge pull request #<numéro> from <owner>/<branche>`, avec le titre de la PR en description.
- Jamais `--squash` ni `--rebase`. Jamais de `Co-Authored-By` ni de mention de Claude.
- Si GitHub refuse (conflit avec `main`, PR non mergeable) : ne rien forcer, le dire à l'utilisateur.

## 4. Supprimer la branche et remettre `main` à jour

`--delete-branch` supprime la branche sur GitHub et en local, et repasse sur `main`. Vérifier, puis compléter si besoin :

```bash
git checkout main
git pull
git branch -d <branche>                 # seulement si elle existe encore
git push origin --delete <branche>      # seulement si elle existe encore sur GitHub
git fetch --prune
```

## 5. Passer la tâche en Terminé dans Jira

- Passer en **Terminé** (transition `transitionJiraIssue`) la tâche et ses sous-tâches qui ne le sont pas déjà.
- Seulement cette tâche et ses sous-tâches : pas les tâches liées, pas l'epic, pas les tâches des autres. Si une sous-tâche n'a pas été faite dans la branche, la laisser et le signaler.
- Ne rien assigner, ne rien commenter.

## 6. Récapituler

Numéro de la PR et commit de merge sur `main`, branche supprimée (GitHub et local), tâches passées en Terminé, ce qui reste ouvert, et la prochaine tâche prévue.
