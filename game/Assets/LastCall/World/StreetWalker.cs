using LastCall.Core;
using LastCall.Core.Map;
using UnityEngine;

namespace LastCall.World
{
    /// <summary>
    /// Moves something along one kind of surface, cell by cell, at a constant speed and for ever. It turns
    /// only into the near side of a crossing or where the way ahead ends, so cars keep to the right.
    /// </summary>
    public sealed class StreetWalker : MonoBehaviour
    {
        private const float Half = BlockPlan.CellSize / 2f;
        private const float TurnLength = Half * 1.62f; // A quarter bend between the middles of two edges.

        private StreetGrid _grid;
        private CellKind _surface;
        private SeededRandom _choices;
        private float _speed;
        private float _keepRight;
        private float _turnChance;
        private float _degreesPerSecond;

        private GridPoint _cell;
        private GridPoint _arriving;
        private GridPoint _leaving;
        private bool _openOnRight;
        private float _travelled;
        private Quaternion _facing;

        private float CellLength => IsTurn ? TurnLength : BlockPlan.CellSize;
        private bool IsTurn => _arriving.X * _leaving.X + _arriving.Y * _leaving.Y == 0;

        /// <param name="keepRight">Metres to the right of the middle of the cell; negative is left.</param>
        /// <param name="turnChance">How often to turn right at a crossing, from 0 to 1.</param>
        /// <param name="degreesPerSecond">How fast it can turn to face a new way.</param>
        public void Begin(StreetGrid grid, CellKind surface, GridPoint cell, GridPoint heading, SeededRandom choices,
            float speed, float keepRight, float turnChance, float degreesPerSecond)
        {
            _grid = grid;
            _surface = surface;
            _choices = choices;
            _speed = speed;
            _keepRight = keepRight;
            _turnChance = turnChance;
            _degreesPerSecond = degreesPerSecond;

            _cell = cell;
            _arriving = heading;
            _openOnRight = true;
            _leaving = NextHeading();
            _travelled = 0f;
            _facing = Facing(heading);
            Place();
        }

        private void Update() => Advance(Time.deltaTime);

        /// <summary>Moves on by this many seconds.</summary>
        public void Advance(float seconds)
        {
            _travelled += _speed * seconds;
            while (_travelled >= CellLength)
            {
                _travelled -= CellLength;
                _cell = Next(_cell, _leaving);
                _arriving = _leaving;
                _leaving = NextHeading();
            }
            _facing = Quaternion.RotateTowards(_facing, Facing(Heading()), _degreesPerSecond * seconds);
            Place();
        }

        private void Place()
        {
            Vector3 centre = StreetGrid.ToWorld(_cell);
            if (_surface != CellKind.Road)
                centre.y = StreetGrid.SidewalkHeight;
            transform.SetPositionAndRotation(
                centre + OnPath(_travelled / CellLength) + _facing * new Vector3(_keepRight, 0f, 0f), _facing);
        }

        // Relative to the middle of the cell. Bends are smooth; turning back goes to the middle and out again.
        private Vector3 OnPath(float t)
        {
            Vector3 from = Direction(_arriving) * -Half;
            Vector3 to = Direction(_leaving) * Half;
            if (IsTurn)
                return from * ((1f - t) * (1f - t)) + to * (t * t);
            return t < 0.5f ? from * (1f - 2f * t) : to * (2f * t - 1f);
        }

        private Vector3 Heading()
        {
            float t = _travelled / CellLength;
            if (IsTurn)
                return Direction(_arriving) * (1f - t) + Direction(_leaving) * t;
            return Direction(t < 0.5f ? _arriving : _leaving);
        }

        private GridPoint NextHeading()
        {
            GridPoint ahead = _arriving;
            var right = new GridPoint(-ahead.Y, ahead.X);
            var left = new GridPoint(ahead.Y, -ahead.X);
            bool canGoOn = IsOpen(ahead);
            bool crossingStarts = IsOpen(right) && !_openOnRight;
            _openOnRight = IsOpen(right);

            if (canGoOn && !(crossingStarts && _choices.NextFloat() < _turnChance))
                return ahead;
            _openOnRight = true;
            if (crossingStarts)
                return right;
            if (IsOpen(left))
                return left;
            return IsOpen(right) ? right : new GridPoint(-ahead.X, -ahead.Y);
        }

        private bool IsOpen(GridPoint direction) => _grid.Is(Next(_cell, direction), _surface);

        private static GridPoint Next(GridPoint cell, GridPoint direction) =>
            new GridPoint(cell.X + direction.X, cell.Y + direction.Y);

        private static Vector3 Direction(GridPoint heading) => new Vector3(heading.X, 0f, -heading.Y);

        private static Quaternion Facing(GridPoint heading) => Facing(Direction(heading));

        private static Quaternion Facing(Vector3 direction) => Quaternion.LookRotation(direction, Vector3.up);
    }
}
