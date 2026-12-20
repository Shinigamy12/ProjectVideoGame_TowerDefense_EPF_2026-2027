---
name: maj-docs
description: Met à jour la documentation du dépôt (docs/ : Conventions, fiches d'architecture, Équilibrage, index Jira) après un changement dans le code. À utiliser à la fin de chaque tâche qui ajoute un namespace, un dossier, une action d'Input, un layer, un event, un composant ou un système.
---

# Mettre à jour la documentation

Les documents de référence sont dans le dépôt, dossier `docs/` : `README.md` (index), `Conventions.md`, une fiche par système dans `architecture/`, `Equilibrage.md`, `Map.md` et `Jira.md` (index des tickets).

## 1. Repérer ce qui doit changer

Comparer les changements de la branche à `main` (`git diff main --stat`, puis le détail des `.cs`). Pour chaque changement, chercher s'il touche ce que décrivent les docs :

- nouveau dossier de scripts / namespace → Conventions §3 ;
- nouveau dossier dans `Assets/_Project` → Conventions §4 ;
- nouvelle action d'Input → Conventions §7 ;
- nouveau layer → Conventions §8 ;
- nouvel event ou event modifié → `architecture/Core.md`, « Liste des events » (tableau) ;
- nouveau composant d'un système → fiche du système, nouvelle section `##` au plan commun (Conventions §12 : **Rôle**, **API publique**, **Réglages**, **À relier dans Unity**, **Pièges**, **Tester**) ;
- nouveau système → nouvelle fiche dans `architecture/`, ajoutée au tableau du `README.md` ;
- appel au GameManager, phase → `architecture/Core.md` ;
- valeur d'équilibrage (tableaux des bâtiments, ennemis, vagues) → `Equilibrage.md` ;
- point réglé → retirer du « Reste à faire » du `README.md`.

S'il n'y a rien à changer dans les documents techniques, le dire (la ligne de `Jira.md` reste à ajouter).

## 2. Modifier le dépôt

Modifier les documents concernés en gardant le style existant (phrases courtes, en français). Ne pas réécrire les sections non concernées.

- **Pas de Jira dans les documents techniques** : ni clé `SCRUM-…`, ni historique (« corrigé avec… »). Si l'historique cache un piège, écrire le fait encore vrai dans **Pièges**.
- **`Jira.md`** : ajouter la ligne du ticket sous son epic, triée par numéro : `- SCRUM-XX Titre du ticket → [Fiche.md, Section](architecture/Fiche.md#ancre)`.
- Vérifier que chaque lien mène à une section qui existe (ancre au format GitHub : minuscules, accents gardés, ponctuation retirée, espaces → `-`).

## 3. Récapituler

Lister les sections modifiées dans chaque document. Les modifications de `docs/` sont commitées avec le code de la tâche (même branche, même clé Jira dans le message de commit).
