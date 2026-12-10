---
name: maj-docs
description: Met à jour les documents Conventions et Architecture du dépôt (docs/) après un changement dans le code. À utiliser à la fin de chaque tâche qui ajoute un namespace, un dossier, une action d'Input, un layer, un event, un composant ou un système.
---

# Mettre à jour la documentation

Les documents de référence sont dans le dépôt : `docs/Conventions.md` et `docs/Architecture.md`.

## 1. Repérer ce qui doit changer

Comparer les changements de la branche à `main` (`git diff main --stat`, puis le détail des `.cs`). Pour chaque changement, chercher s'il touche ce que décrivent les docs :

- nouveau dossier de scripts / namespace → Conventions §3 ;
- nouveau dossier dans `Assets/_Project` → Conventions §4 ;
- nouvelle action d'Input → Conventions §7 ;
- nouveau layer → Conventions §8 ;
- nouvel event ou event modifié → Architecture §4 (tableau) ;
- nouveau composant commun ou système → Architecture, nouvelle section numérotée (emplacement du code, réglages, API publique, events, pièges, exemple et test) ;
- appel au GameManager, phase → Architecture §1 à §3 ;
- point réglé → retirer de Architecture §14 « Reste à faire ».

S'il n'y a rien à changer, le dire et s'arrêter.

## 2. Modifier le dépôt

Modifier `docs/Conventions.md` et / ou `docs/Architecture.md` en gardant le style existant (phrases courtes, en français, clé Jira entre parenthèses à côté de l'ajout). Ne pas réécrire les sections non concernées.

## 3. Récapituler

Lister les sections modifiées dans chaque document. Les modifications de `docs/` sont commitées avec le code de la tâche (même branche, même clé Jira).
