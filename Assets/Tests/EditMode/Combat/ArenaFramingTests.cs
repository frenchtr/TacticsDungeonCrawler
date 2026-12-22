using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;

namespace Tactics.Tests.EditMode.Combat
{
    public class ArenaFramingTests
    {
        [Test]
        public void GivenRidgeWatch_WhenCombatStarts_ThenCameraFramesTheWhole16By16Arena()
        {
            AssertWholeArenaFraming("ridge_watch", 16, 16);
        }

        [Test]
        public void GivenStoneFord_WhenCombatStarts_ThenCameraFramesTheWhole16By16Arena()
        {
            AssertWholeArenaFraming("stone_ford", 16, 16);
        }

        [Test]
        public void GivenCasterHollow_WhenCombatStarts_ThenCameraFramesTheWhole16By16Arena()
        {
            AssertWholeArenaFraming("caster_hollow", 16, 16);
        }

        [Test]
        public void GivenPrototype_WhenCombatStarts_ThenCameraFramesTheWhole20By20Arena()
        {
            AssertWholeArenaFraming("prototype", 20, 20);
        }

        [Test]
        public void GivenCombatStart_WhenFramingIsApplied_ThenItUsesEncounterWidthHeightAndTwoUnitCellSpacing()
        {
            // Given
            var catalog = new GameCatalog();
            IEncounterTemplate ridgeWatch = CatalogFind.Encounter(catalog, "ridge_watch");
            IEncounterTemplate prototype = CatalogFind.Encounter(catalog, "prototype");

            // When
            Vector3 ridgeCenter = ArenaFraming.LookCenter(ridgeWatch.Width, ridgeWatch.Height);
            Vector3 prototypeCenter = ArenaFraming.LookCenter(prototype.Width, prototype.Height);
            float ridgeOrtho = ArenaFraming.StartOrthographicSize(ridgeWatch.Width, ridgeWatch.Height, 4f / 3f);
            float prototypeOrtho = ArenaFraming.StartOrthographicSize(prototype.Width, prototype.Height, 4f / 3f);

            // Then
            Assert.AreEqual(2f, GridWorld.CellSize);
            Assert.AreEqual(new Vector3(14f, 0f, 14f), ridgeCenter);
            Assert.AreEqual(new Vector3(18f, 0f, 18f), prototypeCenter);
            Assert.Greater(prototypeOrtho, ridgeOrtho);
            Assert.Greater(ArenaFraming.PanLimit(prototype.Width, prototype.Height), ArenaFraming.PanLimit(ridgeWatch.Width, ridgeWatch.Height));
        }

        [Test]
        public void GivenFramed16By16Arena_WhenThePlayerZoomsPansAndScrollsToAnEdge_ThenThatEdgeCellStaysReachable()
        {
            AssertEdgeCellsAreReachable(16, 16);
        }

        [Test]
        public void GivenFramed20By20Arena_WhenThePlayerZoomsPansAndScrollsToAnEdge_ThenThatEdgeCellStaysReachable()
        {
            AssertEdgeCellsAreReachable(20, 20);
        }

        private static void AssertWholeArenaFraming(string encounterId, int width, int height)
        {
            // Given
            var catalog = new GameCatalog();
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, encounterId);

            // When
            Vector3 center = ArenaFraming.LookCenter(encounter.Width, encounter.Height);
            float startOrtho = ArenaFraming.StartOrthographicSize(encounter.Width, encounter.Height, 4f / 3f);
            float widescreenOrtho = ArenaFraming.StartOrthographicSize(encounter.Width, encounter.Height, 16f / 9f);

            // Then
            Assert.AreEqual(width, encounter.Width);
            Assert.AreEqual(height, encounter.Height);
            Assert.AreEqual(GridWorld.ToWorld(new CellCoord((width - 1) / 2, (height - 1) / 2)), center);
            Assert.GreaterOrEqual(startOrtho, ArenaFraming.MinZoom);
            Assert.AreEqual(startOrtho, ArenaFraming.MaxZoom(startOrtho));
            Assert.GreaterOrEqual(startOrtho, widescreenOrtho);
        }

        private static void AssertEdgeCellsAreReachable(int width, int height)
        {
            // Given
            Vector3 center = ArenaFraming.LookCenter(width, height);
            float panLimit = ArenaFraming.PanLimit(width, height);
            Vector3[] edgeLooks =
            {
                GridWorld.ToWorld(new CellCoord(0, 0)),
                GridWorld.ToWorld(new CellCoord(width - 1, 0)),
                GridWorld.ToWorld(new CellCoord(0, height - 1)),
                GridWorld.ToWorld(new CellCoord(width - 1, height - 1))
            };

            // Then
            for (int i = 0; i < edgeLooks.Length; i++)
            {
                Assert.LessOrEqual(Mathf.Abs(edgeLooks[i].x - center.x), panLimit, "Pan cannot reach an edge Cell on x.");
                Assert.LessOrEqual(Mathf.Abs(edgeLooks[i].z - center.z), panLimit, "Pan cannot reach an edge Cell on z.");
            }
        }
    }
}
