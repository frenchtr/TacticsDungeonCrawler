// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
using System.Collections.Generic;
using System.Linq;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    /// <summary>Read-model / ordering for the Turn bar. Rebuild when Units enter Downed.</summary>
    public sealed class InitiativeOrder
    {
        readonly List<Unit> _order = new();

        public IReadOnlyList<Unit> Order => _order;

        public void Rebuild(IEnumerable<Unit> units)
        {
            _order.Clear();
            _order.AddRange(
                units
                    .Where(u => !u.IsDowned)
                    .OrderByDescending(u => u.Initiative)
                    .ThenBy(u => u.Team == Team.Hero ? 0 : 1)
                    .ThenBy(u => u.Id));
        }

        public int IndexOf(Unit unit) => _order.IndexOf(unit);

        public Unit NextAfter(Unit current)
        {
            if (_order.Count == 0)
                return null;
            if (current == null)
                return _order[0];

            var idx = _order.IndexOf(current);
            if (idx < 0)
                return _order[0];
            return _order[(idx + 1) % _order.Count];
        }
    }
}
