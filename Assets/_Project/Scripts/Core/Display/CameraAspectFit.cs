using UnityEngine;

namespace _Project.Scripts.Core.Display
{
    // Le plateau est cadré pour un écran 16:9. Plus large (21:9), la caméra garde la largeur du 16:9 et voit moins en hauteur ;
    // plus étroit (4:3, 16:10), la hauteur ne change pas et on voit moins sur les côtés. On ne voit jamais plus de plateau qu'en 16:9.
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(-50)]
    public class CameraAspectFit : MonoBehaviour
    {
        private const float ReferenceAspect = 16f / 9f;

        private Camera _camera;
        private float _baseSize;
        private float _appliedAspect;

        public float BaseSize => _baseSize;

        // Awake avant les autres scripts : les limites de la sorcière (PlayerMovement) lisent la vue de la caméra.
        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _baseSize = _camera.orthographicSize;
            Apply(_camera.aspect);
        }

        private void LateUpdate()
        {
            if (!Mathf.Approximately(_camera.aspect, _appliedAspect))
                Apply(_camera.aspect);
        }

        public static float GetSizeForAspect(float baseSize, float aspect) =>
            baseSize * Mathf.Min(1f, ReferenceAspect / aspect);

        private void Apply(float aspect)
        {
            _appliedAspect = aspect;
            _camera.orthographicSize = GetSizeForAspect(_baseSize, aspect);
        }

        [ContextMenu("Test : tailles pour 16:9, 21:9, 16:10 et 4:3")]
        private void LogTestSizes()
        {
            float baseSize = Application.isPlaying ? _baseSize : GetComponent<Camera>().orthographicSize;
            Debug.Log($"[CameraAspectFit] base {baseSize} : 16:9 → {GetSizeForAspect(baseSize, 16f / 9f)}, " +
                      $"21:9 → {GetSizeForAspect(baseSize, 21f / 9f)}, 16:10 → {GetSizeForAspect(baseSize, 16f / 10f)}, " +
                      $"4:3 → {GetSizeForAspect(baseSize, 4f / 3f)}");
        }
    }
}
