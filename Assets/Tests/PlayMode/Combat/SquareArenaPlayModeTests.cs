using NUnit.Framework;
using Tactics.Runtime.Application.Adventure.Combat;
using Tactics.Runtime.Domain.Catalog;
using Tactics.Runtime.Domain.Combat;
using Tactics.Runtime.Domain.Grid;
using Tactics.Runtime.Presentation.Combat;
using UnityEngine;

namespace Tactics.Tests.PlayMode.Combat
{
    public class SquareArenaPlayModeTests
    {
        private const string CellPrefabPath = "Assets/Runtime/Content/Combat/Cell.prefab";
        private const string RockPrefabPath = "Assets/Runtime/Content/Combat/Rock.prefab";
        private const string CharacterPrefabPath = "Assets/Runtime/Content/Combat/Character.prefab";

        [Test]
        public void GivenCombatPresentation_WhenGridIsBuilt_ThenCellsAreTwoUnitsApartAndTheSlabPrefabIsUsed()
        {
            // Given
            var catalog = new GameCatalog();
            var session = new CombatSession(
                CatalogFind.Encounter(catalog, "buildcraft_ambush"),
                new CombatRules(),
                0f,
                catalog,
                new CombatRandom((minInclusive, maxExclusive) => minInclusive));
            session.Build();
            GameObject cellPrefab = LoadPrefab(CellPrefabPath);
            GameObject rockPrefab = LoadPrefab(RockPrefabPath);
            GameObject characterPrefab = LoadPrefab(CharacterPrefabPath);
            var view = new GridView(cellPrefab, rockPrefab);

            // When
            view.Build(session);

            // Then
            try
            {
                Assert.AreEqual(2f, GridWorld.CellSize);
                Assert.AreEqual(new Vector3(0f, 0f, 0f), GridWorld.ToWorld(new CellCoord(0, 0)));
                Assert.AreEqual(new Vector3(2f, 0f, 0f), GridWorld.ToWorld(new CellCoord(1, 0)));
                Assert.AreEqual(new Vector3(0f, 0f, 2f), GridWorld.ToWorld(new CellCoord(0, 1)));

                GameObject originCell = GameObject.Find("Cell 0,0");
                GameObject nextCell = GameObject.Find("Cell 1,0");
                Assert.IsNotNull(originCell);
                Assert.IsNotNull(nextCell);
                Assert.AreEqual(2f, nextCell.transform.position.x - originCell.transform.position.x);
                Assert.AreEqual(0f, nextCell.transform.position.z - originCell.transform.position.z);

                MeshFilter cellMesh = cellPrefab.GetComponent<MeshFilter>();
                Assert.IsNotNull(cellMesh);
                Assert.IsNotNull(cellMesh.sharedMesh);
                Assert.AreEqual(0.96f, cellMesh.sharedMesh.bounds.extents.x, 0.001f);
                Assert.AreEqual(0.125f, cellMesh.sharedMesh.bounds.extents.y, 0.001f);
                Assert.AreEqual(0.96f, cellMesh.sharedMesh.bounds.extents.z, 0.001f);

                Assert.AreEqual(Vector3.one, characterPrefab.transform.localScale);
                Transform body = characterPrefab.transform.Find("Body");
                Transform ring = characterPrefab.transform.Find("Ring");
                Assert.IsNotNull(body);
                Assert.IsNotNull(ring);
                Assert.AreEqual(new Vector3(0.5f, 0.45f, 0.5f), body.localScale);
                Assert.AreEqual(new Vector3(0.9f, 0.02f, 0.9f), ring.localScale);
                Assert.AreEqual(1f, CatalogFind.Character(catalog, "brakka_s4").BodyScale);
            }
            finally
            {
                view.Clear();
            }
        }

        private static GameObject LoadPrefab(string path)
        {
#if UNITY_EDITOR
            GameObject prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(prefab, path);
            return prefab;
#else
            Assert.Fail("PlayMode prefab checks need the Editor AssetDatabase.");
            return null;
#endif
        }
    }
}
