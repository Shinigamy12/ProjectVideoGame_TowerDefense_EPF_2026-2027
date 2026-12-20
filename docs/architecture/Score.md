# Score et meilleurs scores

Code dans `Scripts/Core/Score`. Décision d'équipe (14/12) : le score se gagne **à chaque vague gagnée**, pour que deux joueurs arrivés à la même manche soient départagés par leur rapidité. L'affichage est dans le HUD ([UI](UI.md#score-et-record-scorehud)).

## Règles du score

- **Formule d'une vague gagnée** : `100 × numéro de la manche` (score fixe du niveau) + **bonus de rapidité**, de 100 points (vague finie instantanément) à 0 (vague de 60 s ou plus), jamais négatif. Exemple : manche 3 finie en 15 s = 300 + 75 = 375. Les trois nombres sont réglables sur le `ScoreManager` (Points Per Round, Max Time Bonus, Reference Wave Duration), à équilibrer.
- **Temps mesuré** : seulement la phase de vague (`WaveDefense`), du clic sur « Lancer la vague » à la fin de la vague. Le temps de pose ne compte pas. Le chronomètre additionne `Time.deltaTime` : il s'arrête pendant la pause et le choix des cartes.
- **Défaite** : la vague en cours ne rapporte rien ; le total des vagues gagnées est gardé. **Partie abandonnée** (retour au menu) : rien n'est enregistré. **Victoire immédiate** (bouton invisible, `InstantVictoryCheat`) : le score actuel est enregistré, la vague en cours ne rapporte rien (`GameManager.IsLastWaveWon` n'est vrai que pour la vraie dernière vague gagnée).

## ScoreManager

**Rôle** : objet unique de la scène de jeu (à ajouter dans chaque scène qui joue une partie, comme le `GameManager`), singleton `ScoreManager.Instance`. `[DefaultExecutionOrder(-90)]` : passe juste après le `GameManager` (-100) et avant les autres scripts.

**API publique** :
- Écoute `PhaseChanged` : en entrant en vague, note la manche et remet le chrono à 0 (la manche est notée au départ car `EndWave` l'augmente avant de changer de phase) ; en sortant d'une vague autrement que par une défaite, ajoute les points ; en victoire ou défaite, enregistre le total une seule fois (un score de 0 n'est pas enregistré).
- Lecture : `Score` (partie en cours), `Highscore` (le plus grand entre le record enregistré et le score en cours), `RunTime` (durée de la partie en secondes, en temps du jeu : figée pendant la pause, le choix des cartes et après la victoire ou la défaite).
- Event global `ScoreChanged` (le nouveau score, `int`) : HUD, écran de fin.

**Réglages** : Points Per Round, Max Time Bonus, Reference Wave Duration. *Save Highscore* (coché par défaut) : décoché, le score de la partie n'entre pas dans les meilleurs scores (scène du tutoriel).

**Tester** :
- Menus de test (clic droit sur le composant) : « Test : afficher les meilleurs scores », « Test : effacer les meilleurs scores ».
- Dans `Test_Jonah` (objet `ScoreManager`, HUD), « Test : effacer les meilleurs scores », puis en mode Play avec le `GameManager` (clic droit ou F11) : « Tirages terminés », « Lancer la vague », attendre, « Vague terminée » ; le score monte de 100 × manche + bonus. « Tour détruite » enregistre le total ; relancer le mode Play : le record est gardé.

## ScoreSave

**Rôle** : classe statique, utilisable sans partie en cours, par exemple depuis l'écran titre : les 5 meilleurs scores (`MaxEntries`), dans les PlayerPrefs `Score.Best0` (le record) à `Score.Best4`, avec le nom du joueur dans `Score.Name0` à `Score.Name4` (vide si aucun nom n'a été saisi), et le dernier nom saisi dans `Score.LastName`.

**API publique** :
- `Highscore` : le meilleur score (0 s'il n'y en a pas).
- `GetBestScores()` : la liste, du meilleur au moins bon (seulement les cases remplies).
- `GetBestNames()` : les noms, dans le même ordre que `GetBestScores()`.
- `Submit(score, nom = "")` : range le score (et son nom) à sa place et renvoie son rang (0 = nouveau record), ou -1 s'il n'entre pas dans les 5. S'il entre, l'event statique `Submitted(rang)` prévient l'écran de fin de partie.
- `SetName(rang, nom)` : donne un nom au score de ce rang (espaces du début et de la fin retirés) et le garde comme `LastName`, proposé à la partie suivante.
- `Clear()` : efface le tableau (tests).
