# Audio

Le code est dans `Scripts/Audio` et le Mixer dans `Audio/MainMixer`. Toute la musique et tous les effets passent par ce Mixer, ce qui permet de régler les volumes depuis le menu d'options.

## Mixer

**Rôle** : groupe Master, avec deux enfants, Music et SFX. Leurs volumes sont exposés sous les noms `MasterVolume`, `MusicVolume` et `SfxVolume`.

**Pièges** : **Règle** : toute Audio Source du jeu a son Output réglé sur le groupe Music ou SFX. Sinon, elle ignore les réglages de volume.

## AudioManager

**Rôle** : **`AudioManager`** : objet unique de la scène, sans Singleton. Ceux qui en ont besoin reçoivent une référence dans l'inspector.

**API publique** :
- **Musique** : suit `PhaseChanged`. Musique calme pendant le tirage et la pose (elle ne redémarre pas entre les deux), musique de vague pendant `WaveDefense`, jingle joué une fois à la victoire et à la défaite. Un champ laissé vide coupe la musique.
- **Pause** : suit `PauseChanged`. `AudioListener.pause` fige les effets, la musique continue (`ignoreListenerPause`).
- **`PlaySfx(AudioClip)`** : joue un effet global sur la source SFX. Un clip null est ignoré.
- **Volumes** : `SetVolume(AudioChannel, float)` et `GetVolume(AudioChannel)`, avec une valeur de 0 à 1 (`AudioChannel` : `Master`, `Music`, `Sfx`). La valeur est convertie en décibels, enregistrée dans les PlayerPrefs et réappliquée au lancement, dans `Start`, car le Mixer ignore les réglages faits dans `Awake`. Le menu d'options n'a qu'à appeler ces deux méthodes. Sans AudioManager dans la scène (menu principal), les méthodes statiques `SaveVolume` et `LoadVolume` lisent et enregistrent la valeur sans l'appliquer.

**Pièges** : `AudioListener.pause` est global : l'AudioManager le remet à `false` quand il est détruit, comme le GameManager pour `Time.timeScale`.

**Tester** : clic droit sur le composant `AudioManager` (« Test : musique à 20 % », « Test : volumes au max », « Test : jouer un effet »). À lancer en mode Play.

## Sons des objets créés pendant la partie

Ennemis, défenses, projectiles : une Audio Source sur leur prefab, branchée sur SFX, qui réagit à leurs events d'instance (`Attacked`, `DamageTaken`, `Died`). Le composant commun sera fait dans une tâche à part.
