---
name: maj-docs
description: Met à jour les documents Conventions et Architecture après un changement dans le code, dans le dépôt (docs/) ET dans les Google Docs du Drive. À utiliser à la fin de chaque tâche qui ajoute un namespace, un dossier, une action d'Input, un layer, un event, un composant ou un système.
---

# Mettre à jour la documentation (dépôt + Drive)

Les documents existent en deux exemplaires qui doivent rester identiques :

| Document | Dépôt | Drive (Google Doc) |
|---|---|---|
| Conventions | `docs/Conventions.md` | id `12Mekj68vOr1s88ArIs5I6NynjqIdE8TSy-mSbELVcd0` |
| Architecture | `docs/Architecture.md` | id `1LKK0PcB6dSm_OvFr8AsEyFakltujG3maYjTqSmv_pHc` |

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

## 3. Reporter dans le Drive

1. Lire le Google Doc avec le connecteur Google Drive.
2. S'il contient des changements absents de `docs/` (modifiés par un coéquipier), **ne pas les écraser** : les reporter d'abord dans `docs/` et le signaler.
3. Appliquer exactement le même changement dans le Google Doc, au même endroit, sans toucher au reste du document.
4. Si le connecteur n'est pas disponible ou refuse l'écriture, le dire clairement et donner le texte exact à copier à la main.

## 4. Récapituler

Lister les sections modifiées dans chaque document et confirmer que le dépôt et le Drive sont identiques. Les modifications de `docs/` sont commitées avec le code de la tâche (même branche, même clé Jira).
