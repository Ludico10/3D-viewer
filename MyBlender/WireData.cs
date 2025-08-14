using MathNet.Numerics.LinearAlgebra;

namespace MyBlender
{
    internal class WireData
    {
        public List<Vector<double>> V { get; set; }
        public List<Vector<double>> VT { get; set; }
        public List<Vector<double>> VN { get; set; }
        public List<Vector<double>> C { get; set; }
        public List<List<Vector<double>>> F { get; set; }

        public WireData()
        {
            V = new List<Vector<double>>();
            VT = new List<Vector<double>>();
            VN = new List<Vector<double>>();
            C = new List<Vector<double>>();
            F = new List<List<Vector<double>>>();
        }

        public WireData(WireData data)
        {
            this.V = new List<Vector<double>>(data.V);
            this.VT = new List<Vector<double>>(data.VT);
            this.VN = new List<Vector<double>>(data.VN);
            this.C = new List<Vector<double>>(data.C);
            this.F = new List<List<Vector<double>>>(data.F);
        }

        public void FillColor(Color color)
        {
            for (int i = 0; i < this.V.Count; i++)
            {
                C.Add(Vector<double>.Build.DenseOfArray(new double[] { color.A, color.R, color.G, color.B}));
            }
        }

        public static Vector<double> CreateEye(double R, double Alpha, double Phi)
        {
            return Vector<double>.Build.DenseOfArray(new[]
            {
                    R * Math.Cos(Phi) * Math.Sin(Alpha),
                    R * Math.Sin(Phi),
                    R * Math.Cos(Phi) * Math.Cos(Alpha)
            });
        }

        public static Matrix<double> CreateView(Vector<double> eye, Vector<double> target)
        {
            var ZAxis = eye - target;
            ZAxis /= ZAxis.L2Norm();
            var up = Vector<double>.Build.DenseOfArray(new[] { 0.0, 1.0, 0.0 });
            //var up = VectorOperations.VectorMultiply3D(ZAxis, Vector<double>.Build.DenseOfArray(new[] { 0, 1.0, 0 }));
            //up = VectorOperations.VectorMultiply3D(up, ZAxis);
            var XAxis = VectorOperations.VectorMultiply3D(up, ZAxis);
            XAxis /= XAxis.L2Norm();
            up = VectorOperations.VectorMultiply3D(ZAxis, XAxis);
            up /= up.L2Norm();

            var matrix = Matrix<double>.Build.DenseOfArray(new[,]
                    { { XAxis[0], XAxis[1], XAxis[2], -(XAxis * eye) },
                      {    up[0],    up[1],    up[2],    -(up * eye) },
                      { ZAxis[0], ZAxis[1], ZAxis[2], -(ZAxis * eye) },
                      {        0,        0,        0,             1  }
                    });
            return matrix;
        }

        public static Matrix<double> CreateProjection(double fov, double aspect, double near, double far)
        {
            var scalar = far / (near - far);
            var tan = Math.Tan(fov / 2);
            var matrix = Matrix<double>.Build.DenseOfArray(new[,]
                    { { 1.0 / (aspect * tan),         0,      0,             0 },
                      {                    0, 1.0 / tan,      0,             0 },
                      {                    0,         0, scalar, near * scalar },
                      {                    0,         0,     -1,             0 }
                    });
            return matrix;
        }

        public static Matrix<double> CreateViewport(double width, double height, double Xmin, double Ymin)
        {
            var matrix = Matrix<double>.Build.DenseOfArray(new[,]
                    { { width / 2,           0, 0,  Xmin + width / 2 },
                      {         0, -height / 2, 0, Ymin + height / 2 },
                      {         0,           0, 1,                 0 },
                      {         0,           0, 0,                 1 }
                    });
            return matrix;
        }
    }
}
