// STUB: Domain/Encounter — sandbox scenario factory. Domain merge may replace with scenario SO.
namespace TacticsDungeonCrawler.Domain.Encounter
{
    /// <summary>Builds the MVP sandbox Encounter: 8×8 Board, 3 Heroes, 2+ Enemies.</summary>
    public static class EncounterFactory
    {
        public const int DefaultBoardSize = 8;

        public static Encounter CreateSandbox()
        {
            var board = new Board(DefaultBoardSize, DefaultBoardSize);
            var encounter = new Encounter(board);

            var vanguard = new Hero(
                "hero_vanguard", "Vanguard", HeroRole.Vanguard,
                maxHp: 18, maxAp: 3, initiative: 12,
                new CellCoord(1, 1), AbilityCatalog.ForHero(HeroRole.Vanguard));

            var channeler = new Hero(
                "hero_channeler", "Channeler", HeroRole.Channeler,
                maxHp: 12, maxAp: 3, initiative: 10,
                new CellCoord(2, 1), AbilityCatalog.ForHero(HeroRole.Channeler));

            var warden = new Hero(
                "hero_warden", "Warden", HeroRole.Warden,
                maxHp: 14, maxAp: 3, initiative: 8,
                new CellCoord(1, 2), AbilityCatalog.ForHero(HeroRole.Warden));

            var grunt = new Enemy(
                "enemy_grunt", "Grunt",
                maxHp: 10, maxAp: 3, initiative: 9,
                new CellCoord(6, 6), AbilityCatalog.ForEnemy(ranged: false));

            var spitters = new Enemy(
                "enemy_spitter", "Spitter",
                maxHp: 8, maxAp: 3, initiative: 11,
                new CellCoord(5, 6), AbilityCatalog.ForEnemy(ranged: true));

            var brute = new Enemy(
                "enemy_brute", "Brute",
                maxHp: 14, maxAp: 2, initiative: 6,
                new CellCoord(6, 5), AbilityCatalog.ForEnemy(ranged: false));

            encounter.AddUnit(vanguard);
            encounter.AddUnit(channeler);
            encounter.AddUnit(warden);
            encounter.AddUnit(grunt);
            encounter.AddUnit(spitters);
            encounter.AddUnit(brute);

            return encounter;
        }
    }
}
