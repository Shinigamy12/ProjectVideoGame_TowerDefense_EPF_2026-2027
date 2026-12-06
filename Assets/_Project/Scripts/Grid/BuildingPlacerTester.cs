using _Project.Scripts.Core;
using UnityEngine;

namespace _Project.Scripts.Grid
{
    public class BuildingPlacerTester : MonoBehaviour
    {
        [Header("Références")]
        [Tooltip("Mode construction à tester")]
        [SerializeField] private BuildingPlacer _placer;

        [Tooltip("Prefab de défense 1 (par exemple Defense_Cannon)")]
        [SerializeField] private GameObject _firstPrefab;

        [Tooltip("Prefab de défense 2 (par exemple Defense_Wall)")]
        [SerializeField] private GameObject _secondPrefab;

        private void OnEnable()
        {
            _placer.DefenseBuilt += OnDefenseBuilt;
            _placer.BuildCancelled += OnBuildCancelled;
        }

        private void OnDisable()
        {
            _placer.DefenseBuilt -= OnDefenseBuilt;
            _placer.BuildCancelled -= OnBuildCancelled;
        }

        [ContextMenu("Passer en phase de pose")]
        private void GoToPlacementPhase()
        {
            GameManager.Instance.EndDrawing();
        }

        [ContextMenu("Construire la défense 1")]
        private void BuildFirst()
        {
            _placer.StartBuilding(_firstPrefab);
        }

        [ContextMenu("Construire la défense 2")]
        private void BuildSecond()
        {
            _placer.StartBuilding(_secondPrefab);
        }

        [ContextMenu("Lancer la vague (annule la pose)")]
        private void StartWave()
        {
            GameManager.Instance.StartWave();
        }

        private void OnDefenseBuilt(GameObject defense)
        {
            Debug.Log($"DefenseBuilt : {defense.name}");
        }

        private void OnBuildCancelled()
        {
            Debug.Log("BuildCancelled");
        }
    }
}