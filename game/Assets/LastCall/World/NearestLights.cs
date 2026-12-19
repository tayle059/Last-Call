using UnityEngine;

namespace LastCall.World
{
    /// <summary>Picks the positions closest to a point without allocating.</summary>
    public static class NearestLights
    {
        /// <summary>
        /// Fills <paramref name="nearest"/> with the indices of the closest of the first
        /// <paramref name="count"/> positions, nearest first, and returns how many it found.
        /// </summary>
        public static int Find(Vector3 from, Vector3[] positions, int count, int[] nearest)
        {
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                float distance = (positions[i] - from).sqrMagnitude;
                int place = found;
                while (place > 0 && (positions[nearest[place - 1]] - from).sqrMagnitude > distance)
                    place--;
                if (place == nearest.Length)
                    continue;
                if (found < nearest.Length)
                    found++;
                for (int k = found - 1; k > place; k--)
                    nearest[k] = nearest[k - 1];
                nearest[place] = i;
            }
            return found;
        }
    }
}
