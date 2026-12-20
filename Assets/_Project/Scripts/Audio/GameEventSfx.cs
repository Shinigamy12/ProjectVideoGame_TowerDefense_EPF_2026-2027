using System.Collections.Generic;
using _Project.Scripts.Cards;
using _Project.Scripts.Cards.Choice;
using _Project.Scripts.Cards.Draw;
using _Project.Scripts.Core;
using _Project.Scripts.Core.Health;
using _Project.Scripts.Enemies;
using _Project.Scripts.Grid;
using _Project.Scripts.Weapons;
using UnityEngine;

namespace _Project.Scripts.Audio
{
    public class GameEventSfx : MonoBehaviour
    {
        [Header("Objets de la scène écoutés (tous facultatifs)")]
        [SerializeField] private WaveManager _waveManager;
        [SerializeField] private BuildingPlacer _buildingPlacer;
        [SerializeField] private CardDrawer _cardDrawer;
        [SerializeField] private CardChoiceScreen _cardChoiceScreen;
        [SerializeField] private WeaponInventory _weaponInventory;
        [SerializeField] private HealthComponent _towerHealth;

        [Header("Manche")]
        [SerializeField] private SoundEffect _waveStart = new();
        [SerializeField] private SoundEffect _waveCleared = new();

        [Header("Tour")]
        [Tooltip("Joué une fois quand les PV de la tour passent sous le seuil")]
        [SerializeField] private SoundEffect _towerDanger = new();

        [Tooltip("Part des PV de la tour sous laquelle on joue le son de danger")]
        [SerializeField, Range(0f, 1f)] private float _dangerThreshold = 0.3f;

        [Header("Cartes")]
        [SerializeField] private SoundEffect _cardsDrawn = new();
        [SerializeField] private SoundEffect _cardPicked = new();

        [Header("Défenses")]
        [SerializeField] private SoundEffect _defenseBuilt = new();
        [SerializeField] private SoundEffect _buildCancelled = new();

        [Header("Armes")]
        [SerializeField] private SoundEffect _weaponAdded = new();
        [SerializeField] private SoundEffect _weaponSwitched = new();

        private GameManager _gameManager;
        private bool _isTowerInDanger;

        private void OnEnable()
        {
            _gameManager = GameManager.Instance;
            if (_gameManager != null) _gameManager.PhaseChanged += OnPhaseChanged;
            if (_waveManager != null) _waveManager.WaveCleared += OnWaveCleared;
            if (_buildingPlacer != null)
            {
                _buildingPlacer.DefenseBuilt += OnDefenseBuilt;
                _buildingPlacer.BuildCancelled += OnBuildCancelled;
            }
            if (_cardDrawer != null) _cardDrawer.CardsDrawn += OnCardsDrawn;
            if (_cardChoiceScreen != null) _cardChoiceScreen.CardPicked += OnCardPicked;
            if (_weaponInventory != null)
            {
                _weaponInventory.WeaponAdded += OnWeaponAdded;
                _weaponInventory.ActiveWeaponChanged += OnActiveWeaponChanged;
            }
            if (_towerHealth != null) _towerHealth.DamageTaken += OnTowerDamageTaken;
        }

        private void OnDisable()
        {
            if (_gameManager != null) _gameManager.PhaseChanged -= OnPhaseChanged;
            if (_waveManager != null) _waveManager.WaveCleared -= OnWaveCleared;
            if (_buildingPlacer != null)
            {
                _buildingPlacer.DefenseBuilt -= OnDefenseBuilt;
                _buildingPlacer.BuildCancelled -= OnBuildCancelled;
            }
            if (_cardDrawer != null) _cardDrawer.CardsDrawn -= OnCardsDrawn;
            if (_cardChoiceScreen != null) _cardChoiceScreen.CardPicked -= OnCardPicked;
            if (_weaponInventory != null)
            {
                _weaponInventory.WeaponAdded -= OnWeaponAdded;
                _weaponInventory.ActiveWeaponChanged -= OnActiveWeaponChanged;
            }
            if (_towerHealth != null) _towerHealth.DamageTaken -= OnTowerDamageTaken;
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.WaveDefense)
            {
                SfxPlayer.Play(_waveStart);
            }
        }

        private void OnWaveCleared() => SfxPlayer.Play(_waveCleared);
        private void OnDefenseBuilt(GameObject defense) => SfxPlayer.Play(_defenseBuilt);
        private void OnBuildCancelled() => SfxPlayer.Play(_buildCancelled);
        private void OnCardsDrawn(IReadOnlyList<CardData> cards) => SfxPlayer.PlayUi(_cardsDrawn);
        private void OnCardPicked(CardData card) => SfxPlayer.PlayUi(_cardPicked);
        private void OnWeaponAdded(int slot, Weapon weapon) => SfxPlayer.Play(_weaponAdded);
        private void OnActiveWeaponChanged(int slot, Weapon weapon) => SfxPlayer.Play(_weaponSwitched);

        private void OnTowerDamageTaken(float damage, float remainingHealth)
        {
            bool isInDanger = remainingHealth > 0f && remainingHealth <= _towerHealth.MaxHealth * _dangerThreshold;
            if (isInDanger && !_isTowerInDanger)
            {
                SfxPlayer.Play(_towerDanger);
            }
            _isTowerInDanger = isInDanger;
        }
    }
}