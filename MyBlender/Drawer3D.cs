using MathNet.Numerics.LinearAlgebra;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MyBlender
{
    internal class Drawer3D
    {
        private const string difTexturePath = "your path.png";
        private const string normTexturePath = "your path.tga.png";
        private const string specTexturePath = "your path.tga.png";

        private readonly Bitmap _bitmap;
        private readonly int _width;
        private readonly int _height;
        private int depth;

        private double[] zBuffer;
        private Texturing texturing;

        public Drawer3D(PictureBox pb)
        {
            _width = pb.Width;
            _height = pb.Height;
            _bitmap = new Bitmap(_width, _height);
            zBuffer = new double[_width * _height];
            texturing = new Texturing(difTexturePath, normTexturePath, specTexturePath);
        }

        public Vector<double> CoordinateTransform(Vector<double> vector, double observe, double screenPos, double far, double width, double height)
        {
            var scale = width / (2 * screenPos * Math.Tan(observe / 2));

            if (vector[2] > 0 && vector[2] < far)
            {
                var delta = screenPos / vector[2];// * scale;
                vector *= delta;
                vector[0] += width / 2;
                vector[1] -= height / 2;
                vector[1] *= -1;
                if (vector[0] > 0 && vector[0] < width && vector[1] > 0 && vector[1] < height)
                    return vector;
            }
            return Vector<double>.Build.Dense(4, double.NaN);
        }

        public Bitmap DDAWire(WireData wire, WireData worldData, FongLightning light, Vector<double> eye)
        {
            var rect = new Rectangle(0, 0, _width, _height);
            depth = Bitmap.GetPixelFormatSize(_bitmap.PixelFormat) / 8;
            var buffer = new byte[_bitmap.Width * _bitmap.Height * depth];
            BufferInit();
            var actions = new List<Action>();
            Parallel.ForEach(wire.F, (poly) => FillPolygon(buffer, poly, wire, worldData, light, eye));
            var data = _bitmap.LockBits(rect, ImageLockMode.ReadWrite, _bitmap.PixelFormat);
            Marshal.Copy(buffer, 0, data.Scan0, buffer.Length);
            _bitmap.UnlockBits(data);
            return _bitmap;
        }

        private void DDAAxis(byte[] buffer, Vector<double> zero, Vector<double> axis, Color color)
        {
            if (axis[0] < 0) axis[0] = 0;
            if (axis[1] < 0) axis[1] = 0;
            if (axis[0] > _width) axis[0] = _width;
            if (axis[1] > _height) axis[1] = _height;
            DDALine(buffer, zero[0], zero[1], axis[0], axis[1], color);
        }

        public void DDAPolygon(byte[] buffer, List<Vector<double>> poly, WireData wire, Color color)
        {
            for (int i = 0; i < poly.Count - 1; i++)
            {
                int num0 = (int)poly[i][0];
                int num1 = (int)poly[i + 1][0];
                DDALine(buffer, wire.V[num0][0], wire.V[num0][1], wire.V[num1][0], wire.V[num1][1], color);
            }
            DDALine(buffer, wire.V[(int)poly.Last()[0]][0], wire.V[(int)poly.Last()[0]][1],
                wire.V[(int)poly.First()[0]][0], wire.V[(int)poly.First()[0]][1], color);
        }

        public void DDALine(byte[] buffer, double x0, double y0, double x1, double y1, Color color)
        {
            double dx = x1 - x0;
            double dy = y1 - y0;
            double step;
            if (Math.Abs(dx) > Math.Abs(dy))
                step = Math.Abs(dx);
            else
                step = Math.Abs(dy);

            double x = x0;
            double y = y0;
            double incX = dx / step;
            double incY = dy / step;
            for (int i = 0; i < step; i++)
            {
                if (x > 0 && y > 0 && x < _width && y < _height)
                {
                    FillPixel(buffer, (int)x, (int)y, color);
                    x += incX;
                    y += incY;
                }
            }
        }

        public void FillPixel(byte[] buffer, int x, int y, Color color)
        {
            if (x > 0 && y > 0 && x < _width && y < _height)
            {
                var offset = ((y * _width) + x) * depth;
                buffer[offset] = color.B;
                buffer[offset + 1] = color.G;
                buffer[offset + 2] = color.R;
                buffer[offset + 3] = color.A;
            }
        }

        public void FillPolygon(byte[] buffer, List<Vector<double>> poly, WireData screenData, WireData worldData, FongLightning light, Vector<double> eye)
        {
            var v0_info = poly[0];
            for (int i = 2; i < poly.Count; i++)
            {
                var v1_info = poly[i - 1];
                var v2_info = poly[i];
                //для модели освещени Ламберта передать в FillTriangle color вместо light
                //var color = LambertLighting(worldData, (int)v0_info[0], (int)v1_info[0], (int)v2_info[0], light.position);
                FillTriangle(buffer, screenData, worldData, v0_info, v1_info, v2_info, light, eye);
            }
        }

        private void FillTriangle(byte[] buffer, WireData data, Vector<double> v0_info, Vector<double> v1_info, Vector<double> v2_info, Color color)
        {
            var v0 = data.V[(int)v0_info[0]];
            var v1 = data.V[(int)v1_info[0]];
            var v2 = data.V[(int)v2_info[0]];

            if (isVisible(v0, v1, v2))
            {
                if (v0[1] > v1[1]) (v0, v1) = (v1, v0);
                if (v0[1] > v2[1]) (v0, v2) = (v2, v0);
                if (v1[1] > v2[1]) (v1, v2) = (v2, v1);

                var kv1 = (v2 - v0) / (v2[1] - v0[1]);
                var kv2 = (v1 - v0) / (v1[1] - v0[1]);
                var kv3 = (v2 - v1) / (v2[1] - v1[1]);

                var top = Math.Max(0, (int)Math.Ceiling(v0[1]));
                var bottom = Math.Min(_height, (int)Math.Ceiling(v2[1]));
                for (int i = top; i < bottom; i++)
                {
                    {
                        var A = v0 + (i - v0[1]) * kv1;
                        var B = i < v1[1] ? v0 + (i - v0[1]) * kv2 : v1 + (i - v1[1]) * kv3;

                        if (A[0] > B[0]) (A, B) = (B, A);
                        A[0] = Math.Max(Math.Ceiling(A[0]), 0);
                        B[0] = Math.Min(Math.Ceiling(B[0]), _width);
                        for (int j = (int)A[0]; j < B[0]; j++)
                        {
                            //Bufferization(buffer, j, i, A, B, color);
                        }
                    }
                }
            }
        }

        private void FillTriangle(byte[] buffer, WireData data, WireData worldData, Vector<double> v0_info, Vector<double> v1_info, Vector<double> v2_info, FongLightning light, Vector<double> eye)
        {
            var v0 = data.V[(int)v0_info[0]];
            var v1 = data.V[(int)v1_info[0]];
            var v2 = data.V[(int)v2_info[0]];

            if (isVisible(v0, v1, v2))
            {
                if (v0[1] > v1[1])
                {
                    (v0, v1) = (v1, v0);
                    (v0_info, v1_info) = (v1_info, v0_info);
                }
                if (v0[1] > v2[1])
                {
                    (v0, v2) = (v2, v0);
                    (v0_info, v2_info) = (v2_info, v0_info);
                }
                if (v1[1] > v2[1])
                {
                    (v1, v2) = (v2, v1);
                    (v1_info, v2_info) = (v2_info, v1_info);
                }

                var vn0 = data.VN[(int)v0_info[2]];
                var vn1 = data.VN[(int)v1_info[2]];
                var vn2 = data.VN[(int)v2_info[2]];

                var vt0 = data.VT[(int)v0_info[1]] * v0[3];
                var vt1 = data.VT[(int)v1_info[1]] * v1[3];
                var vt2 = data.VT[(int)v2_info[1]] * v2[3];

                var kv1 = (v2 - v0) / (v2[1] - v0[1]);
                var kv2 = (v1 - v0) / (v1[1] - v0[1]);
                var kv3 = (v2 - v1) / (v2[1] - v1[1]);

                var kvn1 = (vn2 - vn0) / (v2[1] - v0[1]);
                var kvn2 = (vn1 - vn0) / (v1[1] - v0[1]);
                var kvn3 = (vn2 - vn1) / (v2[1] - v1[1]);

                var kvt1 = (vt2 - vt0) / (v2[1] - v0[1]);
                var kvt2 = (vt1 - vt0) / (v1[1] - v0[1]);
                var kvt3 = (vt2 - vt1) / (v2[1] - v1[1]);

                var top = Math.Max(0, (int)Math.Ceiling(v0[1]));
                var bottom = Math.Min(_height, (int)Math.Ceiling(v2[1]));
                for (int i = top; i < bottom; i++)
                {
                    {
                        var A = v0 + (i - v0[1]) * kv1;
                        var normA = vn0 + (i - v0[1]) * kvn1;
                        //var t = (i - v0[1]) / (v2[1] - v0[1]);
                        //var uvA = ((1 - t) * vt0 * v0[3] + t * vt2 * v2[3]) / ((1 - t) * v0[3] + t * v2[3]);
                        var uvA = vt0 + (i - v0[1]) * kvt1;

                        Vector<double>? B, normB, uvB;
                        if (i < v1[1])
                        {
                            B = v0 + (i - v0[1]) * kv2;
                            normB = vn0 + (i - v0[1]) * kvn2;
                            //t = (i - v0[1]) / (v1[1] - v0[1]);
                            //uvB = ((1 - t) * vt0 * v0[3] + t * vt1 * v1[3]) / ((1 - t) * v0[3] + t * v1[3]);
                            uvB = vt0 + (i - v0[1]) * kvt2;
                        }
                        else
                        {
                            B = v1 + (i - v1[1]) * kv3;
                            normB = vn1 + (i - v1[1]) * kvn3;
                            //t = (i - v1[1]) / (v2[1] - v1[1]);
                            //uvB = ((1 - t) * vt1 * v1[3] + t * vt2 * v2[3]) / ((1 - t) * v1[3] + t * v2[3]);
                            uvB = vt1 + (i - v1[1]) * kvt3;
                        }

                        if (A[0] > B[0])
                        {
                            (A, B) = (B, A);
                            (normA, normB) = (normB, normA);
                            (uvA, uvB) = (uvB, uvA);
                        }

                        var k = (B - A) / (B[0] - A[0]);
                        var kvn = (normB - normA) / (B[0] - A[0]);
                        var kvt = (uvB - uvA) / (B[0] - A[0]);
                        A[0] = Math.Ceiling(A[0]);
                        B[0] = Math.Ceiling(B[0]);

                        if (A[0] != B[0])
                        {
                            //var oldAx = A[0];
                            if (A[0] < 0)
                            {
                                normA += (0 - A[0]) * kvn;
                                //t = (0 - oldAx) / (B[0] - oldAx);
                                //uvA = ((1 - t) * uvA * A[3] + t * uvB * B[3]) / ((1 - t) * A[3] + t * B[3]);
                                uvA += (0 - A[0]) * kvt;
                                A += (0 - A[0]) * k;
                            }

                            //var oldBx = B[0];
                            if (B[0] > _width)
                            {
                                B[0] = _width;
                                //t = (_width - oldAx) / (oldBx - oldAx);
                                //uvB = ((1 - t) * uvA * A[3] + t * uvB * B[3]) / ((1 - t) * A[3] + t * B[3]);
                            }

                            var P = A;
                            var norm = normA;
                            var uv = uvA;
                            for (int j = (int)A[0]; j < B[0]; j++)
                            {
                                //t = (j - oldAx) / (oldBx - oldAx);
                                //var uv = ((1 - t) * uvA * A[3] + t * uvB * B[3]) / ((1 - t) * A[3] + t * B[3]);
                                Bufferization(buffer, j, i, light, norm, uv / P[3], P, data);
                                P += k;
                                norm += kvn;
                                uv += kvt;
                            }
                        }
                    }
                }
            }
        }

        private void BufferInit()
        {
            for (int i = 0; i < zBuffer.Length; i++)
            {
                zBuffer[i] = double.PositiveInfinity;
            }
        }

        private void Bufferization(byte[] buffer, int x, int y, FongLightning light, Vector<double> norm, Vector<double> texture, Vector<double> P, WireData data)
        {
            int idx = (int)P[1] * _width + (int)P[0];
            if (zBuffer[idx] > P[2])
            {
                zBuffer[idx] = P[2];
                var dif = texturing.GetPixelColor(texture[0], texture[1]);
                Color color;
                if (RayTracing(P, light, data))
                {
                    var normal = texturing.GetPixelNormal(texture[0], texture[1]);
                    var spec = texturing.GetPixelSpecular(texture[0], texture[1]);
                    color = light.GetPixelColor(normal, P, dif, dif, spec);
                }
                else
                {
                    color = light.GetDifColor(dif);
                }

                FillPixel(buffer, x, y, color);
            }
        }

        public bool isVisible(Vector<double> v0, Vector<double> v1, Vector<double> v2)
        {
            Vector<double> r1 = v1 - v0;
            Vector<double> r2 = v2 - v0;
            return r1[1] * r2[0] - r1[0] * r2[1] > 0;
        }


        private Color LambertLighting(WireData worldData, int v0_idx, int v1_idx, int v2_idx, Vector<double> light)
        {
            light = VectorOperations.VectorNormalize(light);
            light = Vector<double>.Build.DenseOfArray(new[] { light[0], light[1], light[2] });
            Vector<double> n = VectorOperations.VectorMultiply3D((worldData.V[v2_idx] - worldData.V[v0_idx]), (worldData.V[v1_idx] - worldData.V[v0_idx]));
            var intensity = Math.Max(-light * VectorOperations.VectorNormalize(n), 0);
            var mid = (worldData.C[v0_idx] + worldData.C[v1_idx] + worldData.C[v2_idx]) / 3 * intensity;
            return Color.FromArgb((int)mid[1], (int)mid[2], (int)mid[3]);
        }

        private bool RayTracing(Vector<double> P, FongLightning light, WireData data)
        {
            var dir = P - light.position;
            double len = dir.L2Norm();
            dir = VectorOperations.VectorNormalize(dir);
            dir = Vector<double>.Build.DenseOfArray(new double[] { dir[0], dir[1], dir[2] });
            var light3D = Vector<double>.Build.DenseOfArray(new double[] { light.position[0], light.position[1], light.position[2] });
            foreach (var poly in data.F)
            {
                var v0_info = poly[0];
                var v0 = Vector<double>.Build.DenseOfArray(new double[] { data.V[(int)v0_info[0]][0], data.V[(int)v0_info[0]][1], data.V[(int)v0_info[0]][2] });
                for (int i = 2; i < poly.Count; i++)
                {
                    var v1_info = poly[i - 1];
                    var v2_info = poly[i];
                    var v1 = Vector<double>.Build.DenseOfArray(new double[] { data.V[(int)v1_info[0]][0], data.V[(int)v1_info[0]][1], data.V[(int)v1_info[0]][2] });
                    var v2 = Vector<double>.Build.DenseOfArray(new double[] { data.V[(int)v2_info[0]][0], data.V[(int)v2_info[0]][1], data.V[(int)v2_info[0]][2] });
                    double polyLen = TriangleIntersection(light3D, dir, v0, v1, v2);
                    if (polyLen > 0 && len - polyLen > 0.00001)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private double TriangleIntersection(Vector<double> lightPos, Vector<double> lightDir, Vector<double> v0, Vector<double> v1, Vector<double> v2)
        { 
            var e1 = v1 - v0;
            var e2 = v2 - v0;
            var pvec = VectorOperations.VectorMultiply3D(lightDir, e2);
            double det = e1 * pvec;
            if (det > -0.00001 && det < 0.00001)
                return 0;

            var tvec = lightPos - v0;
            double u = tvec * pvec / det;
            if (u < 0 || u > 1)
                return 0;

            var qvec = VectorOperations.VectorMultiply3D(tvec, e1);
            double v = lightDir * qvec / det;
            if (v < 0 || v + u > 1)
                return 0;

            return e2 * qvec / det;
        }
    }
}
