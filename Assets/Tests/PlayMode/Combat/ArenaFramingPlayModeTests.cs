using NUnit.Framework;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Encounters;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Cameras;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;

namespace Tactics.Tests.PlayMode.Combat
{
    public class ArenaFramingPlayModeTests
    {
        [Test]
        public void GivenRidgeWatch_WhenCombatStarts_ThenEveryCellIsInsideTheCameraView()
        {
            AssertEncounterFitsCameraView("ridge_watch");
        }

        [Test]
        public void GivenStoneFord_WhenCombatStarts_ThenEveryCellIsInsideTheCameraView()
        {
            AssertEncounterFitsCameraView("stone_ford");
        }

        [Test]
        public void GivenCasterHollow_WhenCombatStarts_ThenEveryCellIsInsideTheCameraView()
        {
            AssertEncounterFitsCameraView("caster_hollow");
        }

        [Test]
        public void GivenPrototype_WhenCombatStarts_ThenEveryCellIsInsideTheCameraView()
        {
            AssertEncounterFitsCameraView("prototype");
        }

        [Test]
        public void GivenCombatStart_WhenTheWholeArenaIsFramed_ThenEveryCellIsInsideTheCameraViewAndTheStartFrameIsNotPaddedForHudChrome()
        {
            // Given
            var catalog = new GameCatalog();
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, "ridge_watch");
            CameraRig rig = CameraRig.Create(encounter.Width, encounter.Height, 4f / 3f);

            try
            {
                // When
                float startOrtho = rig.Camera.orthographicSize;
                float tightFit = ArenaFraming.StartOrthographicSize(encounter.Width, encounter.Height, 4f / 3f);

                // Then
                Assert.AreEqual(tightFit, startOrtho, 0.001f);
                AssertEveryCellInsideView(rig.Camera, encounter.Width, encounter.Height);
                Assert.Less(startOrtho, tightFit * 1.15f, "Start framing should not pad for HUD chrome.");
            }
            finally
            {
                rig.Destroy();
            }
        }

        [Test]
        public void GivenFramed16By16Arena_WhenThePlayerZoomsPansAndScrollsToAnEdge_ThenThatEdgeCellStaysReachable()
        {
            AssertEdgeCellsReachableAfterZoomAndPan(16, 16, ArenaFraming.DefaultYaw);
        }

        [Test]
        public void GivenFramed20By20Arena_WhenThePlayerZoomsPansAndScrollsToAnEdge_ThenThatEdgeCellStaysReachable()
        {
            AssertEdgeCellsReachableAfterZoomAndPan(20, 20, ArenaFraming.DefaultYaw);
        }

        [Test]
        public void GivenFramedArena_WhenThePlayerRotatesAndThenPansToAnEdge_ThenThatEdgeCellStaysReachable()
        {
            AssertEdgeCellsReachableAfterZoomAndPan(16, 16, 0f);
            AssertEdgeCellsReachableAfterZoomAndPan(20, 20, 90f);
        }

        private static void AssertEncounterFitsCameraView(string encounterId)
        {
            // Given
            var catalog = new GameCatalog();
            IEncounterTemplate encounter = CatalogFind.Encounter(catalog, encounterId);
            CameraRig defaultAspect = CameraRig.Create(encounter.Width, encounter.Height, 4f / 3f);
            CameraRig widescreen = CameraRig.Create(encounter.Width, encounter.Height, 16f / 9f);

            try
            {
                // Then
                AssertEveryCellInsideView(defaultAspect.Camera, encounter.Width, encounter.Height);
                AssertEveryCellInsideView(widescreen.Camera, encounter.Width, encounter.Height);
            }
            finally
            {
                defaultAspect.Destroy();
                widescreen.Destroy();
            }
        }

        private static void AssertEdgeCellsReachableAfterZoomAndPan(int width, int height, float yaw)
        {
            // Given
            CameraRig rig = CameraRig.Create(width, height, 4f / 3f);
            CellCoord[] edges =
            {
                new CellCoord(0, 0),
                new CellCoord(width - 1, 0),
                new CellCoord(0, height - 1),
                new CellCoord(width - 1, height - 1)
            };

            try
            {
                // When
                rig.TacticsCamera.SetYaw(yaw);
                rig.TacticsCamera.SetOrthographicSize(ArenaFraming.MinZoom);

                // Then
                for (int i = 0; i < edges.Length; i++)
                {
                    Vector3 edgeLook = GridWorld.ToWorld(edges[i]);
                    Vector3 clamped = rig.TacticsCamera.ClampLookPosition(edgeLook);
                    Assert.AreEqual(edgeLook.x, clamped.x, 0.001f);
                    Assert.AreEqual(edgeLook.z, clamped.z, 0.001f);
                    rig.TacticsCamera.LookAtClamped(edgeLook);
                    Assert.IsTrue(
                        ArenaFraming.IsCellInsideCameraView(rig.Camera, edges[i]),
                        "Edge Cell " + edges[i].x + "," + edges[i].z + " should stay reachable after zoom and pan.");
                }

                rig.TacticsCamera.SetOrthographicSize(rig.TacticsCamera.MaxZoom);
                rig.TacticsCamera.LookAtClamped(ArenaFraming.LookCenter(width, height));
                AssertEveryCellInsideView(rig.Camera, width, height);
            }
            finally
            {
                rig.Destroy();
            }
        }

        private static void AssertEveryCellInsideView(Camera camera, int width, int height)
        {
            foreach (CellCoord cell in Square.MapCells(width, height))
            {
                Assert.IsTrue(
                    ArenaFraming.IsCellInsideCameraView(camera, cell),
                    "Cell " + cell.x + "," + cell.z + " is outside the camera view.");
            }
        }

        private sealed class CameraRig
        {
            public Camera Camera { get; private set; }

            public TacticsCamera TacticsCamera { get; private set; }

            private GameObject root;
            private GameObject cameraObject;

            public static CameraRig Create(int width, int height, float aspect)
            {
                var rig = new CameraRig();
                Vector3 center = ArenaFraming.LookCenter(width, height);
                float ortho = ArenaFraming.StartOrthographicSize(width, height, aspect);
                rig.root = new GameObject("ArenaFramingRig");
                rig.root.transform.position = center;
                rig.root.transform.rotation = Quaternion.Euler(0f, ArenaFraming.DefaultYaw, 0f);
                rig.cameraObject = new GameObject("ArenaFramingCamera");
                rig.cameraObject.transform.SetParent(rig.root.transform, false);
                rig.cameraObject.transform.localPosition = ArenaFraming.CameraLocalPosition(width, height);
                rig.cameraObject.transform.localRotation = Quaternion.Euler(ArenaFraming.DefaultPitch, 0f, 0f);
                rig.Camera = rig.cameraObject.AddComponent<Camera>();
                rig.Camera.orthographic = true;
                rig.Camera.aspect = aspect;
                rig.Camera.orthographicSize = ortho;
                rig.TacticsCamera = rig.root.AddComponent<TacticsCamera>();
                rig.TacticsCamera.Configure(
                    rig.Camera,
                    null,
                    center,
                    ArenaFraming.MinZoom,
                    ArenaFraming.MaxZoom(ortho),
                    ArenaFraming.PanLimit(width, height),
                    () => false);
                return rig;
            }

            public void Destroy()
            {
                if (this.cameraObject != null)
                {
                    Object.DestroyImmediate(this.cameraObject);
                }

                if (this.root != null)
                {
                    Object.DestroyImmediate(this.root);
                }
            }
        }
    }
}
