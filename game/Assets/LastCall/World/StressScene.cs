using System;
using System.Collections.Generic;
using LastCall.Core;
using LastCall.Core.Map;
using UnityEngine;

namespace LastCall.World
{
    /// <summary>
    /// Fills a street with as many moving people, cars and lights as the finished game needs, so frame times
    /// measured here say something about the game. They are made when the scene starts and never saved in it.
    /// </summary>
    public sealed class StressScene : MonoBehaviour
    {
        public const int Characters = 60;
        public const int Cars = 12;

        private const float CarSpeed = 7f;
        private const float SpeedPerStride = 1.35f; // Metres covered by one loop of the walk.

        private static readonly GridPoint[] Headings =
        {
            new GridPoint(1, 0), new GridPoint(0, 1), new GridPoint(-1, 0), new GridPoint(0, -1)
        };

        [SerializeField] private Transform _street;
        [SerializeField] private ulong _seed;

        /// <summary>Chooses what to fill when the scene starts.</summary>
        public void Use(Transform street, ulong seed)
        {
            _street = street;
            _seed = seed;
        }

        private void Start() => Populate(_street, _seed);

        /// <summary>
        /// Adds the people to the street's sidewalks and the cars to its roads. The same street and seed
        /// always give the same start and the same walks.
        /// </summary>
        public static void Populate(Transform street, ulong seed)
        {
            if (!street.TryGetComponent(out StreetGrid grid))
                throw new ArgumentException("This isn't a street made by StreetBuilder.", nameof(street));
            var random = new SeededRandom(seed);
            AddCharacters(grid, random.Fork("characters"));
            AddCars(grid, random.Fork("cars"));
        }

        private static void AddCharacters(StreetGrid grid, SeededRandom random)
        {
            Transform group = AddGroup("Characters", grid);
            List<(GridPoint Cell, GridPoint Heading)> starts = FindStarts(grid, CellKind.Sidewalk, _ => true);
            Shuffle(starts, random);
            var standIn = new StandInCharacter();
            for (int i = 0; i < Characters; i++)
            {
                float speed = Between(random, 1.1f, 1.6f);
                // Off the middle of the pavement, where the lampposts stand.
                float side = Between(random, 0.55f, 1.3f) * (random.NextFloat() < 0.5f ? -1f : 1f);
                GameObject person = standIn.Create("Character " + i.ToString("00"), group,
                    random.Range(0, 3), random.NextFloat(), speed / SpeedPerStride);
                (GridPoint cell, GridPoint heading) = starts[i % starts.Count];
                person.AddComponent<StreetWalker>().Begin(grid, CellKind.Sidewalk, cell, heading,
                    random.Fork("walk"), speed, side, 0.35f, 240f);
            }
        }

        private static void AddCars(StreetGrid grid, SeededRandom random)
        {
            Transform group = AddGroup("Cars", grid);
            // In the right-hand lane with road ahead, unless the street is too small for lanes.
            List<(GridPoint Cell, GridPoint Heading)> starts = FindStarts(grid, CellKind.Road, start =>
                !grid.Is(Step(start.Cell, RightOf(start.Heading)), CellKind.Road));
            if (starts.Count < Cars)
                starts = FindStarts(grid, CellKind.Road, _ => true);
            Shuffle(starts, random);
            KeepApart(starts, Cars);
            var standIn = new StandInCar();
            for (int i = 0; i < Cars; i++)
            {
                (GridPoint cell, GridPoint heading) = starts[i % starts.Count];
                // Turning right at every corner keeps each car in the lane round one block. They all drive
                // equally fast, so cars that start apart never meet.
                standIn.Create("Car " + i.ToString("00"), group).AddComponent<StreetWalker>().Begin(
                    grid, CellKind.Road, cell, heading, random, CarSpeed, 0f, 1f, 150f);
            }
        }

        // Moves starts with room round them to the front of the list, as many as are wanted and can be found.
        private static void KeepApart(List<(GridPoint Cell, GridPoint Heading)> starts, int wanted)
        {
            const int cellsApart = 4;
            int kept = 0;
            for (int i = 0; i < starts.Count && kept < wanted; i++)
            {
                GridPoint cell = starts[i].Cell;
                bool hasRoom = true;
                for (int k = 0; k < kept; k++)
                {
                    GridPoint other = starts[k].Cell;
                    hasRoom &= Math.Abs(cell.X - other.X) + Math.Abs(cell.Y - other.Y) >= cellsApart;
                }
                if (!hasRoom)
                    continue;
                (starts[kept], starts[i]) = (starts[i], starts[kept]);
                kept++;
            }
        }

        private static Transform AddGroup(string name, StreetGrid grid)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(grid.transform, false);
            return group;
        }

        private static List<(GridPoint Cell, GridPoint Heading)> FindStarts(
            StreetGrid grid, CellKind surface, Predicate<(GridPoint Cell, GridPoint Heading)> suits)
        {
            var starts = new List<(GridPoint, GridPoint)>();
            for (int y = 0; y < grid.Height; y++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    var cell = new GridPoint(x, y);
                    if (!grid.Is(cell, surface))
                        continue;
                    foreach (GridPoint heading in Headings)
                    {
                        if (grid.Is(Step(cell, heading), surface) && suits((cell, heading)))
                            starts.Add((cell, heading));
                    }
                }
            }
            if (starts.Count == 0)
                throw new ArgumentException("The street has nowhere to move about on: " + surface);
            return starts;
        }

        private static void Shuffle<T>(List<T> items, SeededRandom random)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int other = random.Range(0, i + 1);
                (items[i], items[other]) = (items[other], items[i]);
            }
        }

        private static GridPoint Step(GridPoint cell, GridPoint heading) =>
            new GridPoint(cell.X + heading.X, cell.Y + heading.Y);

        private static GridPoint RightOf(GridPoint heading) => new GridPoint(-heading.Y, heading.X);

        private static float Between(SeededRandom random, float min, float max) =>
            min + (max - min) * random.NextFloat();
    }
}
