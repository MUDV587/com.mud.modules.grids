using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MUD.Modules.Grids.Tests
{
    public class GridBoundsRendererTests
    {
        private GameObject go;
        private Grid grid;
        private GridBounds bounds;
        private GridBoundsRenderer renderer;
        private Mesh mesh;
        private Material material;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("GridBoundsRendererTest");

            var camGo = new GameObject("Camera");
            camGo.transform.SetParent(go.transform);
            var camera = camGo.AddComponent<Camera>();
            camera.orthographic = true;

            grid = go.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Hexagon;

            bounds = go.AddComponent<GridBounds>();
            bounds.MinCell = new Vector2Int(-3, -2);
            bounds.SizeInCells = new Vector2Int(6, 4);

            renderer = go.AddComponent<GridBoundsRenderer>();
            material = new Material(Shader.Find("MUD.Modules.Grids/GridBounds"));
            mesh = new Mesh();

            var so = new SerializedObject(renderer);
            so.FindProperty("grid").objectReferenceValue = grid;
            so.FindProperty("bounds").objectReferenceValue = bounds;
            so.FindProperty("targetCamera").objectReferenceValue = camera;
            so.FindProperty("material").objectReferenceValue = material;
            so.FindProperty("mesh").objectReferenceValue = mesh;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            if (go != null)
                Object.DestroyImmediate(go);
            if (material != null)
                Object.DestroyImmediate(material);
            if (mesh != null)
                Object.DestroyImmediate(mesh);
        }

        private void InvokeLateUpdate()
        {
            typeof(GridBoundsRenderer)
                .GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(renderer, null);
        }

        [Test]
        public void HexOutline_HasOneQuadPerPerimeterEdge()
        {
            InvokeLateUpdate();

            // 6x4 offset region: 6 cells x 6 edges minus shared edges on both sides = 38 perimeter edges.
            Assert.AreEqual(38 * 4, mesh.vertexCount);
        }

        [Test]
        public void RectangleOutline_HasFourQuads()
        {
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            InvokeLateUpdate();

            Assert.AreEqual(4 * 4, mesh.vertexCount);
        }

        [Test]
        public void DisabledBounds_DrawsNothing()
        {
            bounds.enabled = false;
            InvokeLateUpdate();

            Assert.AreEqual(0, mesh.vertexCount);
        }

        [Test]
        public void SwizzleChange_RebuildsOutline()
        {
            var cachedSwizzle = typeof(GridBoundsRenderer)
                .GetField("cachedSwizzle", BindingFlags.Instance | BindingFlags.NonPublic);

            InvokeLateUpdate();
            Assert.AreEqual(GridLayout.CellSwizzle.XYZ, cachedSwizzle.GetValue(renderer));

            grid.cellSwizzle = GridLayout.CellSwizzle.XZY;
            InvokeLateUpdate();

            Assert.AreEqual(GridLayout.CellSwizzle.XZY, cachedSwizzle.GetValue(renderer));
        }
    }
}
