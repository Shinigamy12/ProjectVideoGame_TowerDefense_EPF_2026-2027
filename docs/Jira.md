# Index Jira

Une ligne par ticket : sa clé, son titre et la section de la documentation qui décrit ce qu'il a produit. Statut, assignation et sprint : voir Jira (projet SCRUM).

Chaque tâche ajoute sa ligne ici, sous l'epic du ticket (Conventions, section 12).

## SCRUM-6 Personnage principal

- SCRUM-5 Créer les mécaniques de déplacement du personnage → [Player.md, Limites de déplacement](architecture/Player.md#limites-de-déplacement)
- SCRUM-6 Personnage principal → [Player.md](architecture/Player.md) ; [Weapons.md](architecture/Weapons.md)
- SCRUM-26 Créer les mécaniques d'utilisation des armes → [Weapons.md, WeaponInventory](architecture/Weapons.md#weaponinventory) ; [Weapons.md, WeaponController](architecture/Weapons.md#weaponcontroller)
- SCRUM-56 gérer l'inventaire des armes → [Cards.md, Passage à l'inventaire d'armes final](architecture/Cards.md#passage-à-linventaire-darmes-final) ; [Weapons.md, WeaponInventory](architecture/Weapons.md#weaponinventory)
- SCRUM-87 Sons du personnage → [Audio.md, SfxOnEvents](architecture/Audio.md#sfxonevents) ; [Audio.md, GameEventSfx](architecture/Audio.md#gameeventsfx) ; [Audio.md, Liste des sons](architecture/Audio.md#liste-des-sons) ; [Weapons.md, SpriteFadeOut](architecture/Weapons.md#spritefadeout)
- SCRUM-104 Graphismes de la sorcière → [Player.md, Visuel](architecture/Player.md#visuel) ; [Player.md, Animation](architecture/Player.md#animation)
- SCRUM-105 Graphismes des armes → [Weapons.md, Graphismes des armes](architecture/Weapons.md#graphismes-des-armes) ; [Player.md, Arme en main](architecture/Player.md#arme-en-main)
- SCRUM-160 Améliorations d'arme (côté personnage) → [Weapons.md, Weapon](architecture/Weapons.md#weapon)
- SCRUM-179 Orienter le sprite → [Player.md, Animation](architecture/Player.md#animation)
- SCRUM-183 Arme : Baguette magique (arme de départ) → [Weapons.md, Baguette magique](architecture/Weapons.md#baguette-magique) ; [Weapons.md, StraightProjectile, tir en ligne droite](architecture/Weapons.md#straightprojectile-tir-en-ligne-droite)
- SCRUM-184 Arme : Desert Eagle → [Weapons.md, Desert Eagle](architecture/Weapons.md#desert-eagle)
- SCRUM-185 Arme : Bâton magique → [Weapons.md, Bâton magique](architecture/Weapons.md#bâton-magique)
- SCRUM-186 Arme : Livre magique (trou noir) → [Weapons.md, Livre magique](architecture/Weapons.md#livre-magique)
- SCRUM-187 Arme : Épée magique → [Weapons.md, Épée magique](architecture/Weapons.md#épée-magique)
- SCRUM-188 Arme : Tornade → [Weapons.md, Tornade](architecture/Weapons.md#tornade)
- SCRUM-189 Arme : Hache de glace → [Weapons.md, Hache de glace](architecture/Weapons.md#hache-de-glace)
- SCRUM-190 Arme : Boule de feu → [Weapons.md, Boule de feu](architecture/Weapons.md#boule-de-feu) ; [Weapons.md, Dégâts de zone](architecture/Weapons.md#dégâts-de-zone)
- SCRUM-191 Arme : Masse d'arme électrique → [Weapons.md, Masse électrique](architecture/Weapons.md#masse-électrique)
- SCRUM-192 Arme : Gant de l'infini → [Weapons.md, Gant de l'infini](architecture/Weapons.md#gant-de-linfini)
- SCRUM-193 Variations de la baguette magique → [Weapons.md, Variations de la baguette](architecture/Weapons.md#variations-de-la-baguette)
- SCRUM-210 La sorcière traverse les défenses, les ennemis et la tour → [Player.md, Traverse les obstacles](architecture/Player.md#traverse-les-obstacles)
- SCRUM-211 Limites de déplacement de la sorcière sur toute la map → [Player.md, Limites de déplacement](architecture/Player.md#limites-de-déplacement)

## SCRUM-7 Système de cartes et de tirage

- SCRUM-27 Données et instanciation des cartes → [Cards.md, Données d'une carte](architecture/Cards.md#données-dune-carte) ; [Cards.md, Affichage d'une carte](architecture/Cards.md#affichage-dune-carte)
- SCRUM-28 Système de tirage → [Cards.md, Tirage](architecture/Cards.md#tirage)
- SCRUM-29 Interface de choix des cartes (version simple) → [Cards.md, Écran de choix](architecture/Cards.md#écran-de-choix)
- SCRUM-30 Inventaire des cartes de défense → [Cards.md, Inventaire des défenses](architecture/Cards.md#inventaire-des-défenses) ; [Cards.md, Liste des défenses](architecture/Cards.md#liste-des-défenses)
- SCRUM-35 Déclenchement temporaire d'un tirage par une touche → [Cards.md, Tirage](architecture/Cards.md#tirage)
- SCRUM-89 Visuels des cartes → [Cards.md, Affichage d'une carte](architecture/Cards.md#affichage-dune-carte)
- SCRUM-90 Sons des cartes → [Audio.md, GameEventSfx](architecture/Audio.md#gameeventsfx) ; [Audio.md, UiButtonSfx](architecture/Audio.md#uibuttonsfx)
- SCRUM-91 Animations simples des cartes (survol et choix) → [Cards.md, Affichage d'une carte](architecture/Cards.md#affichage-dune-carte) ; [Cards.md, Écran de choix](architecture/Cards.md#écran-de-choix)
- SCRUM-124 Effets des cartes (obtenir une arme, ajouter un bâtiment) → [Cards.md, Données d'une carte](architecture/Cards.md#données-dune-carte) ; [Cards.md, Écran de choix](architecture/Cards.md#écran-de-choix)
- SCRUM-125 Pose d'une défense à la souris depuis l'inventaire → [Cards.md, Pose depuis la liste des défenses](architecture/Cards.md#pose-depuis-la-liste-des-défenses)
- SCRUM-126 Filtre de tirage : armes (unicité et limite de 3 armes annexes) → [Cards.md, Cartes impossibles](architecture/Cards.md#cartes-impossibles)
- SCRUM-127 Création du contenu des cartes → [Cards.md, Contenu de la première version](architecture/Cards.md#contenu-de-la-première-version) ; [Cards.md, Cartes d'amélioration](architecture/Cards.md#cartes-damélioration)
- SCRUM-161 Cartes d'amélioration d'arme et filtre « arme possédée » → [Cards.md, Cartes d'amélioration](architecture/Cards.md#cartes-damélioration)
- SCRUM-167 Système de relance des cartes → [Cards.md, Relance](architecture/Cards.md#relance)
- SCRUM-182 Tirage spécial des variations de la baguette → [Cards.md, Variations de la baguette](architecture/Cards.md#variations-de-la-baguette)

## SCRUM-9 Ennemis

- SCRUM-40 Calcul du chemin le plus court vers la tour → [Enemies.md, Chemin vers la tour](architecture/Enemies.md#chemin-vers-la-tour)
- SCRUM-41 Déplacement d'un ennemi le long du chemin calculé → [Enemies.md, Déplacement](architecture/Enemies.md#déplacement)
- SCRUM-42 Gestion de l'arrivée au point d'arrivée (End / Base) → [Enemies.md, Attaque de la tour](architecture/Enemies.md#attaque-de-la-tour) ; [Core.md, À valider avec l'équipe](architecture/Core.md#à-valider-avec-léquipe)
- SCRUM-43 Différenciation des vitesses de déplacement → [Enemies.md, Déplacement](architecture/Enemies.md#déplacement)
- SCRUM-92 Graphismes des ennemis → [Enemies.md, Sprites des ennemis](architecture/Enemies.md#sprites-des-ennemis) ; [Enemies.md, Prefabs d'ennemis](architecture/Enemies.md#prefabs-dennemis)
- SCRUM-93 Sons des ennemis → [Enemies.md, Sapeur](architecture/Enemies.md#sapeur) ; [Audio.md, SfxOnEvents](architecture/Audio.md#sfxonevents) ; [Audio.md, Liste des sons](architecture/Audio.md#liste-des-sons)
- SCRUM-94 Feedbacks de dégâts et de mort des ennemis → [Enemies.md, Sapeur](architecture/Enemies.md#sapeur)
- SCRUM-128 PV des ennemis, réception des dégâts et mort → [Enemies.md, Ennemi, PV et mort](architecture/Enemies.md#ennemi-pv-et-mort)
- SCRUM-129 Dégâts infligés à la tour à l'arrivée → [Enemies.md, Attaque de la tour](architecture/Enemies.md#attaque-de-la-tour)
- SCRUM-137 Types d'ennemis en données → [Enemies.md, Types d'ennemis en données](architecture/Enemies.md#types-dennemis-en-données)
- SCRUM-165 Boss de la manche 10 : la nécromancienne → [Enemies.md, Nécromancienne](architecture/Enemies.md#nécromancienne)
- SCRUM-169 Chemin bloqué : attaque du mur le plus proche → [Enemies.md, Chemin bloqué : attaque du mur le plus proche](architecture/Enemies.md#chemin-bloqué--attaque-du-mur-le-plus-proche)
- SCRUM-170 Ennemi sapeur (kamikaze) → [Enemies.md, Sapeur](architecture/Enemies.md#sapeur)
- SCRUM-194 Boss de la manche 20 : l'ex de la sorcière → [Enemies.md, Ex de la sorcière](architecture/Enemies.md#ex-de-la-sorcière)
- SCRUM-195 Gros mobs : araignée géante (vague 5) et troll (vague 15) → [Enemies.md, Gros mobs : araignée géante et troll](architecture/Enemies.md#gros-mobs--araignée-géante-et-troll)
- SCRUM-196 Écart entre les ennemis d'un groupe (pas de superposition) → [Enemies.md, Écart entre les ennemis](architecture/Enemies.md#écart-entre-les-ennemis)
- SCRUM-197 Animations de marche et de mort des ennemis → [Enemies.md, Animations des ennemis](architecture/Enemies.md#animations-des-ennemis)
- SCRUM-205 Performance : écart entre les ennemis (ApplySeparation) trop lent à 400-500 ennemis → [Enemies.md, Écart entre les ennemis](architecture/Enemies.md#écart-entre-les-ennemis)

## SCRUM-10 Grid de la map et placement des défenses

- SCRUM-13 Créer une grille interactive → [Grid.md, Case visée par la souris](architecture/Grid.md#case-visée-par-la-souris)
- SCRUM-14 Grille → [Grid.md, Grille](architecture/Grid.md#grille) ; [Grid.md, IGridOccupant](architecture/Grid.md#igridoccupant)
- SCRUM-15 Créer des entités qui rentrent dans la grille → [Defenses.md, Defense](architecture/Defenses.md#defense)
- SCRUM-18 Mode construction → [Grid.md, Mode construction](architecture/Grid.md#mode-construction)
- SCRUM-95 Graphismes des bâtiments et de la grille → [Defenses.md, Sprites des défenses](architecture/Defenses.md#sprites-des-défenses) ; [Defenses.md, ProjectileFacing](architecture/Defenses.md#projectilefacing)
- SCRUM-96 Sons des défenses → [Audio.md, SfxOnEvents](architecture/Audio.md#sfxonevents) ; [Audio.md, GameEventSfx](architecture/Audio.md#gameeventsfx)
- SCRUM-130 Types de bâtiments en données (canon, mur, tour de mage) → [Defenses.md, Types de bâtiments en données](architecture/Defenses.md#types-de-bâtiments-en-données)
- SCRUM-131 Comportement des défenses (portée, ciblage, tir) → [Defenses.md, Tir des défenses](architecture/Defenses.md#tir-des-défenses) ; [Defenses.md, HomingProjectile, projectile guidé](architecture/Defenses.md#homingprojectile-projectile-guidé)
- SCRUM-132 Implémentation de l'interface bâtiment partagée → [Grid.md, Mode construction](architecture/Grid.md#mode-construction)
- SCRUM-168 PV et destruction des murs → [Defenses.md, Defense](architecture/Defenses.md#defense) ; [Enemies.md, Chemin bloqué : attaque du mur le plus proche](architecture/Enemies.md#chemin-bloqué--attaque-du-mur-le-plus-proche)
- SCRUM-180 Zones bloquées réglables dans l'Inspector de la grille → [Grid.md, Grille](architecture/Grid.md#grille) ; [Map.md, 2. Éléments et zones bloquées](Map.md#2-éléments-et-zones-bloquées)
- SCRUM-198 Création des défenses restantes (archer, sorcier, laser, bombe, pics) → [Defenses.md, Liste des défenses](architecture/Defenses.md#liste-des-défenses) ; [Defenses.md, Prefabs](architecture/Defenses.md#prefabs)
- SCRUM-199 Tour d'archer magique → [Defenses.md, Prefabs](architecture/Defenses.md#prefabs)
- SCRUM-200 Tour de sorcier → [Defenses.md, Prefabs](architecture/Defenses.md#prefabs) ; [Defenses.md, HomingProjectile, projectile guidé](architecture/Defenses.md#homingprojectile-projectile-guidé)
- SCRUM-201 Piège à pics → [Defenses.md, Pièges](architecture/Defenses.md#pièges)
- SCRUM-202 Lanceur de bombe magique → [Defenses.md, Pièges](architecture/Defenses.md#pièges)
- SCRUM-203 Tour laser (légendaire) → [Defenses.md, Tour laser](architecture/Defenses.md#tour-laser)
- SCRUM-209 Tour transparente quand une défense est cachée derrière (élargi à tous les éléments) → [Build.md, Transparence](architecture/Build.md#transparence-occlusionfader)

## SCRUM-57 Boucle de jeu

- SCRUM-25 Brancher le composant PV sur la tour → [Core.md, Qui prévient le GameManager](architecture/Core.md#qui-prévient-le-gamemanager) ; [Tower.md, Images de la tour](architecture/Tower.md#images-de-la-tour)
- SCRUM-98 Graphisme de la tour centrale → [Tower.md, Images de la tour](architecture/Tower.md#images-de-la-tour) ; [Tower.md, TowerDamageVisual](architecture/Tower.md#towerdamagevisual)
- SCRUM-99 Sons de la tour, de la victoire et de la défaite → [Audio.md, GameEventSfx](architecture/Audio.md#gameeventsfx) ; [Audio.md, AudioManager](architecture/Audio.md#audiomanager)
- SCRUM-118 Phase de tirage (début de partie et après chaque manche) → [Cards.md, Phase de tirage](architecture/Cards.md#phase-de-tirage)
- SCRUM-135 Calcul du score → [Score.md, Règles du score](architecture/Score.md#règles-du-score) ; [Score.md, ScoreManager](architecture/Score.md#scoremanager)
- SCRUM-136 Sauvegarde du highscore → [Score.md, ScoreSave](architecture/Score.md#scoresave)

## SCRUM-58 Interface de menus

- SCRUM-103 Musique et sons des menus → [Audio.md, UiButtonSfx](architecture/Audio.md#uibuttonsfx) ; [Audio.md, AudioManager](architecture/Audio.md#audiomanager)
- SCRUM-147 Écran titre avec tableau des scores → [UI.md, Menu principal](architecture/UI.md#menu-principal) ; [Score.md, ScoreSave](architecture/Score.md#scoresave)
- SCRUM-148 Menu pause / reprise → [UI.md, Menu pause](architecture/UI.md#menu-pause)
- SCRUM-149 Écrans de victoire et de défaite → [UI.md, Écran de fin de partie](architecture/UI.md#écran-de-fin-de-partie)
- SCRUM-150 Écran de crédits → [UI.md, Écran de crédits](architecture/UI.md#écran-de-crédits)
- SCRUM-206 Menu principal : nouvelle partie, paramètres, quitter → [UI.md, Menu principal](architecture/UI.md#menu-principal) ; [UI.md, Paramètres](architecture/UI.md#paramètres)
- SCRUM-207 Écran de chargement entre les scènes → [UI.md, Écran de chargement](architecture/UI.md#écran-de-chargement)

## SCRUM-68 Fondations techniques

- SCRUM-85 Mettre en place le système audio → [Audio.md, Mixer](architecture/Audio.md#mixer) ; [Audio.md, AudioManager](architecture/Audio.md#audiomanager) ; [Audio.md, SfxPlayer](architecture/Audio.md#sfxplayer)
- SCRUM-107 Architecture de base (GameManager, accès aux systèmes) → [Core.md, Le GameManager](architecture/Core.md#le-gamemanager) ; [Core.md, Les phases](architecture/Core.md#les-phases)
- SCRUM-108 Système d'events (pattern Observer) → [Core.md, Les events du jeu](architecture/Core.md#les-events-du-jeu)
- SCRUM-171 Système de PV commun (interface cible attaquable + composant PV) → [Combat.md, Points de vie](architecture/Combat.md#points-de-vie)
- SCRUM-172 Composant Ciblage (cible la plus proche à portée) → [Combat.md, Ciblage](architecture/Combat.md#ciblage)
- SCRUM-173 Composant Attaque (dégâts, cadence, portée) → [Combat.md, Attaque](architecture/Combat.md#attaque)
- SCRUM-174 Composant Projectile → [Combat.md, Projectile](architecture/Combat.md#projectile)
- SCRUM-208 Mode invincible pour tester (case Is Invincible du HealthComponent) → [Combat.md, Points de vie](architecture/Combat.md#points-de-vie)

## SCRUM-69 Documentation

- SCRUM-83 Définir la direction artistique → [Cards.md, Affichage d'une carte](architecture/Cards.md#affichage-dune-carte)
- SCRUM-84 Lister les sons et musiques et leurs déclencheurs → [Audio.md, Liste des sons](architecture/Audio.md#liste-des-sons) ; [Conventions.md, 4. Arborescence des dossiers](Conventions.md#4-arborescence-des-dossiers)
- SCRUM-114 Design du contenu (cartes, défenses, ennemis) → [Defenses.md, Liste des défenses](architecture/Defenses.md#liste-des-défenses) ; [Enemies.md, Comportements particuliers](architecture/Enemies.md#comportements-particuliers)
- SCRUM-212 Réorganisation de la documentation → [README.md](README.md) ; [Conventions.md, 12. Documentation](Conventions.md#12-documentation)

## SCRUM-72 Level design

- SCRUM-79 Système de vagues → [Waves.md, Gestionnaire de vagues](architecture/Waves.md#gestionnaire-de-vagues)
- SCRUM-80 Équilibrage → [Equilibrage.md, Bâtiments](Equilibrage.md#bâtiments) ; [Equilibrage.md, Ennemis](Equilibrage.md#ennemis) ; [Equilibrage.md, Armes](Equilibrage.md#armes) ; [Grid.md, Mode construction](architecture/Grid.md#mode-construction) ; [Equilibrage.md, Progression des 20 manches](Equilibrage.md#progression-des-20-manches) ; [Build.md, Panneau de cheat](architecture/Build.md#panneau-de-cheat)
- SCRUM-81 Décors de la map et post-processing → [Map.md, 4. Construction dans Unity](Map.md#4-construction-dans-unity)
- SCRUM-82 Musique d'ambiance en jeu → [Audio.md, AudioManager](architecture/Audio.md#audiomanager) ; [Audio.md, Liste des sons](architecture/Audio.md#liste-des-sons)
- SCRUM-138 Design papier de la map → [Map.md, 1. Principe](Map.md#1-principe) ; [Map.md, 2. Éléments et zones bloquées](Map.md#2-éléments-et-zones-bloquées)
- SCRUM-139 Construction de la map dans Unity (formes primitives) → [Map.md, 4. Construction dans Unity](Map.md#4-construction-dans-unity)
- SCRUM-214 Map V2 : nouveau plan et décor détaillé → [Map.md, 2. Éléments et zones bloquées](Map.md#2-éléments-et-zones-bloquées) ; [Map.md, 5. Modifier la map : le générateur](Map.md#5-modifier-la-map--le-générateur)
- SCRUM-140 Format de données des vagues (WaveData) → [Waves.md, Vagues en données](architecture/Waves.md#vagues-en-données)
- SCRUM-141 Conception de la progression des 20 manches → [Waves.md, Progression des 20 manches](architecture/Waves.md#progression-des-20-manches) ; [Equilibrage.md, Progression des 20 manches](Equilibrage.md#progression-des-20-manches)

## SCRUM-73 HUD en jeu

- SCRUM-101 Habillage graphique du HUD → [UI.md, HUD](architecture/UI.md#hud)
- SCRUM-142 Affichage des PV de la tour → [UI.md, Jauge des PV de la tour, TowerHealthBar](architecture/UI.md#jauge-des-pv-de-la-tour-towerhealthbar)
- SCRUM-143 Affichage de la manche, de la phase et du bouton « Lancer la vague » → [UI.md, Manche, phase et bouton « Lancer la vague », RoundPhaseHud](architecture/UI.md#manche-phase-et-bouton--lancer-la-vague--roundphasehud)
- SCRUM-144 Affichage du score et du highscore → [UI.md, Score et record, ScoreHud](architecture/UI.md#score-et-record-scorehud)
- SCRUM-145 Intégration de la barre d'armes et de la liste des défenses → [UI.md, Barre d'armes, WeaponBar](architecture/UI.md#barre-darmes-weaponbar) ; [UI.md, Liste des défenses dans le HUD](architecture/UI.md#liste-des-défenses-dans-le-hud)

## SCRUM-76 Tutoriel & onboarding

- SCRUM-213 Scène de tutoriel guidé (3-4 vagues) → [Tutorial.md, La scène](architecture/Tutorial.md#la-scène) ; [Tutorial.md, TutorialDirector](architecture/Tutorial.md#tutorialdirector)

## SCRUM-77 Build, tests & livrables

- SCRUM-153 Configuration du build Windows → [Build.md, Deux scènes de jeu](architecture/Build.md#deux-scènes-de-jeu) ; [Build.md, Build Windows](architecture/Build.md#build-windows)
