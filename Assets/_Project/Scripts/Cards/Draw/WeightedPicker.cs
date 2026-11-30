using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

namespace _Project.Scripts.Cards.Draw
{
    // Tirage aléatoire pondéré, sans remise. Générique pour pouvoir resservir ailleurs (ennemis d'une vague…).
    public static class WeightedPicker
    {
        public static List<T> PickDistinct<T>(IEnumerable<T> items, Func<T, float> getWeight, int count)
        {
            var candidates = new List<T>();
            var weights = new List<float>();
            foreach (T item in items)
            {
                // Un élément présent deux fois dans la liste ne doit pas pouvoir sortir deux fois
                if (candidates.Contains(item)) continue;

                float weight = getWeight(item);
                if (weight <= 0f) continue;

                candidates.Add(item);
                weights.Add(weight);
            }

            var picked = new List<T>(count);
            while (picked.Count < count && candidates.Count > 0)
            {
                int index = PickIndex(weights);
                picked.Add(candidates[index]);

                // Sans remise : l'élément tiré sort du lot pour que les suivants soient différents
                candidates.RemoveAt(index);
                weights.RemoveAt(index);
            }

            return picked;
        }

        private static int PickIndex(List<float> weights)
        {
            float totalWeight = 0f;
            foreach (float weight in weights)
            {
                totalWeight += weight;
            }

            // On lance un nombre entre 0 et le poids total, puis on avance dans la liste :
            // chaque élément occupe une part de l'intervalle proportionnelle à son poids.
            float roll = Random.value * totalWeight;
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0f) return i;
            }

            // Random.value peut valoir exactement 1, et les arrondis des float peuvent laisser roll juste au-dessus de 0
            return weights.Count - 1;
        }
    }
}
