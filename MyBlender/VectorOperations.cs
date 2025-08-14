using MathNet.Numerics.LinearAlgebra;

namespace MyBlender
{
    internal class VectorOperations
    {
        public static Vector<double> VectorMultiply3D(Vector<double> v1, Vector<double> v2)
        {
            var result = Vector<double>.Build.Dense(3);
            result[0] = v1[1] * v2[2] - v1[2] * v2[1];
            result[1] = v1[2] * v2[0] - v1[0] * v2[2];
            result[2] = v1[0] * v2[1] - v1[1] * v2[0];
            return result;
        }

        public static Vector<double> VectorNormalize(Vector<double> vector)
        {
            var len = vector.L2Norm();
            if (len == 0) len = 1;
            return vector / len;
        }

        public static Vector<double> ConvertTo3D(Vector<double> vector)
        {
            return Vector<double>.Build.DenseOfArray(new[] { vector[0], vector[1], vector[2] });
        }

        public static Vector<double> LocalScale(Vector<double> vector, Vector<double> scale)
        {
            for (int i = 0; i < scale.Count; i++)
            {
                vector[i] *= scale[i];
            }

            return vector;
        }

        public static Vector<double> LocalMove(Vector<double> vector, Vector<double> delta)
        {
            for (int i = 0; i < delta.Count; i++)
            {
                vector[i] += delta[i] * vector[3];
            }

            return vector;
        }

        public static Vector<double> LocalRotateX(Vector<double> vector, double angle)
        {
            vector[1] = Math.Cos(angle) * vector[1] - Math.Sin(angle) * vector[2];
            vector[2] = Math.Sin(angle) * vector[1] + Math.Cos(angle) * vector[2];
            return vector;
        }

        public static Vector<double> LocalRotateY(Vector<double> vector, double angle)
        {
            vector[0] = Math.Cos(angle) * vector[0] + Math.Sin(angle) * vector[2];
            vector[2] = -Math.Sin(angle) * vector[0] + Math.Cos(angle) * vector[2];
            return vector;
        }

        public static Vector<double> LocalRotateZ(Vector<double> vector, double angle)
        {
            vector[0] = Math.Cos(angle) * vector[0] - Math.Sin(angle) * vector[1];
            vector[1] = Math.Sin(angle) * vector[0] + Math.Cos(angle) * vector[1];
            return vector;
        }
    }
}
