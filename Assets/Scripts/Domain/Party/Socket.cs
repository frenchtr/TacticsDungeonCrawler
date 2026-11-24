using System;
using TacticsDungeon.Domain.Catalog;

namespace TacticsDungeon.Domain.Party
{
    /// <summary>
    /// MVP rule: exactly one Orb socket per Ability.
    /// </summary>
    public sealed class Socket
    {
        public Orb Occupant { get; private set; }
        public bool IsEmpty => Occupant == null;
        public bool IsOccupied => Occupant != null;

        public Orb SocketOrb(Orb orb)
        {
            if (orb == null) throw new ArgumentNullException(nameof(orb));
            if (IsOccupied)
                throw new InvalidOperationException("Socket already holds an Orb. Unsocket first.");
            Occupant = orb;
            return orb;
        }

        public Orb Unsocket()
        {
            if (IsEmpty)
                throw new InvalidOperationException("Socket is empty.");
            var orb = Occupant;
            Occupant = null;
            return orb;
        }

        public bool TrySocket(Orb orb, out string failureReason)
        {
            failureReason = null;
            if (orb == null)
            {
                failureReason = "Orb is null.";
                return false;
            }

            if (IsOccupied)
            {
                failureReason = "Socket already occupied.";
                return false;
            }

            Occupant = orb;
            return true;
        }
    }

    public sealed class Orb
    {
        public string CatalogId { get; }
        public string DisplayName { get; }
        public OrbEffectKind EffectKind { get; }
        public int Magnitude { get; }

        public Orb(string catalogId, string displayName, OrbEffectKind effectKind, int magnitude)
        {
            CatalogId = catalogId ?? throw new ArgumentNullException(nameof(catalogId));
            DisplayName = displayName ?? catalogId;
            EffectKind = effectKind;
            Magnitude = magnitude;
        }

        public static Orb FromCatalog(MvpCatalogData.OrbData data)
            => new Orb(data.Id, data.DisplayName, data.EffectKind, data.Magnitude);

        public static Orb FromId(string catalogId)
            => FromCatalog(MvpCatalogData.GetOrb(catalogId));
    }
}
