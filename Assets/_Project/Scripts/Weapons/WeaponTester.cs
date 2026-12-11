using UnityEngine;

namespace _Project.Scripts.Weapons
{
    // Arme factice pour tester l'inventaire et le changement d'arme : n'inflige rien, écrit chaque tir dans la console.
    // Un prefab par type d'arme à tester, avec ce composant et un AttackComponent (le cooldown de l'arme).
    public class WeaponTester : Weapon
    {
        public override bool TryUse(Vector3 aimPoint)
        {
            if (!Attack.TryAttack()) return false;

            Debug.Log($"[Armes] Tir de {Type} vers {aimPoint} ({Attack.Damage:0.##} dégâts, " +
                      $"prochain tir dans {Attack.Cooldown:0.##} s)", this);
            return true;
        }
    }
}
