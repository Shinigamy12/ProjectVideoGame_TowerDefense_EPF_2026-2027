using UnityEngine;

namespace _Project.Scripts.Player
{
    // Animation de la sorcière (SCRUM-104), sur la racine du prefab Witch, à côté de PlayerMovement.
    // Marche : alterne deux images pendant le déplacement, première image à l'arrêt (comme les ennemis, SCRUM-197).
    // Orientation : le sprite regarde du côté où elle va (SCRUM-179) et garde ce côté à l'arrêt.
    [RequireComponent(typeof(PlayerMovement))]
    public class WitchAnimator : MonoBehaviour
    {
        // En dessous, la direction horizontale ne change pas le côté regardé (déplacement vertical pur)
        private const float MinHorizontalInput = 0.1f;

        [Header("Références")]
        [Tooltip("Sprite Renderer de l'enfant Visual")]
        [SerializeField] private SpriteRenderer _sprite;

        [Header("Marche")]
        [Tooltip("Les deux images de marche (Sprites/Witch et Witch_Walk). La première sert aussi à l'arrêt")]
        [SerializeField] private Sprite[] _walkFrames = new Sprite[2];

        [Tooltip("Durée d'une image de marche, en secondes")]
        [SerializeField, Range(0.05f, 1f)] private float _walkFrameDuration = 0.15f;

        [Header("Orientation")]
        [Tooltip("Coché si le sprite est dessiné tourné vers la gauche (par défaut : vers la droite)")]
        [SerializeField] private bool _isSpriteFacingLeft;

        private PlayerMovement _movement;
        private int _frameIndex;
        private float _frameTimer;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();

            if (_sprite == null)
            {
                Debug.LogError($"{name} : WitchAnimator n'a pas de Sprite Renderer", this);
                enabled = false;
            }
        }

        private void Update()
        {
            UpdateFacing();
            UpdateWalk();
        }

        private void UpdateFacing()
        {
            float horizontal = _movement.MoveDirection.x;
            if (Mathf.Abs(horizontal) < MinHorizontalInput)
            {
                return;
            }

            bool isGoingLeft = horizontal < 0f;
            _sprite.flipX = isGoingLeft != _isSpriteFacingLeft;
        }

        // Time.deltaTime : la marche est figée pendant la pause et le choix des cartes, comme le déplacement
        private void UpdateWalk()
        {
            if (_walkFrames == null || _walkFrames.Length == 0)
            {
                return;
            }

            if (!_movement.IsMoving)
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
    }
}
