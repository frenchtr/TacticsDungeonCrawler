// STUB: Domain/Encounter — prefer Domain branch types on merge; keep ubiquitous language identical.
using System;

namespace TacticsDungeonCrawler.Domain.Encounter
{
    public readonly struct DamageApplied
    {
        public Unit Source { get; }
        public Unit Target { get; }
        public int Amount { get; }
        public string AbilityId { get; }

        public DamageApplied(Unit source, Unit target, int amount, string abilityId)
        {
            Source = source;
            Target = target;
            Amount = amount;
            AbilityId = abilityId;
        }
    }

    public readonly struct HeroDowned
    {
        public Hero Hero { get; }
        public HeroDowned(Hero hero) => Hero = hero;
    }

    public readonly struct EnemyDefeated
    {
        public Enemy Enemy { get; }
        public EnemyDefeated(Enemy enemy) => Enemy = enemy;
    }

    public readonly struct EncounterWon
    {
        public int Round { get; }
        public EncounterWon(int round) => Round = round;
    }

    public readonly struct EncounterLost
    {
        public int Round { get; }
        public EncounterLost(int round) => Round = round;
    }

    public readonly struct UnitMoved
    {
        public Unit Unit { get; }
        public CellCoord From { get; }
        public CellCoord To { get; }
        public int ApSpent { get; }

        public UnitMoved(Unit unit, CellCoord from, CellCoord to, int apSpent)
        {
            Unit = unit;
            From = from;
            To = to;
            ApSpent = apSpent;
        }
    }

    public readonly struct TurnStarted
    {
        public Unit Unit { get; }
        public int Round { get; }
        public TurnStarted(Unit unit, int round)
        {
            Unit = unit;
            Round = round;
        }
    }

    public readonly struct OrbApplied
    {
        public OrbKind Orb { get; }
        public Unit Caster { get; }
        public string AbilityId { get; }
        public string Description { get; }

        public OrbApplied(OrbKind orb, Unit caster, string abilityId, string description)
        {
            Orb = orb;
            Caster = caster;
            AbilityId = abilityId;
            Description = description;
        }
    }

    /// <summary>Event bus for Encounter lifecycle. Presentation subscribes; Domain raises.</summary>
    public sealed class EncounterEventBus
    {
        public event Action<DamageApplied> DamageApplied;
        public event Action<HeroDowned> HeroDowned;
        public event Action<EnemyDefeated> EnemyDefeated;
        public event Action<EncounterWon> EncounterWon;
        public event Action<EncounterLost> EncounterLost;
        public event Action<UnitMoved> UnitMoved;
        public event Action<TurnStarted> TurnStarted;
        public event Action<OrbApplied> OrbApplied;
        public event Action StateChanged;

        public void Raise(DamageApplied e) => DamageApplied?.Invoke(e);
        public void Raise(HeroDowned e) => HeroDowned?.Invoke(e);
        public void Raise(EnemyDefeated e) => EnemyDefeated?.Invoke(e);
        public void Raise(EncounterWon e) => EncounterWon?.Invoke(e);
        public void Raise(EncounterLost e) => EncounterLost?.Invoke(e);
        public void Raise(UnitMoved e) => UnitMoved?.Invoke(e);
        public void Raise(TurnStarted e) => TurnStarted?.Invoke(e);
        public void Raise(OrbApplied e) => OrbApplied?.Invoke(e);
        public void NotifyStateChanged() => StateChanged?.Invoke();
    }
}
