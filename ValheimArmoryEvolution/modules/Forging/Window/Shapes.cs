using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimArmoryEvolution.modules.Forging {

    // A flat box with a thin edge.
    internal class Plate : MaskableGraphic {
        private Color edge;
        private float thick;

        internal Plate Paint(Color fill, Color edge = default, float thick = 0f) {
            if (color != fill) { color = fill; }
            if (this.edge != edge || this.thick != thick) { (this.edge, this.thick) = (edge, thick); SetVerticesDirty(); }
            return this;
        }

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            Rect box = GetPixelAdjustedRect();
            Quad(mesh, box.xMin, box.yMin, box.xMax, box.yMax, color);
            if (thick <= 0f) { return; }
            Quad(mesh, box.xMin, box.yMin, box.xMax, box.yMin + thick, edge);
            Quad(mesh, box.xMin, box.yMax - thick, box.xMax, box.yMax, edge);
            Quad(mesh, box.xMin, box.yMin, box.xMin + thick, box.yMax, edge);
            Quad(mesh, box.xMax - thick, box.yMin, box.xMax, box.yMax, edge);
        }

        private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color32 color) {
            int at = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left, bottom), color, Vector4.zero);
            mesh.AddVert(new Vector3(left, top), color, Vector4.zero);
            mesh.AddVert(new Vector3(right, top), color, Vector4.zero);
            mesh.AddVert(new Vector3(right, bottom), color, Vector4.zero);
            mesh.AddTriangle(at, at + 1, at + 2);
            mesh.AddTriangle(at, at + 2, at + 3);
        }
    }

    // Dark at the top of the screen, for the words there.
    internal class TopShade : MaskableGraphic {
        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            Rect box = GetPixelAdjustedRect();
            Color clear = new Color(color.r, color.g, color.b, 0f);
            mesh.AddVert(new Vector3(box.xMin, box.yMin), clear, Vector4.zero);
            mesh.AddVert(new Vector3(box.xMin, box.yMax), color, Vector4.zero);
            mesh.AddVert(new Vector3(box.xMax, box.yMax), color, Vector4.zero);
            mesh.AddVert(new Vector3(box.xMax, box.yMin), clear, Vector4.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(0, 2, 3);
        }
    }

    // The lines from the parts to their pictures, each with a ring where it touches the weapon. Their sides fade out over a
    // pixel, as the game's GUI has no smoothing of its own.
    internal class Lines : MaskableGraphic {
        internal struct Line {
            internal Vector2 From, Bend, To;
            internal Color Color;
            internal float Width;
        }

        private const float Fade = 1.2f, Ring = 6f;
        internal readonly List<Line> All = new List<Line>();
        // Draws an arrow head instead: 1 up, -1 down.
        internal int Arrow;
        // Without the rings.
        internal bool Bare;

        protected override void OnPopulateMesh(VertexHelper mesh) {
            mesh.Clear();
            if (Arrow != 0) {
                Stroke(mesh, new Vector2(-8f, -4f * Arrow), new Vector2(0.7f, 4.7f * Arrow), 3f, color);
                Stroke(mesh, new Vector2(-0.7f, 4.7f * Arrow), new Vector2(8f, -4f * Arrow), 3f, color);
                return;
            }
            foreach (Line line in All) {
                Vector2 start = Bare ? line.From : line.From + (line.Bend - line.From).normalized * Ring;
                Stroke(mesh, start, line.Bend, line.Width, line.Color);
                Stroke(mesh, line.Bend, line.To, line.Width, line.Color);
                if (Bare) { continue; }
                Color dark = new Color(0.08f, 0.06f, 0.05f, line.Color.a);
                Disc(mesh, line.From, 0f, Ring, dark);
                Disc(mesh, line.From, Ring - line.Width / 2f, Ring + line.Width / 2f, line.Color);
            }
        }

        private static void Stroke(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color) {
            Vector2 along = (to - from).normalized, across = new Vector2(-along.y, along.x);
            Color clear = new Color(color.r, color.g, color.b, 0f);
            float half = width / 2f;
            (float, Color)[] rows = { (-half - Fade, clear), (-half, color), (half, color), (half + Fade, clear) };
            int at = mesh.currentVertCount;
            foreach ((float off, Color shade) in rows) {
                mesh.AddVert(from + across * off, shade, Vector4.zero);
                mesh.AddVert(to + across * off, shade, Vector4.zero);
            }
            Join(mesh, at, 3);
        }

        private static void Disc(VertexHelper mesh, Vector2 middle, float inner, float outer, Color color) {
            const int Sides = 24;
            Color clear = new Color(color.r, color.g, color.b, 0f);
            (float, Color)[] rings = { (Mathf.Max(0f, inner - Fade), inner > 0f ? clear : color), (inner, color), (outer, color), (outer + Fade, clear) };
            for (int side = 0; side < Sides; side++) {
                Vector2 a = Turned(side), b = Turned(side + 1);
                int at = mesh.currentVertCount;
                foreach ((float far, Color shade) in rings) {
                    mesh.AddVert(middle + a * far, shade, Vector4.zero);
                    mesh.AddVert(middle + b * far, shade, Vector4.zero);
                }
                Join(mesh, at, 3);
            }
            Vector2 Turned(int side) => new Vector2(Mathf.Cos(side * Mathf.PI * 2f / Sides), Mathf.Sin(side * Mathf.PI * 2f / Sides));
        }

        private static void Join(VertexHelper mesh, int at, int strips) {
            for (int i = 0; i < strips; i++, at += 2) {
                mesh.AddTriangle(at, at + 1, at + 3);
                mesh.AddTriangle(at, at + 3, at + 2);
            }
        }
    }
}
