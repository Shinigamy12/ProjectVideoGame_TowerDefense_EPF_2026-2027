using System;
using UnityEngine;

namespace _Project.Scripts.Enemies
{
    // Animation des ennemis en deux images (SCRUM-197), sur la racine du prefab, à côté d'Enemy.
    // Marche : alterne les deux images pendant le déplacement, première image à l'arrêt.
    // Mort : lancée par Enemy sur Died. Image de mort, puis effacement, puis DeathFinished (Enemy détruit alors l'objet).
    public class EnemyAnimator : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Sprite Renderer de l'enfant Visual")]
        [SerializeField] private SpriteRenderer _sprite;

        [Header("Marche")]
        [Tooltip("Les deux images de marche (Sprites/Enemy_<Nom> et Enemy_<Nom>_Walk). La première sert aussi à l'arrêt")]
        [SerializeField] private Sprite[] _walkFrames = new Sprite[2];

        [Tooltip("Durée d'une image de marche, en secondes")]
        [SerializeField, Range(0.05f, 1f)] private float _walkFrameDuration = 0.2f;

        [Header("Mort")]
        [Tooltip("Image affichée à la mort (Sprites/Enemy_<Nom>_Dead)")]
        [SerializeField] private Sprite _deathSprite;

        [Tooltip("Durée de l'animation de mort, en secondes : image de mort pleine la première moitié, puis effacement")]
        [SerializeField, Range(0.1f, 3f)] private float _deathDuration = 0.6f;

        private EnemyMovement _movement;
        private int _frameIndex;
        private float _frameTimer;
        private bool _isDying;
        private float _deathTimer;

        public bool IsDying => _isDying;

        // L'animation de mort est finie : l'objet peut être détruit
        public event Action DeathFinished;

        private void Awake()
        {
            TryGetComponent(out _movement);

            if (_sprite == null)
            {
                Debug.LogError($"{name} : EnemyAnimator n'a pas de Sprite Renderer", this);
            }
        }

        public void PlayDeath()
        {
            if (_isDying) return;

            _isDying = true;
            _deathTimer = 0f;
            if (_sprite != null && _deathSprite != null)
            {
                _sprite.sprite = _deathSprite;
            }
        }

        private void Update()
        {
            if (_sprite == null) return;

            if (_isDying)
            {
                UpdateDeath();
            }
            else
            {
                UpdateWalk();
            }
        }

        // Time.deltaTime : la marche est figée pendant la pause et le choix des cartes, comme le déplacement
        private void UpdateWalk()
        {
            if (_walkFrames == null || _walkFrames.Length == 0) return;

            bool isMoving = _movement != null && _movement.IsMoving;
            if (!isMoving)
            {
                _frameIndex = 0;
                _frameTimer = 0f;
            }
            else
            {
                _frameTimer += Time.deltaTime;
                if (_frameTimer >= _walkFrameDuration)
                {
                    _frameTimer -= _walkFrameDuration;
                    _frameIndex = (_frameIndex + 1) % _walkFrames.Length;
                }
            }

            Sprite frame = _walkFrames[_frameIndex];
            if (frame != null && _sprite.sprite != frame)
            {
                _sprite.sprite = frame;
            }
        }

        // Time.unscaledDeltaTime : la vague se termine souvent sur une mort, et le tirage de cartes qui suit fige le jeu.
        // Sans ça, les derniers corps resteraient affichés pendant tout le choix des cartes.
        private void UpdateDeath()
        {
            _deathTimer += Time.unscaledDeltaTime;

            float fadeStart = _deathDuration * 0.5f;
            float alpha = 1f - Mathf.Clamp01((_deathTimer - fadeStart) / (_deathDuration - fadeStart));
            Color color = _sprite.color;
            color.a = alpha;
            _sprite.color = color;

            if (_deathTimer >= _deathDuration)
            {
                enabled = false;
                DeathFinished?.Invoke();
            }
        }
    }
}
