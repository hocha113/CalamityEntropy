using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CalamityEntropy.Core
{
    public class GeometryShape
    {
        private List<Vector2> vertices;
        private List<Vector2> edges;
        private Vector2 position;

        public List<Vector2> Vertices => vertices;  //局部坐标顶点
        public List<Vector2> Edges => edges;

        public Vector2 Position {
            get => position;
            set => position = value;
        }

        public GeometryShape(List<Vector2> vertices) {
            this.vertices = new List<Vector2>(vertices);
            CalculateEdges();
            position = Vector2.Zero;
        }

        public GeometryShape(List<Vector2> vertices, Vector2 position) {
            this.vertices = new List<Vector2>(vertices);
            this.position = position;
            CalculateEdges();
        }

        private void CalculateEdges() {
            edges = new List<Vector2>();

            for (int i = 0; i < vertices.Count; i++) {
                Vector2 edge = vertices[(i + 1) % vertices.Count] - vertices[i];
                edges.Add(edge);
            }
        }

        public List<Vector2> GetWorldVertices() {
            return vertices.Select(v => v + position).ToList();
        }

        /// <summary>分离轴定理(SAT)多边形碰撞检测</summary>
        public bool CheckCollision(GeometryShape other) {
            List<Vector2> axes = new List<Vector2>();

            foreach (Vector2 edge in edges) {
                axes.Add(new Vector2(-edge.Y, edge.X));
            }

            foreach (Vector2 edge in other.edges) {
                axes.Add(new Vector2(-edge.Y, edge.X));
            }

            for (int i = 0; i < axes.Count; i++) {
                axes[i] = Vector2.Normalize(axes[i]);
            }

            foreach (Vector2 axis in axes) {
                if (axis.LengthSquared() < float.Epsilon)
                    continue;

                float minA = float.MaxValue;
                float maxA = float.MinValue;
                foreach (Vector2 vertex in GetWorldVertices()) {
                    float projection = Vector2.Dot(vertex, axis);
                    minA = Math.Min(minA, projection);
                    maxA = Math.Max(maxA, projection);
                }

                float minB = float.MaxValue;
                float maxB = float.MinValue;
                foreach (Vector2 vertex in other.GetWorldVertices()) {
                    float projection = Vector2.Dot(vertex, axis);
                    minB = Math.Min(minB, projection);
                    maxB = Math.Max(maxB, projection);
                }

                if (maxA < minB || maxB < minA) {
                    return false;
                }
            }

            return true;
        }

        /// <summary>调试绘制顶点与边</summary>
        public void Draw(SpriteBatch spriteBatch, Texture2D texture, Color color) {
            List<Vector2> worldVertices = GetWorldVertices();

            foreach (Vector2 vertex in worldVertices) {
                spriteBatch.Draw(texture, vertex, color);
            }

            for (int i = 0; i < worldVertices.Count; i++) {
                Vector2 start = worldVertices[i];
                Vector2 end = worldVertices[(i + 1) % worldVertices.Count];

                float angle = (float)Math.Atan2(end.Y - start.Y, end.X - start.X);
                float length = Vector2.Distance(start, end);

                spriteBatch.Draw(texture,
                                start,
                                null,
                                color,
                                angle,
                                Vector2.Zero,
                                new Vector2(length, 1),
                                SpriteEffects.None,
                                0);
            }
        }
    }
}