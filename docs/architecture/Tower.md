# Tour centrale

Prefab `Tower` (layer Tower) : racine avec `HealthComponent`, `CentralTower` (défaite à `Died`) et `TowerDamageVisual` ; sprite sur l'enfant `Visual` (4 × 8 cases, 256 × 512 px à 64 px par case, pivot en bas). Code dans `Scripts/Core/Tower`.

## Images de la tour

**Rôle** : `Sprites/Tower` (intacte), `Sprites/Tower_Damaged` (fissures, ardoises et briques manquantes, fenêtre cassée, fumée) `Sprites/Tower_Ruined` (toit cassé en feu, grande fissure, gravats) et `Sprites/Tower_Destroyed` (à 0 PV : tronçon de mur en feu, toit tombé au sol, gravats, grosse fumée). Tour de sorcière en briques, toit d'ardoise pointu, d'après le croquis de l'équipe.

## TowerDamageVisual

**Rôle** : **`TowerDamageVisual`** (code dans `Scripts/Core/Tower`) : écoute `DamageTaken` de la tour et choisit l'image selon la part des PV restants. À 0 PV, image détruite : elle reste affichée à la défaite (le jeu est figé, d'où une image fixe plutôt qu'une animation).

**Réglages** : le `Sprite Renderer` du `Visual`, les quatre images, et les seuils *Damaged Threshold* (0,66 : abîmée en dessous) et *Ruined Threshold* (0,33 : en ruine en dessous).

**Pièges** : lit aussi l'état au `Start`, car `SetMaxHealth` remet les PV au maximum sans event.

**Tester** : en mode Play, clic droit sur `TowerDamageVisual` > « Test : retirer 35 % des PV » : 65 % (abîmée), puis 30 % (en ruine), puis la tour est détruite (défaite). Ou laisser les ennemis attaquer la tour dans `Test_Tristan`.
