using MathNet.Numerics.LinearAlgebra;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace MyBlender
{
    internal class Texturing
    {
        private TextureData difTexture;
        private TextureData normTexture;
        private TextureData specTexture;

        public Texturing(string difTexturePath, string normTexturePath, string specTexturePath)
        {
            difTexture = new TextureData(difTexturePath);
            normTexture = new TextureData(normTexturePath);
            specTexture = new TextureData(specTexturePath);
        }

        public Bitmap DifTextureToBitmap(Bitmap bitmap)
        {
            if (difTexture.arr != null)
            {
                var rect = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
                var data = bitmap.LockBits(rect, ImageLockMode.ReadWrite, bitmap.PixelFormat);
                Marshal.Copy(difTexture.arr, 0, data.Scan0, bitmap.Width * bitmap.Height * 4);
                bitmap.UnlockBits(data);
            }
            return bitmap;
        }

        public Color GetPixelColor(double x, double y)
        {
            var values = difTexture.GetPixelValues(x, y);
            return Color.FromArgb(values[3], values[2], values[1], values[0]);
        }

        public Vector<double> GetPixelNormal(double x, double y)
        {
            var values = normTexture.GetPixelValues(x, y);
            var doubleValues = new double[4];
            for ( var i = 1; i < values.Length; i++ )
            {
                doubleValues[3 - i] = values[i] / 255.0;
            }
            doubleValues[3] = 0;
            var vec = Vector<double>.Build.DenseOfArray(doubleValues);
            vec = VectorOperations.VectorNormalize(vec * 2 - 1);
            return vec;
        }

        public Color GetPixelSpecular(double x, double y)
        {
            var values = specTexture.GetPixelValues(x, y);
            return Color.FromArgb(values[3], values[2], values[1], values[0]);
        }
    }
}
